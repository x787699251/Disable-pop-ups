using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using Microsoft.Win32;

namespace DomainGate;

internal static class Manager
{
	private struct Recovery
	{
		public uint reset;

		public IntPtr msg;

		public IntPtr cmd;

		public int count;

		public IntPtr ptr;
	}

	private const string Adv = "advapi32.dll";

	private const string Key = "SYSTEM\\CurrentControlSet\\Services\\AdobeDomainGate";

	private static readonly string Quoted = "\"" + Product.ServicePath + "\"";

	private static readonly string[] Files = new string[4] { "GateService.exe", "WinDivert.dll", "WinDivert64.sys", "WinDivert.LICENSE.txt" };

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr OpenSCManager(string machine, string db, int rights);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr OpenService(IntPtr m, string name, int rights);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateService(IntPtr m, string name, string display, int rights, int type, int start, int error, string path, string group, IntPtr tag, string deps, string account, string pwd);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool CloseServiceHandle(IntPtr h);

	[DllImport("advapi32.dll", SetLastError = true)]
	private static extern bool DeleteService(IntPtr h);

	[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool ChangeServiceConfig2(IntPtr h, int level, ref Recovery r);

	private static IntPtr Valid(IntPtr h)
	{
		if (h == IntPtr.Zero)
		{
			throw new Win32Exception();
		}
		return h;
	}

	private static void Register()
	{
		IntPtr intPtr = Valid(OpenSCManager(null, null, 3));
		IntPtr intPtr2 = IntPtr.Zero;
		try
		{
			intPtr2 = Valid(CreateService(intPtr, "AdobeDomainGate", "adobe禁止弹窗", 65554, 16, 2, 1, Quoted, null, IntPtr.Zero, "BFE\0\0", null, null));
			int[] array = new int[6] { 1, 3000, 1, 10000, 1, 60000 };
			GCHandle gCHandle = GCHandle.Alloc(array, GCHandleType.Pinned);
			try
			{
				Recovery r = new Recovery
				{
					reset = 86400u,
					count = array.Length / 2,
					ptr = gCHandle.AddrOfPinnedObject()
				};
				if (!ChangeServiceConfig2(intPtr2, 2, ref r))
				{
					throw new Win32Exception();
				}
			}
			finally
			{
				gCHandle.Free();
			}
		}
		finally
		{
			if (intPtr2 != IntPtr.Zero)
			{
				CloseServiceHandle(intPtr2);
			}
			CloseServiceHandle(intPtr);
		}
	}

	private static void Unregister()
	{
		IntPtr intPtr = Valid(OpenSCManager(null, null, 1));
		IntPtr intPtr2 = IntPtr.Zero;
		try
		{
			intPtr2 = Valid(OpenService(intPtr, "AdobeDomainGate", 65536));
			if (!DeleteService(intPtr2))
			{
				throw new Win32Exception();
			}
		}
		finally
		{
			if (intPtr2 != IntPtr.Zero)
			{
				CloseServiceHandle(intPtr2);
			}
			CloseServiceHandle(intPtr);
		}
	}

	private static bool Exists(out bool automatic)
	{
		automatic = false;
		using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\AdobeDomainGate");
		if (registryKey == null)
		{
			return false;
		}
		string a = Convert.ToString(registryKey.GetValue("ImagePath"));
		if (!string.Equals(a, Quoted, StringComparison.OrdinalIgnoreCase) || Convert.ToInt32(registryKey.GetValue("Type")) != 16)
		{
			throw new InvalidOperationException("同名服务的路径或类型不符，已停止操作。");
		}
		automatic = Convert.ToInt32(registryKey.GetValue("Start")) == 2;
		return true;
	}

	private static void SecureFolder()
	{
		if (!Directory.Exists(Product.Folder))
		{
			DirectorySecurity directorySecurity = new DirectorySecurity();
			directorySecurity.SetSecurityDescriptorSddlForm("O:BAG:BAD:P(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)(A;OICI;0x1200a9;;;BU)");
			Directory.CreateDirectory(Product.Folder, directorySecurity);
		}
		if ((File.GetAttributes(Product.Folder) & FileAttributes.ReparsePoint) != 0)
		{
			throw new InvalidOperationException("服务目录不能是链接。");
		}
		DirectorySecurity accessControl = Directory.GetAccessControl(Product.Folder);
		string value = accessControl.GetOwner(typeof(SecurityIdentifier)).Value;
		if (value != "S-1-5-32-544" && value != "S-1-5-18")
		{
			throw new InvalidOperationException("服务目录所有者异常。");
		}
		foreach (FileSystemAccessRule accessRule in accessControl.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier)))
		{
			string value2 = accessRule.IdentityReference.Value;
			if (value2 != "S-1-5-32-544" && value2 != "S-1-5-18" && accessRule.AccessControlType == AccessControlType.Allow && (accessRule.FileSystemRights & (FileSystemRights.Write | FileSystemRights.DeleteSubdirectoriesAndFiles | FileSystemRights.Delete | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership)) != 0)
			{
				throw new InvalidOperationException("服务目录的写入权限不安全。");
			}
		}
	}

	private static Stream Embedded(string name)
	{
		Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
		if (manifestResourceStream == null)
		{
			throw new IOException("缺少内置组件 " + name);
		}
		return manifestResourceStream;
	}

	private static bool Same(string file, string name)
	{
		if (!File.Exists(file) || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
		{
			return false;
		}
		using Stream s = Embedded(name);
		return Product.FileHash(file) == Product.Hash(s);
	}

	private static bool IsLegacy()
	{
		if (File.Exists(Product.ServicePath) && (File.GetAttributes(Product.ServicePath) & FileAttributes.ReparsePoint) == 0)
		{
			return Product.FileHash(Product.ServicePath) == "F5F9920671FD252D1B8A801AC1D3F894A7FEE502DC4A4F583386D682CD43834F";
		}
		return false;
	}

	private static void CheckEngine()
	{
		if (!Same(Product.ServicePath, "GateService.exe"))
		{
			throw new IOException(IsLegacy() ? "检测到旧版服务。请点击“启用拦截”升级，再保存关键词。" : "服务文件与此版本不一致，请先检查已安装的版本。");
		}
	}

	internal static T Exclusive<T>(Func<T> action)
	{
		using Mutex mutex = new Mutex(initiallyOwned: false, "Global\\AdobeDomainGate.Operation");
		try
		{
			if (!mutex.WaitOne(0))
			{
				throw new IOException("另一个窗口正在操作，请稍后重试。");
			}
		}
		catch (AbandonedMutexException)
		{
		}
		try
		{
			return action();
		}
		finally
		{
			mutex.ReleaseMutex();
		}
	}

	private static void Reload(Keywords target)
	{
		using ServiceController serviceController = new ServiceController("AdobeDomainGate");
		serviceController.ExecuteCommand(164);
		for (int i = 0; i < 100; i++)
		{
			if (Settings.Applied(target))
			{
				return;
			}
			Thread.Sleep(50);
		}
		string text = Diagnostic();
		throw new IOException((text.Length > 0) ? text : "未收到后台服务的确认。");
	}

	internal static bool Save(Keywords proposed, string original)
	{
		return Exclusive(delegate
		{
			bool flag = false;
			Keywords keywords;
			try
			{
				keywords = Settings.Read();
			}
			catch (Exception ex)
			{
				if ((!(ex is InvalidDataException) && !(ex is FormatException)) || original != null)
				{
					throw;
				}
				keywords = Keywords.Default;
			}
			if (original != null && keywords.Revision != original)
			{
				throw new IOException("其他窗口已修改关键词，请取消后重新打开高级功能。");
			}
			if (Exists(out var _))
			{
				using ServiceController serviceController = new ServiceController("AdobeDomainGate");
				if (serviceController.Status == ServiceControllerStatus.Running)
				{
					CheckEngine();
					flag = true;
				}
				else if (serviceController.Status != ServiceControllerStatus.Stopped)
				{
					throw new IOException("服务正在切换状态，请稍后重试。");
				}
			}
			Settings.Write(proposed);
			if (!flag)
			{
				return false;
			}
			try
			{
				Reload(proposed);
				Probe.Verify(blocked: true, proposed);
			}
			catch (Exception ex2)
			{
				try
				{
					Keywords keywords2 = Keywords.Create(keywords.Extra);
					Settings.Write(keywords2);
					Reload(keywords2);
				}
				catch (Exception ex3)
				{
					throw new IOException("更新未确认，请检查已保存的关键词并重新启用拦截。" + Reason(ex3));
				}
				throw new IOException("更新失败，已恢复原规则。" + Reason(ex2));
			}
			return true;
		});
	}

	private static void InstallFiles()
	{
		SecureFolder();
		if (IsLegacy())
		{
			File.Delete(Product.ServicePath);
		}
		string[] files = Files;
		string[] array = files;
		foreach (string text in array)
		{
			string text2 = Path.Combine(Product.Folder, text);
			if (File.Exists(text2))
			{
				if (!Same(text2, text))
				{
					throw new IOException(text + " 已存在且与内置版本不一致。");
				}
				continue;
			}
			try
			{
				using Stream stream = Embedded(text);
				using FileStream destination = new FileStream(text2, FileMode.CreateNew, FileAccess.Write, FileShare.None);
				stream.CopyTo(destination);
			}
			catch
			{
				try
				{
					File.Delete(text2);
				}
				catch
				{
				}
				throw;
			}
			if (!Same(text2, text))
			{
				throw new IOException(text + " 写入校验失败。");
			}
		}
		Product.CheckDriver();
	}

	private static string Diagnostic()
	{
		try
		{
			FileInfo fileInfo = new FileInfo(Product.ErrorPath);
			if (fileInfo.Exists && fileInfo.Length < 2048 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0)
			{
				return File.ReadAllText(Product.ErrorPath).Trim();
			}
		}
		catch
		{
		}
		return "";
	}

	private static string Reason(Exception ex)
	{
		while (ex.InnerException != null)
		{
			ex = ex.InnerException;
		}
		return ex.Message.Trim();
	}

	private static bool RemoveFiles()
	{
		if (!Directory.Exists(Product.Folder))
		{
			return true;
		}
		try
		{
			SecureFolder();
			File.Delete(Product.ErrorPath);
			string[] files = Files;
			string[] array = files;
			foreach (string text in array)
			{
				string text2 = Path.Combine(Product.Folder, text);
				if (!Same(text2, text) && (!(text == "GateService.exe") || !IsLegacy()))
				{
					continue;
				}
				for (int j = 0; j < 12; j++)
				{
					try
					{
						File.Delete(text2);
					}
					catch (IOException)
					{
						if (text == "WinDivert64.sys")
						{
							return false;
						}
						Thread.Sleep(100);
						continue;
					}
					catch (UnauthorizedAccessException)
					{
						if (text == "WinDivert64.sys")
						{
							return false;
						}
						throw;
					}
					break;
				}
			}
			if (Directory.GetFileSystemEntries(Product.Folder).Length == 0)
			{
				Directory.Delete(Product.Folder, recursive: false);
			}
			return !Directory.Exists(Product.Folder);
		}
		catch
		{
			return false;
		}
	}

	private static void RemoveService()
	{
		if (!Exists(out var _))
		{
			return;
		}
		using (ServiceController serviceController = new ServiceController("AdobeDomainGate"))
		{
			if (serviceController.Status == ServiceControllerStatus.StartPending)
			{
				for (int i = 0; i < 100; i++)
				{
					if (serviceController.Status != ServiceControllerStatus.StartPending)
					{
						break;
					}
					Thread.Sleep(100);
					serviceController.Refresh();
				}
			}
			if (serviceController.Status != ServiceControllerStatus.Stopped)
			{
				if (serviceController.Status != ServiceControllerStatus.StopPending)
				{
					serviceController.Stop();
				}
				serviceController.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(12.0));
			}
		}
		Unregister();
		for (int j = 0; j < 50; j++)
		{
			Thread.Sleep(100);
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\AdobeDomainGate");
			if (registryKey == null)
			{
				return;
			}
		}
		throw new IOException("服务正在移除，请关闭服务管理器后再检查。");
	}

	private static void Enable()
	{
		Keywords rules = Settings.Read();
		if (Exists(out var automatic))
		{
			if (File.Exists(Product.ServicePath) && !IsLegacy())
			{
				CheckEngine();
			}
			if (automatic && Get(verify: true).Mode == Mode.On)
			{
				return;
			}
			RemoveService();
		}
		InstallFiles();
		File.Delete(Product.ErrorPath);
		try
		{
			Register();
			using (ServiceController serviceController = new ServiceController("AdobeDomainGate"))
			{
				serviceController.Start();
				for (int i = 0; i < 180; i++)
				{
					serviceController.Refresh();
					if (serviceController.Status == ServiceControllerStatus.Running)
					{
						break;
					}
					if (serviceController.Status == ServiceControllerStatus.Stopped)
					{
						throw new IOException("服务启动失败。");
					}
					Thread.Sleep(100);
				}
				if (serviceController.Status != ServiceControllerStatus.Running)
				{
					throw new IOException("等待网络服务超时。");
				}
			}
			Probe.Verify(blocked: true, rules);
		}
		catch (Exception ex)
		{
			string text = Diagnostic();
			try
			{
				RemoveService();
				RemoveFiles();
			}
			catch (Exception ex2)
			{
				throw new IOException("启用失败，清理遇到问题。" + Reason(ex2));
			}
			throw new IOException((text.Length > 0) ? text : Reason(ex));
		}
	}

	internal static State Get(bool verify)
	{
		try
		{
			if (!Exists(out var automatic))
			{
				return new State(Mode.Off, "启用后将拦截域名中包含任一关键词的连接。");
			}
			using (ServiceController serviceController = new ServiceController("AdobeDomainGate"))
			{
				if (serviceController.Status != ServiceControllerStatus.Running)
				{
					string text = Diagnostic();
					return new State(Mode.Fault, (text.Length > 0) ? text : "后台服务未运行，请点击“启用拦截”。");
				}
			}
			CheckEngine();
			Keywords keywords = Settings.Read();
			if (!Settings.Applied(keywords))
			{
				return new State(Mode.Fault, "关键词尚未同步，请重新启用拦截。");
			}
			if (!automatic)
			{
				return new State(Mode.Fault, "服务运行中，但开机自动启动已被关闭。");
			}
			if (verify)
			{
				Probe.Verify(blocked: true, keywords);
				if (!Exists(out automatic))
				{
					return new State(Mode.Off, "启用后将拦截域名中包含任一关键词的连接。");
				}
			}
			return new State(Mode.On, "已按关键词拦截连接，后台服务运行正常。");
		}
		catch (Exception ex)
		{
			return new State(Mode.Fault, Reason(ex));
		}
	}

	internal static State Apply(bool block)
	{
		try
		{
			if (block)
			{
				Enable();
				State state = Get(verify: false);
				if (state.Mode == Mode.On)
				{
					state.Note = "已启用全部关键词，本机拦截测试通过。";
				}
				return state;
			}
			RemoveService();
			bool flag = RemoveFiles();
			Probe.Verify(blocked: false, Keywords.Default);
			State state2 = Get(verify: false);
			if (state2.Mode == Mode.Off)
			{
				state2.Note = (flag ? "已停止拦截，保存的关键词将在下次启用时生效。" : "拦截已关闭，部分组件仍保留在本机。");
			}
			return state2;
		}
		catch (Exception ex)
		{
			State state3 = Get(verify: false);
			if (state3.Mode == Mode.On || !block)
			{
				state3.Mode = Mode.Fault;
			}
			state3.Note = "操作未完成。" + Reason(ex);
			return state3;
		}
	}
}
