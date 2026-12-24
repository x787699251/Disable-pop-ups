using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DomainGate;

internal static class PaintKit
{
	internal static Color C(int rgb)
	{
		return Color.FromArgb(255, Color.FromArgb(rgb));
	}

	internal static GraphicsPath Round(Rectangle r, int rad)
	{
		int num = rad * 2;
		GraphicsPath graphicsPath = new GraphicsPath();
		graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
		graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
		graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
		graphicsPath.CloseFigure();
		return graphicsPath;
	}

	internal static void Label(Graphics g, string text, Rectangle box, int color, float px, bool bold, TextFormatFlags align)
	{
		using Font font = new Font("Microsoft YaHei UI", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
		TextRenderer.DrawText(g, text, font, box, C(color), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | align);
	}

	internal static void Symbol(Graphics g, float x, float y, float r, Color color, bool deny, float thick)
	{
		Pen pen = new Pen(color, thick);
		pen.StartCap = LineCap.Round;
		pen.EndCap = LineCap.Round;
		pen.LineJoin = LineJoin.Round;
		using Pen pen2 = pen;
		g.DrawEllipse(pen2, x - r, y - r, 2f * r, 2f * r);
		if (deny)
		{
			g.DrawLine(pen2, x - r * 0.7f, y + r * 0.7f, x + r * 0.7f, y - r * 0.7f);
			return;
		}
		g.DrawLines(pen2, new PointF[3]
		{
			new PointF(x - r * 0.46f, y),
			new PointF(x - r * 0.09f, y + r * 0.35f),
			new PointF(x + r * 0.5f, y - r * 0.32f)
		});
	}
}
