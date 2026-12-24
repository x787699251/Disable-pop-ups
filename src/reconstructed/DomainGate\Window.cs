using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DomainGate;

internal sealed class Window : CanvasForm
{
	private readonly Bitmap logo;

	private readonly AppButton start;

	private readonly AppButton stop;

	private readonly AppButton advanced;

	private readonly Timer timer = new Timer
	{
		Interval = 3500
	};

	private State state = new State(Mode.Fault, "正在读取本机设置…");

	private Keywords words = Keywords.Default;

	private bool busy = true;

	private bool checking;

	private bool editing;

	private int epoch;

	private int ticks;

	private string pending = "正在检查";

	private string configError;

	internal Window(float scale)
		: base("adobe禁止弹窗", 508, 418, scale, child: false)
	{
		using (Stream stream = typeof(Window).Assembly.GetManifestResourceStream("Logo.png"))
		{
			using Image image = Image.FromStream(stream);
			logo = new Bitmap(P(40f), P(40f));
			using Graphics graphics = Graphics.FromImage(logo);
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
			graphics.DrawImage(image, new Rectangle(0, 0, logo.Width, logo.Height));
		}
		advanced = ButtonAt("高级功能", 365, 21, 119, 39, 0, Style.Normal, Symbol.Sliders);
		stop = ButtonAt("关闭拦截", 23, 284, 226, 50, 1, Style.Normal, Symbol.Stop);
		start = ButtonAt("启用拦截", 259, 284, 226, 50, 2, Style.Accent, Symbol.Start);
		advanced.Click += delegate
		{
			Edit();
		};
		start.Click += delegate
		{
			Change(on: true);
		};
		stop.Click += delegate
		{
			Change(on: false);
		};
		timer.Tick += delegate
		{
			RefreshState(first: false);
		};
		base.Shown += delegate
		{
			RefreshState(first: true);
			timer.Start();
		};
		base.FormClosing += delegate(object sender, FormClosingEventArgs e)
		{
			if (busy && pending != "正在检查" && e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
			}
		};
		help.SetToolTip(advanced, "添加、删除和测试自定义域名关键词");
		Display(state, working: true);
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			timer.Dispose();
			if (logo != null)
			{
				logo.Dispose();
			}
		}
		base.Dispose(disposing);
	}

	private void Display(State next, bool working)
	{
		state = next;
		busy = working;
		advanced.Enabled = !busy;
		stop.Enabled = !busy && state.Mode != Mode.Off;
		start.Enabled = !busy && state.Mode != Mode.On && configError == null;
		string text = string.Join("、", new string[1] { "adobe" }.Concat(words.Extra.Take(12)));
		if (words.Extra.Length > 12)
		{
			text += " 等";
		}
		base.AccessibleDescription = next.Note + " 域名关键词 " + text;
		help.SetToolTip(this, configError ?? ((next.Mode == Mode.Fault) ? next.Note : ("域名关键词  " + text)));
		Invalidate();
	}

	private void ReadWords()
	{
		try
		{
			words = Settings.Read();
			configError = null;
		}
		catch (Exception ex)
		{
			configError = ex.Message;
			words = Keywords.Default;
		}
	}

	private void Edit()
	{
		if (busy || editing)
		{
			return;
		}
		epoch++;
		editing = true;
		timer.Stop();
		try
		{
			ReadWords();
			using Advanced advanced = new Advanced(s, words, this.state.Mode == Mode.On, configError);
			if (advanced.ShowDialog(this) == DialogResult.OK)
			{
				ReadWords();
				State state = Manager.Get(verify: false);
				if (state.Mode != Mode.Fault)
				{
					state.Note = (advanced.Synced ? "关键词已更新，默认词与自定义词同步生效。" : "关键词已保存，下次启用拦截时生效。");
				}
				if (advanced.Synced && words.Extra.Length == 0)
				{
					state.Note = "已恢复默认设置，仅拦截含 adobe 的域名。";
				}
				Display(state, working: false);
				ticks = 0;
			}
		}
		finally
		{
			editing = false;
			timer.Start();
		}
	}

	private async void Change(bool on)
	{
		if (busy || editing)
		{
			return;
		}
		epoch++;
		pending = (on ? "正在启用拦截" : "正在关闭拦截");
		Display(new State(Mode.Fault, "正在检查服务并进行本机连接测试…"), working: true);
		State result;
		try
		{
			result = await Task.Run(() => Manager.Exclusive(() => Manager.Apply(on)));
		}
		catch (Exception ex)
		{
			result = new State(Mode.Fault, ex.Message);
		}
		if (!base.IsDisposed)
		{
			ticks = 0;
			ReadWords();
			Display(result, working: false);
			if (result.Note.StartsWith("操作未完成") || result.Mode == Mode.Fault)
			{
				MessageBox.Show(this, result.Note, "adobe禁止弹窗", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
	}

	private async void RefreshState(bool first)
	{
		if (checking || editing || (!first && busy))
		{
			return;
		}
		int version = epoch;
		checking = true;
		try
		{
			bool test = first || ++ticks % 9 == 0 || state.Mode == Mode.Fault;
			State now = await Task.Run(() => Manager.Get(test));
			if (base.IsDisposed || version != epoch)
			{
				return;
			}
			if (!test && now.Mode == Mode.On && state.Mode != Mode.On)
			{
				now = await Task.Run(() => Manager.Get(verify: true));
			}
			if (!base.IsDisposed && version == epoch)
			{
				string revision = words.Revision;
				string error = configError;
				ReadWords();
				if (first || state.Mode != now.Mode || revision != words.Revision || configError != error || (now.Mode == Mode.Fault && now.Note != state.Note) || ticks == 9)
				{
					Display(now, working: false);
				}
			}
		}
		catch (Exception ex)
		{
			if (!base.IsDisposed && version == epoch)
			{
				Display(new State(Mode.Fault, ex.Message), working: false);
			}
		}
		finally
		{
			checking = false;
		}
	}

	private void Bell(Graphics g, int color, bool silent)
	{
		GraphicsState gstate = g.Save();
		g.TranslateTransform(P(422f), P(146f));
		g.ScaleTransform(s, s);
		Pen pen = new Pen(CanvasForm.C(color), 2.45f);
		pen.StartCap = LineCap.Round;
		pen.EndCap = LineCap.Round;
		pen.LineJoin = LineJoin.Round;
		using (Pen pen2 = pen)
		{
			using GraphicsPath graphicsPath = new GraphicsPath();
			graphicsPath.AddBezier(-13, 8, -13, 6, -10, 5, -10, -2);
			graphicsPath.AddBezier(-10, -2, -10, -17, 10, -17, 10, -2);
			graphicsPath.AddBezier(10, -2, 10, 5, 13, 6, 13, 8);
			graphicsPath.AddLine(13, 8, -13, 8);
			g.DrawPath(pen2, graphicsPath);
			g.DrawLine(pen2, 0, -15, 0, -13);
			g.DrawArc(pen2, -3, 9, 6, 6, 20, 140);
			if (silent)
			{
				using (Pen pen3 = new Pen(CanvasForm.C(14546927), 6f))
				{
					g.DrawLine(pen3, -14, -14, 14, 14);
				}
				g.DrawLine(pen2, -14, -14, 14, 14);
			}
		}
		g.Restore(gstate);
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (s <= 0f)
		{
			return;
		}
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (logo != null)
		{
			graphics.DrawImageUnscaled(logo, P(23f), P(20f));
		}
		Txt(graphics, "adobe禁止弹窗", 75, 15, 275, 48, 1517889, 22f, bold: true);
		Shape(graphics, 24, 81, 460, 184, 16, 16777215, 14148078);
		bool flag = state.Mode == Mode.On;
		bool flag2 = state.Mode == Mode.Off;
		bool flag3 = !busy && (configError != null || (!flag && !flag2));
		int num = (busy ? 2181294 : (flag3 ? 10180106 : (flag ? 554593 : 5465729)));
		Dot(graphics, 50, 108, 4, num);
		Txt(graphics, "拦截状态", 62, 95, 170, 26, 5465729, 13f, bold: true);
		string text = (busy ? pending : (flag3 ? "需要检查" : (flag ? "拦截已开启" : "拦截未开启")));
		Txt(graphics, text, 45, 121, 325, 44, (flag || busy || flag3) ? num : 1517889, 27f, bold: true);
		Txt(graphics, configError ?? state.Note, 46, 164, 330, 39, (flag3 || state.Note.StartsWith("操作未完成")) ? 11417651 : 5465729, 13f, bold: false, TextFormatFlags.WordBreak);
		Dot(graphics, 422, 146, 35, busy ? 15265791 : (flag3 ? 16773850 : (flag ? 14546927 : 15791354)));
		if (flag3)
		{
			Center(graphics, "!", 387, 109, 70, 70, 10180106, 32f, bold: true);
		}
		else if (busy)
		{
			using Pen pen = new Pen(CanvasForm.C(2181294), 3f * s);
			graphics.DrawArc(pen, Box(408, 132, 28, 28), -90f, 265f);
		}
		else
		{
			Bell(graphics, num, flag);
		}
		Line(graphics, 46, 207, 462, 207, 15002356);
		Txt(graphics, "域名关键词", 46, 220, 85, 30, 5465729, 14f, bold: true);
		Shape(graphics, 133, 222, 68, 27, 7, 15265791, 15265791);
		Center(graphics, "adobe", 133, 220, 68, 29, 2181294, 14f, bold: true);
		if (words.Extra.Length > 0)
		{
			Txt(graphics, "+ " + words.Extra.Length + " 个自定义词", 213, 218, 141, 34, 2181294, 13f, bold: true);
		}
		Txt(graphics, "不区分大小写", 351, 220, 111, 30, 5465729, 13f, bold: false, TextFormatFlags.Right | TextFormatFlags.SingleLine);
		Info(graphics, 26, 356);
		Txt(graphics, "启用后随系统启动，关闭窗口不会停止拦截。", 51, 349, 437, 28, 5465729, 13f, bold: false);
		Txt(graphics, "仅拦截可识别的域名，可能影响登录、更新等功能。", 51, 373, 437, 28, 5465729, 13f, bold: false);
	}

	[STAThread]
	private static void Main()
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
		{
			MessageBox.Show("请以管理员身份运行。", "adobe禁止弹窗");
			return;
		}
		using Window mainForm = new Window(0f);
		Application.Run(mainForm);
	}
}
