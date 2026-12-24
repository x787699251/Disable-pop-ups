using System;
using System.IO;
using Microsoft.Win32;

namespace DomainGate;

internal static class Settings
{
	internal const int RefreshCommand = 164;

	private const string PathName = "SOFTWARE\\AdobeDomainGate";

	private const string ValueName = "DomainKeywords";

	private const string LoadedName = "LoadedRevision";

	internal static Keywords Read()
	{
		using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\AdobeDomainGate", writable: false);
		if (registryKey == null)
		{
			return Keywords.Default;
		}
		object value = registryKey.GetValue("DomainKeywords", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
		if (value == null)
		{
			return Keywords.Default;
		}
		if (!(value is string[] array) || array.Length == 0 || array.Length > 257 || !Guid.TryParseExact(array[0], "N", out var _))
		{
			throw new InvalidDataException("关键词配置无效，请在高级功能中重新保存。");
		}
		string[] array2 = new string[array.Length - 1];
		Array.Copy(array, 1, array2, 0, array2.Length);
		return new Keywords(array[0], Keywords.Create(array2).Extra);
	}

	internal static void Write(Keywords value)
	{
		using RegistryKey registryKey = Registry.LocalMachine.CreateSubKey("SOFTWARE\\AdobeDomainGate");
		if (value.Revision == "0")
		{
			registryKey.DeleteValue("DomainKeywords", throwOnMissingValue: false);
			return;
		}
		string[] array = new string[value.Extra.Length + 1];
		array[0] = value.Revision;
		value.Extra.CopyTo(array, 1);
		registryKey.SetValue("DomainKeywords", array, RegistryValueKind.MultiString);
	}

	internal static void Acknowledge(Keywords loaded)
	{
		if (loaded.Revision == "0")
		{
			return;
		}
		using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\AdobeDomainGate", writable: true);
		if (registryKey == null)
		{
			throw new IOException("未找到关键词配置。");
		}
		registryKey.SetValue("LoadedRevision", loaded.Revision, RegistryValueKind.String);
	}

	internal static bool Applied(Keywords saved)
	{
		if (saved.Revision == "0")
		{
			return true;
		}
		using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SOFTWARE\\AdobeDomainGate", writable: false);
		return registryKey != null && saved.Revision.Equals(registryKey.GetValue("LoadedRevision") as string, StringComparison.Ordinal);
	}
}
