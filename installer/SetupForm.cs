using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DesktopWindowSetup;

internal sealed class SetupForm : Form
{
	private readonly TextBox _path;

	private readonly CheckBox _autoStart;

	private readonly CheckBox _deskLink;

	private readonly CheckBox _runNow;

	private readonly ProgressBar _bar;

	private readonly Label _status;

	private readonly Button _install;

	private readonly Button _cancel;

	private readonly Label _tip;

	/// <summary>测试用：把窗口画到图片上然后退出（--shot 参数）。</summary>
	public string ShotPath;

	public SetupForm()
	{
		base.Text = "桌面之窗 安装程序";
		base.ClientSize = new Size(560, 448);
		base.FormBorderStyle = FormBorderStyle.FixedDialog;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.StartPosition = FormStartPosition.CenterScreen;
		base.BackColor = Color.FromArgb(250, 250, 252);
		base.Font = new Font("Microsoft YaHei UI", 9f);
		base.AutoScaleMode = AutoScaleMode.Font;
		try
		{
			base.Icon = LoadIcon();
		}
		catch
		{
		}
		Panel panel = new Panel();
		panel.Dock = DockStyle.Top;
		panel.Height = 104;
		panel.Paint += HeaderPaint;
		base.Controls.Add(panel);
		PictureBox pictureBox = new PictureBox();
		pictureBox.Image = LoadBitmap();
		pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
		pictureBox.Bounds = new Rectangle(28, 24, 56, 56);
		pictureBox.BackColor = Color.Transparent;
		panel.Controls.Add(pictureBox);
		Label label = new Label();
		label.Text = "桌面之窗";
		label.Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
		label.ForeColor = Color.FromArgb(38, 38, 48);
		label.BackColor = Color.Transparent;
		label.AutoSize = true;
		label.Location = new Point(98, 26);
		panel.Controls.Add(label);
		Label label2 = new Label();
		label2.Text = "桌面快捷面板 · 自动收纳 · 液态玻璃    v" + Installer.AppVersion;
		label2.Font = new Font("Microsoft YaHei UI", 9f);
		label2.ForeColor = Color.FromArgb(96, 96, 110);
		label2.BackColor = Color.Transparent;
		label2.AutoSize = true;
		label2.Location = new Point(100, 62);
		panel.Controls.Add(label2);
		Label label3 = new Label();
		label3.Text = "安装位置";
		label3.ForeColor = Color.FromArgb(70, 70, 84);
		label3.Location = new Point(30, 122);
		label3.AutoSize = true;
		base.Controls.Add(label3);
		_path = new TextBox();
		_path.Text = Installer.DefaultDir();
		_path.Location = new Point(30, 146);
		_path.Width = 392;
		base.Controls.Add(_path);
		_path.SelectionStart = 0;
		_path.SelectionLength = 0;
		Button button = new Button();
		button.Text = "浏览…";
		button.Location = new Point(432, 144);
		button.Size = new Size(98, 27);
		button.FlatStyle = FlatStyle.System;
		button.Click += BrowseClick;
		base.Controls.Add(button);
		_autoStart = new CheckBox();
		_autoStart.Text = "开机自动启动（在后台等待，按快捷键呼出）";
		_autoStart.Location = new Point(30, 190);
		_autoStart.AutoSize = true;
		_autoStart.Checked = true;
		base.Controls.Add(_autoStart);
		_deskLink = new CheckBox();
		_deskLink.Text = "创建桌面快捷方式（点击直接展开面板）";
		_deskLink.Location = new Point(30, 218);
		_deskLink.AutoSize = true;
		_deskLink.Checked = true;
		base.Controls.Add(_deskLink);
		_runNow = new CheckBox();
		_runNow.Text = "安装完成后立即运行";
		_runNow.Location = new Point(30, 246);
		_runNow.AutoSize = true;
		_runNow.Checked = true;
		base.Controls.Add(_runNow);
		_status = new Label();
		_status.Text = "准备就绪，点击“安装”开始。";
		_status.ForeColor = Color.FromArgb(110, 110, 124);
		_status.Location = new Point(30, 288);
		_status.Size = new Size(500, 20);
		base.Controls.Add(_status);
		_bar = new ProgressBar();
		_bar.Location = new Point(30, 312);
		_bar.Size = new Size(500, 6);
		_bar.Style = ProgressBarStyle.Continuous;
		_bar.Value = 0;
		base.Controls.Add(_bar);
		_tip = new Label();
		_tip.Text = "装在当前用户目录，不需要管理员权限。";
		_tip.ForeColor = Color.FromArgb(150, 150, 162);
		_tip.Font = new Font("Microsoft YaHei UI", 8.25f);
		_tip.Location = new Point(30, 330);
		_tip.AutoSize = false;
		_tip.Size = new Size(500, 18);
		base.Controls.Add(_tip);
		Label label4 = new Label();
		label4.Text = "卸载：设置 → 应用 → 桌面之窗 → 卸载";
		label4.ForeColor = Color.FromArgb(150, 150, 162);
		label4.Font = new Font("Microsoft YaHei UI", 8.25f);
		label4.Location = new Point(30, 350);
		label4.AutoSize = false;
		label4.Size = new Size(500, 18);
		base.Controls.Add(label4);
		_install = new Button();
		_install.Text = "安装";
		_install.Location = new Point(326, 396);
		_install.Size = new Size(104, 34);
		_install.BackColor = Color.FromArgb(236, 122, 148);
		_install.ForeColor = Color.White;
		_install.FlatStyle = FlatStyle.Flat;
		_install.FlatAppearance.BorderSize = 0;
		_install.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
		_install.Click += InstallClick;
		base.Controls.Add(_install);
		_cancel = new Button();
		_cancel.Text = "取消";
		_cancel.Location = new Point(438, 396);
		_cancel.Size = new Size(92, 34);
		_cancel.FlatStyle = FlatStyle.System;
		_cancel.Click += delegate
		{
			Close();
		};
		base.Controls.Add(_cancel);
		base.AcceptButton = _install;
		base.CancelButton = _cancel;
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		if (string.IsNullOrEmpty(ShotPath))
		{
			return;
		}
		Timer timer = new Timer();
		timer.Interval = 700;
		timer.Tick += delegate
		{
			timer.Stop();
			try
			{
				using Bitmap bitmap = new Bitmap(base.Width, base.Height);
				DrawToBitmap(bitmap, new Rectangle(0, 0, base.Width, base.Height));
				bitmap.Save(ShotPath);
			}
			catch
			{
			}
			Close();
		};
		timer.Start();
	}

	private static Icon LoadIcon()
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DesktopWindowSetup.app.ico");
		return (stream == null) ? null : new Icon(stream);
	}

	private static Image LoadBitmap()
	{
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DesktopWindowSetup.app.ico");
			if (stream == null)
			{
				return null;
			}
			return new Icon(stream, 64, 64).ToBitmap();
		}
		catch
		{
			return null;
		}
	}

	private void HeaderPaint(object sender, PaintEventArgs e)
	{
		Rectangle rect = ((Panel)sender).ClientRectangle;
		using LinearGradientBrush brush = new LinearGradientBrush(rect, Color.FromArgb(255, 226, 236), Color.FromArgb(255, 246, 249), LinearGradientMode.Horizontal);
		e.Graphics.FillRectangle(brush, rect);
		using Pen pen = new Pen(Color.FromArgb(240, 200, 214));
		e.Graphics.DrawLine(pen, 0, rect.Height - 1, rect.Width, rect.Height - 1);
	}

	private void BrowseClick(object sender, EventArgs e)
	{
		using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
		folderBrowserDialog.Description = "选择安装位置";
		if (Directory.Exists(_path.Text))
		{
			folderBrowserDialog.SelectedPath = _path.Text;
		}
		if (folderBrowserDialog.ShowDialog(this) == DialogResult.OK)
		{
			_path.Text = Path.Combine(folderBrowserDialog.SelectedPath, "桌面之窗");
		}
	}

	private void InstallClick(object sender, EventArgs e)
	{
		string text = _path.Text.Trim();
		if (text.Length == 0)
		{
			MessageBox.Show(this, "请先选择安装位置。", "桌面之窗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		try
		{
			text = Path.GetFullPath(text);
		}
		catch
		{
			MessageBox.Show(this, "安装路径不合法。", "桌面之窗", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return;
		}
		if (Directory.Exists(text) && Directory.GetFiles(text, "桌面之窗.exe").Length > 0)
		{
			if (MessageBox.Show(this, "该目录里已经有桌面之窗，继续会覆盖安装。\n\n继续吗？", "桌面之窗", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
			{
				return;
			}
		}
		SetBusy(busy: true);
		try
		{
			Installer.Install(text, _autoStart.Checked, _deskLink.Checked, Report);
			_status.Text = "安装完成。";
			_bar.Value = 100;
			Application.DoEvents();
			if (_runNow.Checked)
			{
				Launch(text);
			}
			MessageBox.Show(this, "桌面之窗安装完成！\n\n· 点击桌面图标即可展开面板\n· 右键面板可以打开设置\n· 右上角电源按钮可以退出程序", "安装完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
			Close();
		}
		catch (Exception ex)
		{
			_status.Text = "安装失败：" + ex.Message;
			MessageBox.Show(this, "安装失败：\n" + ex.Message, "桌面之窗", MessageBoxButtons.OK, MessageBoxIcon.Error);
			SetBusy(busy: false);
		}
	}

	private void Report(int percent, string message)
	{
		_bar.Value = Math.Max(0, Math.Min(100, percent));
		_status.Text = message;
		Application.DoEvents();
	}

	private void Launch(string dir)
	{
		try
		{
			System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Installer.ExeIn(dir), "--open")
			{
				WorkingDirectory = dir
			});
		}
		catch
		{
		}
	}

	private void SetBusy(bool busy)
	{
		_path.Enabled = !busy;
		_autoStart.Enabled = !busy;
		_deskLink.Enabled = !busy;
		_runNow.Enabled = !busy;
		_install.Enabled = !busy;
		_install.Text = (busy ? "安装中…" : "安装");
		Cursor = (busy ? Cursors.WaitCursor : Cursors.Default);
	}
}
