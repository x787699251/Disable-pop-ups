using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DomainGate;

internal sealed class Advanced : CanvasForm
{
	private const string guidance = "支持多个关键词，可用逗号分隔或直接粘贴多行。";

	private readonly EntryBox input;

	private readonly EntryBox sample;

	private readonly AppButton add;

	private readonly AppButton remove;

	private readonly AppButton cancel;

	private readonly AppButton save;

	private readonly ListBox list;

	private readonly Label empty;

	private readonly Label message;

	private readonly Label preview;

	private readonly string original;

	private readonly bool active;

	private bool waiting;

	internal bool Synced;

	internal Advanced(float scale, Keywords initial, bool running, string error)
		: base("高级功能 · adobe禁止弹窗", 508, 562, scale, child: true)
	{
		active = running;
		original = ((error == null) ? initial.Revision : null);
		input = EditBox(35, 99, 327, 0, "输入关键词或域名，如 example.com", batch: true);
		add = ButtonAt("添加", 383, 87, 102, 42, 1, Style.Normal, Symbol.Plus);
		message = Note(25, 134, 458, 25);
		remove = ButtonAt("删除选中", 392, 167, 93, 32, 3, Style.Delete, Symbol.None);
		list = new ListBox
		{
			TabIndex = 2,
			BorderStyle = BorderStyle.None,
			IntegralHeight = false,
			Font = FontAt(14f, bold: false),
			BackColor = CanvasForm.C(16777215),
			ForeColor = CanvasForm.C(1517889),
			DrawMode = DrawMode.OwnerDrawFixed,
			ItemHeight = P(32f),
			Bounds = Box(30, 214, 448, 128),
			SelectionMode = SelectionMode.MultiExtended,
			AccessibleName = "自定义关键词",
			HorizontalScrollbar = false
		};
		list.DrawItem += DrawWord;
		list.SelectedIndexChanged += delegate
		{
			remove.Enabled = !waiting && list.SelectedIndices.Count > 0;
		};
		list.MouseMove += delegate(object sender, MouseEventArgs e)
		{
			int num2 = list.IndexFromPoint(e.Location);
			string text = ((num2 < 0) ? null : list.Items[num2].ToString());
			if (text != null && text.Length < 39)
			{
				text = null;
			}
			if (help.GetToolTip(list) != text)
			{
				help.SetToolTip(list, text);
			}
		};
		list.KeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Delete)
			{
				RemoveSelected();
				e.SuppressKeyPress = true;
			}
			if (e.Control && e.KeyCode == Keys.A)
			{
				list.BeginUpdate();
				for (int i = 0; i < list.Items.Count; i++)
				{
					list.SetSelected(i, value: true);
				}
				list.EndUpdate();
				e.SuppressKeyPress = true;
			}
		};
		base.Controls.Add(list);
		empty = new Label
		{
			Text = "尚未添加自定义关键词，当前仅匹配 adobe",
			TextAlign = ContentAlignment.MiddleCenter,
			BackColor = CanvasForm.C(16777215),
			ForeColor = CanvasForm.C(5465729),
			Font = FontAt(13f, bold: false),
			Bounds = Box(31, 220, 446, 116),
			TabStop = false
		};
		base.Controls.Add(empty);
		empty.BringToFront();
		sample = EditBox(35, 408, 436, 4, "输入域名，查看是否命中当前列表", batch: false);
		preview = Note(25, 442, 458, 28);
		cancel = ButtonAt("取消", 255, 497, 101, 43, 5, Style.Normal, Symbol.None);
		save = ButtonAt(active ? "保存并生效" : "保存", 364, 497, 121, 43, 6, Style.Accent, Symbol.None);
		string[] extra = initial.Extra;
		foreach (string item in extra)
		{
			list.Items.Add(item);
		}
		list.ClearSelected();
		input.TextChanged += delegate
		{
			Notice("支持多个关键词，可用逗号分隔或直接粘贴多行。", 5465729);
		};
		input.KeyDown += delegate(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Return)
			{
				e.SuppressKeyPress = true;
				AddWords();
			}
		};
		sample.TextChanged += delegate
		{
			Preview();
		};
		add.Click += delegate
		{
			AddWords();
		};
		remove.Click += delegate
		{
			RemoveSelected();
		};
		cancel.DialogResult = DialogResult.Cancel;
		base.CancelButton = cancel;
		save.Click += delegate
		{
			Save();
		};
		base.Shown += delegate
		{
			input.Focus();
		};
		base.FormClosing += delegate(object sender, FormClosingEventArgs e)
		{
			if (waiting && e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
			}
		};
		help.SetToolTip(remove, "用 Ctrl 或 Shift 多选，按 Delete 删除");
		help.SetToolTip(save, active ? "保存后后台服务会立即更新规则" : "仅保存关键词，不开启拦截");
		Notice(error ?? "支持多个关键词，可用逗号分隔或直接粘贴多行。", (error == null) ? 5465729 : 11417651);
		UpdateList();
	}

	private EntryBox EditBox(int x, int y, int w, int tab, string placeholder, bool batch)
	{
		EntryBox entryBox = new EntryBox();
		entryBox.Font = FontAt(14f, bold: false);
		entryBox.TabIndex = tab;
		entryBox.BorderStyle = BorderStyle.None;
		entryBox.ForeColor = CanvasForm.C(1517889);
		entryBox.BackColor = CanvasForm.C(16777215);
		entryBox.AutoSize = false;
		entryBox.Bounds = Box(x, y, w, 22);
		entryBox.MaxLength = (batch ? 65535 : 2048);
		entryBox.AccessibleName = (batch ? "新域名关键词" : "测试域名");
		entryBox.Batch = batch;
		entryBox.Prompt = placeholder;
		EntryBox entryBox2 = entryBox;
		entryBox2.GotFocus += delegate
		{
			Invalidate();
		};
		entryBox2.LostFocus += delegate
		{
			Invalidate();
		};
		base.Controls.Add(entryBox2);
		return entryBox2;
	}

	private Label Note(int x, int y, int w, int h)
	{
		Label label = new Label();
		label.Bounds = Box(x, y, w, h);
		label.Font = FontAt(12.5f, bold: false);
		label.ForeColor = CanvasForm.C(5465729);
		label.TextAlign = ContentAlignment.MiddleLeft;
		label.BackColor = CanvasForm.C(16054268);
		label.AutoEllipsis = true;
		label.UseMnemonic = false;
		Label label2 = label;
		base.Controls.Add(label2);
		return label2;
	}

	private void Notice(string text, int color)
	{
		message.ForeColor = CanvasForm.C(color);
		message.Text = text;
		help.SetToolTip(message, text);
	}

	private string[] Custom()
	{
		return list.Items.Cast<string>().ToArray();
	}

	private void UpdateList()
	{
		list.Visible = list.Items.Count > 0;
		empty.Visible = list.Items.Count == 0;
		remove.Enabled = list.SelectedIndices.Count > 0;
		list.TabStop = list.Items.Count > 0;
		Preview();
		Invalidate();
	}

	private void Preview()
	{
		string text = sample.Text.Trim();
		preview.ForeColor = CanvasForm.C(5465729);
		if (text.Length == 0)
		{
			preview.Text = "只在本机测试，不会连接到输入的域名。";
			return;
		}
		try
		{
			if (text.Contains("://"))
			{
				if (!Uri.TryCreate(text, UriKind.Absolute, out var result) || result.Host.Length == 0)
				{
					throw new FormatException();
				}
				text = result.Host;
			}
			string host = Keywords.Normalize(text);
			string text2 = new Keywords("", Custom()).Hit(host);
			preview.ForeColor = CanvasForm.C((text2 == null) ? 5465729 : 2181294);
			preview.Text = ((text2 == null) ? "未命中，按当前列表将放行。" : ("命中“" + text2 + "”，按当前列表将拦截该连接。"));
		}
		catch (FormatException)
		{
			preview.ForeColor = CanvasForm.C(11417651);
			preview.Text = "请输入有效的测试域名，例如 news.example.com。";
		}
	}

	private bool AddWords()
	{
		string[] array = (from x in input.Text.Split(new char[7] { ',', '，', ';', '；', '、', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
			where x.Trim().Length > 0
			select x).ToArray();
		if (array.Length == 0)
		{
			Notice("请先输入关键词或域名。", 11417651);
			input.Focus();
			return false;
		}
		try
		{
			int count = list.Items.Count;
			Keywords keywords = Keywords.Create(Custom().Concat(array));
			int num = keywords.Extra.Length - count;
			for (int num2 = count; num2 < keywords.Extra.Length; num2++)
			{
				list.Items.Add(keywords.Extra[num2]);
			}
			input.Clear();
			input.Focus();
			list.ClearSelected();
			if (num > 0)
			{
				list.TopIndex = Math.Max(0, list.Items.Count - 4);
				int num3 = array.Length - num;
				string text = "已添加 " + num + " 个" + ((num3 > 0) ? ("，跳过 " + num3 + " 个重复项") : "") + "。请保存更改。";
				if (keywords.Extra.Skip(count).Any((string x) => x.Length < 3 || new string[4] { "com", "net", "org", "www" }.Contains(x)))
				{
					Notice("已添加。过短或常用的关键词可能会拦截大量无关域名。", 10180106);
				}
				else
				{
					Notice(text, 554593);
				}
			}
			else
			{
				Notice("关键词已存在。默认词 adobe 始终保留，无需重复添加。", 2181294);
			}
			UpdateList();
			return true;
		}
		catch (FormatException ex)
		{
			Notice(ex.Message, 11417651);
			input.Focus();
			input.SelectAll();
			return false;
		}
	}

	private void RemoveSelected()
	{
		if (list.SelectedIndices.Count != 0 && !waiting)
		{
			int count = list.SelectedIndices.Count;
			int[] array = (from int x in list.SelectedIndices
				orderby x descending
				select x).ToArray();
			list.BeginUpdate();
			int[] array2 = array;
			foreach (int index in array2)
			{
				list.Items.RemoveAt(index);
			}
			list.ClearSelected();
			list.EndUpdate();
			Notice("已移除 " + count + " 个关键词。请保存更改。", 2181294);
			UpdateList();
			input.Focus();
		}
	}

	private async void Save()
	{
		if (waiting || (input.Text.Trim().Length > 0 && !AddWords()))
		{
			return;
		}
		Keywords proposed = Keywords.Create(Custom());
		waiting = true;
		EntryBox entryBox = input;
		EntryBox entryBox2 = sample;
		ListBox listBox = list;
		AppButton appButton = save;
		AppButton appButton2 = cancel;
		AppButton appButton3 = remove;
		bool flag = (add.Enabled = false);
		bool flag3 = (appButton3.Enabled = flag);
		bool flag5 = (appButton2.Enabled = flag3);
		bool flag7 = (appButton.Enabled = flag5);
		bool flag9 = (listBox.Enabled = flag7);
		bool enabled = (entryBox2.Enabled = flag9);
		entryBox.Enabled = enabled;
		Notice(active ? "正在同步关键词并检查本机拦截效果…" : "正在保存关键词…", 2181294);
		try
		{
			Synced = await Task.Run(() => Manager.Save(proposed, original));
			waiting = false;
			if (!base.IsDisposed)
			{
				base.DialogResult = DialogResult.OK;
				Close();
			}
		}
		catch (Exception ex)
		{
			if (!base.IsDisposed)
			{
				waiting = false;
				EntryBox entryBox3 = input;
				EntryBox entryBox4 = sample;
				ListBox listBox2 = list;
				AppButton appButton4 = save;
				AppButton appButton5 = cancel;
				bool flag12 = (add.Enabled = true);
				bool flag14 = (appButton5.Enabled = flag12);
				bool flag16 = (appButton4.Enabled = flag14);
				bool flag18 = (listBox2.Enabled = flag16);
				bool enabled2 = (entryBox4.Enabled = flag18);
				entryBox3.Enabled = enabled2;
				remove.Enabled = list.SelectedIndices.Count > 0;
				Notice(ex.Message, 11417651);
				MessageBox.Show(this, ex.Message, "未能保存关键词", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
			}
		}
	}

	private void DrawWord(object sender, DrawItemEventArgs e)
	{
		if (e.Index >= 0 && e.Index < list.Items.Count)
		{
			bool flag = (e.State & DrawItemState.Selected) != 0;
			using (SolidBrush brush = new SolidBrush(CanvasForm.C(flag ? 15265791 : 16777215)))
			{
				e.Graphics.FillRectangle(brush, e.Bounds);
			}
			Rectangle bounds = e.Bounds;
			bounds.X += P(10f);
			bounds.Width -= P(20f);
			TextRenderer.DrawText(e.Graphics, list.Items[e.Index].ToString(), list.Font, bounds, CanvasForm.C(flag ? 2181294 : 1517889), TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
			if ((e.State & DrawItemState.Focus) != DrawItemState.None && list.Focused)
			{
				e.DrawFocusRectangle();
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (!(s <= 0f) && input != null && sample != null && list != null)
		{
			Graphics graphics = e.Graphics;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			Txt(graphics, "域名关键词", 24, 15, 278, 39, 1517889, 21f, bold: true);
			Shape(graphics, 341, 20, 143, 30, 8, 15265791, 14214399);
			Center(graphics, "默认词   adobe", 341, 20, 143, 30, 2181294, 14f, bold: true);
			Txt(graphics, "域名中包含任一默认词或自定义词就会被拦截，不区分大小写。", 25, 51, 460, 26, 5465729, 13f, bold: false);
			Shape(graphics, 24, 88, 349, 40, 8, 16777215, input.Focused ? 2181294 : 14148078);
			Txt(graphics, "自定义关键词  (" + list.Items.Count + ")", 25, 166, 250, 34, 1517889, 15f, bold: true);
			Shape(graphics, 24, 208, 460, 140, 10, 16777215, 14148078);
			Txt(graphics, "匹配测试", 25, 358, 220, 32, 1517889, 15f, bold: true);
			Shape(graphics, 24, 396, 460, 40, 8, 16777215, sample.Focused ? 2181294 : 14148078);
			Line(graphics, 24, 478, 484, 478, 14148078);
			Txt(graphics, active ? "保存后立即更新拦截规则。" : "保存后将在下次启用时生效。", 25, 500, 225, 38, 5465729, 13f, bold: false);
		}
	}
}
