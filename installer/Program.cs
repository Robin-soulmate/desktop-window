using System;
using System.IO;
using System.Windows.Forms;

namespace DesktopWindowSetup;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		Application.SetCompatibleTextRenderingDefault(defaultValue: false);
		bool flag = Has(args, "--uninstall");
		bool flag2 = Has(args, "--silent");
		string text = Arg(args, "--dir");
		if (string.IsNullOrEmpty(text))
		{
			text = Installer.DefaultDir();
		}
		if (flag)
		{
			Uninstaller.Run(text, flag2);
			return;
		}
		if (flag2)
		{
			// 静默安装：给批处理 / 批量部署用，也方便自己测试
			try
			{
				Installer.Install(text, !Has(args, "--no-autostart"), !Has(args, "--no-desktop"), delegate
				{
				});
			}
			catch (Exception ex)
			{
				Console.Error.WriteLine(ex.Message);
				Environment.ExitCode = 1;
			}
			return;
		}
		string text2 = Arg(args, "--shot");
		if (!string.IsNullOrEmpty(text2))
		{
			Application.Run(new SetupForm
			{
				ShotPath = text2
			});
			return;
		}
		Application.Run(new SetupForm());
	}

	private static bool Has(string[] args, string key)
	{
		if (args == null)
		{
			return false;
		}
		foreach (string text in args)
		{
			if (string.Equals(text, key, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static string Arg(string[] args, string key)
	{
		if (args == null)
		{
			return null;
		}
		for (int i = 0; i < args.Length - 1; i++)
		{
			if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
			{
				return Path.GetFullPath(args[i + 1]);
			}
		}
		return null;
	}
}
