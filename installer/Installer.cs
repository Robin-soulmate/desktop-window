using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DesktopWindowSetup;

/// <summary>安装 / 卸载的实际动作，界面只负责调用。</summary>
internal static class Installer
{
	public const string AppTitle = "桌面之窗";

	public const string AppVersion = "1.17.0";

	public const string Publisher = "Hoshimiya";

	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string RunValue = "桌面之窗";

	private const string TaskName = "桌面之窗-开机启动";

	private const string UninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\桌面之窗";

	private const string LegacyUninstallKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\DesktopWindow";

	public static string DefaultDir()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopWindow");
	}

	public static string ExeIn(string dir)
	{
		return Path.Combine(dir, "桌面之窗.exe");
	}

	public static string DesktopLink()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "桌面之窗.lnk");
	}

	public static string StartMenuLink()
	{
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
		return Path.Combine(folderPath, "桌面之窗.lnk");
	}

	/// <summary>真正的安装：解压 → 快捷方式 → 开机自启 → 卸载信息。</summary>
	public static void Install(string dir, bool autostart, bool desktopLink, Action<int, string> report)
	{
		Directory.CreateDirectory(dir);
		StopRunning();
		report(8, "正在释放文件…");
		ExtractPayload(dir);
		report(45, "正在创建快捷方式…");
		TryDelete(DesktopLink());
		TryDelete(StartMenuLink());
		if (desktopLink)
		{
			CreateShortcut(DesktopLink(), ExeIn(dir), "--open", dir, ExeIn(dir));
		}
		CreateShortcut(StartMenuLink(), ExeIn(dir), "--open", dir, ExeIn(dir));
		report(60, "正在写入开机自启…");
		SetStartup(dir, autostart);
		report(72, "正在注册卸载信息…");
		CopyUninstaller(dir);
		WriteUninstallKey(dir);
		report(92, "正在整理…");
		report(100, "安装完成");
	}

	/// <summary>卸载：关进程 → 删快捷方式/注册表 → 交给后台脚本删目录（自己删不掉自己）。</summary>
	public static void Uninstall(string dir)
	{
		StopRunning();
		TryDelete(DesktopLink());
		TryDelete(StartMenuLink());
		SetStartup(dir, false);
		string fxRuntime = FxRuntimeDir();
		if (Directory.Exists(fxRuntime))
		{
			ScheduleDelete(fxRuntime);
		}
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, throwOnMissingSubKey: false);
			Registry.CurrentUser.DeleteSubKeyTree(LegacyUninstallKey, throwOnMissingSubKey: false);
		}
		catch
		{
		}
	}

	/// <summary>把安装目录删掉：等自己退出后再动手，避免“文件正在使用”。</summary>
	public static void ScheduleDelete(string dir)
	{
		try
		{
			string text = Path.Combine(Path.GetTempPath(), "dw_uninstall_" + Guid.NewGuid().ToString("N") + ".ps1");
			string contents = "$ErrorActionPreference = 'SilentlyContinue'\r\nStart-Sleep -Milliseconds 1500\r\nRemove-Item -LiteralPath '" + dir.Replace("'", "''") + "' -Recurse -Force\r\nRemove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force\r\n";
			File.WriteAllText(text, contents, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			ProcessStartInfo processStartInfo = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + text + "\"");
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			// 关键：工作目录不能留在安装目录里，否则目录被占用删不掉
			processStartInfo.WorkingDirectory = Path.GetTempPath();
			Process.Start(processStartInfo);
		}
		catch
		{
		}
	}

	public static void StopRunning()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("桌面之窗");
			Process[] legacyProcesses = Process.GetProcessesByName("DesktopWindow");
			foreach (Process process in processesByName.Concat(legacyProcesses))
			{
				try
				{
					process.Kill();
					process.WaitForExit(2500);
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		try
		{
			string fxRuntime = FxRuntimeDir();
			foreach (Process process in Process.GetProcessesByName("windhawk"))
			{
				try
				{
					if (process.MainModule.FileName.StartsWith(fxRuntime, StringComparison.OrdinalIgnoreCase))
					{
						process.Kill();
						process.WaitForExit(2500);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	private static string FxRuntimeDir()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "桌面之窗", "Windhawk");
	}

	private static void ExtractPayload(string dir)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		using Stream stream = executingAssembly.GetManifestResourceStream("DesktopWindowSetup.payload.zip");
		if (stream == null)
		{
			throw new InvalidOperationException("安装包内容缺失（payload.zip）");
		}
		using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read);
		foreach (ZipArchiveEntry entry in zipArchive.Entries)
		{
			string text = Path.Combine(dir, entry.FullName);
			string directoryName = Path.GetDirectoryName(text);
			if (!string.IsNullOrEmpty(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			if (entry.Name.Length != 0)
			{
				entry.ExtractToFile(text, overwrite: true);
			}
		}
	}

	private static void CopyUninstaller(string dir)
	{
		try
		{
			string location = Assembly.GetExecutingAssembly().Location;
			string text = Path.Combine(dir, "Uninstall.exe");
			if (!string.Equals(location, text, StringComparison.OrdinalIgnoreCase))
			{
				File.Copy(location, text, overwrite: true);
			}
		}
		catch
		{
		}
	}

	private static void WriteUninstallKey(string dir)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(UninstallKey);
		registryKey.SetValue("DisplayName", AppTitle);
		registryKey.SetValue("DisplayVersion", AppVersion);
		registryKey.SetValue("Publisher", Publisher);
		registryKey.SetValue("DisplayIcon", ExeIn(dir) + ",0");
		registryKey.SetValue("InstallLocation", dir);
		registryKey.SetValue("UninstallString", "\"" + Path.Combine(dir, "Uninstall.exe") + "\" --uninstall");
		registryKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
		registryKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
		registryKey.SetValue("EstimatedSize", 1024, RegistryValueKind.DWord);
	}

	private static void TryDelete(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				File.Delete(path);
			}
		}
		catch
		{
		}
	}

	public static void CreateShortcut(string linkPath, string target, string args, string workDir, string iconPath)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
		if (typeFromProgID == null)
		{
			return;
		}
		object obj = Activator.CreateInstance(typeFromProgID);
		object obj2 = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj, new object[1] { linkPath });
		Type type = obj2.GetType();
		type.InvokeMember("TargetPath", BindingFlags.SetProperty, null, obj2, new object[1] { target });
		type.InvokeMember("Arguments", BindingFlags.SetProperty, null, obj2, new object[1] { args });
		type.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, obj2, new object[1] { workDir });
		type.InvokeMember("IconLocation", BindingFlags.SetProperty, null, obj2, new object[1] { iconPath });
		type.InvokeMember("Description", BindingFlags.SetProperty, null, obj2, new object[1] { "桌面之窗 桌面快捷面板" });
		type.InvokeMember("Save", BindingFlags.InvokeMethod, null, obj2, null);
	}

	/// <summary>用“登录时计划任务 + 当前用户 Run”双保险实现真正开机自启。</summary>
	public static void SetStartup(string dir, bool enabled)
	{
		try
		{
			using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
			key.DeleteValue("SideDrawer", throwOnMissingValue: false);
			key.DeleteValue("DesktopWindow", throwOnMissingValue: false);
			if (enabled)
			{
				key.SetValue(RunValue, "\"" + ExeIn(dir) + "\" --autostart");
			}
			else
			{
				key.DeleteValue(RunValue, throwOnMissingValue: false);
			}
		}
		catch
		{
		}
		try
		{
			if (enabled)
			{
				RunSchtasks("/Create /TN \"" + TaskName + "\" /TR \"\\\"" + ExeIn(dir) + "\\\" --autostart\" /SC ONLOGON /RL LIMITED /F");
			}
			else
			{
				RunSchtasks("/Delete /TN \"" + TaskName + "\" /F");
			}
		}
		catch
		{
		}
	}

	private static int RunSchtasks(string args)
	{
		try
		{
			ProcessStartInfo startInfo = new ProcessStartInfo("schtasks.exe", args)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			using Process process = Process.Start(startInfo);
			if (process == null)
			{
				return -1;
			}
			process.StandardOutput.ReadToEnd();
			process.StandardError.ReadToEnd();
			process.WaitForExit(8000);
			return process.ExitCode;
		}
		catch
		{
			return -1;
		}
	}

}
