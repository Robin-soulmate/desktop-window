using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace DesktopWindowSetup;

internal static class Uninstaller
{
	public static void Run(string fallbackDir, bool silent)
	{
		string text = fallbackDir;
		try
		{
			string directoryName = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			if (!string.IsNullOrEmpty(directoryName) && File.Exists(Path.Combine(directoryName, "桌面之窗.exe")))
			{
				text = directoryName;
			}
		}
		catch
		{
		}
		if (!silent && MessageBox.Show("确定要卸载桌面之窗吗？\n\n桌面快捷方式、开机自启和面板设置都会一起删掉。", "卸载桌面之窗", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
		{
			return;
		}
		try
		{
			Installer.Uninstall(text);
			if (!silent)
			{
				MessageBox.Show("已经卸载，安装目录马上会自动清理干净。\n感谢使用！", "桌面之窗", MessageBoxButtons.OK, MessageBoxIcon.Information);
			}
		}
		catch (Exception ex)
		{
			if (!silent)
			{
				MessageBox.Show("卸载时出了点问题：\n" + ex.Message, "桌面之窗", MessageBoxButtons.OK, MessageBoxIcon.Error);
			}
		}
		// 提示关掉之后再让后台脚本删目录，免得提示框还开着、exe 占着文件
		Installer.ScheduleDelete(text);
	}
}
