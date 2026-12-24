using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace DomainGate;

internal static class Probe
{
	internal static byte[] Http(string host)
	{
		return Encoding.ASCII.GetBytes("CONNECT " + host + ":443 HTTP/1.1\r\nHost: " + host + ":443\r\n\r\n");
	}

	internal static byte[] Datagram(string host)
	{
		byte[] bytes = Encoding.ASCII.GetBytes("\0\0\0\u0003" + (char)host.Length + host + "\u0001\0");
		bytes[4] = (byte)host.Length;
		bytes[bytes.Length - 1] = 187;
		return bytes;
	}

	internal static bool Delivered(byte[] data, IPAddress address, int port, int timeout, int split)
	{
		TcpListener tcpListener = new TcpListener(address, (port != 0) ? port : 0);
		tcpListener.Start();
		try
		{
			using TcpClient tcpClient = new TcpClient(address.AddressFamily);
			tcpClient.NoDelay = true;
			tcpClient.SendTimeout = 1400;
			tcpClient.Connect((IPEndPoint)tcpListener.LocalEndpoint);
			if (!tcpListener.Server.Poll(1500000, SelectMode.SelectRead))
			{
				throw new IOException("本机连接不可用");
			}
			using TcpClient tcpClient2 = tcpListener.AcceptTcpClient();
			tcpClient.LingerState = new LingerOption(enable: true, 0);
			NetworkStream stream = tcpClient.GetStream();
			if (split > 0)
			{
				stream.Write(data, 0, split);
				Thread.Sleep(40);
			}
			stream.Write(data, split, data.Length - split);
			Stopwatch stopwatch = Stopwatch.StartNew();
			byte[] array = new byte[data.Length];
			int i;
			int num2;
			for (i = 0; i < array.Length; i += num2)
			{
				int num = timeout - (int)stopwatch.ElapsedMilliseconds;
				if (num <= 0 || !tcpClient2.Client.Poll(num * 1000, SelectMode.SelectRead))
				{
					return false;
				}
				num2 = tcpClient2.Client.Receive(array, i, array.Length - i, SocketFlags.None);
				if (num2 == 0)
				{
					throw new IOException("本机连接中断");
				}
			}
			for (int j = 0; j < i; j++)
			{
				if (array[j] != data[j])
				{
					throw new IOException("本机测试内容异常");
				}
			}
			return true;
		}
		finally
		{
			tcpListener.Stop();
		}
	}

	internal static bool Udp(byte[] data, int timeout)
	{
		using UdpClient udpClient = new UdpClient(new IPEndPoint(Product.Local, 0));
		using UdpClient udpClient2 = new UdpClient(new IPEndPoint(Product.Local, 0));
		IPEndPoint endPoint = (IPEndPoint)udpClient.Client.LocalEndPoint;
		udpClient2.Send(data, data.Length, endPoint);
		if (!udpClient.Client.Poll(1000 * timeout, SelectMode.SelectRead))
		{
			return false;
		}
		IPEndPoint remoteEP = null;
		return udpClient.Receive(ref remoteEP).Length == data.Length;
	}

	internal static void Verify(bool blocked, Keywords rules)
	{
		string host = rules.ControlHost();
		if (!Delivered(Http(host), Product.Local, 0, 1200, 0))
		{
			throw new IOException("本机 TCP 对照请求未通过，请检查网络防护软件。");
		}
		if (!Udp(Datagram(host), 1200))
		{
			throw new IOException("本机 UDP 对照请求未通过，请检查网络防护软件。");
		}
		int timeout = (blocked ? 350 : 1200);
		if (Delivered(Http("test-aDoBe.invalid"), Product.Local, 0, timeout, 0) == blocked || Udp(Datagram("test-aDoBe.invalid"), timeout) == blocked)
		{
			throw new IOException(blocked ? "测试请求仍可通过，未确认拦截。" : "测试请求仍受限制，请检查其他拦截规则。");
		}
		if (blocked && rules.Extra.Length > 0)
		{
			string host2 = rules.Extra[0];
			if (Delivered(Http(host2), Product.Local, 0, timeout, 0) || Udp(Datagram(host2), timeout))
			{
				throw new IOException("自定义关键词未通过本机拦截测试，请重新启用拦截。");
			}
		}
	}
}
