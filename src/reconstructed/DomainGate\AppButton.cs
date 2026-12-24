using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DomainGate;

internal sealed class AppButton : Button
{
	private readonly float scale;

	private readonly Style style;

	private readonly Symbol symbol;

	private bool hover;

	private bool down;

	internal AppButton(string title, float factor, Style kind, Symbol glyph)
	{
		Text = title;
		base.AccessibleName = title;
		scale = factor;
		style = kind;
		symbol = glyph;
		base.FlatStyle = FlatStyle.Flat;
		base.FlatAppearance.BorderSize = 0;
		base.UseVisualStyleBackColor = false;
		Cursor = Cursors.Hand;
		SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		hover = true;
		Invalidate();
		base.OnMouseEnter(e);
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		hover = (down = false);
		Invalidate();
		base.OnMouseLeave(e);
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		down = true;
		Invalidate();
		base.OnMouseDown(e);
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		down = false;
		Invalidate();
		base.OnMouseUp(e);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		graphics.Clear(base.Parent.BackColor);
		bool flag = style == Style.Accent;
		bool flag2 = style == Style.Delete;
		int num = ((!base.Enabled) ? 8885930 : (flag ? 16777215 : (flag2 ? 11417651 : 2181294)));
		int num2 = ((!base.Enabled) ? 15265268 : ((!flag) ? ((!hover) ? 16777215 : (flag2 ? 16641514 : 15265791)) : (down ? 1653129 : (hover ? 2709961 : 2181294))));
		int rgb = ((!base.Enabled || flag) ? num2 : (hover ? num : 13227753));
		Rectangle rectangle = new Rectangle(1, 1, base.Width - 3, base.Height - 3);
		using (GraphicsPath path = PaintKit.Round(rectangle, (int)(scale * (float)(((float)base.Height > 44f * scale) ? 11 : 8))))
		{
			using SolidBrush brush = new SolidBrush(PaintKit.C(num2));
			using Pen pen = new Pen(PaintKit.C(rgb), scale);
			graphics.FillPath(brush, path);
			graphics.DrawPath(pen, path);
		}
		float emSize = (((float)base.Height > 44f * scale) ? 16f : (((float)base.Height > 33f * scale) ? 14f : 13f)) * scale;
		using (Font font = new Font("Microsoft YaHei UI", emSize, FontStyle.Bold, GraphicsUnit.Pixel))
		{
			TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
			int num3 = TextRenderer.MeasureText(graphics, Text, font, new Size(base.Width, base.Height), flags).Width;
			int num4 = ((symbol != Symbol.None) ? ((int)(26f * scale)) : 0);
			if (symbol != Symbol.None)
			{
				GraphicsState gstate = graphics.Save();
				graphics.TranslateTransform((float)(base.Width - num3 - num4) / 2f + 8f * scale, (float)base.Height / 2f);
				graphics.ScaleTransform(scale, scale);
				Pen pen2 = new Pen(PaintKit.C(num), 1.65f);
				pen2.StartCap = LineCap.Round;
				pen2.EndCap = LineCap.Round;
				pen2.LineJoin = LineJoin.Round;
				using (Pen pen3 = pen2)
				{
					if (symbol == Symbol.Sliders)
					{
						graphics.DrawLine(pen3, -7, -4, -5, -4);
						graphics.DrawLine(pen3, -1, -4, 7, -4);
						graphics.DrawEllipse(pen3, -5, -6, 4, 4);
						graphics.DrawLine(pen3, -7, 4, 1, 4);
						graphics.DrawLine(pen3, 5, 4, 7, 4);
						graphics.DrawEllipse(pen3, 1, 2, 4, 4);
					}
					if (symbol == Symbol.Plus)
					{
						graphics.DrawLine(pen3, 0, -6, 0, 6);
						graphics.DrawLine(pen3, -6, 0, 6, 0);
					}
					if (symbol == Symbol.Start || symbol == Symbol.Stop)
					{
						graphics.DrawEllipse(pen3, -8, -8, 16, 16);
						using SolidBrush brush2 = new SolidBrush(PaintKit.C(num));
						if (symbol == Symbol.Start)
						{
							graphics.FillPolygon(brush2, new PointF[3]
							{
								new PointF(-2.2f, -4f),
								new PointF(4f, 0f),
								new PointF(-2.2f, 4f)
							});
						}
						else
						{
							graphics.FillRectangle(brush2, -3, -3, 6, 6);
						}
					}
				}
				graphics.Restore(gstate);
			}
			TextRenderer.DrawText(graphics, Text, font, new Rectangle(num4, 0, base.Width - num4, base.Height - 1), PaintKit.C(num), flags);
		}
		if (Focused && ShowFocusCues)
		{
			rectangle.Inflate(-5, -5);
			ControlPaint.DrawFocusRectangle(graphics, rectangle, PaintKit.C(num), PaintKit.C(num2));
		}
	}
}
