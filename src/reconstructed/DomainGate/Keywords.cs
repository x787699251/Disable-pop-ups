using System;
using System.Collections.Generic;
using System.Globalization;

namespace DomainGate;

internal sealed class Keywords
{
	internal const string BuiltIn = "adobe";

	internal const int Limit = 256;

	internal readonly string Revision;

	internal readonly string[] Extra;

	internal static readonly Keywords Default = new Keywords("0", new string[0]);

	internal static volatile Keywords Current = Default;

	internal Keywords(string revision, string[] custom)
	{
		Revision = revision;
		Extra = (string[])custom.Clone();
	}

	internal static Keywords Create(IEnumerable<string> entries)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		hashSet.Add("adobe");
		HashSet<string> hashSet2 = hashSet;
		List<string> list = new List<string>();
		foreach (string entry in entries)
		{
			string item = Normalize(entry);
			if (hashSet2.Add(item))
			{
				list.Add(item);
			}
		}
		if (list.Count > 256)
		{
			throw new FormatException("最多可添加 " + 256 + " 个自定义关键词。");
		}
		return new Keywords(Guid.NewGuid().ToString("N"), list.ToArray());
	}

	internal static string Normalize(string raw)
	{
		string text = raw.Trim().Replace('。', '.').Replace('．', '.')
			.Replace('｡', '.');
		if (text.EndsWith(".", StringComparison.Ordinal))
		{
			text = text.Substring(0, text.Length - 1);
		}
		if (text.Length == 0 || text.Length > 253 || text.Contains(".."))
		{
			throw new FormatException("请输入有效的关键词或域名，最长 253 个字符。");
		}
		if (text.IndexOfAny(new char[9] { '/', ':', '@', '*', '?', '\\', '#', ' ', '\t' }) >= 0)
		{
			throw new FormatException("请只填关键词或域名，去掉网址前缀、路径、端口和通配符。");
		}
		string[] array = text.Split('.');
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Length == 0)
			{
				throw new FormatException("域名不能包含空白段。");
			}
			string text3 = text2;
			foreach (char c in text3)
			{
				if (c > '\u007f')
				{
					try
					{
						text2 = new IdnMapping().GetAscii(text2);
					}
					catch (ArgumentException)
					{
						throw new FormatException("无法识别这个域名，请检查输入。");
					}
					break;
				}
			}
			if (text2.Length > 63)
			{
				throw new FormatException("域名中每一段最多可有 63 个字符。");
			}
			array[i] = text2;
		}
		text = string.Join(".", array).ToLowerInvariant();
		if (text.Length > 253)
		{
			throw new FormatException("域名总长度不能超过 253 个字符。");
		}
		bool flag = false;
		string text4 = text;
		foreach (char c2 in text4)
		{
			if ((c2 >= 'a' && c2 <= 'z') || (c2 >= '0' && c2 <= '9'))
			{
				flag = true;
			}
			else if (c2 != '-' && c2 != '_' && c2 != '.')
			{
				throw new FormatException("请使用域名、字母、数字、连字符或下划线。");
			}
		}
		if (!flag)
		{
			throw new FormatException("关键词至少要包含一个字母或数字。");
		}
		return text;
	}

	internal string Hit(string host)
	{
		if (host.IndexOf("adobe", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return "adobe";
		}
		string[] extra = Extra;
		foreach (string text in extra)
		{
			if (host.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return text;
			}
		}
		return null;
	}

	internal string ControlHost()
	{
		if (Hit("test-clear.invalid") == null)
		{
			return "test-clear.invalid";
		}
		string text = "abcdefghijklmnopqrstuvwxyz0123456789";
		foreach (char c in text)
		{
			string text2 = new string(c, 7);
			if (Hit(text2) == null)
			{
				return text2;
			}
		}
		return "---";
	}
}
