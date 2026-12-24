using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;

namespace DomainGate;

internal static class Product
{
	internal const string Name = "AdobeDomainGate";

	internal const string Scope = "";

	internal const int Port = 0;

	internal const string Display = "adobe禁止弹窗";

	internal const string Engine = "GateService.exe";

	internal const string DllHash = "C1E060EE19444A259B2162F8AF0F3FE8C4428A1C6F694DCE20DE194AC8D7D9A2";

	internal const string SysHash = "8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2";

	internal static readonly IPAddress Local = IPAddress.Loopback;

	internal static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "AdobeDomainGate");

	internal static readonly string ServicePath = Path.Combine(Folder, "GateService.exe");

	internal static readonly string ErrorPath = Path.Combine(Folder, "status.txt");

	internal static string Hash(Stream s)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(s)).Replace("-", "");
	}

	internal static string FileHash(string file)
	{
		using FileStream s = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
		return Hash(s);
	}

	internal static void CheckDriver()
	{
		if (FileHash(Path.Combine(Folder, "WinDivert.dll")) != "C1E060EE19444A259B2162F8AF0F3FE8C4428A1C6F694DCE20DE194AC8D7D9A2" || FileHash(Path.Combine(Folder, "WinDivert64.sys")) != "8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2")
		{
			throw new InvalidDataException("网络组件校验未通过。");
		}
	}
}
