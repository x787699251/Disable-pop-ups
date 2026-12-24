using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DomainGate;

internal sealed class EntryBox : TextBox
{
	internal string Prompt;

	internal bool Batch;

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, string prompt);

	protected override void OnHandleCreated(EventArgs args)
	{
		base.OnHandleCreated(args);
		SendMessage(base.Handle, 5377, (IntPtr)1, Prompt);
	}

	protected override void WndProc(ref Message msg)
	{
		if (Batch && msg.Msg == 770)
		{
			try
			{
				string text = Clipboard.GetText();
				if (text.Contains("\n") || text.Contains("\r"))
				{
					string selectedText = text.Replace("\r\n", ",").Replace('\r', ',').Replace('\n', ',');
					SelectedText = selectedText;
					return;
				}
			}
			catch (ExternalException)
			{
			}
		}
		base.WndProc(ref msg);
	}
}
