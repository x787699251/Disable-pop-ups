using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DomainGate;

internal abstract class CanvasForm : Form
{
	internal const int Paper = 16054268;

	internal const int Ink = 1517889;

	internal const int Muted = 5465729;

	internal const int Blue = 2181294;

	internal const int Light = 15265791;

	internal const int Border = 14148078;

	internal const int Green = 554593;

	internal const int PaleGreen = 14546927;

	internal const int Red = 11417651;

	internal const int Gold = 10180106;

	internal const int White = 16777215;

	protected readonly float s;

	protected readonly ToolTip help = new ToolTip
	{
		AutoPopDelay = 15000
	};

	internal int P(float x)
	{
		return (int)Math.Round(x * s);
	}

	internal Rectangle Box(int x, int y, int w, int h)
	{
		return new Rectangle(P(x), P(y), P(w), P(h));
	}

	internal static Color C(int c)
	{
		return PaintKit.C(c);
	}

	internal Font FontAt(float px, bool bold)
	{
		return new Font("Microsoft YaHei UI", px * s, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
	}

	protected CanvasForm(string name, int width, int height, float scale, bool child)
	{
		Text = name;
		base.AutoScaleMode = AutoScaleMode.None;
		base.FormBorderStyle = ((!child) ? FormBorderStyle.FixedSingle : FormBorderStyle.FixedDialog);
		base.StartPosition = ((!child) ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent);
		base.MaximizeBox = false;
		base.MinimizeBox = !child;
		base.ShowInTaskbar = !child;
		base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		using (Graphics graphics = CreateGraphics())
		{
			s = ((scale > 0f) ? scale : Math.Max(1f, graphics.DpiX / 96f));
		}
		Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
		s = Math.Min(s, Math.Min(((float)workingArea.Height - 64f) / (float)height, ((float)workingArea.Width - 24f) / (float)width));
		s = Math.Max(0.75f, s);
		base.ClientSize = new Size(P(width), P(height));
		DoubleBuffered = true;
		BackColor = C(16054268);
		ForeColor = C(1517889);
		Font = FontAt(14f, bold: false);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			help.Dispose();
		}
		base.Dispose(disposing);
	}

	protected void Shape(Graphics g, int x, int y, int w, int h, int r, int fill, int border)
	{
		using GraphicsPath path = PaintKit.Round(Box(x, y, w, h), P(r));
		using SolidBrush brush = new SolidBrush(C(fill));
		using Pen pen = new Pen(C(border), s);
		g.FillPath(brush, path);
		g.DrawPath(pen, path);
	}

	protected void Line(Graphics g, int x, int y, int x2, int y2, int color)
	{
		using Pen pen = new Pen(C(color), s);
		g.DrawLine(pen, P(x), P(y), P(x2), P(y2));
	}

	protected void Dot(Graphics g, int x, int y, int radius, int color)
	{
		using SolidBrush brush = new SolidBrush(C(color));
		g.FillEllipse(brush, Box(x - radius, y - radius, radius * 2, radius * 2));
	}

	protected void Txt(Graphics g, string text, int x, int y, int w, int h, int color, float size, bool bold, TextFormatFlags flags = TextFormatFlags.SingleLine)
	{
		PaintKit.Label(g, text, Box(x, y, w, h), color, size * s, bold, flags | TextFormatFlags.VerticalCenter);
	}

	protected void Center(Graphics g, string text, int x, int y, int w, int h, int color, float size, bool bold)
	{
		Txt(g, text, x, y, w, h, color, size, bold, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
	}

	protected AppButton ButtonAt(string text, int x, int y, int w, int h, int tab, Style style, Symbol icon)
	{
		AppButton appButton = new AppButton(text, s, style, icon);
		appButton.Bounds = Box(x, y, w, h);
		appButton.TabIndex = tab;
		AppButton appButton2 = appButton;
		base.Controls.Add(appButton2);
		return appButton2;
	}

	protected void Info(Graphics g, int x, int y)
	{
		using Pen pen = new Pen(C(5465729), 1.4f * s);
		g.DrawEllipse(pen, Box(x, y, 15, 15));
		g.DrawLine(pen, P((float)x + 7.5f), P(y + 7), P((float)x + 7.5f), P(y + 12));
		Dot(g, x + 8, y + 4, 1, 5465729);
	}
}
