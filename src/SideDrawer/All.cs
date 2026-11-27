using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using System.Security.Permissions;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.Win32;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Rect = System.Windows.Rect;
using Path = System.IO.Path;

namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Embedded]
	[AttributeUsage(AttributeTargets.Module, AllowMultiple = false, Inherited = false)]
	internal sealed class RefSafetyRulesAttribute : Attribute
	{
		public readonly int Version;

		public RefSafetyRulesAttribute(int P_0)
		{
			Version = P_0;
		}
	}
}
namespace SideDrawer
{
	internal static class AudioPeak
	{
		[ComImport]
		[Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
		private class MMDeviceEnumerator
		{
		}

		[ComImport]
		[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDeviceEnumerator
		{
			[PreserveSig]
			int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);

			[PreserveSig]
			int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);

			[PreserveSig]
			int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);

			[PreserveSig]
			int RegisterEndpointNotificationCallback(IntPtr client);

			[PreserveSig]
			int UnregisterEndpointNotificationCallback(IntPtr client);
		}

		[ComImport]
		[Guid("D666063F-1587-4E43-81F1-B948E807363F")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IMMDevice
		{
			[PreserveSig]
			int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);

			[PreserveSig]
			int OpenPropertyStore(int access, out IntPtr properties);

			[PreserveSig]
			int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);

			[PreserveSig]
			int GetState(out int state);
		}

		[ComImport]
		[Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IAudioMeterInformation
		{
			[PreserveSig]
			int GetPeakValue(out float peak);

			[PreserveSig]
			int GetMeteringChannelCount(out int channelCount);

			[PreserveSig]
			int GetChannelsPeakValues(int channelCount, [Out] float[] peakValues);

			[PreserveSig]
			int QueryHardwareSupport(out int hardwareSupport);
		}

		private static int _levelX1000;

		private static int _lastBeat;

		private static int _hasData;

		private static int _logged;

		private static bool _started;

		private static int _enabled = 1;

		private static readonly object _lock = new object();

		public static double Level => (double)_levelX1000 / 1000.0;

		public static bool HasData => _hasData != 0;

		public static int LastBeat => _lastBeat;

		public static void SetEnabled(bool on)
		{
			_enabled = (on ? 1 : 0);
		}

		public static void Start()
		{
			lock (_lock)
			{
				if (_started)
				{
					return;
				}
				_started = true;
			}
			Thread thread = new Thread((ThreadStart)delegate
			{
				IAudioMeterInformation audioMeterInformation = null;
				DateTime dateTime = DateTime.MinValue;
				double num = 0.0;
				while (true)
				{
					try
					{
						if (_enabled == 0)
						{
							Thread.Sleep(180);
							continue;
						}
						if (audioMeterInformation == null || (DateTime.Now - dateTime).TotalSeconds > 8.0)
						{
							dateTime = DateTime.Now;
							audioMeterInformation = Open();
						}
						if (audioMeterInformation != null && audioMeterInformation.GetPeakValue(out var peak) == 0)
						{
							if (peak < 0f)
							{
								peak = 0f;
							}
							if (peak > 1f)
							{
								peak = 1f;
							}
							_hasData = 1;
							if (_logged == 0)
							{
								_logged = 1;
								Program.Log("audio peak ok");
							}
							int num2 = (int)Math.Round((double)_levelX1000 * 0.62 + (double)peak * 1000.0 * 0.38);
							if (num2 < 0)
							{
								num2 = 0;
							}
							if (num2 > 1000)
							{
								num2 = 1000;
							}
							_levelX1000 = num2;
							num = num * 0.94 + (double)peak * 0.06;
							if ((double)peak > num * 1.35 && (double)peak > 0.04)
							{
								_lastBeat = Environment.TickCount;
							}
						}
					}
					catch
					{
						audioMeterInformation = null;
					}
					try
					{
						Thread.Sleep(35);
					}
					catch
					{
						break;
					}
				}
			});
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.BelowNormal;
			thread.SetApartmentState(ApartmentState.MTA);
			thread.Name = "DesktopWindowAudio";
			thread.Start();
		}

		private static IAudioMeterInformation Open()
		{
			try
			{
				if (((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 0, out var device) != 0 || device == null)
				{
					return null;
				}
				Guid iid = typeof(IAudioMeterInformation).GUID;
				if (device.Activate(ref iid, 23, IntPtr.Zero, out var interfacePointer) != 0 || interfacePointer == null)
				{
					return null;
				}
				return (IAudioMeterInformation)interfacePointer;
			}
			catch
			{
				return null;
			}
		}
	}
	internal class Cfg
	{
		public double IconSize = 52.0;

		public bool ShowClock = true;

		public bool Pinned;

		public bool MusicPanel = true;

		public bool QuickPanel = true;

		public int AnimMode = 1;

		public string NumberFont = "Candara";

		public bool ShowCpuTemp = true;

		public bool ShowGpuTemp = true;

		/// <summary>内置 Windhawk：任务栏 Dock 动画。</summary>
		public bool TaskbarDockFx = true;

		/// <summary>内置 Windhawk：任务栏 WindowGlass 玻璃样式。</summary>
		public bool TaskbarGlassFx = true;

		/// <summary>内置 Windhawk：任务栏滚轮快捷调音量。</summary>
		public bool VolumeControlFx = true;

		/// <summary>内置 Windhawk：开始菜单玻璃主题。</summary>
		public bool StartMenuFx = true;

		/// <summary>内置 Windhawk：设置应用主题。</summary>
		public bool SettingsStylerFx = true;

		/// <summary>内置 Windhawk：任务栏中键关闭程序。</summary>
		public bool MiddleClickCloseFx = true;

		public int SpectrumMode = 1;

		public List<string> QuickFolders;

		public double WidthRatio = 0.5;

		public int OpacityLevel = 1;

		public int BlurLevel = 1;

		public int GroupSort;

		public int IconSort;

		public int ClockColor;

		public bool RainEffect;

		public bool HideTagged = true;

		public bool CloseOnOutside = true;

		public int GpuMode;

		public int GlassMode;

		public int ThemeMode;

		public int AccentColor = -6895361;

		public int HotMod = 1;

		public int HotVk = 32;

		public bool RetractDark;

		public List<GroupDef> Groups = new List<GroupDef>();

		public List<ItemCfg> Pins = new List<ItemCfg>();

		public List<ItemCfg> Dock = new List<ItemCfg>();

		public List<TagDef> Tags = new List<TagDef>();

		public List<FolderDef> Folders = new List<FolderDef>();

		public List<string> SettingsOpen = new List<string>();

		public string ConfigPath = "";
	}
	internal static class ConfigStore
	{
		public static string PathFor()
		{
			string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
			string text = System.IO.Path.Combine(baseDirectory, "desktopwindow.json");
			string oldPath = System.IO.Path.Combine(baseDirectory, "drawer.json");
			try
			{
				string path = System.IO.Path.Combine(baseDirectory, ".wtest");
				File.WriteAllText(path, "x");
				File.Delete(path);
				Migrate(oldPath, text);
				return text;
			}
			catch
			{
				string text2 = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DesktopWindow");
				Directory.CreateDirectory(text2);
				return System.IO.Path.Combine(text2, "desktopwindow.json");
			}
		}

		private static void Migrate(string oldPath, string newPath)
		{
			try
			{
				if (!File.Exists(newPath) && File.Exists(oldPath))
				{
					File.Move(oldPath, newPath);
				}
			}
			catch
			{
			}
		}

		public static string DesktopDir()
		{
			return Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
		}

		public static bool Alive(string p)
		{
			if (!string.IsNullOrEmpty(p))
			{
				if (!File.Exists(p))
				{
					return Directory.Exists(p);
				}
				return true;
			}
			return false;
		}

		public static ItemCfg ParseItem(object o)
		{
			if (o is string path)
			{
				return new ItemCfg
				{
					Path = path
				};
			}
			if (o is Dictionary<string, object> dictionary)
			{
				ItemCfg itemCfg = new ItemCfg();
				if (dictionary.ContainsKey("path"))
				{
					itemCfg.Path = Convert.ToString(dictionary["path"]);
				}
				if (dictionary.ContainsKey("size"))
				{
					itemCfg.Size = Convert.ToDouble(dictionary["size"]);
				}
				if (dictionary.ContainsKey("x"))
				{
					itemCfg.X = Convert.ToDouble(dictionary["x"]);
				}
				if (dictionary.ContainsKey("y"))
				{
					itemCfg.Y = Convert.ToDouble(dictionary["y"]);
				}
				if (dictionary.ContainsKey("span"))
				{
					itemCfg.Span = Convert.ToInt32(dictionary["span"]);
				}
				if (string.IsNullOrEmpty(itemCfg.Path))
				{
					return null;
				}
				return itemCfg;
			}
			return null;
		}

		public static object ItemToJson(ItemCfg i)
		{
			if (i.Size <= 0.0 && i.X < 0.0 && i.Y < 0.0 && i.Span <= 1)
			{
				return i.Path;
			}
			Dictionary<string, object> dictionary = new Dictionary<string, object>();
			dictionary["path"] = i.Path;
			if (i.Size > 0.0)
			{
				dictionary["size"] = i.Size;
			}
			if (i.X >= 0.0)
			{
				dictionary["x"] = i.X;
			}
			if (i.Y >= 0.0)
			{
				dictionary["y"] = i.Y;
			}
			if (i.Span > 1)
			{
				dictionary["span"] = i.Span;
			}
			return dictionary;
		}

		public static Cfg Load()
		{
			Cfg cfg = new Cfg();
			cfg.ConfigPath = PathFor();
			if (File.Exists(cfg.ConfigPath))
			{
				try
				{
					string input = File.ReadAllText(cfg.ConfigPath, Encoding.UTF8);
					Dictionary<string, object> dictionary = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(input);
					if (dictionary != null)
					{
						if (dictionary.ContainsKey("iconSize"))
						{
							cfg.IconSize = Convert.ToDouble(dictionary["iconSize"]);
						}
						if (dictionary.ContainsKey("showClock"))
						{
							cfg.ShowClock = Convert.ToBoolean(dictionary["showClock"]);
						}
						if (dictionary.ContainsKey("pinned"))
						{
							cfg.Pinned = Convert.ToBoolean(dictionary["pinned"]);
						}
						if (dictionary.ContainsKey("musicPanel"))
						{
							cfg.MusicPanel = Convert.ToBoolean(dictionary["musicPanel"]);
						}
						if (dictionary.ContainsKey("quickPanel"))
						{
							cfg.QuickPanel = Convert.ToBoolean(dictionary["quickPanel"]);
						}
						if (dictionary.ContainsKey("animMode"))
						{
							cfg.AnimMode = Convert.ToInt32(dictionary["animMode"]);
						}
						if (dictionary.ContainsKey("numberFont"))
						{
							string text = Convert.ToString(dictionary["numberFont"]);
							if (!string.IsNullOrEmpty(text))
							{
								cfg.NumberFont = text;
							}
						}
						if (dictionary.ContainsKey("showCpuTemp"))
						{
							cfg.ShowCpuTemp = Convert.ToBoolean(dictionary["showCpuTemp"]);
						}
						if (dictionary.ContainsKey("showGpuTemp"))
						{
							cfg.ShowGpuTemp = Convert.ToBoolean(dictionary["showGpuTemp"]);
						}
						if (dictionary.ContainsKey("taskbarDockFx"))
						{
							cfg.TaskbarDockFx = Convert.ToBoolean(dictionary["taskbarDockFx"]);
						}
						if (dictionary.ContainsKey("taskbarGlassFx"))
						{
							cfg.TaskbarGlassFx = Convert.ToBoolean(dictionary["taskbarGlassFx"]);
						}
						if (dictionary.ContainsKey("volumeControlFx"))
						{
							cfg.VolumeControlFx = Convert.ToBoolean(dictionary["volumeControlFx"]);
						}
						if (dictionary.ContainsKey("startMenuFx"))
						{
							cfg.StartMenuFx = Convert.ToBoolean(dictionary["startMenuFx"]);
						}
						if (dictionary.ContainsKey("settingsStylerFx"))
						{
							cfg.SettingsStylerFx = Convert.ToBoolean(dictionary["settingsStylerFx"]);
						}
						if (dictionary.ContainsKey("middleClickCloseFx"))
						{
							cfg.MiddleClickCloseFx = Convert.ToBoolean(dictionary["middleClickCloseFx"]);
						}
						if (dictionary.ContainsKey("spectrumMode"))
						{
							cfg.SpectrumMode = ((Convert.ToInt32(dictionary["spectrumMode"]) != 0) ? 1 : 0);
						}
						if (dictionary.ContainsKey("quickFolders") && dictionary["quickFolders"] is ArrayList arrayList)
						{
							cfg.QuickFolders = new List<string>();
							foreach (object item in arrayList)
							{
								string text2 = Convert.ToString(item);
								if (!string.IsNullOrEmpty(text2))
								{
									cfg.QuickFolders.Add(text2);
								}
							}
						}
						if (dictionary.ContainsKey("widthRatio"))
						{
							cfg.WidthRatio = Convert.ToDouble(dictionary["widthRatio"]);
						}
						if (dictionary.ContainsKey("opacityLevel"))
						{
							cfg.OpacityLevel = Convert.ToInt32(dictionary["opacityLevel"]);
						}
						cfg.BlurLevel = 0;
						if (dictionary.ContainsKey("groupSort"))
						{
							cfg.GroupSort = Convert.ToInt32(dictionary["groupSort"]);
						}
						if (dictionary.ContainsKey("iconSort"))
						{
							cfg.IconSort = Convert.ToInt32(dictionary["iconSort"]);
						}
						if (dictionary.ContainsKey("clockColor"))
						{
							cfg.ClockColor = Convert.ToInt32(dictionary["clockColor"]);
						}
						if (dictionary.ContainsKey("rainEffect"))
						{
							cfg.RainEffect = Convert.ToBoolean(dictionary["rainEffect"]);
						}
						if (dictionary.ContainsKey("hideTagged"))
						{
							cfg.HideTagged = Convert.ToBoolean(dictionary["hideTagged"]);
						}
						if (dictionary.ContainsKey("closeOnOutside"))
						{
							cfg.CloseOnOutside = Convert.ToBoolean(dictionary["closeOnOutside"]);
						}
						if (dictionary.ContainsKey("gpuMode"))
						{
							cfg.GpuMode = Convert.ToInt32(dictionary["gpuMode"]);
						}
						if (dictionary.ContainsKey("glassMode"))
						{
							cfg.GlassMode = Convert.ToInt32(dictionary["glassMode"]);
						}
						if (dictionary.ContainsKey("themeMode"))
						{
							cfg.ThemeMode = ((Convert.ToInt32(dictionary["themeMode"]) == 1) ? 1 : 0);
						}
						if (dictionary.ContainsKey("accentColor"))
						{
							cfg.AccentColor = Convert.ToInt32(dictionary["accentColor"]);
						}
						if (dictionary.ContainsKey("hotMod"))
						{
							cfg.HotMod = Convert.ToInt32(dictionary["hotMod"]);
						}
						if (dictionary.ContainsKey("hotVk"))
						{
							cfg.HotVk = Convert.ToInt32(dictionary["hotVk"]);
						}
						if (dictionary.ContainsKey("retractDark"))
						{
							cfg.RetractDark = Convert.ToBoolean(dictionary["retractDark"]);
						}
						if (dictionary.ContainsKey("settingsOpen") && dictionary["settingsOpen"] is ArrayList arrayList2)
						{
							cfg.SettingsOpen = new List<string>();
							foreach (object item2 in arrayList2)
							{
								string text3 = Convert.ToString(item2);
								if (!string.IsNullOrEmpty(text3))
								{
									cfg.SettingsOpen.Add(text3);
								}
							}
						}
						if (dictionary.ContainsKey("pins"))
						{
							foreach (object item3 in (IEnumerable)dictionary["pins"])
							{
								ItemCfg itemCfg = ParseItem(item3);
								if (itemCfg != null)
								{
									cfg.Pins.Add(itemCfg);
								}
							}
						}
						if (dictionary.ContainsKey("groups"))
						{
							foreach (object item4 in (IEnumerable)dictionary["groups"])
							{
								if (!(item4 is Dictionary<string, object> dictionary2))
								{
									continue;
								}
								GroupDef groupDef = new GroupDef();
								if (dictionary2.ContainsKey("name"))
								{
									groupDef.Name = Convert.ToString(dictionary2["name"]);
								}
								if (dictionary2.ContainsKey("expanded"))
								{
									groupDef.Expanded = Convert.ToBoolean(dictionary2["expanded"]);
								}
								if (dictionary2.ContainsKey("items"))
								{
									foreach (object item5 in (IEnumerable)dictionary2["items"])
									{
										groupDef.Items.Add(Convert.ToString(item5));
									}
								}
								cfg.Groups.Add(groupDef);
							}
						}
						if (dictionary.ContainsKey("tags"))
						{
							foreach (object item6 in (IEnumerable)dictionary["tags"])
							{
								if (!(item6 is Dictionary<string, object> dictionary3))
								{
									continue;
								}
								TagDef tagDef = new TagDef();
								if (dictionary3.ContainsKey("name"))
								{
									tagDef.Name = Convert.ToString(dictionary3["name"]);
								}
								if (dictionary3.ContainsKey("items"))
								{
									foreach (object item7 in (IEnumerable)dictionary3["items"])
									{
										ItemCfg itemCfg2 = ParseItem(item7);
										if (itemCfg2 != null)
										{
											tagDef.Items.Add(itemCfg2);
										}
									}
								}
								if (dictionary3.ContainsKey("folders"))
								{
									foreach (object item8 in (IEnumerable)dictionary3["folders"])
									{
										if (!(item8 is Dictionary<string, object> dictionary4))
										{
											continue;
										}
										TagFolder tagFolder = new TagFolder();
										if (dictionary4.ContainsKey("name"))
										{
											tagFolder.Name = Convert.ToString(dictionary4["name"]);
										}
										if (dictionary4.ContainsKey("items"))
										{
											foreach (object item9 in (IEnumerable)dictionary4["items"])
											{
												ItemCfg itemCfg3 = ParseItem(item9);
												if (itemCfg3 != null)
												{
													tagFolder.Items.Add(itemCfg3);
												}
											}
										}
										tagDef.Folders.Add(tagFolder);
									}
								}
								cfg.Tags.Add(tagDef);
							}
						}
						if (dictionary.ContainsKey("dock"))
						{
							foreach (object item10 in (IEnumerable)dictionary["dock"])
							{
								ItemCfg itemCfg4 = ParseItem(item10);
								if (itemCfg4 != null)
								{
									cfg.Dock.Add(itemCfg4);
								}
							}
						}
						if (dictionary.ContainsKey("folders"))
						{
							foreach (object item11 in (IEnumerable)dictionary["folders"])
							{
								if (!(item11 is Dictionary<string, object> dictionary5))
								{
									continue;
								}
								FolderDef folderDef = new FolderDef();
								if (dictionary5.ContainsKey("name"))
								{
									folderDef.Name = Convert.ToString(dictionary5["name"]);
								}
								if (dictionary5.ContainsKey("size"))
								{
									folderDef.Size = Convert.ToDouble(dictionary5["size"]);
								}
								if (dictionary5.ContainsKey("x"))
								{
									folderDef.X = Convert.ToDouble(dictionary5["x"]);
								}
								if (dictionary5.ContainsKey("y"))
								{
									folderDef.Y = Convert.ToDouble(dictionary5["y"]);
								}
								if (dictionary5.ContainsKey("span"))
								{
									folderDef.Span = Convert.ToInt32(dictionary5["span"]);
								}
								if (dictionary5.ContainsKey("items"))
								{
									foreach (object item12 in (IEnumerable)dictionary5["items"])
									{
										ItemCfg itemCfg5 = ParseItem(item12);
										if (itemCfg5 != null)
										{
											folderDef.Items.Add(itemCfg5);
										}
									}
								}
								cfg.Folders.Add(folderDef);
							}
						}
						cfg.Pins.RemoveAll((ItemCfg p) => !Alive(p.Path));
						foreach (FolderDef folder in cfg.Folders)
						{
							folder.Items.RemoveAll((ItemCfg p) => !Alive(p.Path));
						}
					}
				}
				catch
				{
				}
			}
			if (cfg.Folders.Count == 0 && cfg.Pins.Count == 0 && cfg.Groups.Count == 0)
			{
				BuildDefault(cfg);
			}
			if (cfg.QuickFolders == null)
			{
				cfg.QuickFolders = DefaultQuickFolders();
			}
			return cfg;
		}

		private static List<string> DefaultQuickFolders()
		{
			List<string> list = new List<string>();
			string[] array = new string[4]
			{
				Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
				System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
				Environment.GetFolderPath(Environment.SpecialFolder.Personal),
				Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
			};
			foreach (string text in array)
			{
				try
				{
					if (!string.IsNullOrEmpty(text) && Directory.Exists(text) && !list.Contains(text))
					{
						list.Add(text);
					}
				}
				catch
				{
				}
			}
			return list;
		}

		public static void BuildDefault(Cfg c)
		{
			List<string> list = new List<string>();
			try
			{
				List<string> list2 = new List<string>();
				list2.Add(DesktopDir());
				string environmentVariable = Environment.GetEnvironmentVariable("PUBLIC");
				if (!string.IsNullOrEmpty(environmentVariable))
				{
					string text = System.IO.Path.Combine(environmentVariable, "Desktop");
					if (Directory.Exists(text))
					{
						list2.Add(text);
					}
				}
				HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (string item in list2)
				{
					if (!Directory.Exists(item))
					{
						continue;
					}
					string[] files = Directory.GetFiles(item);
					foreach (string text2 in files)
					{
						switch (System.IO.Path.GetExtension(text2).ToLowerInvariant())
						{
						case ".lnk":
						case ".url":
						case ".appref-ms":
						case ".exe":
							if (hashSet.Add(NormName(text2)))
							{
								list.Add(text2);
							}
							break;
						}
					}
				}
			}
			catch
			{
			}
			Program.Log("BuildDefault scan=" + list.Count);
			list.Sort(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, GroupDef> dictionary = new Dictionary<string, GroupDef>(StringComparer.OrdinalIgnoreCase);
			foreach (string item2 in list)
			{
				string text3 = Sorter.Classify(item2);
				if (!dictionary.TryGetValue(text3, out var value))
				{
					value = new GroupDef();
					value.Name = text3;
					value.Expanded = true;
					dictionary[text3] = value;
				}
				value.Items.Add(item2);
			}
			List<GroupDef> list3 = new List<GroupDef>(dictionary.Values);
			list3.Sort((GroupDef a, GroupDef b) => Sorter.Rank(a.Name).CompareTo(Sorter.Rank(b.Name)));
			foreach (GroupDef item3 in list3)
			{
				c.Groups.Add(item3);
			}
			foreach (string item4 in list)
			{
				if (c.Pins.Count >= 7)
				{
					break;
				}
				ItemCfg itemCfg = new ItemCfg();
				itemCfg.Path = item4;
				c.Pins.Add(itemCfg);
			}
			Program.Log("BuildDefault groups=" + c.Groups.Count + " pins=" + c.Pins.Count);
			Save(c);
		}

		private static string NormName(string path)
		{
			return System.IO.Path.GetFileNameWithoutExtension(path ?? "").ToLowerInvariant();
		}

		public static void Save(Cfg c)
		{
			try
			{
				Dictionary<string, object> dictionary = new Dictionary<string, object>();
				dictionary["iconSize"] = c.IconSize;
				dictionary["showClock"] = c.ShowClock;
				dictionary["pinned"] = c.Pinned;
				dictionary["musicPanel"] = c.MusicPanel;
				dictionary["quickPanel"] = c.QuickPanel;
				dictionary["animMode"] = c.AnimMode;
				dictionary["numberFont"] = c.NumberFont ?? "";
				dictionary["showCpuTemp"] = c.ShowCpuTemp;
				dictionary["showGpuTemp"] = c.ShowGpuTemp;
				dictionary["taskbarDockFx"] = c.TaskbarDockFx;
				dictionary["taskbarGlassFx"] = c.TaskbarGlassFx;
				dictionary["volumeControlFx"] = c.VolumeControlFx;
				dictionary["startMenuFx"] = c.StartMenuFx;
				dictionary["settingsStylerFx"] = c.SettingsStylerFx;
				dictionary["middleClickCloseFx"] = c.MiddleClickCloseFx;
				dictionary["spectrumMode"] = c.SpectrumMode;
				dictionary["quickFolders"] = ((c.QuickFolders != null) ? new List<string>(c.QuickFolders) : new List<string>());
				dictionary["widthRatio"] = c.WidthRatio;
				dictionary["opacityLevel"] = c.OpacityLevel;
				dictionary["blurLevel"] = c.BlurLevel;
				dictionary["groupSort"] = c.GroupSort;
				dictionary["iconSort"] = c.IconSort;
				dictionary["clockColor"] = c.ClockColor;
				dictionary["rainEffect"] = c.RainEffect;
				dictionary["hideTagged"] = c.HideTagged;
				dictionary["closeOnOutside"] = c.CloseOnOutside;
				dictionary["gpuMode"] = c.GpuMode;
				dictionary["glassMode"] = c.GlassMode;
				dictionary["themeMode"] = c.ThemeMode;
				dictionary["accentColor"] = c.AccentColor;
				dictionary["hotMod"] = c.HotMod;
				dictionary["hotVk"] = c.HotVk;
				dictionary["retractDark"] = c.RetractDark;
				List<object> list = new List<object>();
				foreach (ItemCfg pin in c.Pins)
				{
					list.Add(ItemToJson(pin));
				}
				dictionary["pins"] = list;
				List<object> list2 = new List<object>();
				foreach (ItemCfg item in c.Dock)
				{
					list2.Add(ItemToJson(item));
				}
				dictionary["dock"] = list2;
				List<Dictionary<string, object>> list3 = new List<Dictionary<string, object>>();
				foreach (TagDef tag in c.Tags)
				{
					Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
					dictionary2["name"] = tag.Name;
					List<object> list4 = new List<object>();
					foreach (ItemCfg item2 in tag.Items)
					{
						list4.Add(ItemToJson(item2));
					}
					dictionary2["items"] = list4;
					List<Dictionary<string, object>> list5 = new List<Dictionary<string, object>>();
					foreach (TagFolder folder in tag.Folders)
					{
						Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
						dictionary3["name"] = folder.Name;
						List<object> list6 = new List<object>();
						foreach (ItemCfg item3 in folder.Items)
						{
							list6.Add(ItemToJson(item3));
						}
						dictionary3["items"] = list6;
						list5.Add(dictionary3);
					}
					dictionary2["folders"] = list5;
					list3.Add(dictionary2);
				}
				dictionary["tags"] = list3;
				List<Dictionary<string, object>> list7 = new List<Dictionary<string, object>>();
				foreach (GroupDef group in c.Groups)
				{
					Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
					dictionary4["name"] = group.Name;
					dictionary4["expanded"] = group.Expanded;
					dictionary4["items"] = group.Items;
					list7.Add(dictionary4);
				}
				dictionary["groups"] = list7;
				List<Dictionary<string, object>> list8 = new List<Dictionary<string, object>>();
				foreach (FolderDef folder2 in c.Folders)
				{
					Dictionary<string, object> dictionary5 = new Dictionary<string, object>();
					dictionary5["name"] = folder2.Name;
					if (folder2.Size > 0.0)
					{
						dictionary5["size"] = folder2.Size;
					}
					if (folder2.X >= 0.0)
					{
						dictionary5["x"] = folder2.X;
					}
					if (folder2.Y >= 0.0)
					{
						dictionary5["y"] = folder2.Y;
					}
					if (folder2.Span > 1)
					{
						dictionary5["span"] = folder2.Span;
					}
					List<object> list9 = new List<object>();
					foreach (ItemCfg item4 in folder2.Items)
					{
						list9.Add(ItemToJson(item4));
					}
					dictionary5["items"] = list9;
					list8.Add(dictionary5);
				}
				dictionary["folders"] = list8;
				dictionary["settingsOpen"] = ((c.SettingsOpen != null) ? new List<string>(c.SettingsOpen) : new List<string>());
				JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
				File.WriteAllText(c.ConfigPath, javaScriptSerializer.Serialize(dictionary), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch
			{
			}
		}
	}
	internal static class CpuTemp
	{
		private static int _valueTenths = -1;

		private static volatile string _source = "";

		private static DateTime _stamp = DateTime.MinValue;

		private static bool _started;

		private static bool _logged;

		private static readonly object _lock = new object();

		public static double Value
		{
			get
			{
				if (_valueTenths >= 0)
				{
					return (double)_valueTenths / 10.0;
				}
				return -1.0;
			}
		}

		public static string Source => _source;

		public static void Start()
		{
			lock (_lock)
			{
				if (_started)
				{
					return;
				}
				_started = true;
			}
			Thread thread = new Thread((ThreadStart)delegate
			{
				while (true)
				{
					try
					{
						string src;
						double num = Sample(out src);
						if (num > 0.0)
						{
							_valueTenths = (int)Math.Round(num * 10.0);
							_source = src;
							_stamp = DateTime.Now;
							if (!_logged)
							{
								_logged = true;
								Program.Log("cpu temp " + num.ToString("0.0") + " via " + src);
							}
						}
						else if ((DateTime.Now - _stamp).TotalSeconds > 20.0)
						{
							_valueTenths = -1;
						}
					}
					catch
					{
					}
					try
					{
						Thread.Sleep(3000);
					}
					catch
					{
						break;
					}
				}
			});
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.BelowNormal;
			thread.Name = "DesktopWindowTemp";
			thread.Start();
		}

		private static double Sample(out string src)
		{
			double num = FromHardwareMonitor("root\\LibreHardwareMonitor", out src);
			if (num > 0.0)
			{
				return num;
			}
			num = FromHardwareMonitor("root\\OpenHardwareMonitor", out src);
			if (num > 0.0)
			{
				return num;
			}
			num = FromPerfCounter(out src);
			if (num > 0.0)
			{
				return num;
			}
			return FromAcpi(out src);
		}

		private static double FromHardwareMonitor(string ns, out string src)
		{
			src = null;
			try
			{
				using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher(ns, "SELECT Name, SensorType, Value FROM Sensor");
				double num = -1.0;
				foreach (ManagementBaseObject item in managementObjectSearcher.Get())
				{
					try
					{
						if (!string.Equals(Convert.ToString(item["SensorType"]), "Temperature", StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						string text = Convert.ToString(item["Name"]) ?? "";
						if (text.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("Package", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("Tctl", StringComparison.OrdinalIgnoreCase) < 0)
						{
							continue;
						}
						double num2 = Convert.ToDouble(item["Value"]);
						if (!(num2 < 15.0) && !(num2 > 115.0))
						{
							if (text.IndexOf("Package", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("Tctl", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								src = ns + " / " + text;
								return num2;
							}
							if (num2 > num)
							{
								num = num2;
								src = ns + " / " + text;
							}
						}
					}
					catch
					{
					}
				}
				return num;
			}
			catch
			{
				src = null;
				return -1.0;
			}
		}

		private static double FromPerfCounter(out string src)
		{
			src = null;
			try
			{
				using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("SELECT Name, HighPrecisionTemperature FROM Win32_PerfFormattedData_Counters_ThermalZoneInformation");
				double num = -1.0;
				foreach (ManagementBaseObject item in managementObjectSearcher.Get())
				{
					try
					{
						object obj = item["HighPrecisionTemperature"];
						if (obj == null)
						{
							continue;
						}
						double num2 = Convert.ToDouble(obj) / 10.0 - 273.15;
						if (!(num2 < 15.0) && !(num2 > 115.0))
						{
							string text = Convert.ToString(item["Name"]) ?? "";
							if (text.IndexOf("\\_TZ", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								src = "ACPI " + text;
								return num2;
							}
							if (num2 > num)
							{
								num = num2;
								src = "ACPI " + text;
							}
						}
					}
					catch
					{
					}
				}
				return num;
			}
			catch
			{
				src = null;
				return -1.0;
			}
		}

		private static double FromAcpi(out string src)
		{
			src = null;
			try
			{
				using ManagementObjectSearcher managementObjectSearcher = new ManagementObjectSearcher("root\\WMI", "SELECT InstanceName, CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
				double num = -1.0;
				foreach (ManagementBaseObject item in managementObjectSearcher.Get())
				{
					try
					{
						double num2 = Convert.ToDouble(item["CurrentTemperature"]) / 10.0 - 273.15;
						if (num2 >= 15.0 && num2 <= 115.0 && num2 > num)
						{
							num = num2;
							src = "ACPI " + Convert.ToString(item["InstanceName"]);
						}
					}
					catch
					{
					}
				}
				return num;
			}
			catch
			{
				src = null;
				return -1.0;
			}
		}
	}
	internal sealed class DrawerWindow : Window
	{
		private class HeadRef
		{
			public GroupDef G;

			public Border Bg;

			public Grid Host;

			public double Y;

			public double Height;
		}

		private const double Radius = 16.0;

		private const double HotW = 6.0;

		private const double HotH = 320.0;

		private const double PadX = 20.0;

		private const double PadY = 14.0;

		private const string StartupValue = "DesktopWindow";

		private const string StartupValueOld = "SideDrawer";

		private readonly Cfg _cfg;

		private double _panelW;

		private double _uiScale = 1.0;

		private double _panelH;

		private System.Windows.Rect _workArea;

		private double _visibleRight;

		private double _visibleBottom;

		private bool _open;

		private bool _busy;

		private bool _menuOpen;

		private Grid _root;

		private Grid _panelHost;

		private TranslateTransform _shift;

		private Border _glass;

		private Grid _overlay;

		private Border _nub;

		private System.Windows.Shapes.Rectangle _clickCatcher;

		private System.Windows.Shapes.Rectangle _veil;

		private System.Windows.Shapes.Rectangle _tintRect;

		private System.Windows.Shapes.Rectangle _glowRect;

		private System.Windows.Shapes.Rectangle _noiseRect;

		private Canvas _rainCanvas;

		private List<HeadRef> _groupHeads = new List<HeadRef>();

		private bool _dragging;

		private bool _gDragging;

		private FrameworkElement _gDragHost;

		private GroupDef _gDragGroup;

		private System.Windows.Point _gDragStart;

		private System.Windows.Shapes.Rectangle _gDropLine;

		private System.Windows.Point _dragStart;

		private Item _dragItem;

		private FrameworkElement _dragTile;

		private Canvas _homeCanvas;

		private SmoothScroll _homeSmooth;

		private System.Windows.Point _dragOffset;

		private double _dragFromX;

		private double _dragFromY;

		private TranslateTransform _dragMove;

		private System.Windows.Shapes.Rectangle _dragSlot;

		private FrameworkElement _dragTargetTile;

		private System.Windows.Shapes.Rectangle _dragRing;

		private bool _dragCanSwap;

		private TextBlock _dragTileLabel;

		private string _dragFooterBase;

		private WrapPanel _folderWrap;

		private Grid _homePage;

		private Grid _folderPage;

		private TextBlock _folderTitle;

		private TextBlock _clock;

		private TextBlock _date;

		private Border _pinBtn;

		private Border _exitBtn;

		private TextBlock _exitHint;

		private bool _exitArmed;

		private DispatcherTimer _exitTimer;

		private TextBlock _memPct;

		private TextBlock _memSub;

		private TextBlock _diskPct;

		private TextBlock _diskSub;

		private TextBlock _cpuPct;

		private TextBlock _cpuSub;

		private TextBlock _gpuPct;

		private TextBlock _gpuSub;

		private Grid _cpuBar;

		private Grid _gpuBar;

		private volatile bool _specWantShow;

		private volatile bool _specWantPlay;

		private double _specH;

		private bool _specForce;

		private bool _specShown;

		private SpectrumPanel _spec;

		private Border _cpuFill;

		private Border _memFill;

		private Border _netFill;

		private TextBlock _cpuVal;

		private TextBlock _memVal;

		private TextBlock _netVal;

		private ulong _prevIdle;

		private ulong _prevKernel;

		private ulong _prevUser;

		private long _prevNetBytes;

		private DateTime _prevNetStamp = DateTime.MinValue;

		private Grid _memBar;

		private Grid _diskBar;

		private DispatcherTimer _closeTimer;

		private DispatcherTimer _modeTimer;

		private bool _glassOpaque;

		private IntPtr _lastForeground;

		private DateTime _modeProbeStamp = DateTime.MinValue;

		private System.Windows.Shapes.Rectangle _vignette;

		private FrameworkElement _ornate;

		private IntPtr _hotHandle;

		private TextBlock _footerHint;

		private Border _widgetCard;

		private System.Windows.Shapes.Rectangle _dividerLine;

		private System.Windows.Shapes.Rectangle _topShade;

		private System.Windows.Shapes.Rectangle _bottomShade;

		private List<TextBlock> _widgetTitles = new List<TextBlock>();

		private int _refractTick;

		private DispatcherTimer _clockTimer;

		private EdgeTabWindow _tab;

		private Grid _envelope;

		private StackPanel _tagRail;

		private Border _tagPanel;

		private int _tagOpen = -1;

		private double _tagW = 300.0;

		private Grid _refract;

		private bool _tagDragging;

		private System.Windows.Point _tagDragOffset;

		private System.Windows.Point _tagDragStart;

		private double _tagDragFromX;

		private double _tagDragFromY;

		private double _tagDragStartX;

		private double _tagDragStartY;

		private Item _tagDragItem;

		private FrameworkElement _tagDragTile;

		private MusicPanel _music;

		private QuickPanel _quick;

		private double _quickLeft;

		private double _quickTop;

		private bool _panelsReady;

		private readonly System.Windows.Media.FontFamily _ui = new System.Windows.Media.FontFamily("Microsoft YaHei UI");

		private System.Windows.Media.FontFamily _clockFont = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");

		private TextBlock _tempValue;

		private TextBlock _tempUnit;

		private StackPanel _tempBlock;

		private Viewbox _viewbox;

		private TextBlock _gpuTempValue;

		private TextBlock _gpuTempUnit;

		private StackPanel _gpuTempBlock;

		private Viewbox _gpuTempViewbox;

		private ScaleTransform _panelScale;

		private Canvas _stripCanvas;

		private Canvas _tagCanvas;

		private int _tagFolder = -1;

		private int _openFolderIdx = -1;

		private bool _inFolderPage;

		private bool _imported;

		private Canvas _petals;

		private List<TransformGroup> _petalTf = new List<TransformGroup>();

		private List<double[]> _petalData = new List<double[]>();

		private DispatcherTimer _petalTimer;

		private bool _fDrag;

		private System.Windows.Point _fStart;

		private FrameworkElement _fTile;

		private bool _fHooked;

		private ScrollViewer _tagScroll;

		private BitmapSource _tagGlass;

		private int _tagIndexNow = -1;

		private static string _cpuName;

		private static double[] _gpuLast = new double[2] { -1.0, -1.0 };

		private static Thread _gpuThread;

		private static bool _gpuLogged;

		private Canvas _menuLayer;

		private StackPanel _sectionBody;

		private static Style _menuStyle;

		private static Style _menuItemStyle;

		private static Style _menuSepStyle;

		public bool ShotRaw;

		private double CellW => Math.Max(58.0, _cfg.IconSize + 26.0);

		private double DpiX
		{
			get
			{
				try
				{
					if (PresentationSource.FromVisual(this) != null)
					{
						double[] array = Glass.Dpi(this);
						if (array[0] > 0.0)
						{
							return array[0];
						}
					}
				}
				catch
				{
				}
				try
				{
					uint dpiForSystem = Native.GetDpiForSystem();
					if (dpiForSystem != 0)
					{
						return (double)dpiForSystem / 96.0;
					}
				}
				catch
				{
				}
				return 1.0;
			}
		}

		private double CellH => CellW + 26.0;

		public bool IsOpen => _open;

		public DrawerWindow()
		{
			_cfg = ConfigStore.Load();
			base.WindowStyle = WindowStyle.None;
			base.AllowsTransparency = true;
			base.Background = System.Windows.Media.Brushes.Transparent;
			base.Topmost = true;
			base.ShowInTaskbar = false;
			base.ShowActivated = false;
			base.ResizeMode = ResizeMode.NoResize;
			base.WindowStartupLocation = WindowStartupLocation.Manual;
			base.Title = "桌面之窗";
			base.UseLayoutRounding = true;
			base.SnapsToDevicePixels = true;
			TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
			TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
			RoutedEventHandler value = delegate
			{
				EnsurePanels();
				if (!_open)
				{
					ApplyClosedBounds();
				}
			};
			base.Loaded += value;
		}

		private void ComputeWorkArea()
		{
			Rect workArea = SystemParameters.WorkArea;
			if (workArea.Width < 400.0 || workArea.Height < 300.0)
			{
				workArea = ScreenUtil.WorkAreaDIP(this);
			}
			_workArea = workArea;
			_visibleRight = workArea.X + workArea.Width;
			_visibleBottom = workArea.Y + workArea.Height;
		}

		private void InitLayout()
		{
			Rect workArea = _workArea;
			_panelW = Math.Round(workArea.Width * Math.Max(0.3, Math.Min(0.9, _cfg.WidthRatio)));
			_uiScale = Math.Max(0.75, Math.Min(1.7, workArea.Height / 1104.0));
			_panelH = Math.Round(workArea.Height);
			_specH = Math.Round(Math.Max(160.0, Math.Min(_panelH * 0.4, 720.0)));
			InitTheme();
			ApplyNumberFont();
			StartupHelper.CleanLegacy();
			TaskbarFxHost.Apply(_cfg);
			Motion.Enabled = _cfg.AnimMode != 0;
			StartGpuSampler();
			CpuTemp.Start();
			GpuTemp.Start();
			AudioPeak.Start();
			BuildUi();
			_closeTimer = new DispatcherTimer();
			_closeTimer.Interval = TimeSpan.FromMilliseconds(1600.0);
			_closeTimer.Tick += delegate
			{
				_closeTimer.Stop();
				if (!_cfg.Pinned && !_menuOpen && _tagOpen < 0 && !_dragging && !_tagDragging && Mouse.LeftButton != MouseButtonState.Pressed)
				{
					System.Windows.Point position = Mouse.GetPosition(this);
					if ((!(position.X >= 0.0) || !(position.X <= _panelW) || !(position.Y >= 0.0) || !(position.Y <= base.ActualHeight)) && (_music == null || !_music.IsShown || !CursorInsideMusic()) && (_quick == null || !_quick.IsShown || !CursorInsideQuick()) && !CursorOverTagPanel())
					{
						CloseDrawer();
					}
				}
			};
			_clockTimer = new DispatcherTimer();
			_clockTimer.Interval = TimeSpan.FromSeconds(1.0);
			int ticks = 0;
			_clockTimer.Tick += delegate
			{
				UpdateClock();
				if (++ticks % 3 == 0 && _memPct != null)
				{
					UpdateWidgets();
				}
				_specWantPlay = _music != null && _music.IsPlayingNow();
				UpdateSpectrumWanted();
				ApplySpectrum();
				UpdateCpuTempUi();
			};
			_clockTimer.Start();
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromMilliseconds(600.0);
			dispatcherTimer.Tick += delegate
			{
				if (!_open || _busy || _menuOpen)
				{
					return;
				}
				try
				{
					Native.KeepTopmost(new WindowInteropHelper(this).Handle);
				}
				catch
				{
				}
			};
			dispatcherTimer.Start();
			_modeTimer = new DispatcherTimer();
			_modeTimer.Interval = TimeSpan.FromMilliseconds(500.0);
			_modeTimer.Tick += delegate
			{
				if (_open && !_dragging && !_menuOpen)
				{
					ProbeGlassMode(force: false);
				}
			};
			_modeTimer.Start();
			UpdateClock();
		}

		private void EnsurePanels()
		{
			if (_panelsReady)
			{
				return;
			}
			_panelsReady = true;
			try
			{
				_tab = new EdgeTabWindow(this);
				_tab.Show();
			}
			catch (Exception ex)
			{
				Program.Log("tab failed: " + ex);
			}
		}

		private bool CursorInsideMusic()
		{
			if (_music == null || !_music.IsShown)
			{
				return false;
			}
			if (!Native.GetCursorPos(out var pt))
			{
				return false;
			}
			double[] array = Glass.Dpi(this);
			double num = (double)pt.X / array[0];
			double num2 = (double)pt.Y / array[1];
			double num3 = base.ActualWidth - 372.0 * MusicPanel.S - 18.0;
			double num4 = 26.0;
			if (num >= num3 && num <= num3 + 372.0 * MusicPanel.S && num2 >= num4)
			{
				return num2 <= num4 + 488.0 * MusicPanel.S;
			}
			return false;
		}

		private bool CursorInsideQuick()
		{
			if (_quick == null || !_quick.IsShown)
			{
				return false;
			}
			if (!Native.GetCursorPos(out var pt))
			{
				return false;
			}
			double[] array = Glass.Dpi(this);
			double num = (double)pt.X / array[0];
			double num2 = (double)pt.Y / array[1];
			double num3 = 372.0 * QuickPanel.S;
			double num4 = 244.0 * QuickPanel.S;
			if (num >= _quickLeft && num <= _quickLeft + num3 && num2 >= _quickTop)
			{
				return num2 <= _quickTop + num4;
			}
			return false;
		}

		private void ShowQuickPanel(PanelFx fx = PanelFx.Slide)
		{
			if (_quick == null)
			{
				return;
			}
			double num = 372.0 * QuickPanel.S;
			double num2 = 244.0 * QuickPanel.S;
			_quickLeft = Math.Max(0.0, base.ActualWidth - num - 18.0);
			_quickTop = Math.Max(0.0, base.ActualHeight - num2 - 26.0);
			if (_cfg.MusicPanel && _music != null && _music.IsShown)
			{
				double num3 = 26.0 + 488.0 * MusicPanel.S + 12.0;
				if (num3 + num2 <= base.ActualHeight - 8.0 && _quickTop < num3)
				{
					_quickTop = num3;
				}
			}
			_quick.SetPos(_quickLeft, _quickTop);
			_quick.Show(_quickLeft, _quickTop, this, fx);
		}

		private void ApplyClosedBounds()
		{
			if (_root != null)
			{
				Rect workArea = _workArea;
				base.Left = workArea.Left;
				base.Top = workArea.Top;
				base.Width = _panelW;
				base.Height = _panelH;
				_panelHost.CacheMode = new BitmapCache(1.0);
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_shift.X = 0.0 - _panelW;
				Hide();
			}
		}

		private void ApplyOpenBounds()
		{
			Rect workArea = _workArea;
			base.Left = workArea.Left;
			base.Top = workArea.Top;
			base.Width = workArea.Width;
			base.Height = workArea.Height;
		}

		private void BuildUi()
		{
			_root = new Grid();
			_root.Background = System.Windows.Media.Brushes.Transparent;
			_clickCatcher = new System.Windows.Shapes.Rectangle();
			_clickCatcher.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
			UpdateClickCatcher();
			_clickCatcher.MouseLeftButtonUp += delegate
			{
				if (_menuOpen)
				{
					ClosePanelMenu();
				}
				else if (_open && _cfg.CloseOnOutside)
				{
					CloseDrawer();
				}
			};
			_root.Children.Add(_clickCatcher);
			base.Content = _root;
			_nub = BuildNub();
			_nub.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_nub.VerticalAlignment = VerticalAlignment.Center;
			_nub.Margin = new Thickness(1.0, 0.0, 0.0, 0.0);
			_root.Children.Add(_nub);
			_nub.Opacity = 0.0;
			_nub.IsHitTestVisible = false;
			_panelHost = new Grid();
			_panelHost.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_panelHost.Margin = new Thickness(0.0);
			_panelHost.Width = _panelW;
			_shift = new TranslateTransform(0.0 - _panelW, 0.0);
			_panelScale = new ScaleTransform(1.0, 1.0);
			_panelScale.CenterX = 0.0;
			_panelScale.CenterY = _panelH / 2.0;
			TransformGroup transformGroup = new TransformGroup();
			transformGroup.Children.Add(_panelScale);
			transformGroup.Children.Add(_shift);
			_panelHost.RenderTransform = transformGroup;
			_root.Children.Add(_panelHost);
			MusicPanel.SetScale(_uiScale);
			_music = new MusicPanel();
			_root.Children.Add(_music);
			QuickPanel.SetScale(_uiScale);
			_quick = new QuickPanel(_cfg, delegate
			{
				ConfigStore.Save(_cfg);
			}, Launch, MakeMenu);
			_root.Children.Add(_quick);
			if (Environment.GetEnvironmentVariable("SIDEDRAWER_MARK") == "1")
			{
				Canvas canvas = new Canvas();
				double[] array = new double[5] { 1100.0, 1300.0, 1500.0, 1700.0, 1900.0 };
				System.Windows.Media.Color[] array2 = new System.Windows.Media.Color[5]
				{
					Colors.Red,
					Colors.Lime,
					Colors.Blue,
					Colors.Magenta,
					Colors.Orange
				};
				for (int i = 0; i < array.Length; i++)
				{
					Border border = new Border();
					border.Width = 80.0;
					border.Height = 80.0;
					border.Background = new SolidColorBrush(array2[i]);
					Canvas.SetLeft(border, array[i]);
					Canvas.SetTop(border, 600.0);
					canvas.Children.Add(border);
				}
				_root.Children.Add(canvas);
			}
			if (Environment.GetEnvironmentVariable("SIDEDRAWER_REDTEST") == "1")
			{
				Border border2 = new Border();
				border2.Width = 200.0;
				border2.Height = 200.0;
				border2.Background = System.Windows.Media.Brushes.Red;
				border2.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
				border2.VerticalAlignment = VerticalAlignment.Top;
				_root.Children.Add(border2);
			}
			_glass = new Border();
			_glass.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_glass.Width = _panelW;
			_glass.Height = _panelH;
			_glass.CornerRadius = new CornerRadius(16.0);
			_glass.BorderThickness = new Thickness(1.0);
			_glass.BorderBrush = RimBrush();
			_overlay = new Grid();
			_overlay.OpacityMask = RoundedMask(_panelW, _panelH, 16.0);
			_glass.Child = _overlay;
			_panelHost.Children.Add(_glass);
			new System.Windows.Shapes.Rectangle().Fill = new System.Windows.Media.LinearGradientBrush
			{
				StartPoint = new System.Windows.Point(0.0, 0.0),
				GradientStops = 
				{
					Stop(System.Windows.Media.Color.FromArgb(52, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0),
					Stop(System.Windows.Media.Color.FromArgb(18, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.45),
					Stop(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0),
					Stop(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0)
				}
			};
			_veil = new System.Windows.Shapes.Rectangle();
			_veil.Fill = new SolidColorBrush(ToArgb(VeilAlpha(), 10, 10, 16));
			new System.Windows.Shapes.Rectangle().Fill = new RadialGradientBrush
			{
				Center = new System.Windows.Point(0.2, 0.0),
				GradientOrigin = new System.Windows.Point(0.15, 0.0),
				RadiusX = 1.1,
				RadiusY = 0.65,
				GradientStops = 
				{
					Stop(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0),
					Stop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0)
				}
			};
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			rectangle.Fill = TopShadeBrush();
			_topShade = rectangle;
			_overlay.Children.Add(rectangle);
			System.Windows.Shapes.Rectangle rectangle2 = new System.Windows.Shapes.Rectangle();
			rectangle2.Fill = BottomShadeBrush();
			_bottomShade = rectangle2;
			_overlay.Children.Add(rectangle2);
			new System.Windows.Shapes.Rectangle().Fill = new ImageBrush(MakeNoise(96, 96))
			{
				TileMode = TileMode.Tile,
				Viewport = new Rect(0.0, 0.0, 96.0, 96.0),
				ViewportUnits = BrushMappingMode.Absolute
			};
			Grid grid = new Grid();
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(1.0, GridUnitType.Star)
			});
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			Grid element = BuildHeader();
			Grid.SetRow(element, 0);
			grid.Children.Add(element);
			System.Windows.Shapes.Rectangle rectangle3 = new System.Windows.Shapes.Rectangle();
			rectangle3.Height = 1.0;
			rectangle3.Margin = new Thickness(26.0, 2.0, 26.0, 0.0);
			rectangle3.Fill = DividerBrush();
			_dividerLine = rectangle3;
			Grid.SetRow(rectangle3, 1);
			grid.Children.Add(rectangle3);
			Grid grid2 = new Grid();
			Grid.SetRow(grid2, 2);
			grid.Children.Add(grid2);
			_homePage = new Grid();
			_homePage.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			_homePage.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(1.0, GridUnitType.Star)
			});
			_homePage.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(54.0)
			});
			FrameworkElement element2 = BuildWidgetStrip();
			Grid.SetRow(element2, 0);
			_homePage.Children.Add(element2);
			ScrollViewer scrollViewer = new ScrollViewer();
			scrollViewer.Margin = new Thickness(0.0, 0.0, 0.0, 16.0);
			scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
			scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
			scrollViewer.PanningMode = PanningMode.VerticalOnly;
			_homeCanvas = new Canvas();
			_homeCanvas.Margin = new Thickness(0.0, 0.0, 0.0, 0.0);
			_homeCanvas.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_homeCanvas.VerticalAlignment = VerticalAlignment.Top;
			scrollViewer.Content = _homeCanvas;
			_homeSmooth = SmoothScroll.Attach(scrollViewer);
			Grid.SetRow(scrollViewer, 1);
			_homePage.Children.Add(scrollViewer);
			try
			{
				FrameworkElement frameworkElement = BuildStrip();
				frameworkElement.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				frameworkElement.Margin = new Thickness(12.0, 3.0, 0.0, 3.0);
				frameworkElement.IsHitTestVisible = false;
				Grid.SetRow(frameworkElement, 2);
				_homePage.Children.Add(frameworkElement);
			}
			catch (Exception ex)
			{
				Program.Log("STRIP F fail " + ex.Message);
			}
			_homePage.RenderTransform = new TranslateTransform(0.0, 0.0);
			grid2.Children.Add(_homePage);
			_folderPage = new Grid();
			_folderPage.Opacity = 0.0;
			_folderPage.Visibility = Visibility.Collapsed;
			_folderPage.RenderTransform = new TranslateTransform(26.0, 0.0);
			ScrollViewer scrollViewer2 = new ScrollViewer();
			scrollViewer2.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
			scrollViewer2.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
			StackPanel stackPanel = new StackPanel();
			stackPanel.Margin = new Thickness(20.0, 12.0, 12.0, 20.0);
			Border back = new Border();
			back.CornerRadius = new CornerRadius(9.0);
			back.Padding = new Thickness(8.0, 4.0, 14.0, 4.0);
			back.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			back.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			back.MouseLeftButtonUp += delegate
			{
				CloseFolder();
			};
			back.MouseEnter += delegate
			{
				back.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			back.MouseLeave += delegate
			{
				back.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			back.Cursor = System.Windows.Input.Cursors.Hand;
			TextBlock textBlock = new TextBlock();
			textBlock.Text = "‹  返回";
			textBlock.FontFamily = _ui;
			textBlock.FontSize = 11.5;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			back.Child = textBlock;
			stackPanel.Children.Add(back);
			_folderTitle = new TextBlock();
			_folderTitle.FontFamily = _ui;
			_folderTitle.FontSize = 19.0;
			_folderTitle.FontWeight = FontWeights.SemiBold;
			_folderTitle.Foreground = System.Windows.Media.Brushes.White;
			TextShadow(_folderTitle);
			_folderTitle.Margin = new Thickness(6.0, 12.0, 0.0, 2.0);
			stackPanel.Children.Add(_folderTitle);
			_folderWrap = new WrapPanel();
			_folderWrap.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
			stackPanel.Children.Add(_folderWrap);
			scrollViewer2.Content = stackPanel;
			SmoothScroll.Attach(scrollViewer2);
			_folderPage.Children.Add(scrollViewer2);
			grid2.Children.Add(_folderPage);
			TextBlock textBlock2 = new TextBlock();
			textBlock2.Text = "右键设置    ·    " + HotkeyWindow.Describe(_cfg.HotMod, _cfg.HotVk) + " 呼出";
			textBlock2.FontFamily = _ui;
			textBlock2.FontSize = 10.0;
			textBlock2.Foreground = new SolidColorBrush(Theme.TextMuted);
			textBlock2.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			textBlock2.Margin = new Thickness(0.0, 6.0, 0.0, 10.0);
			Grid.SetRow(textBlock2, 3);
			grid.Children.Add(textBlock2);
			_footerHint = textBlock2;
			_refract = new Grid();
			_refract.IsHitTestVisible = false;
			try
			{
				_spec = new SpectrumPanel(_panelW - 24.0, _specH);
				_spec.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				_spec.VerticalAlignment = VerticalAlignment.Bottom;
				_spec.Margin = new Thickness(12.0, 0.0, 0.0, 62.0);
				_spec.Visibility = Visibility.Collapsed;
				_overlay.Children.Add(_spec);
			}
			catch (Exception ex2)
			{
				Program.Log("spec embed fail " + ex2.Message);
			}
			Grid grid3 = new Grid();
			grid3.IsHitTestVisible = false;
			System.Windows.Shapes.Rectangle rectangle4 = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.8, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(8, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.28));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(16, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.78));
			rectangle4.Fill = linearGradientBrush;
			rectangle4.IsHitTestVisible = false;
			grid3.Children.Add(rectangle4);
			System.Windows.Shapes.Rectangle rectangle5 = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush2 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush2.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush2.EndPoint = new System.Windows.Point(0.0, 1.0);
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(22, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			rectangle5.Fill = linearGradientBrush2;
			rectangle5.IsHitTestVisible = false;
			grid3.Children.Add(rectangle5);
			_overlay.Children.Add(grid3);
			Border border3 = new Border();
			border3.CornerRadius = new CornerRadius(16.0);
			border3.BorderThickness = new Thickness(1.5);
			System.Windows.Media.LinearGradientBrush linearGradientBrush3 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush3.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush3.EndPoint = new System.Windows.Point(1.0, 1.0);
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.25));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(16, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(40, 210, 230, byte.MaxValue), 0.82));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(96, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			border3.BorderBrush = linearGradientBrush3;
			border3.IsHitTestVisible = false;
			_overlay.Children.Add(border3);
			_overlay.Children.Add(_refract);
			_overlay.Children.Add(grid);
			System.Windows.Shapes.Rectangle rectangle6 = new System.Windows.Shapes.Rectangle();
			RadialGradientBrush radialGradientBrush = new RadialGradientBrush();
			radialGradientBrush.Center = new System.Windows.Point(0.5, 0.5);
			radialGradientBrush.GradientOrigin = new System.Windows.Point(0.5, 0.5);
			radialGradientBrush.RadiusX = 0.72;
			radialGradientBrush.RadiusY = 0.72;
			radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 0, 0, 0), 0.0));
			radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, 0, 0, 0), 0.52));
			radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(120, 0, 0, 0), 0.78));
			radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 0, 0, 0), 1.0));
			rectangle6.Fill = radialGradientBrush;
			rectangle6.IsHitTestVisible = false;
			System.Windows.Controls.Panel.SetZIndex(rectangle6, -50);
			_vignette = rectangle6;
			_overlay.Children.Add(rectangle6);
			try
			{
				FrameworkElement element3 = (_ornate = OrnateFrame.Create(_panelW, _panelH, 10.0, Theme.Accent, 0.92));
				_overlay.Children.Add(element3);
			}
			catch
			{
			}
			_envelope = BuildEnvelopeHandle();
			_envelope.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_envelope.VerticalAlignment = VerticalAlignment.Center;
			_envelope.Margin = new Thickness(_panelW - 8.0, 0.0, 0.0, 0.0);
			_panelHost.Children.Add(_envelope);
			BuildTagRail();
			_glass.MouseEnter += delegate
			{
				_closeTimer.Stop();
			};
			_glass.MouseLeave += delegate
			{
				StartCloseTimer();
			};
			_glass.MouseRightButtonUp += delegate
			{
				OpenMenuInPanel();
			};
			_nub.MouseEnter += delegate
			{
				if (!_open)
				{
					Open();
				}
			};
			RebuildTiles();
			ApplyGlassStrength();
		}

		private void BuildTagRail()
		{
			_tagRail = new StackPanel();
			_tagRail.Orientation = System.Windows.Controls.Orientation.Vertical;
			_tagRail.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			_tagRail.VerticalAlignment = VerticalAlignment.Top;
			_tagRail.Margin = new Thickness(0.0, 96.0, 16.0, 0.0);
			_panelHost.Children.Add(_tagRail);
			RefreshTagRail();
		}

		private void RefreshTagRail()
		{
			if (_tagRail == null)
			{
				return;
			}
			_tagRail.Children.Clear();
			for (int i = 0; i < _cfg.Tags.Count; i++)
			{
				int idx = i;
				TagDef tagDef = _cfg.Tags[i];
				bool sel = _tagOpen == i;
				Grid root = new Grid();
				root.Width = 108.0;
				root.Height = 36.0;
				root.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
				root.Cursor = System.Windows.Input.Cursors.Hand;
				root.ToolTip = tagDef.Name + "（" + tagDef.Items.Count + " 个应用，右键重命名/删除）";
				System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
				path.Data = Geometry.Parse("M100,0 H6 A6,6 0 0 0 0,6 V30 A6,6 0 0 0 6,36 H100 A6,6 0 0 1 106,30 V26 L90,18 L106,10 V6 A6,6 0 0 1 100,0 Z");
				System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
				linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
				linearGradientBrush.EndPoint = new System.Windows.Point(0.25, 1.0);
				if (sel)
				{
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(252, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(236, 226, 232, 248), 0.55));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(216, 198, 206, 232), 1.0));
				}
				else
				{
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(210, 58, 60, 78), 0.0));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(188, 30, 32, 44), 0.55));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(206, 16, 18, 26), 1.0));
				}
				path.Fill = linearGradientBrush;
				path.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(sel ? 90u : 70u), byte.MaxValue, byte.MaxValue, byte.MaxValue));
				path.StrokeThickness = 1.0;
				DropShadowEffect dropShadowEffect = new DropShadowEffect();
				dropShadowEffect.Color = Colors.Black;
				dropShadowEffect.BlurRadius = 10.0;
				dropShadowEffect.ShadowDepth = 2.0;
				dropShadowEffect.Direction = 270.0;
				dropShadowEffect.Opacity = 0.45;
				path.Effect = dropShadowEffect;
				root.Children.Add(path);
				System.Windows.Shapes.Path path2 = new System.Windows.Shapes.Path();
				path2.Data = Geometry.Parse("M100,2 H8 A4,4 0 0 0 4,6");
				path2.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(sel ? 60u : 46u), byte.MaxValue, byte.MaxValue, byte.MaxValue));
				path2.StrokeThickness = 2.0;
				path2.StrokeStartLineCap = PenLineCap.Round;
				path2.StrokeEndLineCap = PenLineCap.Round;
				path2.IsHitTestVisible = false;
				root.Children.Add(path2);
				Border border = new Border();
				border.Width = 6.0;
				border.Height = 16.0;
				border.CornerRadius = new CornerRadius(3.0);
				border.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				border.VerticalAlignment = VerticalAlignment.Center;
				border.Margin = new Thickness(9.0, 0.0, 0.0, 0.0);
				System.Windows.Media.Color[] array = new System.Windows.Media.Color[5]
				{
					System.Windows.Media.Color.FromArgb(byte.MaxValue, byte.MaxValue, 138, 128),
					System.Windows.Media.Color.FromArgb(byte.MaxValue, 140, 200, byte.MaxValue),
					System.Windows.Media.Color.FromArgb(byte.MaxValue, 168, 236, 180),
					System.Windows.Media.Color.FromArgb(byte.MaxValue, 250, 220, 130),
					System.Windows.Media.Color.FromArgb(byte.MaxValue, 210, 170, byte.MaxValue)
				};
				border.Background = new SolidColorBrush(array[i % array.Length]);
				border.Opacity = (sel ? 0.95 : 0.75);
				border.IsHitTestVisible = false;
				root.Children.Add(border);
				TextBlock textBlock = new TextBlock();
				textBlock.Text = tagDef.Name;
				textBlock.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
				textBlock.FontSize = 12.0;
				textBlock.FontWeight = FontWeights.Medium;
				textBlock.Foreground = new SolidColorBrush(sel ? System.Windows.Media.Color.FromArgb(byte.MaxValue, 18, 18, 26) : System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				textBlock.TextAlignment = TextAlignment.Center;
				textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				textBlock.Margin = new Thickness(22.0, 0.0, 14.0, 0.0);
				textBlock.IsHitTestVisible = false;
				root.Children.Add(textBlock);
				root.Opacity = (sel ? 1.0 : 0.9);
				root.MouseEnter += delegate
				{
					root.Opacity = 1.0;
				};
				root.MouseLeave += delegate
				{
					root.Opacity = (sel ? 1.0 : 0.9);
				};
				root.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
				{
					e.Handled = true;
					ToggleTag(idx);
				};
				root.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e)
				{
					e.Handled = true;
					OpenTagMenu(idx, root);
				};
				_tagRail.Children.Add(root);
			}
		}

		private void OpenTagMenu(int idx, FrameworkElement target)
		{
			if (idx < 0 || idx >= _cfg.Tags.Count)
			{
				return;
			}
			System.Windows.Controls.ContextMenu obj = new System.Windows.Controls.ContextMenu
			{
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, 20, 20, 26)),
				Foreground = System.Windows.Media.Brushes.White
			};
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
			menuItem.Header = "重命名标签";
			menuItem.Click += delegate
			{
				string text = PromptWindow.Show(this, "重命名标签", _cfg.Tags[idx].Name);
				if (!string.IsNullOrWhiteSpace(text))
				{
					_cfg.Tags[idx].Name = text.Trim();
					ConfigStore.Save(_cfg);
					RefreshTagRail();
					if (_tagOpen == idx)
					{
						ShowTagPanel(idx);
					}
				}
			};
			obj.Items.Add(menuItem);
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
			menuItem2.Header = "删除标签";
			menuItem2.Click += delegate
			{
				if (_tagOpen == idx)
				{
					HideTagPanel();
				}
				_cfg.Tags.RemoveAt(idx);
				ConfigStore.Save(_cfg);
				_tagOpen = -1;
				RefreshTagRail();
			};
			obj.Items.Add(new Separator());
			obj.Items.Add(menuItem2);
			obj.PlacementTarget = target;
			obj.IsOpen = true;
		}

		private void ToggleTag(int index)
		{
			if (_tagOpen == index)
			{
				HideTagPanel();
				return;
			}
			_tagOpen = index;
			ShowTagPanel(index);
			RefreshTagRail();
		}

		private void HideTagPanel()
		{
			_tagOpen = -1;
			if (_tagPanel != null)
			{
				_tagPanel.Visibility = Visibility.Collapsed;
			}
			RefreshTagRail();
		}

		private void ShowTagPanel(int index)
		{
			if (index >= 0 && index < _cfg.Tags.Count)
			{
				TagDef tagDef = _cfg.Tags[index];
				if (_tagPanel == null)
				{
					_tagPanel = new Border();
					_tagPanel.CornerRadius = new CornerRadius(22.0);
					System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
					linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
					linearGradientBrush.EndPoint = new System.Windows.Point(0.4, 1.0);
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(236, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(214, 240, 242, 250), 0.6));
					linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(228, 246, 246, 252), 1.0));
					_tagPanel.Background = linearGradientBrush;
					_tagPanel.BorderThickness = new Thickness(1.0);
					_tagPanel.BorderBrush = new SolidColorBrush(ToArgb(46, 255, 255, 255));
					DropShadowEffect dropShadowEffect = new DropShadowEffect();
					dropShadowEffect.Color = Colors.Black;
					dropShadowEffect.BlurRadius = 30.0;
					dropShadowEffect.ShadowDepth = 0.0;
					dropShadowEffect.Opacity = 0.5;
					_tagPanel.Effect = dropShadowEffect;
					_tagPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
					_tagPanel.VerticalAlignment = VerticalAlignment.Top;
					_root.Children.Add(_tagPanel);
				}
				double num = _workArea.Width - 372.0 - 18.0 - _panelW - 44.0;
				if (num < 300.0)
				{
					num = 300.0;
				}
				_tagPanel.Width = num;
				_tagPanel.Height = _panelH * 2.0 / 3.0;
				_tagPanel.Margin = new Thickness(_panelW + 22.0, 26.0, 0.0, 0.0);
				double height = _panelH * 2.0 / 3.0;
				_tagPanel.Clip = new RectangleGeometry(new Rect(0.0, 0.0, num, height), 22.0, 22.0);
				_tagW = num - 40.0;
				Grid grid = new Grid();
				grid.Margin = new Thickness(16.0, 14.0, 16.0, 16.0);
				grid.RowDefinitions.Add(new RowDefinition
				{
					Height = GridLength.Auto
				});
				grid.RowDefinitions.Add(new RowDefinition
				{
					Height = new GridLength(1.0, GridUnitType.Star)
				});
				System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
				RadialGradientBrush radialGradientBrush = new RadialGradientBrush();
				radialGradientBrush.Center = new System.Windows.Point(0.42, 0.35);
				radialGradientBrush.GradientOrigin = new System.Windows.Point(0.42, 0.35);
				radialGradientBrush.RadiusX = 0.85;
				radialGradientBrush.RadiusY = 0.85;
				radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
				radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
				radialGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
				rectangle.Fill = radialGradientBrush;
				rectangle.IsHitTestVisible = false;
				rectangle.RadiusX = 22.0;
				rectangle.RadiusY = 22.0;
				grid.Children.Insert(0, rectangle);
				System.Windows.Shapes.Rectangle rectangle2 = new System.Windows.Shapes.Rectangle();
				System.Windows.Media.LinearGradientBrush linearGradientBrush2 = new System.Windows.Media.LinearGradientBrush();
				linearGradientBrush2.StartPoint = new System.Windows.Point(0.0, 0.0);
				linearGradientBrush2.EndPoint = new System.Windows.Point(0.8, 1.0);
				linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
				linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(10, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.3));
				linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
				linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(18, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.82));
				linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(4, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
				rectangle2.Fill = linearGradientBrush2;
				rectangle2.IsHitTestVisible = false;
				rectangle2.Margin = new Thickness(-16.0, -14.0, -16.0, -16.0);
				rectangle2.RadiusX = 22.0;
				rectangle2.RadiusY = 22.0;
				grid.Children.Insert(0, rectangle2);
				TextBlock textBlock = new TextBlock();
				textBlock.Text = tagDef.Name + "   ·   " + tagDef.Items.Count;
				textBlock.FontFamily = _ui;
				textBlock.FontSize = 14.0;
				textBlock.FontWeight = FontWeights.SemiBold;
				textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, 28, 28, 40));
				textBlock.Margin = new Thickness(4.0, 0.0, 0.0, 12.0);
				Grid.SetRow(textBlock, 0);
				grid.Children.Add(textBlock);
				ScrollViewer scrollViewer = new ScrollViewer();
				scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
				scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
				_tagCanvas = new Canvas();
				_tagCanvas.Width = _tagW;
				_tagCanvas.Height = 460.0;
				_tagCanvas.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				_tagCanvas.VerticalAlignment = VerticalAlignment.Top;
				scrollViewer.Content = _tagCanvas;
				SmoothScroll.Attach(scrollViewer);
				_tagScroll = scrollViewer;
				Grid.SetRow(scrollViewer, 1);
				grid.Children.Add(scrollViewer);
				_tagPanel.Child = grid;
				_tagPanel.Visibility = Visibility.Visible;
				RebuildTagTiles(index);
			}
		}

		private void RebuildTagTiles(int tagIndex)
		{
			if (_tagCanvas == null)
			{
				return;
			}
			_tagCanvas.Children.Clear();
			if (tagIndex < 0 || tagIndex >= _cfg.Tags.Count)
			{
				return;
			}
			_tagIndexNow = tagIndex;
			TagDef tagDef = _cfg.Tags[tagIndex];
			bool flag = _tagFolder >= 0 && _tagFolder < tagDef.Folders.Count;
			List<ItemCfg> list = (flag ? tagDef.Folders[_tagFolder].Items : tagDef.Items);
			double num = 78.0;
			int cols = Math.Max(1, (int)(_tagW / num));
			HashSet<string> used = new HashSet<string>();
			double num2 = 0.0;
			if (flag)
			{
				FrameworkElement element = BuildBackTile(tagIndex);
				Canvas.SetLeft(element, 6.0);
				Canvas.SetTop(element, 4.0);
				_tagCanvas.Children.Add(element);
				Mark(used, 1, 0, 0);
			}
			List<string> list2 = new List<string>();
			foreach (FolderDef folder in _cfg.Folders)
			{
				foreach (ItemCfg item2 in folder.Items)
				{
					list2.Add(item2.Path);
				}
			}
			foreach (ItemCfg item3 in list)
			{
				if (!ConfigStore.Alive(item3.Path))
				{
					continue;
				}
				Item item = new Item();
				item.Name = System.IO.Path.GetFileNameWithoutExtension(item3.Path);
				item.Path = item3.Path;
				item.Size = item3.Size;
				item.X = item3.X;
				item.Y = item3.Y;
				item.Span = item3.Span;
				item.Cfg = item3;
				item.Icon = IconCache.Get(item3.Path);
				int num3 = ((item3.Span < 1) ? 1 : ((item3.Span > 3) ? 3 : item3.Span));
				int c;
				int r;
				if (item3.X < 0.0 || item3.Y < 0.0)
				{
					if (!FindSlot(used, cols, num3, out c, out r))
					{
						c = 0;
						r = 0;
					}
				}
				else
				{
					c = (int)Math.Round((item3.X - 6.0) / num);
					r = (int)Math.Round((item3.Y - 4.0) / num);
					if (c < 0)
					{
						c = 0;
					}
					if (r < 0)
					{
						r = 0;
					}
					if (!CanPlace(used, cols, num3, c, r) && !FindSlot(used, cols, num3, out c, out r))
					{
						c = 0;
						r = 0;
					}
				}
				Mark(used, num3, c, r);
				FrameworkElement element2 = BuildTagTile(item, tagIndex, num * (double)num3 - 10.0);
				Canvas.SetLeft(element2, 6.0 + (double)c * num);
				Canvas.SetTop(element2, 4.0 + (double)r * num);
				_tagCanvas.Children.Add(element2);
				if (4.0 + (double)r * num + (double)num3 * num > num2)
				{
					num2 = 4.0 + (double)r * num + (double)num3 * num;
				}
			}
			if (!flag)
			{
				for (int i = 0; i < tagDef.Folders.Count; i++)
				{
					if (!FindSlot(used, cols, 1, out var c2, out var r2))
					{
						break;
					}
					Mark(used, 1, c2, r2);
					FrameworkElement element3 = BuildTagFolderTile(tagDef, i, tagIndex, num - 10.0);
					Canvas.SetLeft(element3, 6.0 + (double)c2 * num);
					Canvas.SetTop(element3, 4.0 + (double)r2 * num);
					_tagCanvas.Children.Add(element3);
					if (4.0 + (double)r2 * num + num > num2)
					{
						num2 = 4.0 + (double)r2 * num + num;
					}
				}
			}
			_tagCanvas.Height = Math.Max(300.0, num2 + 20.0);
		}

		private FrameworkElement BuildBackTile(int tagIndex)
		{
			Border obj = new Border
			{
				Width = 68.0,
				Height = 68.0,
				CornerRadius = new CornerRadius(14.0),
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				Cursor = System.Windows.Input.Cursors.Hand,
				Child = new TextBlock
				{
					Text = "‹",
					FontSize = 26.0,
					Foreground = System.Windows.Media.Brushes.White,
					HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center
				},
				ToolTip = "返回"
			};
			int ti = tagIndex;
			obj.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
			{
				e.Handled = true;
				_tagFolder = -1;
				RebuildTagTiles(ti);
			};
			return obj;
		}

		private FrameworkElement BuildTagFolderTile(TagDef tg, int folderIndex, int tagIndex, double w)
		{
			TagFolder tagFolder = tg.Folders[folderIndex];
			Border b = new Border();
			b.Width = 68.0;
			b.Height = 68.0;
			b.CornerRadius = new CornerRadius(14.0);
			b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(52, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			b.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			b.BorderThickness = new Thickness(1.0);
			b.Cursor = System.Windows.Input.Cursors.Hand;
			b.ToolTip = tagFolder.Name + "（" + tagFolder.Items.Count + "）";
			Grid grid = new Grid();
			WrapPanel wrapPanel = new WrapPanel();
			wrapPanel.Width = 52.0;
			wrapPanel.Height = 52.0;
			wrapPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			wrapPanel.VerticalAlignment = VerticalAlignment.Center;
			for (int i = 0; i < 4; i++)
			{
				System.Windows.Controls.Image image = new System.Windows.Controls.Image();
				image.Width = 24.0;
				image.Height = 24.0;
				if (i < tagFolder.Items.Count)
				{
					image.Source = IconCache.Get(tagFolder.Items[i].Path);
				}
				RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
				wrapPanel.Children.Add(image);
			}
			grid.Children.Add(wrapPanel);
			b.Child = grid;
			int fi = folderIndex;
			int ti2 = tagIndex;
			b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e)
			{
				e.Handled = true;
				_tagFolder = fi;
				RebuildTagTiles(ti2);
			};
			b.MouseRightButtonUp += delegate(object o, MouseButtonEventArgs e)
			{
				e.Handled = true;
				System.Windows.Controls.ContextMenu obj = new System.Windows.Controls.ContextMenu
				{
					Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, 20, 20, 26)),
					Foreground = System.Windows.Media.Brushes.White
				};
				System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
				menuItem.Header = "解散文件夹";
				menuItem.Click += delegate
				{
					foreach (ItemCfg item in _cfg.Tags[ti2].Folders[fi].Items)
					{
						_cfg.Tags[ti2].Items.Add(item);
					}
					_cfg.Tags[ti2].Folders.RemoveAt(fi);
					ConfigStore.Save(_cfg);
					_tagFolder = -1;
					RebuildTagTiles(ti2);
				};
				obj.Items.Add(menuItem);
				obj.PlacementTarget = b;
				obj.IsOpen = true;
			};
			return b;
		}

		private FrameworkElement BuildTagTile(Item it, int tagIndex, double w)
		{
			StackPanel sp = new StackPanel();
			sp.Width = w;
			sp.Background = System.Windows.Media.Brushes.Transparent;
			System.Windows.Controls.Image image = new System.Windows.Controls.Image();
			image.Source = it.Icon;
			double num2 = (image.Width = Math.Min(CellW - 14.0, w - 12.0) * ((it.Span >= 2) ? 1.0 : 1.0));
			double height = num2;
			image.Height = height;
			image.Stretch = Stretch.Uniform;
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			image.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			sp.Children.Add(image);
			TextBlock textBlock = new TextBlock();
			textBlock.Text = it.Name;
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
			textBlock.FontSize = 10.0;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
			textBlock.TextAlignment = TextAlignment.Center;
			textBlock.Margin = new Thickness(2.0, 4.0, 2.0, 0.0);
			sp.Children.Add(textBlock);
			sp.ToolTip = it.Path;
			sp.Tag = it;
			Item captured = it;
			int tindex = tagIndex;
			sp.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
			{
				e.GetPosition(this);
				if (e.ClickCount == 2)
				{
					e.Handled = true;
					Launch(captured.Path);
				}
				else
				{
					_tagDragItem = captured;
					_tagDragTile = sp;
					_tagDragFromX = Canvas.GetLeft(sp);
					_tagDragFromY = Canvas.GetTop(sp);
					_tagDragOffset = e.GetPosition(sp);
					_tagDragStartX = e.GetPosition(this).X;
					_tagDragStartY = e.GetPosition(this).Y;
					_tagDragging = false;
					sp.CaptureMouse();
					e.Handled = true;
				}
			};
			sp.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
			{
				if (_tagDragTile == sp && e.LeftButton == MouseButtonState.Pressed)
				{
					System.Windows.Point position2 = e.GetPosition(this);
					if (!_tagDragging && (Math.Abs(position2.X - _tagDragStartX) > 6.0 || Math.Abs(position2.Y - _tagDragStartY) > 6.0))
					{
						_tagDragging = true;
						sp.Opacity = 0.5;
					}
				}
			};
			sp.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				sp.ReleaseMouseCapture();
				sp.Opacity = 1.0;
				if (_tagDragging && _tagCanvas != null)
				{
					_tagDragging = false;
					System.Windows.Point position = e.GetPosition(_tagCanvas);
					double num3 = 78.0;
					int num4 = (int)Math.Round((position.X - _tagDragOffset.X - 6.0) / num3);
					int num5 = (int)Math.Round((position.Y - _tagDragOffset.Y - 4.0) / num3);
					if (num4 < 0)
					{
						num4 = 0;
					}
					if (num5 < 0)
					{
						num5 = 0;
					}
					if (captured.Span >= 1 && captured.Span <= 3)
					{
						_ = captured.Span;
					}
					Canvas.SetLeft(sp, 6.0 + (double)num4 * num3);
					Canvas.SetTop(sp, 4.0 + (double)num5 * num3);
					if (captured.Cfg != null)
					{
						captured.Cfg.X = 6.0 + (double)num4 * num3;
						captured.Cfg.Y = 4.0 + (double)num5 * num3;
					}
					ConfigStore.Save(_cfg);
				}
				_tagDragItem = null;
				_tagDragTile = null;
				e.Handled = true;
			};
			sp.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu
				{
					Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, 20, 20, 26)),
					Foreground = System.Windows.Media.Brushes.White
				};
				for (int i = 1; i <= 3; i++)
				{
					int sv = i;
					System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
					menuItem.Header = "占位 " + i + " × " + i;
					menuItem.IsChecked = ((captured.Span < 1) ? 1 : Math.Min(3, captured.Span)) == i;
					menuItem.Click += delegate
					{
						if (captured.Cfg != null)
						{
							captured.Cfg.Span = sv;
							captured.Cfg.X = -1.0;
							captured.Cfg.Y = -1.0;
						}
						ConfigStore.Save(_cfg);
						RebuildTagTiles(tindex);
					};
					contextMenu.Items.Add(menuItem);
				}
				System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem
				{
					Header = "移入文件夹"
				};
				TagDef tagDef = _cfg.Tags[tagIndex];
				for (int j = 0; j < tagDef.Folders.Count; j++)
				{
					int fIdx = j;
					System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
					menuItem3.Header = tagDef.Folders[j].Name;
					menuItem3.Click += delegate
					{
						if (captured.Cfg != null)
						{
							_cfg.Tags[tagIndex].Items.Remove(captured.Cfg);
							_cfg.Tags[tagIndex].Folders[fIdx].Items.Add(captured.Cfg);
							ConfigStore.Save(_cfg);
							RebuildTagTiles(tagIndex);
						}
					};
					menuItem2.Items.Add(menuItem3);
				}
				if (menuItem2.Items.Count > 0)
				{
					contextMenu.Items.Add(menuItem2);
				}
				System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem();
				menuItem4.Header = "从标签移除";
				menuItem4.Click += delegate
				{
					if (tindex >= 0 && tindex < _cfg.Tags.Count)
					{
						_cfg.Tags[tindex].Items.Remove(captured.Cfg);
					}
					ConfigStore.Save(_cfg);
					RebuildTagTiles(tindex);
				};
				contextMenu.Items.Add(new Separator());
				contextMenu.Items.Add(menuItem4);
				contextMenu.PlacementTarget = sp;
				contextMenu.IsOpen = true;
			};
			return sp;
		}

		private void RebuildEnvelope()
		{
			try
			{
				if (_envelope != null)
				{
					_panelHost.Children.Remove(_envelope);
					_envelope = null;
				}
				_envelope = BuildEnvelopeHandle();
				_envelope.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				_envelope.VerticalAlignment = VerticalAlignment.Center;
				_envelope.Margin = new Thickness(_panelW - 8.0, 0.0, 0.0, 0.0);
				_panelHost.Children.Add(_envelope);
			}
			catch (Exception ex)
			{
				Program.Log("envelope rebuild failed: " + ex.Message);
			}
		}

		private Grid BuildEnvelopeHandle()
		{
			Grid obj = new Grid
			{
				Width = 46.0,
				Height = 368.0,
				Cursor = System.Windows.Input.Cursors.Hand,
				ToolTip = "收起侧边栏"
			};
			Border border = new Border
			{
				CornerRadius = new CornerRadius(23.0)
			};
			System.Windows.Media.LinearGradientBrush bg = new System.Windows.Media.LinearGradientBrush();
			bg.StartPoint = new System.Windows.Point(0.0, 0.0);
			if (_cfg.RetractDark)
			{
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(150, 12, 14, 22), 0.0));
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(196, 20, 22, 34), 0.55));
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(160, 14, 16, 26), 1.0));
				border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(175, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			}
			else
			{
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(72, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(132, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
				bg.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(84, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
				border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(105, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			}
			border.Background = bg;
			border.BorderThickness = new Thickness(1.0);
			obj.Children.Add(border);
			TextBlock element = new TextBlock
			{
				Text = "\ue76b",
				FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
				FontSize = 15.0,
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
				IsHitTestVisible = false
			};
			obj.Children.Add(element);
			obj.MouseEnter += delegate
			{
				bg.GradientStops[0].Color = System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				bg.GradientStops[1].Color = System.Windows.Media.Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				bg.GradientStops[2].Color = System.Windows.Media.Color.FromArgb(64, byte.MaxValue, byte.MaxValue, byte.MaxValue);
			};
			obj.MouseLeave += delegate
			{
				bg.GradientStops[0].Color = System.Windows.Media.Color.FromArgb(80, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				bg.GradientStops[1].Color = System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue);
				bg.GradientStops[2].Color = System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue);
			};
			obj.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				CloseDrawer();
			};
			return obj;
		}

		private Border BuildNub()
		{
			return new Border
			{
				Width = 4.0,
				Height = 96.0,
				CornerRadius = new CornerRadius(2.0),
				Background = new System.Windows.Media.LinearGradientBrush
				{
					StartPoint = new System.Windows.Point(0.0, 0.0),
					EndPoint = new System.Windows.Point(0.0, 1.0),
					GradientStops = 
					{
						Stop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0),
						Stop(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.28),
						Stop(System.Windows.Media.Color.FromArgb(175, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5),
						Stop(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.72),
						Stop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0)
					}
				},
				Effect = new DropShadowEffect
				{
					Color = Colors.White,
					BlurRadius = 14.0,
					ShadowDepth = 0.0,
					Opacity = 0.55
				},
				ToolTip = "移到屏幕左边缘 / 点击打开   (Ctrl+Alt+D)"
			};
		}

		private Grid BuildHeader()
		{
			Grid obj = new Grid
			{
				Margin = new Thickness(58.0 * _uiScale, 52.0 * _uiScale, 40.0, 14.0 * _uiScale)
			};
			StackPanel stackPanel = new StackPanel();
			_clock = new TextBlock();
			_clock.FontFamily = _clockFont;
			_clock.FontSize = 46.0 * _uiScale;
			_clock.FontWeight = FontWeights.Bold;
			_clock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(byte.MaxValue, 16, 16, 16));
			_clock.Text = "--:--";
			TextShadow(_clock);
			TextShadow(_clock);
			stackPanel.Children.Add(_clock);
			_date = new TextBlock();
			_date.FontFamily = _ui;
			_date.FontSize = 12.5 * _uiScale;
			_date.FontWeight = FontWeights.Medium;
			_date.Margin = new Thickness(3.0, 0.0, 0.0, 0.0);
			_date.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, 56, 56, 56));
			TextShadow(_date);
			TextShadow(_date);
			stackPanel.Children.Add(_date);
			Border border3 = new Border();
			border3.CornerRadius = new CornerRadius(20.0);
			border3.Background = System.Windows.Media.Brushes.Transparent;
			border3.BorderBrush = System.Windows.Media.Brushes.Transparent;
			border3.BorderBrush = System.Windows.Media.Brushes.Transparent;
			border3.BorderThickness = new Thickness(0.0);
			border3.Padding = new Thickness(16.0, 10.0, 18.0, 11.0);
			border3.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			border3.Child = stackPanel;
			obj.Children.Add(border3);
			ApplyClockColor();
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 12.0, 0.0, 0.0)
			};
			_exitHint = new TextBlock();
			_exitHint.Text = "再点一次退出";
			_exitHint.FontFamily = _ui;
			_exitHint.FontSize = 11.5 * _uiScale;
			_exitHint.Foreground = new SolidColorBrush(Theme.TextSecondary);
			_exitHint.VerticalAlignment = VerticalAlignment.Center;
			_exitHint.Margin = new Thickness(6.0, 0.0, 8.0, 0.0);
			_exitHint.Opacity = 0.0;
			_exitHint.Visibility = Visibility.Visible;
			_exitHint.IsHitTestVisible = false;
			_pinBtn = MakeRoundButton("●");
			_pinBtn.ToolTip = "固定（不自动收回）";
			_pinBtn.MouseLeftButtonUp += delegate
			{
				_cfg.Pinned = !_cfg.Pinned;
				UpdatePinVisual();
				ConfigStore.Save(_cfg);
			};
			stackPanel2.Children.Add(_pinBtn);
			Border border2 = MakeRoundButton("\ue7e8", mdl2: true);
			border2.ToolTip = "退出 桌面之窗（设置请右键面板）";
			border2.Margin = new Thickness(8.0, 0.0, 0.0, 0.0);
			_exitBtn = border2;
			if (border2.Child is TextBlock textBlock)
			{
				textBlock.FontSize = 12.5;
			}
			border2.MouseEnter += delegate
			{
				if (_exitArmed)
				{
					border2.Background = new SolidColorBrush(Theme.A(120, System.Windows.Media.Color.FromRgb(232, 96, 104)));
				}
			};
			border2.MouseLeave += delegate
			{
				ApplyExitButtonLook();
			};
			border2.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				if (_exitArmed)
				{
					if (_exitTimer != null)
					{
						_exitTimer.Stop();
					}
					Program.Log("exit via header button");
					System.Windows.Application.Current.Shutdown();
				}
				else
				{
					_exitArmed = true;
					ApplyExitButtonLook();
					if (_exitTimer == null)
					{
						_exitTimer = new DispatcherTimer();
						_exitTimer.Interval = TimeSpan.FromSeconds(3.2);
						_exitTimer.Tick += delegate
						{
							_exitTimer.Stop();
							_exitArmed = false;
							ApplyExitButtonLook();
						};
					}
					_exitTimer.Stop();
					_exitTimer.Start();
				}
			};
			stackPanel2.Children.Add(border2);
			obj.Children.Add(stackPanel2);
			_exitHint.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			_exitHint.VerticalAlignment = VerticalAlignment.Top;
			_exitHint.Margin = new Thickness(0.0, 20.0 * _uiScale, 84.0, 0.0);
			obj.Children.Add(_exitHint);
			UpdatePinVisual();
			return obj;
		}

		private StackPanel BuildTempBlock(out TextBlock value, out TextBlock unit, out Viewbox viewbox)
		{
			StackPanel obj = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Bottom,
				Margin = new Thickness(10.0 * _uiScale, 0.0, 0.0, 7.0 * _uiScale),
				IsHitTestVisible = false
			};
			viewbox = new Viewbox();
			viewbox.Width = 10.0 * _uiScale;
			viewbox.Height = 19.0 * _uiScale;
			viewbox.Margin = new Thickness(0.0, 0.0, 4.0 * _uiScale, 3.0 * _uiScale);
			viewbox.VerticalAlignment = VerticalAlignment.Bottom;
			Canvas canvas = new Canvas
			{
				Width = 16.0,
				Height = 28.0
			};
			System.Windows.Shapes.Path element = new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M6.4,4.6 L6.4,18.2 M9.6,4.6 L9.6,18.2 M6.4,4.6 A1.6,1.6 0 0 1 9.6,4.6"),
				StrokeThickness = 1.7,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				Stroke = new SolidColorBrush(Theme.Accent)
			};
			canvas.Children.Add(element);
			Ellipse element2 = new Ellipse
			{
				Width = 10.5,
				Height = 10.5,
				StrokeThickness = 2.2,
				Stroke = new SolidColorBrush(Theme.Accent),
				Fill = new SolidColorBrush(Theme.A(80, Theme.Accent))
			};
			Canvas.SetLeft(element2, 2.75);
			Canvas.SetTop(element2, 16.0);
			canvas.Children.Add(element2);
			System.Windows.Shapes.Rectangle element3 = new System.Windows.Shapes.Rectangle
			{
				Width = 1.6,
				Height = 8.0,
				Fill = new SolidColorBrush(Theme.A(80, Theme.Accent))
			};
			Canvas.SetLeft(element3, 7.2);
			Canvas.SetTop(element3, 10.0);
			canvas.Children.Add(element3);
			viewbox.Child = canvas;
			obj.Children.Add(viewbox);
			value = new TextBlock();
			value.FontFamily = _clockFont;
			value.FontSize = 19.0 * _uiScale;
			value.FontWeight = FontWeights.Bold;
			value.Foreground = new SolidColorBrush(Theme.TextPrimary);
			value.VerticalAlignment = VerticalAlignment.Bottom;
			TextShadow(value);
			obj.Children.Add(value);
			unit = new TextBlock();
			unit.Text = "°C";
			unit.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
			unit.FontSize = 10.0 * _uiScale;
			unit.FontWeight = FontWeights.SemiBold;
			unit.Foreground = new SolidColorBrush(Theme.TextSecondary);
			unit.VerticalAlignment = VerticalAlignment.Bottom;
			unit.Margin = new Thickness(2.0 * _uiScale, 0.0, 0.0, 3.0 * _uiScale);
			obj.Children.Add(unit);
			return obj;
		}

		private void UpdateCpuTempUi()
		{
			ApplyTemp(_tempBlock, _tempValue, _viewbox, _cfg.ShowCpuTemp, CpuTemp.Value);
			ApplyTemp(_gpuTempBlock, _gpuTempValue, _gpuTempViewbox, _cfg.ShowGpuTemp, GpuTemp.Value);
		}

		private static void ApplyTemp(StackPanel block, TextBlock value, Viewbox viewbox, bool show, double temp)
		{
			if (block == null || value == null)
			{
				return;
			}
			if (!show || temp <= 0.0)
			{
				block.Visibility = Visibility.Collapsed;
				return;
			}
			block.Visibility = Visibility.Visible;
			value.Text = ((int)Math.Round(temp)).ToString();
			System.Windows.Media.Color color = ((temp >= 82.0) ? System.Windows.Media.Color.FromRgb(byte.MaxValue, 92, 92) : ((!(temp >= 68.0)) ? Theme.TextPrimary : System.Windows.Media.Color.FromRgb(byte.MaxValue, 176, 84)));
			value.Foreground = new SolidColorBrush(color);
			if (viewbox == null || !(viewbox.Child is Canvas canvas))
			{
				return;
			}
			System.Windows.Media.Color color2 = ((temp >= 68.0) ? color : Theme.Accent);
			foreach (UIElement child in canvas.Children)
			{
				if (child is System.Windows.Shapes.Path path)
				{
					path.Stroke = new SolidColorBrush(color2);
				}
				else if (child is Ellipse ellipse)
				{
					ellipse.Stroke = new SolidColorBrush(color2);
					ellipse.Fill = new SolidColorBrush(Theme.A(90, color2));
				}
			}
		}

		private void UpdatePinVisual()
		{
			if (_pinBtn != null)
			{
				_pinBtn.Background = new SolidColorBrush(_cfg.Pinned ? System.Windows.Media.Color.FromArgb(72, byte.MaxValue, byte.MaxValue, byte.MaxValue) : System.Windows.Media.Color.FromArgb(26, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				if (_pinBtn.Child is TextBlock textBlock)
				{
					textBlock.Opacity = (_cfg.Pinned ? 1.0 : 0.5);
				}
			}
		}

		private void ApplyExitButtonLook()
		{
			if (_exitHint != null)
			{
				_exitHint.Opacity = (_exitArmed ? 1.0 : 0.0);
			}
			if (_exitBtn != null)
			{
				if (_exitArmed)
				{
					System.Windows.Media.Color c = System.Windows.Media.Color.FromRgb(232, 96, 104);
					_exitBtn.Background = new SolidColorBrush(Theme.A(96, c));
					_exitBtn.BorderBrush = new SolidColorBrush(Theme.A(190, c));
					_exitBtn.BorderThickness = new Thickness(1.0);
				}
				else
				{
					_exitBtn.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(26, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					_exitBtn.BorderThickness = new Thickness(0.0);
				}
			}
		}

		private Border MakeRoundButton(string glyph, bool mdl2 = false)
		{
			Border b = new Border();
			b.Width = 30.0;
			b.Height = 30.0;
			b.CornerRadius = new CornerRadius(15.0);
			b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(26, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			b.Cursor = System.Windows.Input.Cursors.Hand;
			TextBlock textBlock = new TextBlock();
			textBlock.Text = glyph;
			textBlock.FontSize = (mdl2 ? 10 : 11);
			textBlock.FontFamily = (mdl2 ? new System.Windows.Media.FontFamily("Segoe MDL2 Assets") : _ui);
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			b.Child = textBlock;
			b.MouseEnter += delegate
			{
				b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(56, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			b.MouseLeave += delegate
			{
				UpdatePinVisual();
			};
			return b;
		}

		private static void TextShadow(TextBlock t)
		{
			DropShadowEffect dropShadowEffect = new DropShadowEffect();
			dropShadowEffect.Color = System.Windows.Media.Color.FromRgb(8, 8, 12);
			dropShadowEffect.BlurRadius = 1.1;
			dropShadowEffect.ShadowDepth = 0.0;
			dropShadowEffect.Opacity = 1.0;
			t.Effect = dropShadowEffect;
		}

		private int BlurRadius()
		{
			int[] obj = new int[5] { 0, 2, 6, 12, 22 };
			int num = _cfg.BlurLevel;
			if (num < 0)
			{
				num = 0;
			}
			if (num > 4)
			{
				num = 4;
			}
			return obj[num];
		}

		private System.Windows.Media.Brush VeilBrush()
		{
			int num = VeilAlpha();
			int a = Math.Min(255, num + 96);
			return new System.Windows.Media.LinearGradientBrush
			{
				StartPoint = new System.Windows.Point(0.0, 0.0),
				EndPoint = new System.Windows.Point(0.0, 1.0),
				GradientStops = 
				{
					new GradientStop(ToArgb(a, 8, 8, 14), 0.0),
					new GradientStop(ToArgb(num + 30, 8, 8, 14), 0.22),
					new GradientStop(ToArgb(num, 8, 8, 14), 0.5),
					new GradientStop(ToArgb(num + 30, 8, 8, 14), 0.78),
					new GradientStop(ToArgb(a, 8, 8, 14), 1.0)
				}
			};
		}

		private static System.Windows.Media.Brush TopShadeBrush()
		{
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.0, 1.0);
			int num = (Theme.Dark ? 120 : 96);
			linearGradientBrush.GradientStops.Add(Stop(System.Windows.Media.Color.FromArgb((byte)num, 0, 0, 0), 0.0));
			linearGradientBrush.GradientStops.Add(Stop(System.Windows.Media.Color.FromArgb((byte)(num / 3), 0, 0, 0), 0.18));
			linearGradientBrush.GradientStops.Add(Stop(System.Windows.Media.Color.FromArgb(0, 0, 0, 0), 0.38));
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Brush BottomShadeBrush()
		{
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.0, 1.0);
			int num = (Theme.Dark ? 90 : 52);
			linearGradientBrush.GradientStops.Add(Stop(System.Windows.Media.Color.FromArgb(0, 0, 0, 0), 0.6));
			linearGradientBrush.GradientStops.Add(Stop(System.Windows.Media.Color.FromArgb((byte)num, 0, 0, 0), 1.0));
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Brush DividerBrush()
		{
			int num = (Theme.Dark ? 42 : 54);
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush(new GradientStopCollection
			{
				Stop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0),
				Stop(System.Windows.Media.Color.FromArgb((byte)num, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5),
				Stop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0)
			}, new System.Windows.Point(0.0, 0.0), new System.Windows.Point(1.0, 0.0));
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Brush FixedBackdrop()
		{
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			if (Theme.Dark)
			{
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(176, 10, 10, 16), 0.0));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(188, 14, 14, 22), 0.5));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(170, 8, 8, 14), 1.0));
			}
			else
			{
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(18, 18, 18, 26), 0.0));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(22, 24, 24, 34), 0.5));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(16, 16, 16, 24), 1.0));
			}
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Brush OpaqueBackdrop()
		{
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.22, 1.0);
			if (Theme.Dark)
			{
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 30, 30, 39), 0.0));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 24, 24, 32), 0.52));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 18, 18, 25), 1.0));
			}
			else
			{
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 251, 251, 253), 0.0));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 243, 243, 248), 0.52));
				linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(byte.MaxValue, 234, 234, 241), 1.0));
			}
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private void ApplyGlassMode(bool opaque)
		{
			_glassOpaque = opaque;
			if (_glass != null)
			{
				_glass.Background = (opaque ? OpaqueBackdrop() : FixedBackdrop());
			}
			if (_vignette != null)
			{
				_vignette.Opacity = ((!opaque) ? (Theme.Dark ? 0.55 : 1.0) : (Theme.Dark ? 0.75 : 0.45));
			}
		}

		private void InitTheme()
		{
			Theme.Dark = _cfg.ThemeMode == 1;
			Theme.Accent = System.Windows.Media.Color.FromArgb(byte.MaxValue, (byte)((uint)(_cfg.AccentColor >> 16) & 0xFFu), (byte)((uint)(_cfg.AccentColor >> 8) & 0xFFu), (byte)((uint)_cfg.AccentColor & 0xFFu));
		}

		private void ApplyTheme(bool rebuild)
		{
			InitTheme();
			Motion.Enabled = _cfg.AnimMode != 0;
			ApplyNumberFont();
			UpdateCpuTempUi();
			if (_glass != null)
			{
				_glass.BorderBrush = RimBrush();
			}
			if (_topShade != null)
			{
				_topShade.Fill = TopShadeBrush();
			}
			if (_bottomShade != null)
			{
				_bottomShade.Fill = BottomShadeBrush();
			}
			if (_dividerLine != null)
			{
				_dividerLine.Fill = DividerBrush();
			}
			ApplyClockColor();
			ApplyWidgetTheme();
			if (_spec != null)
			{
				_spec.RefreshAccent();
			}
			if (_footerHint != null)
			{
				_footerHint.Foreground = new SolidColorBrush(Theme.TextMuted);
			}
			ApplyGlassMode(_glassOpaque);
			if (rebuild)
			{
				RebuildOrnate();
				RebuildEnvelope();
				FillStrip(_stripCanvas);
				RefreshTagRail();
				RebuildTiles();
			}
		}

		private void ApplyNumberFont()
		{
			string text = (string.IsNullOrEmpty(_cfg.NumberFont) ? "Candara" : _cfg.NumberFont);
			_clockFont = new System.Windows.Media.FontFamily(text + ", Microsoft YaHei UI");
			if (_clock != null)
			{
				_clock.FontFamily = _clockFont;
			}
			TextBlock[] array = new TextBlock[5] { _cpuPct, _gpuPct, _memPct, _tempValue, _gpuTempValue };
			foreach (TextBlock textBlock in array)
			{
				if (textBlock != null)
				{
					textBlock.FontFamily = _clockFont;
				}
			}
		}

		private void PickNumberFont()
		{
			try
			{
				using FontDialog fontDialog = new FontDialog();
				fontDialog.ShowEffects = false;
				fontDialog.ShowColor = false;
				fontDialog.AllowScriptChange = false;
				fontDialog.Font = new Font(string.IsNullOrEmpty(_cfg.NumberFont) ? "Candara" : _cfg.NumberFont, 12f);
				if (fontDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
				{
					_cfg.NumberFont = fontDialog.Font.FontFamily.Name;
					ConfigStore.Save(_cfg);
					ApplyNumberFont();
					UpdateCpuTempUi();
				}
			}
			catch (Exception ex)
			{
				Program.Log("font picker failed: " + ex.Message);
			}
		}

		private void SetAnimMode(int mode)
		{
			_cfg.AnimMode = mode;
			Motion.Enabled = mode != 0;
			ConfigStore.Save(_cfg);
		}

		private void ApplyWidthRatio(double ratio)
		{
			double num = Math.Round(Math.Max(0.3, Math.Min(0.9, ratio)), 3);
			if (Math.Abs(_cfg.WidthRatio - num) < 0.005)
			{
				ClosePanelMenu();
				return;
			}
			_cfg.WidthRatio = num;
			ConfigStore.Save(_cfg);
			Program.Log("width ratio -> " + num);
			RestartApp();
		}

		private void AskCustomWidth()
		{
			InputBox inputBox = new InputBox("面板宽度（屏幕的百分比，30 - 90）", Math.Round(_cfg.WidthRatio * 100.0).ToString("0"));
			inputBox.Owner = this;
			if (inputBox.ShowDialog().GetValueOrDefault() && double.TryParse((inputBox.Value ?? "").Trim().Replace("%", ""), out var result))
			{
				ApplyWidthRatio(result / 100.0);
			}
		}

		private void RestartApp()
		{
			try
			{
				string fileName = Process.GetCurrentProcess().MainModule.FileName;
				string arguments = "/c ping -n 2 127.0.0.1 >nul & start \"\" \"" + fileName + "\" --open";
				Process.Start(new ProcessStartInfo("cmd.exe", arguments)
				{
					WorkingDirectory = System.IO.Path.GetDirectoryName(fileName),
					UseShellExecute = false,
					CreateNoWindow = true
				});
				Program.Log("restart scheduled");
			}
			catch (Exception ex)
			{
				Program.Log("restart failed: " + ex.Message);
			}
			System.Windows.Application.Current.Shutdown();
		}

		private void ApplyWidgetTheme()
		{
			if (_widgetCard != null)
			{
				_widgetCard.Background = new SolidColorBrush(Theme.WidgetBg);
				_widgetCard.BorderBrush = new SolidColorBrush(Theme.WidgetBorder);
			}
			foreach (TextBlock widgetTitle in _widgetTitles)
			{
				widgetTitle.Foreground = new SolidColorBrush(Theme.TextSecondary);
			}
			TextBlock[] array = new TextBlock[3] { _cpuPct, _gpuPct, _memPct };
			foreach (TextBlock textBlock in array)
			{
				if (textBlock != null)
				{
					textBlock.Foreground = new SolidColorBrush(Theme.TextPrimary);
				}
			}
			array = new TextBlock[3] { _cpuSub, _gpuSub, _memSub };
			foreach (TextBlock textBlock2 in array)
			{
				if (textBlock2 != null)
				{
					textBlock2.Foreground = new SolidColorBrush(Theme.TextSecondary);
				}
			}
			Grid[] array2 = new Grid[3] { _cpuBar, _gpuBar, _memBar };
			foreach (Grid grid in array2)
			{
				if (grid != null)
				{
					if (grid.Children.Count > 0 && grid.Children[0] is Border border)
					{
						border.Background = new SolidColorBrush(Theme.BarTrack);
					}
					if (grid.Tag is Grid grid2 && grid2.Children.Count > 0 && grid2.Children[0] is Border border2)
					{
						border2.Background = new SolidColorBrush(Theme.BarFill);
					}
				}
			}
		}

		private void RebuildOrnate()
		{
			try
			{
				if (_ornate != null)
				{
					_overlay.Children.Remove(_ornate);
					_ornate = null;
				}
				_ornate = OrnateFrame.Create(_panelW, _panelH, 10.0, Theme.Accent, 0.92);
				_overlay.Children.Add(_ornate);
			}
			catch
			{
			}
		}

		private void ProbeGlassMode(bool force)
		{
			if (_glass == null)
			{
				return;
			}
			bool flag;
			if (_cfg.GlassMode == 1)
			{
				flag = false;
			}
			else if (_cfg.GlassMode == 2)
			{
				flag = true;
			}
			else
			{
				DateTime now = DateTime.Now;
				IntPtr foregroundWindow = Native.GetForegroundWindow();
				if (!force && foregroundWindow == _lastForeground && (now - _modeProbeStamp).TotalSeconds < 4.0)
				{
					return;
				}
				_lastForeground = foregroundWindow;
				_modeProbeStamp = now;
				double[] array = Glass.Dpi(this);
				int left = (int)Math.Round(base.Left * array[0]);
				int top = (int)Math.Round(base.Top * array[1]);
				int right = (int)Math.Round((base.Left + _panelW) * array[0]);
				int bottom = (int)Math.Round((base.Top + _panelH) * array[1]);
				flag = !Native.DesktopOnlyBehind(new WindowInteropHelper(this).Handle, left, top, right, bottom, out var _);
			}
			if (flag != _glassOpaque)
			{
				Program.Log(flag ? "glass -> opaque" : "glass -> transparent");
				ApplyGlassMode(flag);
				UpdateSpectrumWanted();
				ApplySpectrum();
			}
		}

		private int VeilAlpha()
		{
			_ = _cfg.BlurLevel;
			_ = 0;
			return 14;
		}

		private void ApplyVeil()
		{
			if (_veil != null)
			{
				_veil.Fill = new SolidColorBrush(ToArgb(VeilAlpha(), 10, 10, 16));
			}
			ApplyGlassStrength();
		}

		private void UpdateRefraction(ImageSource src)
		{
			if (_refract != null)
			{
				_refract.Children.Clear();
				if (src != null)
				{
					double panelW = _panelW;
					double panelH = _panelH;
					AddRefractStrip(src, 0.0, 0.0, panelW, 28.0, new ScaleTransform(1.0, 1.45, 0.5, 0.0), 0.9);
					AddRefractStrip(src, 0.0, panelH - 28.0, panelW, 28.0, new ScaleTransform(1.0, 1.45, 0.5, 1.0), 0.9);
					AddRefractStrip(src, 0.0, 0.0, 28.0, panelH, new ScaleTransform(1.45, 1.0, 0.0, 0.5), 0.75);
					AddRefractStrip(src, panelW - 28.0, 0.0, 28.0, panelH, new ScaleTransform(1.45, 1.0, 1.0, 0.5), 0.75);
					Border border = new Border();
					border.CornerRadius = new CornerRadius(12.0);
					border.BorderThickness = new Thickness(1.0);
					border.Margin = new Thickness(25.0);
					border.BorderBrush = new SolidColorBrush(ToArgb(30, 255, 255, 255));
					border.IsHitTestVisible = false;
					_refract.Children.Add(border);
				}
			}
		}

		private void AddRefractStrip(ImageSource src, double x, double y, double w, double h, Transform rt, double opacity)
		{
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			ImageBrush imageBrush = new ImageBrush(src);
			imageBrush.Stretch = Stretch.Fill;
			imageBrush.RelativeTransform = rt;
			rectangle.Fill = imageBrush;
			rectangle.Width = w;
			rectangle.Height = h;
			rectangle.Opacity = opacity;
			rectangle.IsHitTestVisible = false;
			RenderOptions.SetBitmapScalingMode(rectangle, BitmapScalingMode.LowQuality);
			Canvas.SetLeft(rectangle, x);
			Canvas.SetTop(rectangle, y);
			BlurEffect blurEffect = new BlurEffect();
			blurEffect.Radius = 1.4;
			rectangle.Effect = blurEffect;
			_refract.Children.Add(rectangle);
			_ = _refract;
			rectangle.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			rectangle.VerticalAlignment = VerticalAlignment.Top;
			rectangle.Margin = new Thickness(x, y, 0.0, 0.0);
		}

		private void ApplyGlassStrength()
		{
			int num = _cfg.BlurLevel;
			if (num < 0)
			{
				num = 0;
			}
			if (num > 4)
			{
				num = 4;
			}
			double opacity = ((num == 0) ? 0.18 : (0.35 + (double)num * 0.16));
			if (_tintRect != null)
			{
				_tintRect.Opacity = opacity;
			}
			if (_glowRect != null)
			{
				_glowRect.Opacity = opacity;
			}
			if (_noiseRect != null)
			{
				_noiseRect.Opacity = ((num == 0) ? 0.006 : (0.012 + (double)num * 0.004));
			}
		}

		private static System.Windows.Media.Color ToArgb(int a, int r, int g, int b)
		{
			return System.Windows.Media.Color.FromArgb((byte)Math.Max(0, Math.Min(255, a)), (byte)r, (byte)g, (byte)b);
		}

		private static GradientStop Stop(System.Windows.Media.Color c, double off)
		{
			return new GradientStop(c, off);
		}

		private static System.Windows.Media.Brush RimBrush()
		{
			return new System.Windows.Media.LinearGradientBrush
			{
				StartPoint = new System.Windows.Point(0.0, 0.0),
				EndPoint = new System.Windows.Point(1.0, 0.6),
				GradientStops = 
				{
					Stop(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0),
					Stop(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.3),
					Stop(System.Windows.Media.Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.65),
					Stop(System.Windows.Media.Color.FromArgb(95, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0)
				}
			};
		}

		private static Geometry RoundedGeometry(double w, double h, double tl, double tr, double br, double bl)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(tl, 0.0), isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(new System.Windows.Point(w - tr, 0.0), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(w, tr), new System.Windows.Size(tr, tr), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(new System.Windows.Point(w, h - br), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(w - br, h), new System.Windows.Size(br, br), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(new System.Windows.Point(bl, h), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(0.0, h - bl), new System.Windows.Size(bl, bl), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(new System.Windows.Point(0.0, tl), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(tl, 0.0), new System.Windows.Size(tl, tl), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			return streamGeometry;
		}

		private static System.Windows.Media.Brush RoundedMask(double w, double h, double r)
		{
			return new DrawingBrush
			{
				Drawing = new GeometryDrawing(System.Windows.Media.Brushes.White, null, RoundedGeometry(w, h, r, r, r, r)),
				Viewbox = new Rect(0.0, 0.0, w, h),
				ViewboxUnits = BrushMappingMode.Absolute,
				Viewport = new Rect(0.0, 0.0, w, h),
				ViewportUnits = BrushMappingMode.Absolute,
				Stretch = Stretch.Fill
			};
		}

		private static ImageSource MakeNoise(int w, int h)
		{
			Random random = new Random(7);
			int num = w * 4;
			byte[] array = new byte[num * h];
			for (int i = 0; i < w * h; i++)
			{
				array[i * 4 + 2] = (array[i * 4 + 1] = (array[i * 4] = (byte)random.Next(0, 255)));
				array[i * 4 + 3] = byte.MaxValue;
			}
			BitmapSource bitmapSource = BitmapSource.Create(w, h, 96.0, 96.0, PixelFormats.Bgra32, null, array, num);
			bitmapSource.Freeze();
			return bitmapSource;
		}

		private FrameworkElement BuildWidgetStrip()
		{
			Border border = new Border();
			border.CornerRadius = new CornerRadius(20.0);
			border.Background = new SolidColorBrush(Theme.WidgetBg);
			border.BorderBrush = new SolidColorBrush(Theme.WidgetBorder);
			border.BorderThickness = new Thickness(1.0);
			_widgetCard = border;
			border.Padding = new Thickness(22.0 * _uiScale, 16.0 * _uiScale, 22.0 * _uiScale, 16.0 * _uiScale);
			border.Margin = new Thickness(22.0 * _uiScale, 4.0 * _uiScale, 22.0 * _uiScale, 4.0 * _uiScale);
			border.Width = Math.Max(360.0, Math.Min(900.0, 560.0 * _uiScale));
			border.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			FrameworkElement frameworkElement = WidgetColumn("CPU", out _cpuPct, out _cpuSub, out _cpuBar, 0);
			grid.Children.Add(frameworkElement);
			FrameworkElement frameworkElement2 = WidgetColumn("GPU", out _gpuPct, out _gpuSub, out _gpuBar, 1);
			grid.Children.Add(frameworkElement2);
			grid.Children.Add(WidgetColumn("内存", out _memPct, out _memSub, out _memBar, 2));
			_tempBlock = BuildTempBlock(out _tempValue, out _tempUnit, out _viewbox);
			AttachTempInline(frameworkElement, _tempBlock);
			_gpuTempBlock = BuildTempBlock(out _gpuTempValue, out _gpuTempUnit, out _gpuTempViewbox);
			AttachTempInline(frameworkElement2, _gpuTempBlock);
			border.Child = grid;
			UpdateWidgets();
			UpdateCpuTempUi();
			return border;
		}

		private static void AttachTempInline(FrameworkElement column, StackPanel temp)
		{
			if (column is StackPanel stackPanel && stackPanel.Children.Count > 1 && stackPanel.Children[1] is TextBlock element)
			{
				stackPanel.Children.RemoveAt(1);
				StackPanel stackPanel2 = new StackPanel();
				stackPanel2.Orientation = System.Windows.Controls.Orientation.Horizontal;
				stackPanel2.VerticalAlignment = VerticalAlignment.Center;
				stackPanel2.Children.Add(element);
				stackPanel2.Children.Add(temp);
				stackPanel.Children.Insert(1, stackPanel2);
			}
		}

		private FrameworkElement WidgetColumn(string title, out TextBlock big, out TextBlock sub, out Grid bar, int column)
		{
			StackPanel stackPanel = new StackPanel();
			Grid.SetColumn(stackPanel, column);
			TextBlock textBlock = new TextBlock
			{
				Text = title,
				FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI"),
				Foreground = new SolidColorBrush(Theme.TextSecondary),
				Margin = new Thickness(0.0, 0.0, 0.0, 2.0 * _uiScale)
			};
			_widgetTitles.Add(textBlock);
			TextShadow(textBlock);
			stackPanel.Children.Add(textBlock);
			big = new TextBlock();
			big.FontFamily = _clockFont;
			big.FontSize = 27.0 * _uiScale;
			big.Foreground = new SolidColorBrush(Theme.TextPrimary);
			big.Margin = new Thickness(0.0, 1.0 * _uiScale, 0.0, 11.0 * _uiScale);
			stackPanel.Children.Add(big);
			bar = new Grid();
			bar.Height = 5.0;
			bar.Margin = new Thickness(0.0, 1.0 * _uiScale, 0.0, 0.0);
			Border element = new Border
			{
				Background = new SolidColorBrush(Theme.BarTrack)
			};
			bar.Children.Add(element);
			Grid grid = new Grid
			{
				ColumnDefinitions = 
				{
					new ColumnDefinition
					{
						Width = new GridLength(0.5, GridUnitType.Star)
					},
					new ColumnDefinition
					{
						Width = new GridLength(0.5, GridUnitType.Star)
					}
				}
			};
			Border element2 = new Border
			{
				Background = new SolidColorBrush(Theme.BarFill)
			};
			Grid.SetColumn(element2, 0);
			grid.Children.Add(element2);
			bar.Children.Add(grid);
			bar.Tag = grid;
			stackPanel.Children.Add(bar);
			sub = new TextBlock();
			sub.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
			sub.FontSize = 10.5 * _uiScale;
			sub.Foreground = new SolidColorBrush(Theme.TextSecondary);
			sub.Margin = new Thickness(0.0, 8.0 * _uiScale, 0.0, 0.0);
			TextShadow(sub);
			stackPanel.Children.Add(sub);
			return stackPanel;
		}

		private static void SetBar(Grid bar, double ratio)
		{
			if (bar != null)
			{
				ratio = Math.Max(0.02, Math.Min(1.0, ratio));
				if (bar.Tag is Grid grid)
				{
					grid.ColumnDefinitions[0].Width = new GridLength(ratio, GridUnitType.Star);
					grid.ColumnDefinitions[1].Width = new GridLength(1.0 - ratio, GridUnitType.Star);
				}
			}
		}

		private void UpdateWidgets()
		{
			try
			{
				Native.MEMORYSTATUSEX lpBuffer = default(Native.MEMORYSTATUSEX);
				lpBuffer.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
				if (Native.GlobalMemoryStatusEx(ref lpBuffer) && lpBuffer.ullTotalPhys != 0L)
				{
					double num = (double)lpBuffer.ullTotalPhys / 1073741824.0;
					double num2 = (double)(lpBuffer.ullTotalPhys - lpBuffer.ullAvailPhys) / 1073741824.0;
					_memPct.Text = lpBuffer.dwMemoryLoad + "%";
					_memSub.Text = $"已用 {num2:0.0} / {num:0.0} GB";
					SetBar(_memBar, (double)lpBuffer.dwMemoryLoad / 100.0);
				}
			}
			catch
			{
			}
			try
			{
				if (Native.GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
				{
					ulong num3 = idleTime - _prevIdle;
					ulong num4 = kernelTime - _prevKernel;
					ulong num5 = userTime - _prevUser;
					ulong num6 = num4 + num5;
					double num7 = ((num6 != 0L) ? (1.0 - (double)num3 / (double)num6) : 0.0);
					if (num7 < 0.0)
					{
						num7 = 0.0;
					}
					if (num7 > 1.0)
					{
						num7 = 1.0;
					}
					_prevIdle = idleTime;
					_prevKernel = kernelTime;
					_prevUser = userTime;
					if (_cpuPct != null)
					{
						_cpuPct.Text = (num7 * 100.0).ToString("0") + "%";
						_cpuSub.Text = CpuName();
						SetBar(_cpuBar, num7);
					}
				}
			}
			catch
			{
			}
			try
			{
				if (_gpuPct == null)
				{
					return;
				}
				double[] gpuLast = _gpuLast;
				if (gpuLast == null || gpuLast[0] < 0.0)
				{
					_gpuPct.Text = "--";
					_gpuSub.Text = "显卡占用";
					SetBar(_gpuBar, 0.0);
					return;
				}
				bool num8 = _cfg.GpuMode == 1 || (_cfg.GpuMode == 0 && gpuLast[1] >= 0.0);
				double num9 = gpuLast[0];
				double num10 = gpuLast[1];
				if (num8 && num10 >= 0.0)
				{
					_gpuPct.Text = num9.ToString("0") + "% / " + num10.ToString("0") + "%";
					_gpuSub.Text = "双显卡 1 / 2";
					SetBar(_gpuBar, num9 / 100.0);
				}
				else
				{
					_gpuPct.Text = num9.ToString("0") + "%";
					_gpuSub.Text = "显卡占用";
					SetBar(_gpuBar, num9 / 100.0);
				}
			}
			catch
			{
			}
		}

		private static string CpuName()
		{
			if (_cpuName != null)
			{
				return _cpuName;
			}
			try
			{
				string text = null;
				try
				{
					using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("HARDWARE\\DESCRIPTION\\System\\CentralProcessor\\0");
					if (registryKey != null)
					{
						text = registryKey.GetValue("ProcessorNameString") as string;
					}
				}
				catch
				{
				}
				if (string.IsNullOrEmpty(text))
				{
					text = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
				}
				if (string.IsNullOrEmpty(text))
				{
					text = "CPU";
				}
				text = text.Trim();
				text = text.Replace("(R)", "").Replace("(TM)", "").Replace("  ", " ");
				_cpuName = ((text.Length > 34) ? text.Substring(0, 34) : text);
			}
			catch
			{
				_cpuName = "CPU";
			}
			return _cpuName;
		}

		private void StartGpuSampler()
		{
			if (_gpuThread != null)
			{
				return;
			}
			Dispatcher dispatcher = base.Dispatcher;
			_gpuThread = new Thread((ThreadStart)delegate
			{
				while (true)
				{
					try
					{
						double[] array = GpuMeter.Sample();
						if (array != null)
						{
							_gpuLast = array;
							if (!_gpuLogged)
							{
								_gpuLogged = true;
								try
								{
									dispatcher.BeginInvoke((Action)delegate
									{
										UpdateWidgets();
									});
								}
								catch
								{
								}
							}
						}
					}
					catch (Exception ex)
					{
						if (!_gpuLogged)
						{
							_gpuLogged = true;
							Program.Log("gpu sample failed: " + ex.Message);
						}
					}
					try
					{
						Thread.Sleep(1200);
					}
					catch
					{
						break;
					}
				}
			});
			_gpuThread.IsBackground = true;
			_gpuThread.Priority = ThreadPriority.BelowNormal;
			_gpuThread.Name = "SideDrawerGpu";
			_gpuThread.Start();
		}

		private List<Item> BuildHomeItems()
		{
			List<Item> list = new List<Item>();
			List<string> list2 = new List<string>();
			foreach (TagDef tag in _cfg.Tags)
			{
				foreach (ItemCfg item4 in tag.Items)
				{
					list2.Add(item4.Path);
				}
				foreach (TagFolder folder in tag.Folders)
				{
					foreach (ItemCfg item5 in folder.Items)
					{
						list2.Add(item5.Path);
					}
				}
			}
			List<string> list3 = new List<string>();
			foreach (FolderDef folder2 in _cfg.Folders)
			{
				foreach (ItemCfg item6 in folder2.Items)
				{
					if (item6.Path != null)
					{
						list3.Add(item6.Path);
					}
				}
			}
			foreach (ItemCfg pin in _cfg.Pins)
			{
				if (pin.Path == null)
				{
					continue;
				}
				bool flag = false;
				foreach (string item7 in list3)
				{
					if (string.Equals(item7, pin.Path, StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					list3.Add(pin.Path);
					Item item = new Item();
					item.Name = System.IO.Path.GetFileNameWithoutExtension(pin.Path);
					item.Path = pin.Path;
					item.Size = pin.Size;
					item.X = pin.X;
					item.Y = pin.Y;
					item.Span = pin.Span;
					item.Cfg = pin;
					item.Icon = IconCache.Get(pin.Path);
					list.Add(item);
				}
			}
			for (int i = 0; i < _cfg.Folders.Count; i++)
			{
				FolderDef folderDef = _cfg.Folders[i];
				Item item2 = new Item();
				item2.IsFolder = true;
				item2.Name = folderDef.Name;
				item2.Path = "";
				item2.FolderIndex = i;
				item2.Size = folderDef.Size;
				item2.X = folderDef.X;
				item2.Y = folderDef.Y;
				item2.Span = folderDef.Span;
				foreach (ItemCfg item8 in folderDef.Items)
				{
					Item item3 = new Item();
					item3.Name = System.IO.Path.GetFileNameWithoutExtension(item8.Path);
					item3.Path = item8.Path;
					item3.Size = item8.Size;
					item3.Cfg = item8;
					item3.Icon = IconCache.Get(item8.Path);
					item2.Children.Add(item3);
				}
				list.Add(item2);
			}
			return list;
		}

		private void ImportDesktopShortcuts()
		{
			try
			{
				List<string> list = new List<string>();
				string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
				if (!string.IsNullOrEmpty(folderPath))
				{
					list.Add(folderPath);
				}
				string environmentVariable = Environment.GetEnvironmentVariable("PUBLIC");
				if (!string.IsNullOrEmpty(environmentVariable))
				{
					list.Add(System.IO.Path.Combine(environmentVariable, "Desktop"));
				}
				List<string> list2 = new List<string>();
				HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (GroupDef group in _cfg.Groups)
				{
					foreach (string item in group.Items)
					{
						list2.Add(item);
						hashSet.Add(NormName(item));
					}
				}
				int num = 0;
				foreach (string item2 in list)
				{
					if (!Directory.Exists(item2))
					{
						continue;
					}
					List<string> list3 = new List<string>();
					try
					{
						list3.AddRange(Directory.GetFiles(item2, "*.*", SearchOption.AllDirectories));
					}
					catch
					{
					}
					foreach (string item3 in list3)
					{
						string text = System.IO.Path.GetExtension(item3).ToLowerInvariant();
						if ((text != ".lnk" && text != ".url" && text != ".appref-ms") || System.IO.Path.GetFileName(item3).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase) || hashSet.Contains(NormName(item3)))
						{
							continue;
						}
						bool flag = false;
						foreach (string item4 in list2)
						{
							if (string.Equals(item4, item3, StringComparison.OrdinalIgnoreCase))
							{
								flag = true;
								break;
							}
						}
						if (!flag)
						{
							System.IO.Path.GetFileNameWithoutExtension(item3);
							GroupDef groupDef = PickGroupFor(item3);
							if (groupDef != null)
							{
								groupDef.Items.Add(item3);
								list2.Add(item3);
								hashSet.Add(NormName(item3));
								num++;
							}
						}
					}
				}
				if (num > 0)
				{
					ConfigStore.Save(_cfg);
					Program.Log("import added=" + num);
				}
				else
				{
					Program.Log("import nothing new");
				}
			}
			catch (Exception ex)
			{
				Program.Log("import failed: " + ex.Message);
			}
		}

		private static string NormName(string path)
		{
			string text = System.IO.Path.GetFileNameWithoutExtension(path ?? "").ToLowerInvariant().Replace("：", ":")
				.Replace(" ", "")
				.Replace("\u3000", "");
			StringBuilder stringBuilder = new StringBuilder();
			string text2 = text;
			foreach (char c in text2)
			{
				if (char.IsLetterOrDigit(c) || c > '⺀')
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}

		private GroupDef PickGroupFor(string fullPath)
		{
			string text = Sorter.Classify(fullPath);
			foreach (GroupDef group in _cfg.Groups)
			{
				if (string.Equals(group.Name, text, StringComparison.OrdinalIgnoreCase))
				{
					return group;
				}
			}
			GroupDef groupDef = new GroupDef();
			groupDef.Name = text;
			groupDef.Expanded = true;
			int index = _cfg.Groups.Count;
			int num = Sorter.Rank(text);
			for (int i = 0; i < _cfg.Groups.Count; i++)
			{
				if (Sorter.Rank(_cfg.Groups[i].Name) > num)
				{
					index = i;
					break;
				}
			}
			_cfg.Groups.Insert(index, groupDef);
			Program.Log("new group " + text + " for " + System.IO.Path.GetFileName(fullPath));
			return groupDef;
		}

		private void RepairMissingIcons()
		{
			bool flag = false;
			List<string> list = new List<string>();
			foreach (ItemCfg pin in _cfg.Pins)
			{
				list.Add(pin.Path);
			}
			foreach (FolderDef folder in _cfg.Folders)
			{
				foreach (ItemCfg item in folder.Items)
				{
					list.Add(item.Path);
				}
			}
			foreach (TagDef tag in _cfg.Tags)
			{
				List<ItemCfg> list2 = new List<ItemCfg>();
				foreach (ItemCfg item2 in tag.Items)
				{
					list2.Add(item2);
				}
				foreach (TagFolder folder2 in tag.Folders)
				{
					foreach (ItemCfg item3 in folder2.Items)
					{
						list2.Add(item3);
					}
				}
				foreach (ItemCfg item4 in list2)
				{
					if (!string.IsNullOrEmpty(item4.Path) && ConfigStore.Alive(item4.Path) && !list.Contains(item4.Path))
					{
						ItemCfg itemCfg = new ItemCfg();
						itemCfg.Path = item4.Path;
						_cfg.Pins.Add(itemCfg);
						list.Add(item4.Path);
						flag = true;
					}
				}
			}
			if (flag)
			{
				ConfigStore.Save(_cfg);
			}
		}

		private void UpdateSpectrumWanted()
		{
			_specWantShow = _specForce || (_open && !_glassOpaque && _specWantPlay);
		}

		private void ApplySpectrum()
		{
			SpectrumPanel spec = _spec;
			if (spec == null)
			{
				return;
			}
			spec.SetMode(_cfg.SpectrumMode);
			spec.SetPlaying(_specWantPlay || _specForce);
			if (_specWantShow != _specShown)
			{
				_specShown = _specWantShow;
				if (_specWantShow)
				{
					spec.ShowPanel();
				}
				else
				{
					spec.HidePanel();
				}
			}
		}

		private void AddIconToGroup(GroupDef g)
		{
			try
			{
				string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
				AddIconToGroupCore(g, folderPath);
			}
			catch (Exception ex)
			{
				Program.Log("add icon failed: " + ex.Message);
			}
		}

		private void AddIconToGroupCore(GroupDef g, string initialDir)
		{
			if (g == null)
			{
				return;
			}
			Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();
			openFileDialog.Title = "选择要加入「" + g.Name + "」的程序或快捷方式";
			openFileDialog.Filter = "快捷方式与程序|*.lnk;*.url;*.appref-ms;*.exe|所有文件|*.*";
			openFileDialog.Multiselect = true;
			if (!string.IsNullOrEmpty(initialDir))
			{
				openFileDialog.InitialDirectory = initialDir;
			}
			if (!openFileDialog.ShowDialog().GetValueOrDefault())
			{
				return;
			}
			int num = 0;
			string[] fileNames = openFileDialog.FileNames;
			foreach (string text in fileNames)
			{
				if (string.IsNullOrEmpty(text))
				{
					continue;
				}
				string text2 = NormName(text);
				bool flag = false;
				foreach (GroupDef group in _cfg.Groups)
				{
					foreach (string item in group.Items)
					{
						if (NormName(item) == text2 || string.Equals(item, text, StringComparison.OrdinalIgnoreCase))
						{
							flag = true;
							break;
						}
					}
				}
				if (flag)
				{
					Program.Log("add icon skip dup: " + text);
					continue;
				}
				g.Items.Add(text);
				num++;
			}
			if (num > 0)
			{
				ConfigStore.Save(_cfg);
				RebuildTiles();
				Program.Log("add icon ok=" + num + " -> " + g.Name);
			}
		}

		private void AddGroup()
		{
			InputBox obj = new InputBox("新建分类", "新分类")
			{
				Owner = this
			};
			bool valueOrDefault = obj.ShowDialog().GetValueOrDefault();
			string text = (obj.Value ?? "").Trim();
			if (valueOrDefault && text.Length != 0)
			{
				GroupDef groupDef = new GroupDef();
				groupDef.Name = text;
				groupDef.Expanded = true;
				_cfg.Groups.Add(groupDef);
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private void RenameGroup(GroupDef g)
		{
			InputBox obj = new InputBox("重命名分类", g.Name)
			{
				Owner = this
			};
			bool valueOrDefault = obj.ShowDialog().GetValueOrDefault();
			string text = (obj.Value ?? "").Trim();
			if (valueOrDefault && text.Length != 0)
			{
				g.Name = text;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private void DeleteGroup(GroupDef g)
		{
			if (System.Windows.MessageBox.Show(this, "删除分类「" + g.Name + "」？\n分类里的 " + g.Items.Count + " 个快捷方式会回到自动扫描的结果里（不会删除文件）。", "删除分类", MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK)
			{
				_cfg.Groups.Remove(g);
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private void GroupDragStart(FrameworkElement host, GroupDef g, MouseButtonEventArgs e)
		{
			if (e.ChangedButton == MouseButton.Left)
			{
				_gDragGroup = g;
				_gDragHost = host;
				_gDragStart = e.GetPosition(this);
				_gDragging = false;
				host.CaptureMouse();
				e.Handled = true;
			}
		}

		private void GroupDragMove(FrameworkElement host, System.Windows.Input.MouseEventArgs e)
		{
			if (_gDragHost == host && e.LeftButton == MouseButtonState.Pressed)
			{
				System.Windows.Point position = e.GetPosition(this);
				if (!_gDragging && (Math.Abs(position.X - _gDragStart.X) > 6.0 || Math.Abs(position.Y - _gDragStart.Y) > 6.0))
				{
					_gDragging = true;
					host.Opacity = 0.45;
				}
				if (_gDragging)
				{
					GroupDropIndex(e.GetPosition(_homeCanvas).Y, out var _, out var lineY);
					ShowGroupDropLine(lineY);
				}
			}
		}

		private void GroupDragEnd(FrameworkElement host, MouseButtonEventArgs e)
		{
			if (_gDragHost != host)
			{
				return;
			}
			try
			{
				host.ReleaseMouseCapture();
			}
			catch
			{
			}
			if (!_gDragging || _gDragGroup == null)
			{
				_gDragHost = null;
				_gDragGroup = null;
				ClearGroupDropLine();
				return;
			}
			if (_cfg.GroupSort == 1)
			{
				_cfg.Groups.Sort((GroupDef a, GroupDef b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
			}
			int num = _cfg.Groups.IndexOf(_gDragGroup);
			GroupDropIndex(e.GetPosition(_homeCanvas).Y, out var index, out var _);
			_gDragging = false;
			_gDragHost = null;
			_gDragGroup = null;
			ClearGroupDropLine();
			if (num >= 0 && index != num && index != num + 1)
			{
				if (index > num)
				{
					index--;
				}
				if (index < 0)
				{
					index = 0;
				}
				if (index > _cfg.Groups.Count - 1)
				{
					index = _cfg.Groups.Count - 1;
				}
				GroupDef item = _cfg.Groups[num];
				_cfg.Groups.RemoveAt(num);
				_cfg.Groups.Insert(index, item);
				_cfg.GroupSort = 2;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
			else
			{
				host.Opacity = 1.0;
			}
		}

		private void GroupDropIndex(double y, out int index, out double lineY)
		{
			index = _groupHeads.Count;
			lineY = 0.0;
			for (int i = 0; i < _groupHeads.Count; i++)
			{
				HeadRef headRef = _groupHeads[i];
				if (y < headRef.Y + headRef.Height * 0.5)
				{
					index = i;
					lineY = headRef.Y - 8.0;
					return;
				}
			}
			if (_groupHeads.Count > 0)
			{
				HeadRef headRef2 = _groupHeads[_groupHeads.Count - 1];
				lineY = headRef2.Y + headRef2.Height - 2.0;
			}
		}

		private void ShowGroupDropLine(double y)
		{
			if (_homeCanvas != null)
			{
				if (_gDropLine == null)
				{
					_gDropLine = new System.Windows.Shapes.Rectangle();
					_gDropLine.Height = 3.0;
					_gDropLine.Width = Math.Max(60.0, _panelW - 52.0);
					_gDropLine.RadiusX = 1.5;
					_gDropLine.RadiusY = 1.5;
					_gDropLine.Fill = new SolidColorBrush(Theme.A(235, Theme.Accent));
					_gDropLine.IsHitTestVisible = false;
					System.Windows.Controls.Panel.SetZIndex(_gDropLine, 500);
					_gDropLine.Visibility = Visibility.Visible;
					_homeCanvas.Children.Add(_gDropLine);
				}
				Canvas.SetLeft(_gDropLine, 26.0);
				Canvas.SetTop(_gDropLine, y);
			}
		}

		private void ClearGroupDropLine()
		{
			if (_gDropLine != null)
			{
				_homeCanvas.Children.Remove(_gDropLine);
				_gDropLine = null;
			}
		}

		private void RebuildGrouped()
		{
			_homeCanvas.Children.Clear();
			_groupHeads.Clear();
			double num = 14.0;
			double cellH = CellH;
			int num2 = Math.Max(1, (int)((_panelW - 52.0 - 36.0) / CellW));
			List<GroupDef> list = new List<GroupDef>(_cfg.Groups);
			if (_cfg.GroupSort == 1)
			{
				list.Sort((GroupDef a, GroupDef b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
			}
			foreach (GroupDef item2 in list)
			{
				int num3 = (item2.Expanded ? item2.Items.Count : Math.Min(num2, item2.Items.Count));
				int num4 = Math.Max(1, (int)Math.Ceiling((double)num3 / (double)num2));
				double num5 = 34.0 * _uiScale + (double)num4 * cellH + 10.0 * _uiScale;
				Border border = new Border();
				border.Width = _panelW - 52.0;
				border.Height = num5;
				border.CornerRadius = new CornerRadius(20.0);
				border.Background = new SolidColorBrush(Theme.CardBg);
				border.BorderBrush = new SolidColorBrush(Theme.CardBorder);
				border.BorderThickness = new Thickness(1.0);
				border.IsHitTestVisible = false;
				Canvas.SetLeft(border, 26.0);
				Canvas.SetTop(border, num - 6.0);
				_homeCanvas.Children.Add(border);
				Grid grid = new Grid();
				grid.Width = border.Width - 32.0;
				grid.Height = 26.0 * _uiScale;
				Canvas.SetLeft(grid, 42.0);
				Canvas.SetTop(grid, num + 3.0);
				_homeCanvas.Children.Add(grid);
				Border border2 = new Border();
				border2.CornerRadius = new CornerRadius(9.0);
				border2.Margin = new Thickness(-6.0, -2.0, -6.0, -2.0);
				border2.Background = System.Windows.Media.Brushes.Transparent;
				grid.Children.Add(border2);
				HeadRef headRef = new HeadRef();
				headRef.G = item2;
				headRef.Bg = border2;
				headRef.Host = grid;
				headRef.Y = num;
				headRef.Height = num5;
				_groupHeads.Add(headRef);
				StackPanel stackPanel = new StackPanel();
				stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
				stackPanel.VerticalAlignment = VerticalAlignment.Center;
				stackPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
				TextBlock textBlock = new TextBlock();
				textBlock.Text = item2.Name.ToUpperInvariant();
				textBlock.FontFamily = _clockFont;
				textBlock.FontSize = 17.0 * _uiScale;
				textBlock.FontWeight = FontWeights.Bold;
				textBlock.Foreground = new SolidColorBrush(Theme.TextPrimary);
				if (!Theme.Dark)
				{
					TextShadow(textBlock);
				}
				stackPanel.Children.Add(textBlock);
				TextBlock textBlock2 = new TextBlock();
				textBlock2.Text = "  " + item2.Items.Count;
				textBlock2.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
				textBlock2.FontSize = 11.0 * _uiScale;
				textBlock2.VerticalAlignment = VerticalAlignment.Center;
				textBlock2.Foreground = new SolidColorBrush(Theme.TextSecondary);
				if (!Theme.Dark)
				{
					TextShadow(textBlock2);
				}
				stackPanel.Children.Add(textBlock2);
				grid.Children.Add(stackPanel);
				stackPanel.Background = System.Windows.Media.Brushes.Transparent;
				stackPanel.Cursor = System.Windows.Input.Cursors.Hand;
				GroupDef menuG = item2;
				stackPanel.MouseRightButtonUp += delegate(object s3, MouseButtonEventArgs e3)
				{
					e3.Handled = true;
					ShowGroupMenu(menuG);
				};
				GroupDef dragG = item2;
				grid.Background = System.Windows.Media.Brushes.Transparent;
				grid.Cursor = System.Windows.Input.Cursors.SizeAll;
				grid.ToolTip = "按住拖动可以调整分类顺序";
				grid.MouseLeftButtonDown += delegate(object s4, MouseButtonEventArgs e4)
				{
					GroupDragStart(grid, dragG, e4);
				};
				grid.MouseMove += delegate(object s4, System.Windows.Input.MouseEventArgs e4)
				{
					GroupDragMove(grid, e4);
				};
				grid.MouseLeftButtonUp += delegate(object s4, MouseButtonEventArgs e4)
				{
					GroupDragEnd(grid, e4);
				};
				Border border3 = new Border();
				border3.Width = 40.0 * _uiScale;
				border3.Height = 22.0 * _uiScale;
				border3.CornerRadius = new CornerRadius(11.0 * _uiScale);
				border3.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(232, 58, 58, 72));
				border3.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(190, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				border3.BorderThickness = new Thickness(1.0);
				border3.Cursor = System.Windows.Input.Cursors.Hand;
				System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
				path.Data = Geometry.Parse(item2.Expanded ? "M0,5 L5,0 L10,5" : "M0,0 L5,5 L10,0");
				path.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				path.StrokeThickness = 1.7;
				path.StrokeStartLineCap = PenLineCap.Round;
				path.StrokeEndLineCap = PenLineCap.Round;
				path.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				path.VerticalAlignment = VerticalAlignment.Center;
				border3.Child = path;
				GroupDef capturedG = item2;
				border3.MouseLeftButtonUp += delegate(object s2, MouseButtonEventArgs e2)
				{
					e2.Handled = true;
					capturedG.Expanded = !capturedG.Expanded;
					ConfigStore.Save(_cfg);
					RebuildTiles();
				};
				Canvas.SetLeft(border3, 26.0 + (_panelW - 52.0) - 46.0);
				Canvas.SetTop(border3, num + 4.0);
				_homeCanvas.Children.Add(border3);
				num += 32.0;
				List<string> list2 = new List<string>(item2.Items);
				if (_cfg.IconSort == 1)
				{
					list2.Sort((string a, string b) => string.Compare(System.IO.Path.GetFileNameWithoutExtension(a), System.IO.Path.GetFileNameWithoutExtension(b), StringComparison.CurrentCultureIgnoreCase));
				}
				int num6 = Math.Min(item2.Expanded ? list2.Count : num2, list2.Count);
				for (int i = 0; i < num6; i++)
				{
					string text = list2[i];
					if (ConfigStore.Alive(text))
					{
						Item item = new Item();
						item.Name = System.IO.Path.GetFileNameWithoutExtension(text);
						item.Path = text;
						item.Icon = IconCache.Get(text);
						FrameworkElement element = BuildTile(item);
						int num7 = i % num2;
						int num8 = i / num2;
						Canvas.SetLeft(element, 44.0 + (double)num7 * CellW);
						Canvas.SetTop(element, num + (double)num8 * cellH);
						_homeCanvas.Children.Add(element);
					}
				}
				Math.Max(1, (int)Math.Ceiling((double)num6 / (double)num2));
				num += num5 + 6.0;
			}
			_homeCanvas.Height = Math.Max(220.0, num + 20.0);
		}

		private void RebuildTiles()
		{
			if (!_imported && _homeCanvas != null)
			{
				_imported = true;
				ImportDesktopShortcuts();
			}
			if (_cfg.Groups.Count > 0)
			{
				RebuildGrouped();
			}
			else
			{
				if (_homeCanvas == null)
				{
					return;
				}
				_homeCanvas.Children.Clear();
				List<Item> list = BuildHomeItems();
				int cols = Math.Max(1, (int)((_panelW - 40.0) / CellW));
				HashSet<string> used = new HashSet<string>();
				double num = 0.0;
				for (int i = 0; i < list.Count; i++)
				{
					Item item = list[i];
					int num2 = ((item.Span < 1) ? 1 : ((item.Span > 3) ? 3 : item.Span));
					int c;
					int r;
					if (item.X < 0.0 || item.Y < 0.0)
					{
						if (!FindSlot(used, cols, num2, out c, out r))
						{
							c = 0;
							r = 0;
						}
					}
					else
					{
						c = (int)Math.Round((item.X - 20.0) / CellW);
						r = (int)Math.Round((item.Y - 14.0) / CellH);
						if (c < 0)
						{
							c = 0;
						}
						if (r < 0)
						{
							r = 0;
						}
						if (!CanPlace(used, cols, num2, c, r) && !FindSlot(used, cols, num2, out c, out r))
						{
							c = 0;
							r = 0;
						}
					}
					Mark(used, num2, c, r);
					FrameworkElement element = BuildTile(item);
					double length = 20.0 + (double)c * CellW;
					double num3 = 14.0 + (double)r * CellH;
					Canvas.SetLeft(element, length);
					Canvas.SetTop(element, num3);
					_homeCanvas.Children.Add(element);
					if (num3 + (double)num2 * CellH > num)
					{
						num = num3 + (double)num2 * CellH;
					}
				}
				_homeCanvas.Width = Math.Max(100.0, _panelW - 16.0);
				_homeCanvas.Height = Math.Max(220.0, num + 40.0);
			}
		}

		private static bool CanPlace(HashSet<string> used, int cols, int span, int c, int r)
		{
			if (c + span > cols)
			{
				return false;
			}
			for (int i = 0; i < span; i++)
			{
				for (int j = 0; j < span; j++)
				{
					if (used.Contains(r + i + "." + (c + j)))
					{
						return false;
					}
				}
			}
			return true;
		}

		private static void Mark(HashSet<string> used, int span, int c, int r)
		{
			for (int i = 0; i < span; i++)
			{
				for (int j = 0; j < span; j++)
				{
					used.Add(r + i + "." + (c + j));
				}
			}
		}

		private static bool FindSlot(HashSet<string> used, int cols, int span, out int c, out int r)
		{
			c = 0;
			r = 0;
			for (int i = 0; i < 400; i++)
			{
				for (int j = 0; j + span <= cols; j++)
				{
					if (CanPlace(used, cols, span, j, i))
					{
						c = j;
						r = i;
						return true;
					}
				}
			}
			return false;
		}

		private void FreezeLayout()
		{
			bool flag = false;
			foreach (UIElement child in _homeCanvas.Children)
			{
				if (!(child is FrameworkElement { Tag: Item tag } frameworkElement))
				{
					continue;
				}
				double left = Canvas.GetLeft(frameworkElement);
				double top = Canvas.GetTop(frameworkElement);
				if (double.IsNaN(left) || double.IsNaN(top))
				{
					continue;
				}
				if (tag.IsFolder)
				{
					if (tag.FolderIndex >= 0 && tag.FolderIndex < _cfg.Folders.Count)
					{
						FolderDef folderDef = _cfg.Folders[tag.FolderIndex];
						if (folderDef.X < 0.0 || folderDef.Y < 0.0)
						{
							folderDef.X = left;
							folderDef.Y = top;
							flag = true;
						}
					}
				}
				else if (tag.Cfg != null && (tag.Cfg.X < 0.0 || tag.Cfg.Y < 0.0))
				{
					tag.Cfg.X = left;
					tag.Cfg.Y = top;
					flag = true;
				}
			}
			if (flag)
			{
				ConfigStore.Save(_cfg);
			}
		}

		private void SetItemPos(Item it, double x, double y)
		{
			if (it == null)
			{
				return;
			}
			it.X = x;
			it.Y = y;
			if (it.IsFolder)
			{
				if (it.FolderIndex >= 0 && it.FolderIndex < _cfg.Folders.Count)
				{
					_cfg.Folders[it.FolderIndex].X = x;
					_cfg.Folders[it.FolderIndex].Y = y;
				}
			}
			else if (it.Cfg != null)
			{
				it.Cfg.X = x;
				it.Cfg.Y = y;
			}
			ConfigStore.Save(_cfg);
		}

		private void SetItemSize(ItemCfg cfg, double size)
		{
			if (cfg != null)
			{
				cfg.Size = size;
				ConfigStore.Save(_cfg);
				RebuildTiles();
				ApplyGlassStrength();
			}
		}

		private void SetFolderSize(int index, double size)
		{
			if (index >= 0 && index < _cfg.Folders.Count)
			{
				_cfg.Folders[index].Size = size;
				ConfigStore.Save(_cfg);
				RebuildTiles();
				ApplyGlassStrength();
			}
		}

		private bool TryReorderInGroup(Item drag, Item target)
		{
			if (drag == null || target == null || string.IsNullOrEmpty(drag.Path) || string.IsNullOrEmpty(target.Path))
			{
				return false;
			}
			GroupDef groupDef = null;
			GroupDef groupDef2 = null;
			foreach (GroupDef group in _cfg.Groups)
			{
				foreach (string item in group.Items)
				{
					if (string.Equals(item, drag.Path, StringComparison.OrdinalIgnoreCase))
					{
						groupDef = group;
					}
					if (string.Equals(item, target.Path, StringComparison.OrdinalIgnoreCase))
					{
						groupDef2 = group;
					}
				}
				if (groupDef != null && groupDef2 != null)
				{
					break;
				}
			}
			if (groupDef2 == null)
			{
				return false;
			}
			try
			{
				int num = IndexOfPath(groupDef2.Items, drag.Path);
				if (groupDef == groupDef2)
				{
					if (num < 0)
					{
						return false;
					}
					groupDef2.Items.RemoveAt(num);
					int num2 = IndexOfPath(groupDef2.Items, target.Path);
					if (num2 < 0)
					{
						num2 = groupDef2.Items.Count;
					}
					groupDef2.Items.Insert(num2, drag.Path);
				}
				else
				{
					if (groupDef != null && num >= 0)
					{
						groupDef.Items.RemoveAt(num);
					}
					int num3 = IndexOfPath(groupDef2.Items, target.Path);
					if (num3 < 0)
					{
						num3 = groupDef2.Items.Count;
					}
					groupDef2.Items.Insert(num3, drag.Path);
				}
				ConfigStore.Save(_cfg);
				RebuildTiles();
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static int IndexOfPath(List<string> list, string path)
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (string.Equals(list[i], path, StringComparison.OrdinalIgnoreCase))
				{
					return i;
				}
			}
			return -1;
		}

		private Item TileAt(System.Windows.Point p)
		{
			if (_homeCanvas == null)
			{
				return null;
			}
			foreach (UIElement child in _homeCanvas.Children)
			{
				if (!(child is FrameworkElement frameworkElement))
				{
					continue;
				}
				try
				{
					Item tagItem = frameworkElement.Tag as Item;
					if (tagItem != null && new Rect(frameworkElement.TransformToAncestor(_homeCanvas).Transform(new System.Windows.Point(0.0, 0.0)), new System.Windows.Size(frameworkElement.ActualWidth, frameworkElement.ActualHeight)).Contains(p))
					{
						return tagItem;
					}
				}
				catch
				{
				}
			}
			return null;
		}

		private void BeginTileDrag(FrameworkElement tile)
		{
			_dragging = true;
			_dragCanSwap = false;
			_dragTargetTile = null;
			if (double.IsNaN(_dragFromX))
			{
				_dragFromX = 0.0;
			}
			if (double.IsNaN(_dragFromY))
			{
				_dragFromY = 0.0;
			}
			tile.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
			TransformGroup transformGroup = new TransformGroup();
			transformGroup.Children.Add(new ScaleTransform(1.05, 1.05));
			_dragMove = new TranslateTransform(0.0, 0.0);
			transformGroup.Children.Add(_dragMove);
			tile.RenderTransform = transformGroup;
			tile.Opacity = 0.85;
			if ((tile as Border)?.Child is StackPanel stackPanel && stackPanel.Children.Count > 0 && stackPanel.Children[stackPanel.Children.Count - 1] is TextBlock textBlock)
			{
				_dragTileLabel = textBlock;
				textBlock.Visibility = Visibility.Collapsed;
			}
			System.Windows.Controls.Panel.SetZIndex(tile, 900);
			DropShadowEffect dropShadowEffect = new DropShadowEffect();
			dropShadowEffect.Color = Colors.Black;
			dropShadowEffect.BlurRadius = 20.0;
			dropShadowEffect.ShadowDepth = 5.0;
			dropShadowEffect.Direction = 270.0;
			dropShadowEffect.Opacity = 0.38;
			tile.Effect = dropShadowEffect;
			if (_homeCanvas != null && _dragSlot == null)
			{
				_dragSlot = new System.Windows.Shapes.Rectangle();
				_dragSlot.Width = Math.Max(26.0, tile.ActualWidth);
				_dragSlot.Height = Math.Max(26.0, tile.ActualHeight);
				_dragSlot.RadiusX = 16.0;
				_dragSlot.RadiusY = 16.0;
				_dragSlot.StrokeThickness = 1.4;
				_dragSlot.Stroke = new SolidColorBrush(Theme.A(150, Theme.Accent));
				_dragSlot.Fill = new SolidColorBrush(Theme.A(20, Theme.Accent));
				_dragSlot.StrokeDashArray = new DoubleCollection { 4.0, 3.0 };
				_dragSlot.IsHitTestVisible = false;
				Canvas.SetLeft(_dragSlot, _dragFromX);
				Canvas.SetTop(_dragSlot, _dragFromY);
				System.Windows.Controls.Panel.SetZIndex(_dragSlot, 210);
				_homeCanvas.Children.Add(_dragSlot);
			}
			SetFooterHint("拖到同组图标上交换位置    ·    拖到分类标题换组    ·    松手取消");
		}

		private void UpdateTileDrag(System.Windows.Point p)
		{
			if (_dragMove != null)
			{
				_dragMove.X = p.X - _dragStart.X;
				_dragMove.Y = p.Y - _dragStart.Y;
			}
			HighlightGroupHead(p);
			if (_dragItem == null || _dragItem.IsFolder || _homeCanvas == null)
			{
				return;
			}
			FrameworkElement frameworkElement = TileAtElement(PointToCanvas(p), _dragTile);
			Item item = ((frameworkElement == null) ? null : (frameworkElement.Tag as Item));
			if (_dragCanSwap = item != null && !item.IsFolder && !string.Equals(item.Path, _dragItem.Path, StringComparison.OrdinalIgnoreCase) && SameGroup(_dragItem.Path, item.Path))
			{
				ShowSwapRing(frameworkElement);
				if (_dragTile != null)
				{
					_dragTile.Cursor = System.Windows.Input.Cursors.Hand;
				}
				return;
			}
			_dragTargetTile = null;
			ClearSwapRing();
			if (_dragTile != null)
			{
				_dragTile.Cursor = System.Windows.Input.Cursors.No;
			}
		}

		private void ShowSwapRing(FrameworkElement target)
		{
			if (_homeCanvas == null || target == null)
			{
				return;
			}
			try
			{
				if (_dragTargetTile != null && _dragTargetTile != target)
				{
					ResetSwapTarget(_dragTargetTile);
				}
				_dragTargetTile = target;
				if (target.RenderTransform == null)
				{
					target.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
					target.RenderTransform = new ScaleTransform(1.04, 1.04);
				}
				System.Windows.Point point = target.TransformToAncestor(_homeCanvas).Transform(new System.Windows.Point(0.0, 0.0));
				if (_dragRing == null)
				{
					_dragRing = new System.Windows.Shapes.Rectangle();
					_dragRing.RadiusX = 15.0;
					_dragRing.RadiusY = 15.0;
					_dragRing.StrokeThickness = 2.0;
					_dragRing.Stroke = new SolidColorBrush(Theme.A(240, Theme.Accent));
					_dragRing.Fill = new SolidColorBrush(Theme.A(26, Theme.Accent));
					_dragRing.IsHitTestVisible = false;
					System.Windows.Controls.Panel.SetZIndex(_dragRing, 250);
					_homeCanvas.Children.Add(_dragRing);
				}
				_dragRing.Width = target.ActualWidth + 8.0;
				_dragRing.Height = target.ActualHeight + 8.0;
				Canvas.SetLeft(_dragRing, point.X - 4.0);
				Canvas.SetTop(_dragRing, point.Y - 4.0);
			}
			catch
			{
			}
		}

		private void ClearSwapRing()
		{
			if (_dragRing != null)
			{
				if (_homeCanvas != null)
				{
					_homeCanvas.Children.Remove(_dragRing);
				}
				_dragRing = null;
			}
			if (_dragTargetTile != null)
			{
				ResetSwapTarget(_dragTargetTile);
				_dragTargetTile = null;
			}
		}

		private void ResetSwapTarget(FrameworkElement target)
		{
			if (target != null)
			{
				target.RenderTransform = null;
				System.Windows.Controls.Panel.SetZIndex(target, 0);
			}
		}

		private void CleanupTileDrag(FrameworkElement tile)
		{
			ClearSwapRing();
			if (_dragSlot != null && _homeCanvas != null)
			{
				_homeCanvas.Children.Remove(_dragSlot);
			}
			_dragSlot = null;
			_dragTargetTile = null;
			_dragCanSwap = false;
			RestoreFooterHint();
			ResetTileDragVisual(tile);
		}

		private void AnimateTileBack(FrameworkElement tile)
		{
			ClearSwapRing();
			if (_dragSlot != null && _homeCanvas != null)
			{
				_homeCanvas.Children.Remove(_dragSlot);
			}
			_dragSlot = null;
			_dragTargetTile = null;
			_dragCanSwap = false;
			RestoreFooterHint();
			if (tile == null)
			{
				return;
			}
			if (tile.Cursor != null)
			{
				tile.Cursor = System.Windows.Input.Cursors.Hand;
			}
			if (_dragMove == null)
			{
				ResetTileDragVisual(tile);
				return;
			}
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(190.0));
			DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(190.0));
			CubicEase cubicEase = new CubicEase();
			cubicEase.EasingMode = EasingMode.EaseOut;
			doubleAnimation.EasingFunction = cubicEase;
			doubleAnimation2.EasingFunction = cubicEase;
			doubleAnimation.Completed += delegate
			{
				ResetTileDragVisual(tile);
			};
			_dragMove.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
			_dragMove.BeginAnimation(TranslateTransform.YProperty, doubleAnimation2);
			DoubleAnimation animation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(190.0));
			tile.BeginAnimation(UIElement.OpacityProperty, animation);
		}

		private void ResetTileDragVisual(FrameworkElement tile)
		{
			if (tile != null)
			{
				tile.BeginAnimation(UIElement.OpacityProperty, null);
				tile.Opacity = 1.0;
				tile.Effect = null;
				tile.RenderTransform = null;
				System.Windows.Controls.Panel.SetZIndex(tile, 0);
				tile.Cursor = System.Windows.Input.Cursors.Hand;
				if (_dragTileLabel != null)
				{
					_dragTileLabel.Visibility = Visibility.Visible;
					_dragTileLabel = null;
				}
				_dragMove = null;
			}
		}

		private void SetFooterHint(string text)
		{
			if (_footerHint != null)
			{
				if (_dragFooterBase == null)
				{
					_dragFooterBase = _footerHint.Text;
				}
				_footerHint.Text = text;
			}
		}

		private void RestoreFooterHint()
		{
			if (_footerHint != null && _dragFooterBase != null)
			{
				_footerHint.Text = _dragFooterBase;
				_dragFooterBase = null;
			}
		}

		private bool SameGroup(string pathA, string pathB)
		{
			if (GroupIndexOfPath(pathA) >= 0)
			{
				return GroupIndexOfPath(pathA) == GroupIndexOfPath(pathB);
			}
			return false;
		}

		private int GroupIndexOfPath(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return -1;
			}
			for (int i = 0; i < _cfg.Groups.Count; i++)
			{
				foreach (string item in _cfg.Groups[i].Items)
				{
					if (string.Equals(item, path, StringComparison.OrdinalIgnoreCase))
					{
						return i;
					}
				}
			}
			return -1;
		}

		private static bool GroupHasPath(GroupDef group, string path)
		{
			if (group == null || string.IsNullOrEmpty(path))
			{
				return false;
			}
			foreach (string item in group.Items)
			{
				if (string.Equals(item, path, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}

		private bool SwapInGroup(string pathA, string pathB)
		{
			if (string.IsNullOrEmpty(pathA) || string.IsNullOrEmpty(pathB) || string.Equals(pathA, pathB, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			foreach (GroupDef group in _cfg.Groups)
			{
				int num = -1;
				int num2 = -1;
				for (int i = 0; i < group.Items.Count; i++)
				{
					if (string.Equals(group.Items[i], pathA, StringComparison.OrdinalIgnoreCase))
					{
						num = i;
					}
					else if (string.Equals(group.Items[i], pathB, StringComparison.OrdinalIgnoreCase))
					{
						num2 = i;
					}
				}
				if (num >= 0 && num2 >= 0)
				{
					string value = group.Items[num];
					group.Items[num] = group.Items[num2];
					group.Items[num2] = value;
					ConfigStore.Save(_cfg);
					return true;
				}
			}
			return false;
		}

		private System.Windows.Point PointToCanvas(System.Windows.Point p)
		{
			try
			{
				if (_homeCanvas != null)
				{
					return TranslatePoint(p, _homeCanvas);
				}
			}
			catch
			{
			}
			return p;
		}

		private FrameworkElement TileAtElement(System.Windows.Point p, FrameworkElement except)
		{
			if (_homeCanvas == null)
			{
				return null;
			}
			foreach (UIElement child in _homeCanvas.Children)
			{
				if (!(child is FrameworkElement frameworkElement) || frameworkElement == except || !(frameworkElement.Tag is Item))
				{
					continue;
				}
				try
				{
					if (new Rect(frameworkElement.TransformToAncestor(_homeCanvas).Transform(new System.Windows.Point(0.0, 0.0)), new System.Windows.Size(frameworkElement.ActualWidth, frameworkElement.ActualHeight)).Contains(p))
					{
						return frameworkElement;
					}
				}
				catch
				{
				}
			}
			return null;
		}

		private Item TileAtExcept(System.Windows.Point p, FrameworkElement except)
		{
			FrameworkElement frameworkElement = TileAtElement(p, except);
			if (frameworkElement != null)
			{
				return frameworkElement.Tag as Item;
			}
			return null;
		}

		private void MoveIntoFolder(Item item, Item folder)
		{
			if (item != null && folder != null && folder.IsFolder && !item.IsFolder && folder.FolderIndex >= 0 && folder.FolderIndex < _cfg.Folders.Count && item.Cfg != null)
			{
				_cfg.Pins.Remove(item.Cfg);
				_cfg.Folders[folder.FolderIndex].Items.Add(item.Cfg);
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private void MoveToTag(Item item, int tagIndex)
		{
			if (item == null || item.Cfg == null || tagIndex < 0 || tagIndex >= _cfg.Tags.Count)
			{
				return;
			}
			string path = item.Cfg.Path;
			TagDef tagDef = _cfg.Tags[tagIndex];
			foreach (ItemCfg item2 in tagDef.Items)
			{
				if (item2.Path == path)
				{
					RebuildTiles();
					return;
				}
			}
			_cfg.Pins.Remove(item.Cfg);
			ItemCfg itemCfg = new ItemCfg();
			itemCfg.Path = item.Cfg.Path;
			itemCfg.Span = item.Cfg.Span;
			tagDef.Items.Add(itemCfg);
			ConfigStore.Save(_cfg);
			RebuildTiles();
			if (_tagOpen == tagIndex)
			{
				ShowTagPanel(tagIndex);
			}
			RefreshTagRail();
		}

		private void MoveFolderItem(string path, int delta)
		{
			if (_openFolderIdx < 0 || _openFolderIdx >= _cfg.Folders.Count)
			{
				return;
			}
			FolderDef folderDef = _cfg.Folders[_openFolderIdx];
			int num = -1;
			for (int i = 0; i < folderDef.Items.Count; i++)
			{
				if (string.Equals(folderDef.Items[i].Path, path, StringComparison.OrdinalIgnoreCase))
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				return;
			}
			int num2 = num + delta;
			if (num2 < 0 || num2 >= folderDef.Items.Count)
			{
				return;
			}
			ItemCfg item = folderDef.Items[num];
			folderDef.Items.RemoveAt(num);
			folderDef.Items.Insert(num2, item);
			ConfigStore.Save(_cfg);
			RebuildTiles();
			foreach (Item item2 in BuildHomeItems())
			{
				if (item2.IsFolder && item2.FolderIndex == _openFolderIdx)
				{
					OpenFolder(item2);
					break;
				}
			}
		}

		private void SetItemSpan(Item it, int span)
		{
			if (it != null && it.Cfg != null)
			{
				it.Cfg.Span = span;
				it.Cfg.X = -1.0;
				it.Cfg.Y = -1.0;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private void SetFolderSpan(int index, int span)
		{
			if (index >= 0 && index < _cfg.Folders.Count)
			{
				_cfg.Folders[index].Span = span;
				_cfg.Folders[index].X = -1.0;
				_cfg.Folders[index].Y = -1.0;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
		}

		private FrameworkElement BuildTile(Item it)
		{
			int num = ((it.Span < 1) ? 1 : ((it.Span > 3) ? 3 : it.Span));
			double num2 = CellW * (double)num - 26.0;
			double num3 = CellW * (double)num - 8.0;
			Border b = new Border();
			b.Width = num3;
			b.CornerRadius = new CornerRadius(16.0);
			b.Margin = new Thickness(1.0, 2.0, 1.0, 2.0);
			b.Padding = new Thickness(2.0, 6.0, 2.0, 4.0);
			b.Background = System.Windows.Media.Brushes.Transparent;
			b.Cursor = System.Windows.Input.Cursors.Hand;
			StackPanel stackPanel = new StackPanel();
			stackPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			if (it.IsFolder)
			{
				stackPanel.Children.Add(BuildFolderGlyph(it, num2));
			}
			else
			{
				System.Windows.Controls.Image image = new System.Windows.Controls.Image();
				image.Source = IconCache.GetSized(it.Path, num2, DpiX);
				image.Width = num2;
				image.Height = num2;
				image.Stretch = Stretch.Uniform;
				image.Clip = new RectangleGeometry(new Rect(0.0, 0.0, num2, num2), num2 * 0.22, num2 * 0.22);
				RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.LowQuality);
				stackPanel.Children.Add(image);
			}
			TextBlock textBlock = new TextBlock();
			textBlock.Text = it.Name;
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Candara, Microsoft YaHei UI");
			textBlock.Foreground = new SolidColorBrush(Theme.TextPrimary);
			textBlock.TextAlignment = TextAlignment.Center;
			textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
			textBlock.Width = num3 - 6.0;
			textBlock.Margin = new Thickness(0.0, 7.0, 0.0, 1.0);
			stackPanel.Children.Add(textBlock);
			b.Child = stackPanel;
			b.Tag = it;
			b.MouseEnter += delegate
			{
				b.Background = new SolidColorBrush(Theme.TileHover);
			};
			b.MouseLeave += delegate
			{
				b.Background = System.Windows.Media.Brushes.Transparent;
			};
			Item captured = it;
			b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
			{
				if (!_inFolderPage)
				{
					e.Handled = true;
					_dragItem = captured;
					_dragTile = b;
					_dragStart = e.GetPosition(this);
					_dragOffset = e.GetPosition(b);
					_dragFromX = Canvas.GetLeft(b);
					_dragFromY = Canvas.GetTop(b);
					_dragging = false;
					b.CaptureMouse();
				}
			};
			b.MouseMove += delegate(object s, System.Windows.Input.MouseEventArgs e)
			{
				if (_dragTile == b && e.LeftButton == MouseButtonState.Pressed)
				{
					System.Windows.Point position4 = e.GetPosition(this);
					if (!_dragging && (Math.Abs(position4.X - _dragStart.X) > 6.0 || Math.Abs(position4.Y - _dragStart.Y) > 6.0))
					{
						BeginTileDrag(b);
					}
					if (_dragging)
					{
						UpdateTileDrag(position4);
					}
				}
			};
			b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				b.ReleaseMouseCapture();
				if (!_dragging)
				{
					_dragTile = null;
					_dragItem = null;
					ResetTileDragVisual(b);
					if (captured.IsFolder)
					{
						OpenFolder(captured);
					}
					else
					{
						Launch(captured.Path);
					}
				}
				else
				{
					_dragging = false;
					ClearGroupHeadHighlight();
					System.Windows.Point position = e.GetPosition(this);
					bool flag = false;
					if (_dragCanSwap && _dragTargetTile != null && _dragItem != null && _dragTargetTile.Tag is Item item && SwapInGroup(_dragItem.Path, item.Path))
					{
						Program.Log("swap " + captured.Name + " <-> " + item.Name);
						flag = true;
					}
					if (!flag && _dragItem != null && !_dragItem.IsFolder)
					{
						GroupDef groupDef = GroupUnderPoint(position);
						if (groupDef != null && !GroupHasPath(groupDef, _dragItem.Path))
						{
							MoveItemToGroup(_dragItem, groupDef);
							flag = true;
						}
					}
					if (!flag && _dragItem != null && _tagRail != null && !_dragItem.IsFolder)
					{
						for (int i = 0; i < _tagRail.Children.Count && i < _cfg.Tags.Count; i++)
						{
							if (_tagRail.Children[i] is FrameworkElement frameworkElement)
							{
								System.Windows.Point position2 = e.GetPosition(frameworkElement);
								if (position2.X >= 0.0 && position2.Y >= 0.0 && position2.X <= frameworkElement.ActualWidth && position2.Y <= frameworkElement.ActualHeight)
								{
									MoveToTag(_dragItem, i);
									flag = true;
									break;
								}
							}
						}
					}
					if (!flag && _dragItem != null && _tagOpen >= 0 && _tagPanel != null && _tagPanel.Visibility == Visibility.Visible && !_dragItem.IsFolder)
					{
						System.Windows.Point position3 = e.GetPosition(_tagPanel);
						if (position3.X >= 0.0 && position3.Y >= 0.0 && position3.X <= _tagPanel.ActualWidth && position3.Y <= _tagPanel.ActualHeight)
						{
							MoveToTag(_dragItem, _tagOpen);
							flag = true;
						}
					}
					if (!flag && _dragItem != null && !_dragItem.IsFolder)
					{
						Item item2 = TileAtExcept(PointToCanvas(position), b);
						if (item2 != null && item2.IsFolder)
						{
							MoveIntoFolder(_dragItem, item2);
							flag = true;
						}
					}
					if (flag)
					{
						CleanupTileDrag(b);
						_dragItem = null;
						_dragTile = null;
						RebuildTiles();
					}
					else
					{
						Program.Log("drag reject " + captured.Name);
						_dragItem = null;
						_dragTile = null;
						AnimateTileBack(b);
					}
				}
			};
			b.MouseRightButtonUp += delegate(object s2, MouseButtonEventArgs e2)
			{
				e2.Handled = true;
				ShowItemMenu(captured, b);
			};
			if (!it.IsFolder)
			{
				b.ToolTip = it.Path;
			}
			return b;
		}

		private FrameworkElement BuildFolderGlyph(Item it, double sz)
		{
			Border border = new Border();
			border.Width = sz;
			border.Height = sz;
			border.CornerRadius = new CornerRadius(sz * 0.24);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.BorderThickness = new Thickness(1.0);
			border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(56, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			UniformGrid uniformGrid = new UniformGrid();
			uniformGrid.Rows = 3;
			uniformGrid.Columns = 3;
			uniformGrid.Margin = new Thickness(sz * 0.12);
			double num = sz * 0.24;
			double num2 = num * 0.22;
			for (int i = 0; i < 9; i++)
			{
				if (i < it.Children.Count)
				{
					System.Windows.Controls.Image image = new System.Windows.Controls.Image();
					image.Source = it.Children[i].Icon;
					image.Width = num;
					image.Height = num;
					image.Stretch = Stretch.Uniform;
					image.Margin = new Thickness(0.8);
					image.Clip = new RectangleGeometry(new Rect(0.0, 0.0, num, num), num2, num2);
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
					uniformGrid.Children.Add(image);
				}
				else
				{
					uniformGrid.Children.Add(new Border());
				}
			}
			border.Child = uniformGrid;
			return border;
		}

		private void OpenFolder(Item folder)
		{
			_inFolderPage = true;
			_openFolderIdx = folder.FolderIndex;
			_folderWrap.Children.Clear();
			_folderTitle.Text = folder.Name + "   ·   " + folder.Children.Count;
			List<string> list = new List<string>();
			foreach (TagDef tag in _cfg.Tags)
			{
				foreach (ItemCfg item4 in tag.Items)
				{
					list.Add(item4.Path);
				}
				foreach (TagFolder folder2 in tag.Folders)
				{
					foreach (ItemCfg item5 in folder2.Items)
					{
						list.Add(item5.Path);
					}
				}
			}
			foreach (Item child in folder.Children)
			{
				if (!list.Contains(child.Path))
				{
					_folderWrap.Children.Add(BuildTile(child));
				}
			}
			if (!_fHooked && _folderWrap != null)
			{
				_fHooked = true;
				_folderWrap.AddHandler(UIElement.MouseLeftButtonDownEvent, (MouseButtonEventHandler)delegate(object s0, MouseButtonEventArgs e0)
				{
					_fDrag = false;
					_fTile = null;
					_fStart = e0.GetPosition(this);
					foreach (UIElement child2 in _folderWrap.Children)
					{
						if (child2 is FrameworkElement frameworkElement3)
						{
							System.Windows.Point position3 = e0.GetPosition(frameworkElement3);
							if (position3.X >= 0.0 && position3.Y >= 0.0 && position3.X <= frameworkElement3.ActualWidth && position3.Y <= frameworkElement3.ActualHeight)
							{
								_fTile = frameworkElement3;
								break;
							}
						}
					}
				}, handledEventsToo: true);
				_folderWrap.AddHandler(UIElement.MouseMoveEvent, (System.Windows.Input.MouseEventHandler)delegate(object s0, System.Windows.Input.MouseEventArgs e0)
				{
					if (_fTile != null && e0.LeftButton == MouseButtonState.Pressed)
					{
						System.Windows.Point position2 = e0.GetPosition(this);
						if (!_fDrag && (Math.Abs(position2.X - _fStart.X) > 5.0 || Math.Abs(position2.Y - _fStart.Y) > 5.0))
						{
							_fDrag = true;
							_fTile.Opacity = 0.5;
							_folderWrap.CaptureMouse();
						}
					}
				}, handledEventsToo: true);
				_folderWrap.AddHandler(UIElement.MouseLeftButtonUpEvent, (MouseButtonEventHandler)delegate(object s0, MouseButtonEventArgs e0)
				{
					_folderWrap.ReleaseMouseCapture();
					if (!_fDrag || _fTile == null)
					{
						_fDrag = false;
					}
					else
					{
						_fDrag = false;
						FrameworkElement fTile = _fTile;
						fTile.Opacity = 1.0;
						Item item = fTile.Tag as Item;
						FrameworkElement frameworkElement = null;
						foreach (UIElement child3 in _folderWrap.Children)
						{
							if (child3 is FrameworkElement frameworkElement2 && frameworkElement2 != fTile)
							{
								System.Windows.Point position = e0.GetPosition(frameworkElement2);
								if (position.X >= 0.0 && position.Y >= 0.0 && position.X <= frameworkElement2.ActualWidth && position.Y <= frameworkElement2.ActualHeight)
								{
									frameworkElement = frameworkElement2;
									break;
								}
							}
						}
						if (item != null && frameworkElement != null && frameworkElement.Tag is Item item2 && _openFolderIdx >= 0 && _openFolderIdx < _cfg.Folders.Count)
						{
							FolderDef folderDef = _cfg.Folders[_openFolderIdx];
							int num = -1;
							int num2 = -1;
							for (int i = 0; i < folderDef.Items.Count; i++)
							{
								if (string.Equals(folderDef.Items[i].Path, item.Path, StringComparison.OrdinalIgnoreCase))
								{
									num = i;
								}
								if (string.Equals(folderDef.Items[i].Path, item2.Path, StringComparison.OrdinalIgnoreCase))
								{
									num2 = i;
								}
							}
							if (num >= 0 && num2 >= 0 && num != num2)
							{
								ItemCfg item3 = folderDef.Items[num];
								folderDef.Items.RemoveAt(num);
								folderDef.Items.Insert(num2, item3);
								ConfigStore.Save(_cfg);
								RebuildTiles();
								foreach (Item item6 in BuildHomeItems())
								{
									if (item6.IsFolder && item6.FolderIndex == _openFolderIdx)
									{
										OpenFolder(item6);
										break;
									}
								}
							}
						}
					}
				}, handledEventsToo: true);
			}
			_folderPage.Visibility = Visibility.Visible;
			_folderPage.IsHitTestVisible = true;
			_homePage.IsHitTestVisible = false;
			Fade(_folderPage, 1.0, 190, 0);
			Slide((TranslateTransform)_folderPage.RenderTransform, 26.0, 0.0, 230, overshoot: false);
			Fade(_homePage, 0.0, 140, 0);
			Slide((TranslateTransform)_homePage.RenderTransform, 0.0, -22.0, 230, overshoot: false);
			DispatcherTimer hide = new DispatcherTimer();
			hide.Interval = TimeSpan.FromMilliseconds(220.0);
			hide.Tick += delegate
			{
				hide.Stop();
				if (_folderPage.Visibility == Visibility.Visible)
				{
					_homePage.Visibility = Visibility.Collapsed;
				}
			};
			hide.Start();
		}

		private void CloseFolder()
		{
			_inFolderPage = false;
			if (_folderPage.Visibility == Visibility.Visible)
			{
				_folderPage.IsHitTestVisible = false;
				_homePage.IsHitTestVisible = true;
				_homePage.Visibility = Visibility.Visible;
				Fade(_folderPage, 0.0, 140, 0);
				Slide((TranslateTransform)_folderPage.RenderTransform, 0.0, 26.0, 200, overshoot: false);
				Fade(_homePage, 1.0, 200, 0);
				Slide((TranslateTransform)_homePage.RenderTransform, -22.0, 0.0, 230, overshoot: false);
			}
		}

		private static void Fade(UIElement el, double to, int ms, int delay)
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms));
			doubleAnimation.BeginTime = TimeSpan.FromMilliseconds(delay);
			doubleAnimation.EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			el.BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}

		private static void Slide(TranslateTransform tt, double from, double to, int ms, bool overshoot)
		{
			tt.X = from;
			DoubleAnimation doubleAnimation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms));
			object obj = (overshoot ? ((EasingFunctionBase)new BackEase
			{
				Amplitude = 0.35,
				EasingMode = EasingMode.EaseOut
			}) : ((EasingFunctionBase)new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			}));
			doubleAnimation.EasingFunction = (IEasingFunction)obj;
			tt.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
		}

		public void OpenFromEdge()
		{
			if (_open)
			{
				return;
			}
			try
			{
				if (_busy)
				{
					DispatcherTimer t = new DispatcherTimer();
					t.Interval = TimeSpan.FromMilliseconds(120.0);
					t.Tick += delegate
					{
						t.Stop();
						OpenFromEdge();
					};
					t.Start();
				}
				else
				{
					Open();
				}
			}
			catch
			{
			}
		}

		public void CancelAutoClose()
		{
			_closeTimer.Stop();
		}

		private void UpdateClickCatcher()
		{
			if (_clickCatcher != null)
			{
				bool flag = _open && (_cfg.CloseOnOutside || _menuOpen);
				_clickCatcher.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			}
		}

		public void Open()
		{
			if (_open || _busy)
			{
				return;
			}
			if (_root == null)
			{
				ComputeWorkArea();
				InitLayout();
			}
			_open = true;
			_busy = true;
			try
			{
				OpenCore();
			}
			catch (Exception ex)
			{
				Program.Log("Open failed: " + ex);
				_busy = false;
			}
		}

		private void OpenCore()
		{
			if (_tab != null)
			{
				_tab.HideNow();
			}
			try
			{
				PruneMissingItems();
			}
			catch
			{
			}
			ApplyOpenBounds();
			Show();
			UpdateClickCatcher();
			Native.KeepTopmost(new WindowInteropHelper(this).Handle);
			bool flag = _cfg.AnimMode == 3;
			PanelFx fx = FxFor(_cfg.AnimMode);
			if (_cfg.MusicPanel && _music != null)
			{
				_music.SetVeil(VeilAlpha() + 10);
				double num = Math.Max(0.0, base.ActualWidth - 372.0 * MusicPanel.S - 18.0);
				_music.SetPos(num, 26.0);
				if (flag)
				{
					double left = num;
					DelayedShow(240, delegate
					{
						if (_cfg.MusicPanel && _music != null && !_music.IsShown)
						{
							_music.Show(left, 26.0, this, PanelFx.Fade);
						}
					});
				}
				else
				{
					_music.Show(num, 26.0, this, fx);
				}
			}
			if (_cfg.QuickPanel && _quick != null)
			{
				if (flag)
				{
					DelayedShow(440, delegate
					{
						if (_cfg.QuickPanel && _quick != null && !_quick.IsShown)
						{
							ShowQuickPanel(PanelFx.Fade);
						}
					});
				}
				else
				{
					ShowQuickPanel(fx);
				}
			}
			ProbeGlassMode(force: true);
			UpdateWidgets();
			UpdateSpectrumWanted();
			ApplySpectrum();
			try
			{
				RefreshGlass();
			}
			catch
			{
			}
			_panelHost.CacheMode = new BitmapCache(1.0);
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			_panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
			_overlay.BeginAnimation(UIElement.OpacityProperty, null);
			_panelHost.BeginAnimation(UIElement.OpacityProperty, null);
			_shift.X = 0.0;
			_panelScale.ScaleX = 1.0;
			_panelScale.ScaleY = 1.0;
			_overlay.Opacity = 1.0;
			_panelHost.Opacity = 1.0;
			switch (_cfg.AnimMode)
			{
			case 3:
			{
				_overlay.Opacity = 1.0;
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(280.0));
				doubleAnimation2.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				};
				doubleAnimation2.Completed += delegate
				{
					_overlay.Opacity = 1.0;
				};
				_panelHost.BeginAnimation(UIElement.OpacityProperty, doubleAnimation2);
				_busy = false;
				_panelHost.CacheMode = null;
				break;
			}
			case 2:
				_shift.X = 0.0 - _panelW;
				_overlay.Opacity = 0.0;
				SlidePanelX(0.0 - _panelW, 0.0, 340, 10.0, delegate
				{
					_busy = false;
					_panelHost.CacheMode = null;
				});
				Fade(_overlay, 1.0, 240, 80);
				break;
			case 1:
			{
				_panelScale.ScaleX = 0.02;
				_panelScale.ScaleY = 1.0;
				_overlay.Opacity = 0.0;
				DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(320.0));
				doubleAnimation.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				};
				doubleAnimation.Completed += delegate
				{
					_busy = false;
					_panelHost.CacheMode = null;
				};
				_panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation);
				Fade(_overlay, 1.0, 260, 40);
				break;
			}
			default:
				_busy = false;
				_panelHost.CacheMode = null;
				break;
			}
		}

		private static PanelFx FxFor(int mode)
		{
			return mode switch
			{
				1 => PanelFx.Flip, 
				3 => PanelFx.Fade, 
				_ => PanelFx.Slide, 
			};
		}

		private void SlidePanelX(double from, double to, int ms, double overshoot, Action done)
		{
			DoubleAnimationUsingKeyFrames doubleAnimationUsingKeyFrames = new DoubleAnimationUsingKeyFrames();
			doubleAnimationUsingKeyFrames.Duration = TimeSpan.FromMilliseconds(ms);
			LinearDoubleKeyFrame keyFrame = new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero));
			EasingDoubleKeyFrame easingDoubleKeyFrame = new EasingDoubleKeyFrame(to + overshoot, KeyTime.FromPercent(0.62));
			easingDoubleKeyFrame.EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			EasingDoubleKeyFrame easingDoubleKeyFrame2 = new EasingDoubleKeyFrame(to, KeyTime.FromPercent(1.0));
			easingDoubleKeyFrame2.EasingFunction = new SineEase
			{
				EasingMode = EasingMode.EaseInOut
			};
			doubleAnimationUsingKeyFrames.KeyFrames.Add(keyFrame);
			doubleAnimationUsingKeyFrames.KeyFrames.Add(easingDoubleKeyFrame);
			doubleAnimationUsingKeyFrames.KeyFrames.Add(easingDoubleKeyFrame2);
			if (done != null)
			{
				doubleAnimationUsingKeyFrames.Completed += delegate
				{
					done();
				};
			}
			_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimationUsingKeyFrames);
		}

		private void DelayedShow(int ms, Action action)
		{
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromMilliseconds(ms);
			dispatcherTimer.Tick += delegate
			{
				dispatcherTimer.Stop();
				if (!_open)
				{
					return;
				}
				try
				{
					Program.Log("delayed show fire " + ms);
					action();
				}
				catch (Exception ex)
				{
					Program.Log("delayed show failed: " + ex.Message);
				}
			};
			dispatcherTimer.Start();
		}

		private void DelayedClose(int ms, Action action)
		{
			DispatcherTimer dispatcherTimer = new DispatcherTimer();
			dispatcherTimer.Interval = TimeSpan.FromMilliseconds(ms);
			dispatcherTimer.Tick += delegate
			{
				dispatcherTimer.Stop();
				try
				{
					action();
				}
				catch (Exception ex)
				{
					Program.Log("delayed close failed: " + ex.Message);
				}
			};
			dispatcherTimer.Start();
		}

		private void RefreshGlass()
		{
			ApplyGlassStrength();
			_glass.Background = (_glassOpaque ? OpaqueBackdrop() : FixedBackdrop());
		}

		public void CloseDrawer()
		{
			if (!_open || _busy)
			{
				return;
			}
			if (_exitArmed)
			{
				_exitArmed = false;
				if (_exitTimer != null)
				{
					_exitTimer.Stop();
				}
				ApplyExitButtonLook();
			}
			CloseFolder();
			_specWantShow = false;
			_specShown = false;
			if (_spec != null)
			{
				_spec.HidePanel();
			}
			HideTagPanel();
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			_panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
			_overlay.BeginAnimation(UIElement.OpacityProperty, null);
			_panelHost.BeginAnimation(UIElement.OpacityProperty, null);
			_panelHost.Opacity = 1.0;
			int animMode = _cfg.AnimMode;
			PanelFx fx = FxFor(animMode);
			Action finish = delegate
			{
				_open = false;
				ApplyClosedBounds();
				UpdateClickCatcher();
			};
			if (animMode == 0)
			{
				if (_music != null)
				{
					_music.Hide();
				}
				if (_quick != null)
				{
					_quick.Hide();
				}
				_shift.X = 0.0 - _panelW;
				_overlay.Opacity = 0.1;
				finish();
				return;
			}
			_panelHost.CacheMode = new BitmapCache(1.0);
			if (animMode == 3)
			{
				if (_quick != null)
				{
					_quick.Hide(PanelFx.Fade);
				}
				DelayedClose(150, delegate
				{
					if (_music != null)
					{
						_music.Hide(PanelFx.Fade);
					}
				});
				DelayedClose(300, delegate
				{
					AnimatePanelOut(fx, finish);
				});
			}
			else
			{
				if (_music != null)
				{
					_music.Hide(fx);
				}
				if (_quick != null)
				{
					_quick.Hide(fx);
				}
				AnimatePanelOut(fx, finish);
			}
		}

		private void AnimatePanelOut(PanelFx fx, Action finish)
		{
			switch (fx)
			{
			case PanelFx.Flip:
			{
				_panelScale.ScaleY = 1.0;
				DoubleAnimation doubleAnimation3 = new DoubleAnimation(0.02, TimeSpan.FromMilliseconds(280.0));
				doubleAnimation3.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation3.Completed += delegate
				{
					_panelScale.ScaleX = 1.0;
					_panelHost.CacheMode = null;
					finish();
				};
				_panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation3);
				break;
			}
			case PanelFx.Fade:
			{
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200.0));
				doubleAnimation2.Completed += delegate
				{
					_overlay.Opacity = 1.0;
					_panelHost.CacheMode = null;
					finish();
				};
				_overlay.BeginAnimation(UIElement.OpacityProperty, doubleAnimation2);
				break;
			}
			default:
			{
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.0 - _panelW, TimeSpan.FromMilliseconds(300.0));
				doubleAnimation.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation.Completed += delegate
				{
					_panelHost.CacheMode = null;
					finish();
				};
				_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
				Fade(_overlay, 0.1, 260, 40);
				break;
			}
			}
		}

		public void Toggle()
		{
			if (_open)
			{
				CloseDrawer();
			}
			else
			{
				Open();
			}
		}

		private void FadeNub(double to, int ms)
		{
			if (_nub != null)
			{
				DoubleAnimation animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms));
				_nub.BeginAnimation(UIElement.OpacityProperty, animation);
			}
		}

		private void StartCloseTimer()
		{
			_closeTimer.Stop();
			if (!_cfg.Pinned && _tagOpen < 0 && !_menuOpen && !_dragging && !_tagDragging && Mouse.LeftButton != MouseButtonState.Pressed && !CursorOverTagPanel())
			{
				_closeTimer.Start();
			}
		}

		private bool CursorOverTagPanel()
		{
			if (_tagPanel == null || _tagPanel.Visibility != 0)
			{
				return false;
			}
			try
			{
				System.Windows.Point position = Mouse.GetPosition(_tagPanel);
				return position.X >= 0.0 && position.Y >= 0.0 && position.X <= _tagPanel.ActualWidth && position.Y <= _tagPanel.ActualHeight;
			}
			catch
			{
				return false;
			}
		}

		private ImageSource CaptureForGlass()
		{
			Rect rect = ScreenUtil.WorkAreaDIP(this);
			double num = 1.0;
			double num2 = 1.0;
			try
			{
				PresentationSource presentationSource = PresentationSource.FromVisual(this);
				if (presentationSource != null && presentationSource.CompositionTarget != null)
				{
					System.Windows.Media.Matrix transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
					num = transformToDevice.M11;
					num2 = transformToDevice.M22;
				}
			}
			catch
			{
			}
			int sourceX = (int)Math.Round(rect.Left * num);
			int sourceY = (int)Math.Round(rect.Top * num2);
			int num3 = (int)Math.Round(_panelW * num);
			int num4 = (int)Math.Round(_panelH * num2);
			if (num3 < 8 || num4 < 8)
			{
				return null;
			}
			try
			{
				using Bitmap bitmap = new Bitmap(num3, num4, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				using (Graphics graphics = Graphics.FromImage(bitmap))
				{
					graphics.CopyFromScreen(sourceX, sourceY, 0, 0, new System.Drawing.Size(num3, num4), CopyPixelOperation.SourceCopy);
				}
				int num5 = Math.Max(8, num3 / 2);
				int num6 = Math.Max(8, num4 / 2);
				Bitmap bitmap2 = new Bitmap(num5, num6, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				using (Graphics graphics2 = Graphics.FromImage(bitmap2))
				{
					graphics2.InterpolationMode = InterpolationMode.Bilinear;
					graphics2.DrawImage(bitmap, new System.Drawing.Rectangle(0, 0, num5, num6));
				}
				bitmap.Dispose();
				BitmapData bitmapData = bitmap2.LockBits(new System.Drawing.Rectangle(0, 0, num5, num6), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				try
				{
					int stride = bitmapData.Stride;
					byte[] array = new byte[stride * num6];
					Marshal.Copy(bitmapData.Scan0, array, 0, array.Length);
					try
					{
						double num7 = (double)num5 / Math.Max(1.0, _panelW);
						RefractInPlace(array, num5, num6, 16.0 * num7, 26.0 * num7, -22.0 * num7);
					}
					catch
					{
					}
					BitmapSource bitmapSource = BitmapSource.Create(num5, num6, 96.0, 96.0, PixelFormats.Bgra32, null, array, stride);
					bitmapSource.Freeze();
					return BlurDown(bitmapSource, num5, num6, BlurRadius());
				}
				finally
				{
					bitmap2.UnlockBits(bitmapData);
				}
			}
			catch
			{
				return FallbackGlass();
			}
		}

		private static BitmapSource RenderElement(FrameworkElement el, int w, int h)
		{
			el.Width = w;
			el.Height = h;
			el.Measure(new System.Windows.Size(w, h));
			el.Arrange(new Rect(0.0, 0.0, w, h));
			el.UpdateLayout();
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(w, h, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(el);
			renderTargetBitmap.Freeze();
			return renderTargetBitmap;
		}

		private static void RefractInPlace(byte[] buf, int w, int h, double radius, double refractionHeight, double refractionAmount)
		{
			if (refractionHeight <= 0.0 || refractionAmount == 0.0)
			{
				return;
			}
			int num = w * 4;
			byte[] array = new byte[buf.Length];
			System.Buffer.BlockCopy(buf, 0, array, 0, buf.Length);
			double num2 = (double)w * 0.5;
			double num3 = (double)h * 0.5;
			double num4 = Math.Min(radius, Math.Min(num2, num3));
			double num5 = Math.Min(num4 * 1.5, Math.Min(num2, num3));
			int num6 = (int)Math.Ceiling(refractionHeight) + 2;
			for (int i = 0; i < h; i++)
			{
				bool flag = i < num6 || i >= h - num6;
				if (!flag && h - 2 * num6 <= 0)
				{
					flag = true;
				}
				double value = (double)i + 0.5 - num3;
				for (int j = 0; j < w; j++)
				{
					int num7 = j;
					if (!flag && j >= num6 && j < w - num6)
					{
						continue;
					}
					double value2 = (double)num7 + 0.5 - num2;
					double val = Math.Abs(value2) - (num2 - num4);
					double num8 = Math.Abs(value) - (num3 - num4);
					double num9 = Math.Sqrt(Math.Max(val, 0.0) * Math.Max(val, 0.0) + Math.Max(num8, 0.0) * Math.Max(num8, 0.0)) - num4;
					double num10 = Math.Min(Math.Max(val, num8), 0.0);
					double num11 = num9 + num10;
					if (0.0 - num11 >= refractionHeight)
					{
						continue;
					}
					double num12 = 1.0 + num11 / refractionHeight;
					if (num12 < 0.0)
					{
						num12 = 0.0;
					}
					double num13 = (1.0 - Math.Sqrt(Math.Max(0.0, 1.0 - num12 * num12))) * refractionAmount;
					double num14 = Math.Abs(value2) - (num2 - num5);
					double num15 = Math.Abs(value) - (num3 - num5);
					double num19;
					double num20;
					if (num14 >= 0.0 || num15 >= 0.0)
					{
						double num16 = Math.Max(num14, 0.0);
						double num17 = Math.Max(num15, 0.0);
						double num18 = Math.Sqrt(num16 * num16 + num17 * num17);
						if (num18 < 1E-06)
						{
							num16 = 0.0;
							num17 = 1.0;
							num18 = 1.0;
						}
						num19 = (double)Math.Sign(value2) * num16 / num18;
						num20 = (double)Math.Sign(value) * num17 / num18;
					}
					else
					{
						double num21 = ((num15 <= num14) ? 1.0 : 0.0);
						num19 = (double)Math.Sign(value2) * num21;
						num20 = (double)Math.Sign(value) * (1.0 - num21);
						if (num19 == 0.0 && num20 == 0.0)
						{
							num20 = 1.0;
						}
					}
					int num22 = (int)Math.Round((double)num7 + num13 * num19);
					int num23 = (int)Math.Round((double)i + num13 * num20);
					if (num22 < 0)
					{
						num22 = 0;
					}
					if (num22 >= w)
					{
						num22 = w - 1;
					}
					if (num23 < 0)
					{
						num23 = 0;
					}
					if (num23 >= h)
					{
						num23 = h - 1;
					}
					int num24 = i * num + num7 * 4;
					int num25 = num23 * num + num22 * 4;
					buf[num24] = array[num25];
					buf[num24 + 1] = array[num25 + 1];
					buf[num24 + 2] = array[num25 + 2];
					buf[num24 + 3] = byte.MaxValue;
				}
			}
		}

		private static ImageSource BlurDown(BitmapSource src, int w, int h, int radius)
		{
			if (radius <= 0)
			{
				return src;
			}
			int num = 10;
			int w2 = Math.Max(2, w / num);
			int h2 = Math.Max(2, h / num);
			System.Windows.Controls.Image obj = new System.Windows.Controls.Image
			{
				Source = src,
				Stretch = Stretch.Fill
			};
			double num2 = 1.0 + Math.Min(0.25, 24.0 / (double)Math.Max(1, w));
			obj.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
			obj.RenderTransform = new ScaleTransform(num2, num2);
			obj.Effect = new BlurEffect
			{
				KernelType = KernelType.Gaussian,
				Radius = 9.0,
				RenderingBias = RenderingBias.Quality
			};
			BitmapSource source = RenderElement(obj, w2, h2);
			System.Windows.Controls.Image obj2 = new System.Windows.Controls.Image
			{
				Source = source,
				Stretch = Stretch.Fill
			};
			RenderOptions.SetBitmapScalingMode(obj2, BitmapScalingMode.HighQuality);
			RenderOptions.SetEdgeMode(obj2, EdgeMode.Unspecified);
			return RenderElement(obj2, w, h);
		}

		private ImageSource FallbackGlass()
		{
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				System.Windows.Media.LinearGradientBrush brush = new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Color.FromRgb(30, 30, 38), System.Windows.Media.Color.FromRgb(16, 16, 20), 90.0);
				drawingContext.DrawRectangle(brush, null, new Rect(0.0, 0.0, _panelW, _panelH));
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap((int)_panelW, (int)_panelH, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			renderTargetBitmap.Freeze();
			return renderTargetBitmap;
		}

		private void Launch(string path)
		{
			StartTarget(path, asAdmin: false);
		}

		private void LaunchAdmin(string path)
		{
			StartTarget(path, asAdmin: true);
		}

		private void StartTarget(string path, bool asAdmin)
		{
			try
			{
				string text = path;
				string text2 = "";
				string text3 = null;
				if (path.ToLowerInvariant().EndsWith(".lnk"))
				{
					try
					{
						Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
						object target = Activator.CreateInstance(typeFromProgID);
						object obj = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, target, new object[1] { path });
						string text4 = obj.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, obj, null) as string;
						string text5 = obj.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, obj, null) as string;
						string text6 = obj.GetType().InvokeMember("WorkingDirectory", BindingFlags.GetProperty, null, obj, null) as string;
						if (!string.IsNullOrEmpty(text4))
						{
							text = text4;
							text2 = text5 ?? "";
							text3 = (string.IsNullOrEmpty(text6) ? System.IO.Path.GetDirectoryName(text4) : text6);
						}
					}
					catch (Exception ex)
					{
						Program.Log("lnk resolve failed: " + ex.Message);
					}
				}
				ProcessStartInfo processStartInfo = new ProcessStartInfo();
				if (asAdmin)
				{
					processStartInfo.FileName = text;
					if (!string.IsNullOrEmpty(text2))
					{
						processStartInfo.Arguments = text2;
					}
					if (!string.IsNullOrEmpty(text3))
					{
						processStartInfo.WorkingDirectory = text3;
					}
					processStartInfo.Verb = "runas";
				}
				else
				{
					processStartInfo.FileName = path;
				}
				processStartInfo.UseShellExecute = true;
				Process process = Process.Start(processStartInfo);
				Program.Log("launch " + path + " -> " + text + (asAdmin ? " (admin)" : "") + " pid=" + (process?.Id ?? 0));
				DispatcherTimer closeAfter = new DispatcherTimer();
				closeAfter.Interval = TimeSpan.FromMilliseconds(220.0);
				closeAfter.Tick += delegate
				{
					closeAfter.Stop();
					try
					{
						CloseDrawer();
					}
					catch
					{
					}
				};
				closeAfter.Start();
			}
			catch (Exception ex2)
			{
				Program.Log("launch FAILED " + path + ": " + ex2.Message);
			}
		}

		private void PruneMissingItems()
		{
			try
			{
				bool flag = false;
				foreach (GroupDef group in _cfg.Groups)
				{
					for (int num = group.Items.Count - 1; num >= 0; num--)
					{
						string text = group.Items[num];
						if (string.IsNullOrEmpty(text))
						{
							group.Items.RemoveAt(num);
							flag = true;
						}
						else if (!File.Exists(text) && !Directory.Exists(text))
						{
							group.Items.RemoveAt(num);
							flag = true;
							Program.Log("prune missing: " + text);
						}
					}
				}
				for (int num2 = _cfg.Pins.Count - 1; num2 >= 0; num2--)
				{
					string path = _cfg.Pins[num2].Path;
					if (string.IsNullOrEmpty(path) || (!File.Exists(path) && !Directory.Exists(path)))
					{
						_cfg.Pins.RemoveAt(num2);
						flag = true;
					}
				}
				foreach (FolderDef folder in _cfg.Folders)
				{
					for (int num3 = folder.Items.Count - 1; num3 >= 0; num3--)
					{
						string path2 = folder.Items[num3].Path;
						if (string.IsNullOrEmpty(path2) || (!File.Exists(path2) && !Directory.Exists(path2)))
						{
							folder.Items.RemoveAt(num3);
							flag = true;
						}
					}
				}
				if (flag)
				{
					ConfigStore.Save(_cfg);
					RebuildTiles();
				}
			}
			catch (Exception ex)
			{
				Program.Log("prune failed: " + ex.Message);
			}
		}

		private void RemoveItemFromPanel(Item it, bool alsoDeleteFile)
		{
			if (it == null || string.IsNullOrEmpty(it.Path))
			{
				return;
			}
			try
			{
				if (alsoDeleteFile)
				{
					switch (System.IO.Path.GetExtension(it.Path).ToLowerInvariant())
					{
					case ".lnk":
					case ".url":
					case ".appref-ms":
						if (System.Windows.MessageBox.Show(this, "确定删除快捷方式文件？\n" + it.Path + "\n\n只删除这个快捷方式，不会删除程序本体。", "删除快捷方式", MessageBoxButton.OKCancel, MessageBoxImage.Exclamation) != MessageBoxResult.OK)
						{
							return;
						}
						try
						{
							File.Delete(it.Path);
						}
						catch
						{
						}
						break;
					}
				}
				foreach (GroupDef group in _cfg.Groups)
				{
					for (int num = group.Items.Count - 1; num >= 0; num--)
					{
						if (string.Equals(group.Items[num], it.Path, StringComparison.OrdinalIgnoreCase))
						{
							group.Items.RemoveAt(num);
						}
					}
				}
				for (int num2 = _cfg.Pins.Count - 1; num2 >= 0; num2--)
				{
					if (string.Equals(_cfg.Pins[num2].Path, it.Path, StringComparison.OrdinalIgnoreCase))
					{
						_cfg.Pins.RemoveAt(num2);
					}
				}
				foreach (FolderDef folder in _cfg.Folders)
				{
					for (int num3 = folder.Items.Count - 1; num3 >= 0; num3--)
					{
						if (string.Equals(folder.Items[num3].Path, it.Path, StringComparison.OrdinalIgnoreCase))
						{
							folder.Items.RemoveAt(num3);
						}
					}
				}
				ConfigStore.Save(_cfg);
				Program.Log("removed from panel: " + it.Path + " deleteFile=" + alsoDeleteFile);
				RebuildTiles();
			}
			catch (Exception ex)
			{
				Program.Log("remove failed: " + ex.Message);
			}
		}

		private void OpenItemMenu(Item it, FrameworkElement anchor)
		{
			System.Windows.Controls.ContextMenu contextMenu = MakeMenu();
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
			menuItem.Header = "打开";
			menuItem.Click += delegate
			{
				if (it.IsFolder)
				{
					OpenFolder(it);
				}
				else
				{
					Launch(it.Path);
				}
			};
			contextMenu.Items.Add(menuItem);
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
			menuItem2.Header = "打开所在位置";
			menuItem2.Click += delegate
			{
				try
				{
					string text2 = ((!it.IsFolder) ? it.Path : ((it.Children.Count > 0) ? it.Children[0].Path : ""));
					if (!string.IsNullOrEmpty(text2))
					{
						Process.Start(new ProcessStartInfo
						{
							FileName = "explorer.exe",
							Arguments = "/select,\"" + text2 + "\"",
							UseShellExecute = true
						});
					}
				}
				catch
				{
				}
			};
			contextMenu.Items.Add(menuItem2);
			contextMenu.Items.Add(new Separator());
			System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
			menuItem3.Header = "从面板移除（不删文件）";
			menuItem3.Click += delegate
			{
				RemoveItemFromPanel(it, alsoDeleteFile: false);
			};
			contextMenu.Items.Add(menuItem3);
			if (!it.IsFolder)
			{
				System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem();
				menuItem4.Header = "删除快捷方式（连文件一起删）";
				menuItem4.Click += delegate
				{
					RemoveItemFromPanel(it, alsoDeleteFile: true);
				};
				contextMenu.Items.Add(menuItem4);
			}
			if (!it.IsFolder)
			{
				System.Windows.Controls.MenuItem menuItem5 = new System.Windows.Controls.MenuItem();
				menuItem5.Header = "以管理员身份运行";
				menuItem5.Click += delegate
				{
					LaunchAdmin(it.Path);
				};
				contextMenu.Items.Add(menuItem5);
			}
			if (!it.IsFolder && it.Cfg != null)
			{
				contextMenu.Items.Add(new Separator());
				System.Windows.Controls.MenuItem menuItem6 = new System.Windows.Controls.MenuItem();
				menuItem6.Header = "占位大小";
				for (int i = 1; i <= 3; i++)
				{
					int sv2 = i;
					System.Windows.Controls.MenuItem menuItem7 = new System.Windows.Controls.MenuItem();
					System.Windows.Controls.MenuItem menuItem8 = menuItem7;
					menuItem8.Header = i switch
					{
						2 => "2 × 2（大格子）", 
						1 => "1 × 1（普通）", 
						_ => "3 × 3（超大格子）", 
					};
					menuItem7.IsChecked = ((it.Cfg.Span <= 1) ? 1 : ((it.Cfg.Span >= 3) ? 3 : 2)) == i;
					menuItem7.Click += delegate
					{
						SetItemSpan(it, sv2);
					};
					menuItem6.Items.Add(menuItem7);
				}
				contextMenu.Items.Add(menuItem6);
			}
			else if (it.IsFolder && it.FolderIndex >= 0)
			{
				contextMenu.Items.Add(new Separator());
				System.Windows.Controls.MenuItem menuItem9 = new System.Windows.Controls.MenuItem();
				menuItem9.Header = "重命名文件夹";
				menuItem9.Click += delegate
				{
					if (it.FolderIndex >= 0 && it.FolderIndex < _cfg.Folders.Count)
					{
						string text = PromptWindow.Show(this, "重命名文件夹", _cfg.Folders[it.FolderIndex].Name);
						if (!string.IsNullOrEmpty(text))
						{
							_cfg.Folders[it.FolderIndex].Name = text.Trim();
							ConfigStore.Save(_cfg);
							RebuildTiles();
						}
					}
				};
				contextMenu.Items.Add(menuItem9);
				FolderDef folderDef = _cfg.Folders[it.FolderIndex];
				System.Windows.Controls.MenuItem menuItem10 = new System.Windows.Controls.MenuItem();
				menuItem10.Header = "占位大小";
				for (int j = 1; j <= 3; j++)
				{
					int sv = j;
					System.Windows.Controls.MenuItem menuItem11 = new System.Windows.Controls.MenuItem();
					System.Windows.Controls.MenuItem menuItem8 = menuItem11;
					menuItem8.Header = j switch
					{
						2 => "2 × 2（大格子）", 
						1 => "1 × 1（普通）", 
						_ => "3 × 3（超大格子）", 
					};
					menuItem11.IsChecked = ((folderDef.Span <= 1) ? 1 : ((folderDef.Span >= 3) ? 3 : 2)) == j;
					menuItem11.Click += delegate
					{
						SetFolderSpan(it.FolderIndex, sv);
					};
					menuItem10.Items.Add(menuItem11);
				}
				contextMenu.Items.Add(menuItem10);
				System.Windows.Controls.MenuItem menuItem12 = new System.Windows.Controls.MenuItem();
				menuItem12.Header = "解散文件夹（图标移回首页）";
				menuItem12.Click += delegate
				{
					if (it.FolderIndex >= 0 && it.FolderIndex < _cfg.Folders.Count)
					{
						FolderDef folderDef2 = _cfg.Folders[it.FolderIndex];
						_cfg.Pins.AddRange(folderDef2.Items);
						_cfg.Folders.RemoveAt(it.FolderIndex);
						ConfigStore.Save(_cfg);
						RebuildTiles();
					}
				};
				contextMenu.Items.Add(menuItem12);
			}
			_menuOpen = true;
			UpdateClickCatcher();
			contextMenu.Closed += delegate
			{
				_menuOpen = false;
				UpdateClickCatcher();
			};
			contextMenu.PlacementTarget = anchor;
			contextMenu.IsOpen = true;
		}

		private void ResortAll()
		{
			if (System.Windows.MessageBox.Show(this, "会按收纳规则重新分类所有图标，手动调整的顺序会丢失。\n\n继续吗？", "重新收纳", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK)
			{
				return;
			}
			List<string> list = new List<string>();
			foreach (GroupDef group in _cfg.Groups)
			{
				foreach (string item in group.Items)
				{
					if (!list.Contains(item))
					{
						list.Add(item);
					}
				}
			}
			_cfg.Groups.Clear();
			foreach (string item2 in list)
			{
				PickGroupFor(item2).Items.Add(item2);
			}
			ConfigStore.Save(_cfg);
			Program.Log("resort " + list.Count + " items -> " + _cfg.Groups.Count + " groups");
			RebuildTiles();
			ClosePanelMenu();
		}

		private void MoveItemToGroup(Item it, GroupDef target)
		{
			if (it == null || target == null || string.IsNullOrEmpty(it.Path))
			{
				return;
			}
			foreach (GroupDef group in _cfg.Groups)
			{
				for (int num = group.Items.Count - 1; num >= 0; num--)
				{
					if (string.Equals(group.Items[num], it.Path, StringComparison.OrdinalIgnoreCase))
					{
						group.Items.RemoveAt(num);
					}
				}
			}
			_cfg.Pins.RemoveAll((ItemCfg p) => string.Equals(p.Path, it.Path, StringComparison.OrdinalIgnoreCase));
			bool flag = false;
			foreach (string item in target.Items)
			{
				if (string.Equals(item, it.Path, StringComparison.OrdinalIgnoreCase))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				target.Items.Add(it.Path);
			}
			target.Expanded = true;
			ConfigStore.Save(_cfg);
			Program.Log("move " + it.Path + " -> " + target.Name);
			RebuildTiles();
		}

		private void HighlightGroupHead(System.Windows.Point p)
		{
			for (int i = 0; i < _groupHeads.Count; i++)
			{
				HeadRef headRef = _groupHeads[i];
				if (headRef.Host != null)
				{
					System.Windows.Point point = p;
					try
					{
						point = TranslatePoint(p, headRef.Host);
					}
					catch
					{
					}
					bool flag = point.X >= 0.0 && point.Y >= 0.0 && point.X <= headRef.Host.ActualWidth && point.Y <= headRef.Host.ActualHeight;
					headRef.Bg.Background = (flag ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue)) : System.Windows.Media.Brushes.Transparent);
				}
			}
		}

		private void ClearGroupHeadHighlight()
		{
			for (int i = 0; i < _groupHeads.Count; i++)
			{
				if (_groupHeads[i].Bg != null)
				{
					_groupHeads[i].Bg.Background = System.Windows.Media.Brushes.Transparent;
				}
			}
		}

		private GroupDef GroupUnderPoint(System.Windows.Point p)
		{
			for (int i = 0; i < _groupHeads.Count; i++)
			{
				HeadRef headRef = _groupHeads[i];
				if (headRef.Host != null)
				{
					System.Windows.Point point = p;
					try
					{
						point = TranslatePoint(p, headRef.Host);
					}
					catch
					{
					}
					if (point.X >= 0.0 && point.Y >= 0.0 && point.X <= headRef.Host.ActualWidth && point.Y <= headRef.Host.ActualHeight)
					{
						return headRef.G;
					}
				}
			}
			return null;
		}

		private void OpenMenu()
		{
			System.Windows.Controls.ContextMenu contextMenu = MakeMenu();
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
			menuItem.Header = "图标大小";
			double[] array = new double[4] { 40.0, 52.0, 66.0, 82.0 };
			string[] array2 = new string[4] { "小", "中", "大", "特大" };
			for (int i = 0; i < array.Length; i++)
			{
				double s = array[i];
				System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
				menuItem2.Header = array2[i] + "  (" + (int)s + "px)";
				menuItem2.IsChecked = Math.Abs(_cfg.IconSize - s) < 0.5;
				menuItem2.Click += delegate
				{
					_cfg.IconSize = s;
					ConfigStore.Save(_cfg);
					RebuildTiles();
				};
				menuItem.Items.Add(menuItem2);
			}
			contextMenu.Items.Add(menuItem);
			System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
			menuItem3.Header = "显示时钟";
			menuItem3.IsCheckable = true;
			menuItem3.IsChecked = _cfg.ShowClock;
			menuItem3.Click += delegate
			{
				_cfg.ShowClock = !_cfg.ShowClock;
				_clock.Visibility = ((!_cfg.ShowClock) ? Visibility.Collapsed : Visibility.Visible);
				_date.Visibility = ((!_cfg.ShowClock) ? Visibility.Collapsed : Visibility.Visible);
				ConfigStore.Save(_cfg);
			};
			contextMenu.Items.Add(menuItem3);
			System.Windows.Controls.MenuItem menuItem4 = new System.Windows.Controls.MenuItem();
			menuItem4.Header = "音乐面板（跟随系统播放器）";
			menuItem4.IsCheckable = true;
			menuItem4.IsChecked = _cfg.MusicPanel;
			menuItem4.Click += delegate
			{
				_cfg.MusicPanel = !_cfg.MusicPanel;
				ConfigStore.Save(_cfg);
				if (_music != null)
				{
					if (_cfg.MusicPanel && _open)
					{
						double num2 = Math.Max(0.0, base.ActualWidth - 372.0 * MusicPanel.S - 18.0);
						_music.SetPos(num2, 26.0);
						_music.Show(num2, 26.0, this);
					}
					else
					{
						_music.Hide();
					}
				}
			};
			contextMenu.Items.Add(menuItem4);
			System.Windows.Controls.MenuItem menuItem5 = new System.Windows.Controls.MenuItem();
			menuItem5.Header = "快速访问面板（常用文件夹 + 最近文件）";
			menuItem5.IsCheckable = true;
			menuItem5.IsChecked = _cfg.QuickPanel;
			menuItem5.Click += delegate
			{
				_cfg.QuickPanel = !_cfg.QuickPanel;
				ConfigStore.Save(_cfg);
				if (_quick != null)
				{
					if (_cfg.QuickPanel && _open)
					{
						ShowQuickPanel();
					}
					else
					{
						_quick.Hide();
					}
				}
			};
			contextMenu.Items.Add(menuItem5);
			System.Windows.Controls.MenuItem menuItem6 = new System.Windows.Controls.MenuItem();
			menuItem6.Header = "添加常用文件夹…";
			menuItem6.Click += delegate
			{
				if (_quick != null)
				{
					_quick.AddFolderDialog();
				}
			};
			contextMenu.Items.Add(menuItem6);
			contextMenu.Items.Add(new Separator());
			System.Windows.Controls.MenuItem menuItem7 = new System.Windows.Controls.MenuItem();
			menuItem7.Header = "显示 / 隐藏桌面图标";
			menuItem7.Click += delegate
			{
				try
				{
					IntPtr intPtr = Native.FindDefView();
					if (intPtr != IntPtr.Zero)
					{
						Native.SendMessage(intPtr, 273, (IntPtr)29698, IntPtr.Zero);
					}
				}
				catch
				{
				}
			};
			contextMenu.Items.Add(menuItem7);
			System.Windows.Controls.MenuItem menuItem8 = new System.Windows.Controls.MenuItem();
			menuItem8.Header = "图标重新排列（恢复网格）";
			menuItem8.Click += delegate
			{
				foreach (ItemCfg pin in _cfg.Pins)
				{
					pin.X = -1.0;
					pin.Y = -1.0;
				}
				foreach (FolderDef folder in _cfg.Folders)
				{
					folder.X = -1.0;
					folder.Y = -1.0;
				}
				ConfigStore.Save(_cfg);
				RebuildTiles();
			};
			contextMenu.Items.Add(menuItem8);
			System.Windows.Controls.MenuItem menuItem9 = new System.Windows.Controls.MenuItem();
			menuItem9.Header = "重新扫描桌面";
			menuItem9.Click += delegate
			{
				Cfg cfg = new Cfg
				{
					ConfigPath = _cfg.ConfigPath
				};
				try
				{
					ConfigStore.BuildDefault(cfg);
				}
				catch
				{
				}
				List<string> list = new List<string>();
				foreach (ItemCfg pin2 in _cfg.Pins)
				{
					list.Add(pin2.Path);
				}
				foreach (FolderDef folder2 in _cfg.Folders)
				{
					foreach (ItemCfg item in folder2.Items)
					{
						list.Add(item.Path);
					}
				}
				foreach (TagDef tag in _cfg.Tags)
				{
					foreach (ItemCfg item2 in tag.Items)
					{
						list.Add(item2.Path);
					}
					foreach (TagFolder folder3 in tag.Folders)
					{
						foreach (ItemCfg item3 in folder3.Items)
						{
							list.Add(item3.Path);
						}
					}
				}
				int num = 0;
				foreach (ItemCfg pin3 in cfg.Pins)
				{
					if (!string.IsNullOrEmpty(pin3.Path))
					{
						bool flag = false;
						foreach (string item4 in list)
						{
							if (string.Equals(item4, pin3.Path, StringComparison.OrdinalIgnoreCase))
							{
								flag = true;
								break;
							}
						}
						if (!flag)
						{
							_cfg.Pins.Add(pin3);
							list.Add(pin3.Path);
							num++;
						}
					}
				}
				foreach (FolderDef folder4 in cfg.Folders)
				{
					foreach (ItemCfg item5 in folder4.Items)
					{
						if (!string.IsNullOrEmpty(item5.Path))
						{
							bool flag2 = false;
							foreach (string item6 in list)
							{
								if (string.Equals(item6, item5.Path, StringComparison.OrdinalIgnoreCase))
								{
									flag2 = true;
									break;
								}
							}
							if (!flag2)
							{
								_cfg.Pins.Add(item5);
								list.Add(item5.Path);
								num++;
							}
						}
					}
				}
				ConfigStore.Save(_cfg);
				RebuildTiles();
			};
			contextMenu.Items.Add(menuItem9);
			System.Windows.Controls.MenuItem menuItem10 = new System.Windows.Controls.MenuItem();
			menuItem10.Header = "编辑配置 (drawer.json)";
			menuItem10.Click += delegate
			{
				try
				{
					Process.Start("notepad.exe", _cfg.ConfigPath);
				}
				catch
				{
				}
			};
			contextMenu.Items.Add(menuItem10);
			System.Windows.Controls.MenuItem menuItem11 = new System.Windows.Controls.MenuItem();
			menuItem11.Header = "开机自启（登录时）";
			menuItem11.IsCheckable = true;
			menuItem11.IsChecked = IsStartup();
			menuItem11.Click += delegate
			{
				try
				{
					StartupHelper.SetEnabled(!StartupHelper.IsEnabled());
				}
				catch
				{
				}
			};
			contextMenu.Items.Add(menuItem11);
			contextMenu.Items.Add(new Separator());
			System.Windows.Controls.MenuItem menuItem12 = new System.Windows.Controls.MenuItem();
			menuItem12.Header = "退出";
			menuItem12.Click += delegate
			{
				System.Windows.Application.Current.Shutdown();
			};
			contextMenu.Items.Add(menuItem12);
			_menuOpen = true;
			UpdateClickCatcher();
			contextMenu.Closed += delegate
			{
				_menuOpen = false;
				UpdateClickCatcher();
			};
			contextMenu.PlacementTarget = _glass;
			contextMenu.IsOpen = true;
		}

		private void ClosePanelMenu()
		{
			_sectionBody = null;
			if (_menuLayer != null)
			{
				_overlay.Children.Remove(_menuLayer);
				_menuLayer = null;
			}
			_menuOpen = false;
			UpdateClickCatcher();
		}

		private void OpenMenuInPanel()
		{
			ClosePanelMenu();
			_sectionBody = null;
			_menuOpen = true;
			UpdateClickCatcher();
			_menuLayer = new Canvas();
			_menuLayer.Width = _panelW;
			_menuLayer.Height = _panelH;
			System.Windows.Controls.Panel.SetZIndex(_menuLayer, 900);
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			rectangle.Width = _panelW;
			rectangle.Height = _panelH;
			rectangle.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
			rectangle.MouseLeftButtonUp += delegate
			{
				ClosePanelMenu();
			};
			_menuLayer.Children.Add(rectangle);
			Border border = new Border();
			border.Width = 268.0;
			border.CornerRadius = new CornerRadius(14.0);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, 22, 22, 30));
			border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(80, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.BorderThickness = new Thickness(1.0);
			border.Padding = new Thickness(6.0);
			ScrollViewer scrollViewer = new ScrollViewer();
			scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
			scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
			scrollViewer.MaxHeight = Math.Max(420.0, _panelH - 140.0);
			SmoothScroll.Attach(scrollViewer);
			object obj = (scrollViewer.Content = new StackPanel());
			StackPanel list = (StackPanel)obj;
			border.Child = scrollViewer;
			AddMenuItem(list, "＋ 新建分类", delegate
			{
				AddGroup();
			}, isChecked: false);
			AddMenuSection(list, "添加图标", _cfg.Groups.Count + " 个分类");
			foreach (GroupDef group in _cfg.Groups)
			{
				GroupDef agLocal = group;
				AddMenuItem(list, "＋ 加入 " + agLocal.Name, delegate
				{
					AddIconToGroup(agLocal);
				}, isChecked: false);
			}
			AddMenuSection(list, "图标排序", (_cfg.IconSort == 0) ? "拖入顺序" : "名称 A→Z");
			AddMenuItem(list, "按拖入顺序", delegate
			{
				_cfg.IconSort = 0;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, _cfg.IconSort == 0);
			AddMenuItem(list, "按名称 A→Z", delegate
			{
				_cfg.IconSort = 1;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, _cfg.IconSort == 1);
			AddMenuSection(list, "图标大小", ((int)_cfg.IconSize).ToString());
			double[] array = new double[4] { 40.0, 52.0, 66.0, 82.0 };
			string[] array2 = new string[4] { "小 (40)", "中 (52)", "大 (66)", "特大 (82)" };
			for (int i = 0; i < array.Length; i++)
			{
				double sz = array[i];
				AddMenuItem(list, array2[i], delegate
				{
					_cfg.IconSize = sz;
					ConfigStore.Save(_cfg);
					RebuildTiles();
				}, Math.Abs(_cfg.IconSize - sz) < 0.5);
			}
			AddMenuSection(list, "分类栏排序", (_cfg.GroupSort == 0) ? "创建时间" : ((_cfg.GroupSort == 1) ? "名称 A→Z" : "手动"));
			AddMenuItem(list, "按创建时间", delegate
			{
				_cfg.GroupSort = 0;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, _cfg.GroupSort == 0);
			AddMenuItem(list, "按名称 A→Z", delegate
			{
				_cfg.GroupSort = 1;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, _cfg.GroupSort == 1);
			AddMenuItem(list, "手动（拖动分类标题排序）", delegate
			{
				_cfg.GroupSort = 2;
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, _cfg.GroupSort == 2);
			AddMenuItem(list, "按规则重新收纳所有图标", delegate
			{
				ResortAll();
			}, isChecked: false);
			AddMenuSection(list, "透明效果", (_cfg.GlassMode == 0) ? "自动" : ((_cfg.GlassMode == 1) ? "始终透明" : "纯色底"));
			AddMenuItem(list, "自动（只有桌面时透明）", delegate
			{
				_cfg.GlassMode = 0;
				ConfigStore.Save(_cfg);
				ProbeGlassMode(force: true);
			}, _cfg.GlassMode == 0);
			AddMenuItem(list, "始终透明", delegate
			{
				_cfg.GlassMode = 1;
				ConfigStore.Save(_cfg);
				ProbeGlassMode(force: true);
			}, _cfg.GlassMode == 1);
			AddMenuItem(list, "关闭透明（纯色底）", delegate
			{
				_cfg.GlassMode = 2;
				ConfigStore.Save(_cfg);
				ProbeGlassMode(force: true);
			}, _cfg.GlassMode == 2);
			AddMenuSection(list, "主题", (_cfg.ThemeMode == 1) ? "深色" : "浅色");
			AddMenuItem(list, "浅色", delegate
			{
				_cfg.ThemeMode = 0;
				ConfigStore.Save(_cfg);
				ApplyTheme(rebuild: true);
			}, _cfg.ThemeMode == 0);
			AddMenuItem(list, "深色", delegate
			{
				_cfg.ThemeMode = 1;
				ConfigStore.Save(_cfg);
				ApplyTheme(rebuild: true);
			}, _cfg.ThemeMode == 1);
			AddThemeColorRow(list);
			AddMenuSection(list, "音频条", (_cfg.SpectrumMode == 0) ? "模拟跳动" : "跟拍跳动");
			AddMenuItem(list, "模拟跳动（低负载）", delegate
			{
				_cfg.SpectrumMode = 0;
				ConfigStore.Save(_cfg);
			}, _cfg.SpectrumMode == 0);
			AddMenuItem(list, "跟拍跳动（跟音乐打拍）", delegate
			{
				_cfg.SpectrumMode = 1;
				ConfigStore.Save(_cfg);
			}, _cfg.SpectrumMode == 1);
			AddMenuSection(list, "开合动画", AnimName(_cfg.AnimMode));
			string[] array3 = new string[4] { "无（瞬间）", "翻页（像开柜门）", "平移（带惯性）", "依次浮现" };
			for (int j = 0; j < array3.Length; j++)
			{
				int mode = j;
				AddMenuItem(list, array3[j], delegate
				{
					SetAnimMode(mode);
				}, _cfg.AnimMode == j);
			}
			AddMenuSection(list, "面板宽度", Math.Round(_cfg.WidthRatio * 100.0) + "%");
			double[] array4 = new double[5] { 0.35, 0.45, 0.55, 0.65, 0.75 };
			foreach (double num in array4)
			{
				double ratio = num;
				AddMenuItem(list, Math.Round(ratio * 100.0) + "%", delegate
				{
					ApplyWidthRatio(ratio);
				}, Math.Abs(_cfg.WidthRatio - ratio) < 0.005);
			}
			AddMenuItem(list, "自定义宽度…（现在 " + Math.Round(_cfg.WidthRatio * 100.0) + "%）", delegate
			{
				AskCustomWidth();
			}, isChecked: false);
			AddMenuSection(list, "数字字体", Shorten(_cfg.NumberFont, 12));
			string[] array5 = new string[5] { "Candara", "Bahnschrift", "Segoe UI", "Microsoft YaHei UI", "Consolas" };
			foreach (string text in array5)
			{
				string font = text;
				AddMenuItem(list, font, delegate
				{
					_cfg.NumberFont = font;
					ConfigStore.Save(_cfg);
					ApplyNumberFont();
					UpdateCpuTempUi();
				}, string.Equals(_cfg.NumberFont, font, StringComparison.OrdinalIgnoreCase));
			}
			AddMenuItem(list, "选择字体…", delegate
			{
				PickNumberFont();
			}, isChecked: false);
			AddMenuSection(list, "快捷键", HotkeyWindow.Describe(_cfg.HotMod, _cfg.HotVk));
			AddMenuItem(list, "呼出快捷键：" + HotkeyWindow.Describe(_cfg.HotMod, _cfg.HotVk), delegate
			{
				ChangeHotkey();
			}, isChecked: false);
			AddMenuItem(list, "恢复默认（Alt + 空格）", delegate
			{
				_cfg.HotMod = 1;
				_cfg.HotVk = 32;
				ConfigStore.Save(_cfg);
				RegisterHotkey();
			}, _cfg.HotMod == 1 && _cfg.HotVk == 32);
			AddMenuSection(list, "时钟文字", (_cfg.ClockColor == 0) ? "黑色" : "白色");
			AddMenuItem(list, "黑色", delegate
			{
				_cfg.ClockColor = 0;
				ConfigStore.Save(_cfg);
				ApplyClockColor();
			}, _cfg.ClockColor == 0);
			AddMenuItem(list, "白色", delegate
			{
				_cfg.ClockColor = 1;
				ConfigStore.Save(_cfg);
				ApplyClockColor();
			}, _cfg.ClockColor == 1);
			AddMenuItem(list, "显示时钟", delegate
			{
				_cfg.ShowClock = !_cfg.ShowClock;
				_clock.Visibility = ((!_cfg.ShowClock) ? Visibility.Collapsed : Visibility.Visible);
				_date.Visibility = ((!_cfg.ShowClock) ? Visibility.Collapsed : Visibility.Visible);
				ConfigStore.Save(_cfg);
			}, _cfg.ShowClock);
			AddMenuSection(list, "收起按钮", _cfg.RetractDark ? "深色" : "浅色");
			AddMenuItem(list, "浅色（默认）", delegate
			{
				_cfg.RetractDark = false;
				ConfigStore.Save(_cfg);
				RebuildEnvelope();
				ClosePanelMenu();
			}, !_cfg.RetractDark);
			AddMenuItem(list, "深色（更醒目）", delegate
			{
				_cfg.RetractDark = true;
				ConfigStore.Save(_cfg);
				RebuildEnvelope();
				ClosePanelMenu();
			}, _cfg.RetractDark);
			string text2 = ((_cfg.GpuMode == 0) ? "自动" : ((_cfg.GpuMode == 1) ? "双显卡" : "单显卡"));
			text2 += ((_cfg.ShowCpuTemp || _cfg.ShowGpuTemp) ? " · 温度" : " · 无温度");
			AddMenuSection(list, "硬件监控", text2);
			AddMenuItem(list, "自动识别", delegate
			{
				_cfg.GpuMode = 0;
				ConfigStore.Save(_cfg);
				UpdateWidgets();
				ClosePanelMenu();
			}, _cfg.GpuMode == 0);
			AddMenuItem(list, "双显卡（显示两路占用）", delegate
			{
				_cfg.GpuMode = 1;
				ConfigStore.Save(_cfg);
				UpdateWidgets();
				ClosePanelMenu();
			}, _cfg.GpuMode == 1);
			AddMenuItem(list, "单显卡（只显示一路）", delegate
			{
				_cfg.GpuMode = 2;
				ConfigStore.Save(_cfg);
				UpdateWidgets();
				ClosePanelMenu();
			}, _cfg.GpuMode == 2);
			AddMenuItem(list, "CPU 温度", delegate
			{
				_cfg.ShowCpuTemp = !_cfg.ShowCpuTemp;
				ConfigStore.Save(_cfg);
				UpdateCpuTempUi();
			}, _cfg.ShowCpuTemp);
			AddMenuItem(list, _cfg.ShowGpuTemp ? "显卡温度（NVIDIA）" : "显卡温度（NVIDIA，已关）", delegate
			{
				_cfg.ShowGpuTemp = !_cfg.ShowGpuTemp;
				ConfigStore.Save(_cfg);
				UpdateCpuTempUi();
			}, _cfg.ShowGpuTemp);
			string summary = ((_cfg.MusicPanel && _cfg.QuickPanel) ? "音乐 + 快速访问" : (_cfg.MusicPanel ? "仅音乐面板" : ((!_cfg.QuickPanel) ? "都关闭" : "仅快速访问")));
			AddMenuSection(list, "侧边面板", summary);
			AddMenuItem(list, "音乐面板（跟随系统播放器）", delegate
			{
				_cfg.MusicPanel = !_cfg.MusicPanel;
				ConfigStore.Save(_cfg);
				if (_music != null)
				{
					if (_cfg.MusicPanel && _open)
					{
						double num5 = Math.Max(0.0, base.ActualWidth - 372.0 * MusicPanel.S - 18.0);
						_music.SetPos(num5, 26.0);
						_music.Show(num5, 26.0, this);
					}
					else
					{
						_music.Hide();
					}
				}
			}, _cfg.MusicPanel);
			AddMenuItem(list, "快速访问面板（常用 + 最近）", delegate
			{
				_cfg.QuickPanel = !_cfg.QuickPanel;
				ConfigStore.Save(_cfg);
				if (_quick != null)
				{
					if (_cfg.QuickPanel && _open)
					{
						ShowQuickPanel();
					}
					else
					{
						_quick.Hide();
					}
				}
			}, _cfg.QuickPanel);
			AddMenuItem(list, "添加常用文件夹…", delegate
			{
				if (_quick != null)
				{
					_quick.AddFolderDialog();
				}
			}, isChecked: false);
			AddMenuSection(list, "任务栏美化（内置）");
			AddMenuItem(list, "任务栏 Dock 动画", delegate
			{
				_cfg.TaskbarDockFx = !_cfg.TaskbarDockFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.TaskbarDockFx);
			AddMenuItem(list, "任务栏玻璃 · WindowGlass", delegate
			{
				_cfg.TaskbarGlassFx = !_cfg.TaskbarGlassFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.TaskbarGlassFx);
			AddMenuItem(list, "任务栏滚轮调音量", delegate
			{
				_cfg.VolumeControlFx = !_cfg.VolumeControlFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.VolumeControlFx);
			AddMenuItem(list, "开始菜单 · FrostyGlass", delegate
			{
				_cfg.StartMenuFx = !_cfg.StartMenuFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.StartMenuFx);
			AddMenuItem(list, "设置应用 · StoreFrame11", delegate
			{
				_cfg.SettingsStylerFx = !_cfg.SettingsStylerFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.SettingsStylerFx);
			AddMenuItem(list, "任务栏中键关闭程序", delegate
			{
				_cfg.MiddleClickCloseFx = !_cfg.MiddleClickCloseFx;
				ConfigStore.Save(_cfg);
				TaskbarFxHost.Apply(_cfg);
				ClosePanelMenu();
			}, _cfg.MiddleClickCloseFx);
			AddMenuSection(list, "其他");
			AddMenuItem(list, "点击面板外收回", delegate
			{
				_cfg.CloseOnOutside = !_cfg.CloseOnOutside;
				ConfigStore.Save(_cfg);
				if (_clickCatcher != null && _open)
				{
					UpdateClickCatcher();
				}
				ClosePanelMenu();
			}, _cfg.CloseOnOutside);
			AddMenuItem(list, "显示 / 隐藏桌面图标", delegate
			{
				try
				{
					IntPtr intPtr = Native.FindDefView();
					if (intPtr != IntPtr.Zero)
					{
						Native.SendMessage(intPtr, 273, (IntPtr)29698, IntPtr.Zero);
					}
				}
				catch
				{
				}
			}, isChecked: false);
			AddMenuItem(list, "图标重新排列（恢复网格）", delegate
			{
				foreach (ItemCfg pin in _cfg.Pins)
				{
					pin.X = -1.0;
					pin.Y = -1.0;
				}
				foreach (FolderDef folder in _cfg.Folders)
				{
					folder.X = -1.0;
					folder.Y = -1.0;
				}
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}, isChecked: false);
			AddMenuItem(list, "编辑配置文件", delegate
			{
				try
				{
					Process.Start("notepad.exe", _cfg.ConfigPath);
				}
				catch
				{
				}
			}, isChecked: false);
			AddMenuItem(list, "开机自启（登录时）", delegate
			{
				try
				{
					StartupHelper.SetEnabled(!StartupHelper.IsEnabled());
				}
				catch
				{
				}
				ClosePanelMenu();
			}, StartupHelper.IsEnabled());
			AddMenuItem(list, "退出", delegate
			{
				System.Windows.Application.Current.Shutdown();
			}, isChecked: false);
			_menuLayer.Children.Add(border);
			System.Windows.Point position = Mouse.GetPosition(this);
			double num2 = Math.Min(_panelH - 70.0, MeasureMenuHeight(border));
			double num3 = position.X + 6.0;
			double num4 = position.Y + 6.0;
			if (num3 + 268.0 > _panelW - 12.0)
			{
				num3 = Math.Max(12.0, _panelW - 280.0);
			}
			if (num4 + num2 > _panelH - 12.0)
			{
				num4 = Math.Max(12.0, _panelH - num2 - 12.0);
			}
			Canvas.SetLeft(border, num3);
			Canvas.SetTop(border, num4);
			_overlay.Children.Add(_menuLayer);
		}

		private void AddThemeColorRow(StackPanel list)
		{
			Border border = new Border();
			border.CornerRadius = new CornerRadius(9.0);
			border.Padding = new Thickness(10.0, 5.0, 10.0, 6.0);
			border.Background = System.Windows.Media.Brushes.Transparent;
			StackPanel stackPanel = new StackPanel();
			stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
			TextBlock textBlock = new TextBlock();
			textBlock.Text = "主题色";
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			textBlock.FontSize = 12.5;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			textBlock.Width = 42.0;
			stackPanel.Children.Add(textBlock);
			System.Windows.Media.Color[] obj = new System.Windows.Media.Color[8]
			{
				System.Windows.Media.Color.FromRgb(150, 200, byte.MaxValue),
				System.Windows.Media.Color.FromRgb(byte.MaxValue, 168, 192),
				System.Windows.Media.Color.FromRgb(byte.MaxValue, 138, 128),
				System.Windows.Media.Color.FromRgb(byte.MaxValue, 196, 120),
				System.Windows.Media.Color.FromRgb(240, 215, 140),
				System.Windows.Media.Color.FromRgb(160, 225, 165),
				System.Windows.Media.Color.FromRgb(130, 225, 220),
				System.Windows.Media.Color.FromRgb(196, 160, byte.MaxValue)
			};
			System.Windows.Media.Color accent = Theme.Accent;
			System.Windows.Media.Color[] array = obj;
			foreach (System.Windows.Media.Color color in array)
			{
				System.Windows.Media.Color c = color;
				bool flag = c.R == accent.R && c.G == accent.G && c.B == accent.B;
				Border border2 = new Border();
				border2.Width = 14.0;
				border2.Height = 14.0;
				border2.CornerRadius = new CornerRadius(7.0);
				border2.Margin = new Thickness(0.0, 4.0, 4.0, 4.0);
				border2.Background = new SolidColorBrush(c);
				border2.BorderThickness = new Thickness(flag ? 2.0 : 0.0);
				border2.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				border2.Cursor = System.Windows.Input.Cursors.Hand;
				border2.ToolTip = "设为该主题色";
				border2.MouseLeftButtonUp += delegate
				{
					SetAccent(c);
				};
				stackPanel.Children.Add(border2);
			}
			Border border3 = new Border();
			border3.Width = 14.0;
			border3.Height = 14.0;
			border3.CornerRadius = new CornerRadius(7.0);
			border3.Margin = new Thickness(0.0, 4.0, 2.0, 4.0);
			border3.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border3.Cursor = System.Windows.Input.Cursors.Hand;
			border3.ToolTip = "自定义颜色…";
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
			path.Data = Geometry.Parse("M0,4 L8,4 M4,0 L4,8");
			path.Stroke = System.Windows.Media.Brushes.White;
			path.StrokeThickness = 1.2;
			path.StrokeStartLineCap = PenLineCap.Round;
			path.StrokeEndLineCap = PenLineCap.Round;
			path.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			path.VerticalAlignment = VerticalAlignment.Center;
			border3.Child = path;
			border3.MouseLeftButtonUp += delegate
			{
				PickAccentColor();
			};
			stackPanel.Children.Add(border3);
			border.Child = stackPanel;
			(_sectionBody ?? list).Children.Add(border);
		}

		private void SetAccent(System.Windows.Media.Color c)
		{
			_cfg.AccentColor = (c.R << 16) | (c.G << 8) | c.B | -16777216;
			ConfigStore.Save(_cfg);
			ApplyTheme(rebuild: true);
			ClosePanelMenu();
		}

		private void PickAccentColor()
		{
			try
			{
				using ColorDialog colorDialog = new ColorDialog();
				colorDialog.FullOpen = true;
				colorDialog.Color = System.Drawing.Color.FromArgb(Theme.Accent.R, Theme.Accent.G, Theme.Accent.B);
				if (colorDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
				{
					SetAccent(System.Windows.Media.Color.FromRgb(colorDialog.Color.R, colorDialog.Color.G, colorDialog.Color.B));
				}
			}
			catch (Exception ex)
			{
				Program.Log("color picker failed: " + ex.Message);
			}
		}

		private static double MeasureMenuHeight(FrameworkElement menu)
		{
			try
			{
				menu.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
				return menu.DesiredSize.Height + 8.0;
			}
			catch
			{
				return 300.0;
			}
		}

		private static string AnimName(int mode)
		{
			return mode switch
			{
				1 => "翻页", 
				2 => "平移", 
				3 => "依次", 
				_ => "无", 
			};
		}

		private static string Shorten(string text, int max)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			if (text.Length > max)
			{
				return text.Substring(0, max) + "…";
			}
			return text;
		}

		private void AddMenuSection(StackPanel list, string text, string summary = null)
		{
			_sectionBody = null;
			bool flag = _cfg.SettingsOpen != null && _cfg.SettingsOpen.Contains(text);
			Border header = new Border();
			header.CornerRadius = new CornerRadius(9.0);
			header.Padding = new Thickness(8.0, 7.0, 10.0, 8.0);
			header.Margin = new Thickness(0.0, 3.0, 0.0, 1.0);
			header.Background = System.Windows.Media.Brushes.Transparent;
			header.Cursor = System.Windows.Input.Cursors.Hand;
			Grid grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(14.0)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			grid.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = GridLength.Auto
			});
			TextBlock chevron = new TextBlock();
			chevron.Text = (flag ? "\ue70d" : "\ue76c");
			chevron.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
			chevron.FontSize = 8.0;
			chevron.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			chevron.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(chevron, 0);
			grid.Children.Add(chevron);
			TextBlock textBlock = new TextBlock();
			textBlock.Text = text;
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			textBlock.FontSize = 11.0;
			textBlock.FontWeight = FontWeights.SemiBold;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(214, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			Grid.SetColumn(textBlock, 1);
			grid.Children.Add(textBlock);
			TextBlock textBlock2 = new TextBlock();
			textBlock2.Text = summary ?? "";
			textBlock2.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			textBlock2.FontSize = 9.5;
			textBlock2.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(130, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock2.VerticalAlignment = VerticalAlignment.Center;
			textBlock2.Margin = new Thickness(6.0, 0.0, 2.0, 0.0);
			textBlock2.MaxWidth = 112.0;
			textBlock2.TextTrimming = TextTrimming.CharacterEllipsis;
			Grid.SetColumn(textBlock2, 2);
			grid.Children.Add(textBlock2);
			header.Child = grid;
			StackPanel body = new StackPanel();
			body.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			header.MouseEnter += delegate
			{
				header.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			header.MouseLeave += delegate
			{
				header.Background = System.Windows.Media.Brushes.Transparent;
			};
			header.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				bool flag2 = body.Visibility != Visibility.Visible;
				body.Visibility = ((!flag2) ? Visibility.Collapsed : Visibility.Visible);
				chevron.Text = (flag2 ? "\ue70d" : "\ue76c");
				if (_cfg.SettingsOpen == null)
				{
					_cfg.SettingsOpen = new List<string>();
				}
				_cfg.SettingsOpen.Remove(text);
				if (flag2)
				{
					_cfg.SettingsOpen.Add(text);
				}
				ConfigStore.Save(_cfg);
			};
			list.Children.Add(header);
			list.Children.Add(body);
			_sectionBody = body;
		}

		private void AddMenuItem(StackPanel list, string text, Action act, bool isChecked)
		{
			StackPanel obj = _sectionBody ?? list;
			Border row = new Border();
			row.CornerRadius = new CornerRadius(9.0);
			row.Padding = new Thickness(10.0, 7.0, 14.0, 8.0);
			row.Background = System.Windows.Media.Brushes.Transparent;
			row.Cursor = System.Windows.Input.Cursors.Hand;
			Grid grid = new Grid
			{
				ColumnDefinitions = 
				{
					new ColumnDefinition
					{
						Width = new GridLength(18.0)
					},
					new ColumnDefinition
					{
						Width = new GridLength(1.0, GridUnitType.Star)
					}
				}
			};
			TextBlock element = new TextBlock
			{
				Text = "✓",
				FontSize = 12.0,
				Foreground = new SolidColorBrush(Theme.Accent),
				VerticalAlignment = VerticalAlignment.Center,
				Visibility = ((!isChecked) ? Visibility.Collapsed : Visibility.Visible)
			};
			Grid.SetColumn(element, 0);
			grid.Children.Add(element);
			TextBlock element2 = new TextBlock
			{
				Text = text,
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				FontSize = 12.5,
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				VerticalAlignment = VerticalAlignment.Center
			};
			Grid.SetColumn(element2, 1);
			grid.Children.Add(element2);
			row.Child = grid;
			row.MouseEnter += delegate
			{
				row.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			row.MouseLeave += delegate
			{
				row.Background = System.Windows.Media.Brushes.Transparent;
			};
			row.MouseLeftButtonUp += delegate
			{
				try
				{
					if (act != null)
					{
						act();
					}
				}
				catch
				{
				}
				ClosePanelMenu();
			};
			obj.Children.Add(row);
		}

		private void AddMenuSeparator(StackPanel list)
		{
			Border border = new Border();
			border.Height = 1.0;
			border.Margin = new Thickness(10.0, 5.0, 10.0, 5.0);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			(_sectionBody ?? list).Children.Add(border);
		}

		private StackPanel BeginPanelMenu(double width)
		{
			ClosePanelMenu();
			_sectionBody = null;
			_menuOpen = true;
			UpdateClickCatcher();
			_menuLayer = new Canvas();
			_menuLayer.Width = _panelW;
			_menuLayer.Height = _panelH;
			System.Windows.Controls.Panel.SetZIndex(_menuLayer, 950);
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			rectangle.Width = _panelW;
			rectangle.Height = _panelH;
			rectangle.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0));
			rectangle.MouseLeftButtonUp += delegate
			{
				ClosePanelMenu();
			};
			_menuLayer.Children.Add(rectangle);
			Border border = new Border();
			border.Width = width;
			border.CornerRadius = new CornerRadius(14.0);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(250, 22, 22, 30));
			border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(80, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.BorderThickness = new Thickness(1.0);
			border.Padding = new Thickness(6.0);
			ScrollViewer scrollViewer = new ScrollViewer();
			scrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
			scrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
			scrollViewer.MaxHeight = 600.0;
			SmoothScroll.Attach(scrollViewer);
			object obj = (scrollViewer.Content = new StackPanel());
			StackPanel stackPanel2 = (StackPanel)obj;
			border.Child = scrollViewer;
			_menuLayer.Children.Add(border);
			System.Windows.Point position = Mouse.GetPosition(this);
			double num = Math.Min(620, stackPanel2.Children.Count * 33 + 30);
			double num2 = position.X + 6.0;
			double num3 = position.Y + 6.0;
			if (num2 + width > _panelW - 12.0)
			{
				num2 = Math.Max(12.0, _panelW - width - 12.0);
			}
			if (num3 + num > _panelH - 12.0)
			{
				num3 = Math.Max(12.0, _panelH - num - 12.0);
			}
			Canvas.SetLeft(border, num2);
			Canvas.SetTop(border, num3);
			_overlay.Children.Add(_menuLayer);
			return stackPanel2;
		}

		private void ShowGroupMenu(GroupDef g)
		{
			StackPanel list = BeginPanelMenu(230.0);
			AddMenuSection(list, "调整顺序");
			AddMenuItem(list, "↑ 上移一位", delegate
			{
				MoveGroup(g, -1);
			}, isChecked: false);
			AddMenuItem(list, "↓ 下移一位", delegate
			{
				MoveGroup(g, 1);
			}, isChecked: false);
			AddMenuItem(list, "移到最上面", delegate
			{
				MoveGroupTo(g, 0);
			}, isChecked: false);
			AddMenuItem(list, "移到最下面", delegate
			{
				MoveGroupTo(g, _cfg.Groups.Count - 1);
			}, isChecked: false);
			AddMenuSeparator(list);
			AddMenuItem(list, "重命名分类", delegate
			{
				RenameGroup(g);
			}, isChecked: false);
			AddMenuItem(list, "删除分类", delegate
			{
				DeleteGroup(g);
			}, isChecked: false);
		}

		private void MoveGroup(GroupDef g, int delta)
		{
			int num = _cfg.Groups.IndexOf(g);
			if (num >= 0)
			{
				MoveGroupTo(g, num + delta);
			}
		}

		private void MoveGroupTo(GroupDef g, int target)
		{
			if (_cfg.GroupSort != 2 && _cfg.GroupSort == 1)
			{
				_cfg.Groups.Sort((GroupDef a, GroupDef b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
			}
			int num = _cfg.Groups.IndexOf(g);
			if (num >= 0)
			{
				if (target < 0)
				{
					target = 0;
				}
				if (target > _cfg.Groups.Count - 1)
				{
					target = _cfg.Groups.Count - 1;
				}
				if (target != num)
				{
					_cfg.Groups.RemoveAt(num);
					_cfg.Groups.Insert(target, g);
					_cfg.GroupSort = 2;
					ConfigStore.Save(_cfg);
					RebuildTiles();
				}
			}
		}

		private void ShowItemMenu(Item it, FrameworkElement anchor)
		{
			if (it == null)
			{
				return;
			}
			StackPanel stackPanel = BeginPanelMenu(250.0);
			AddMenuItem(stackPanel, "打开", delegate
			{
				if (it.IsFolder)
				{
					OpenFolder(it);
				}
				else
				{
					Launch(it.Path);
				}
			}, isChecked: false);
			if (!it.IsFolder)
			{
				AddMenuItem(stackPanel, "以管理员身份运行", delegate
				{
					LaunchAdmin(it.Path);
				}, isChecked: false);
			}
			AddMenuItem(stackPanel, "打开所在位置", delegate
			{
				try
				{
					string text = ((!it.IsFolder) ? it.Path : ((it.Children.Count > 0) ? it.Children[0].Path : ""));
					if (!string.IsNullOrEmpty(text))
					{
						Process.Start(new ProcessStartInfo
						{
							FileName = "explorer.exe",
							Arguments = "/select,\"" + text + "\"",
							UseShellExecute = true
						});
					}
				}
				catch
				{
				}
			}, isChecked: false);
			if (_cfg.Groups.Count > 0 && !it.IsFolder)
			{
				AddMenuItem(stackPanel, "移动到…", delegate
				{
					base.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate
					{
						ShowMoveMenu(it);
					});
				}, isChecked: false);
			}
			AddMenuSeparator(stackPanel);
			if (!it.IsFolder)
			{
				AddMenuItem(stackPanel, "删除快捷方式（连文件一起删）", delegate
				{
					ClosePanelMenu();
					RemoveItemFromPanel(it, alsoDeleteFile: true);
				}, isChecked: false);
			}
			AddMenuItem(stackPanel, "从面板移除（不删文件）", delegate
			{
				ClosePanelMenu();
				RemoveItemFromPanel(it, alsoDeleteFile: false);
			}, isChecked: false);
			if (it.IsFolder)
			{
				return;
			}
			AddMenuSeparator(stackPanel);
			AddMenuSection(stackPanel, "占位大小（1×1 普通）");
			int num = ((it.Span <= 1) ? 1 : ((it.Span >= 3) ? 3 : 2));
			for (int i = 1; i <= 3; i++)
			{
				int sv2 = i;
				StackPanel list = stackPanel;
				AddMenuItem(list, i switch
				{
					2 => "2 × 2", 
					1 => "1 × 1", 
					_ => "3 × 3", 
				}, delegate
				{
					SetSpan(it, sv2);
				}, num == i);
			}
		}

		private GroupDef GroupOfPath(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return null;
			}
			foreach (GroupDef group in _cfg.Groups)
			{
				foreach (string item in group.Items)
				{
					if (string.Equals(item, path, StringComparison.OrdinalIgnoreCase))
					{
						return group;
					}
				}
			}
			return null;
		}

		private void ShowMoveMenu(Item it)
		{
			GroupDef groupDef = GroupOfPath(it.Path);
			StackPanel list = BeginPanelMenu(250.0);
			AddMenuSection(list, "移动到分类");
			int num = 0;
			foreach (GroupDef group in _cfg.Groups)
			{
				GroupDef target = group;
				if (target != groupDef)
				{
					AddMenuItem(list, "→ " + target.Name, delegate
					{
						MoveItemToGroup(it, target);
					}, isChecked: false);
					num++;
				}
			}
			if (num == 0)
			{
				AddMenuItem(list, "（没有其他分类）", null, isChecked: false);
			}
			AddMenuSeparator(list);
			AddMenuItem(list, "＋ 新建分类并移入…", delegate
			{
				MoveItemToNewGroup(it);
			}, isChecked: false);
		}

		private void MoveItemToNewGroup(Item it)
		{
			InputBox inputBox = new InputBox("移动到新分类", "新分类");
			inputBox.Owner = this;
			if (inputBox.ShowDialog().GetValueOrDefault())
			{
				string text = (inputBox.Value ?? "").Trim();
				if (text.Length != 0)
				{
					GroupDef groupDef = new GroupDef();
					groupDef.Name = text;
					groupDef.Expanded = true;
					_cfg.Groups.Add(groupDef);
					MoveItemToGroup(it, groupDef);
				}
			}
		}

		private void SetSpan(Item it, int span)
		{
			try
			{
				if (_cfg.Groups.Count > 0)
				{
					it.Span = span;
				}
				if (it.Cfg != null)
				{
					it.Cfg.Span = span;
				}
				else if (!string.IsNullOrEmpty(it.Path))
				{
					foreach (ItemCfg pin in _cfg.Pins)
					{
						if (string.Equals(pin.Path, it.Path, StringComparison.OrdinalIgnoreCase))
						{
							pin.Span = span;
							break;
						}
					}
				}
				ConfigStore.Save(_cfg);
				RebuildTiles();
			}
			catch
			{
			}
		}

		private FrameworkElement BuildStrip()
		{
			Canvas canvas = new Canvas();
			canvas.Height = 46.0;
			canvas.IsHitTestVisible = false;
			_stripCanvas = canvas;
			FillStrip(canvas);
			return canvas;
		}

		private void FillStrip(Canvas canvas)
		{
			if (canvas == null)
			{
				return;
			}
			canvas.Children.Clear();
			double num2 = (canvas.Width = _panelW - 24.0);
			System.Windows.Media.Color accent = Theme.Accent;
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			rectangle.Width = num2;
			rectangle.Height = 44.0;
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.0, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(0, accent), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(58, accent), 0.5));
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(0, accent), 1.0));
			rectangle.Fill = linearGradientBrush;
			Canvas.SetTop(rectangle, 2.0);
			canvas.Children.Add(rectangle);
			SolidColorBrush stroke = new SolidColorBrush(Mix(accent, 0.42, 235));
			SolidColorBrush stroke2 = new SolidColorBrush(Mix(accent, 0.3, 150));
			SolidColorBrush fill = new SolidColorBrush(Mix(accent, 0.8, 245));
			SolidColorBrush fill2 = new SolidColorBrush(Mix(accent, 0.62, 170));
			double[] array = new double[5] { 0.1, 0.3, 0.5, 0.7, 0.88 };
			double[] array2 = new double[5] { 5.5, 7.5, 9.0, 7.0, 5.0 };
			for (int i = 0; i < array.Length; i++)
			{
				double num3 = num2 * array[i];
				double num4 = 23 + ((i % 2 == 0) ? (-4) : 4);
				for (int j = 0; j < 5; j++)
				{
					Ellipse ellipse = new Ellipse();
					ellipse.Width = array2[i] * 0.62;
					ellipse.Height = array2[i] * 1.05;
					ellipse.Stroke = stroke;
					ellipse.StrokeThickness = 1.0;
					TransformGroup transformGroup = new TransformGroup();
					transformGroup.Children.Add(new TranslateTransform(0.0, (0.0 - array2[i]) * 0.48));
					transformGroup.Children.Add(new RotateTransform(i * 14 + j * 72, 0.0, array2[i] * 0.48));
					ellipse.RenderTransform = transformGroup;
					Canvas.SetLeft(ellipse, num3 - ellipse.Width / 2.0);
					Canvas.SetTop(ellipse, num4 - array2[i] * 0.5);
					canvas.Children.Add(ellipse);
				}
				Ellipse ellipse2 = new Ellipse();
				ellipse2.Width = array2[i] * 0.3;
				ellipse2.Height = array2[i] * 0.3;
				ellipse2.Fill = fill;
				Canvas.SetLeft(ellipse2, num3 - array2[i] * 0.15);
				Canvas.SetTop(ellipse2, num4 - array2[i] * 0.15);
				canvas.Children.Add(ellipse2);
			}
			double[] array3 = new double[4] { 0.2, 0.4, 0.62, 0.79 };
			for (int k = 0; k < array3.Length; k++)
			{
				Ellipse ellipse3 = new Ellipse();
				ellipse3.Width = 3.2;
				ellipse3.Height = 5.0;
				ellipse3.Stroke = stroke2;
				ellipse3.StrokeThickness = 0.9;
				Canvas.SetLeft(ellipse3, num2 * array3[k]);
				Canvas.SetTop(ellipse3, 12 - k % 2 * 3);
				canvas.Children.Add(ellipse3);
			}
			Random random = new Random(11);
			for (int l = 0; l < 12; l++)
			{
				Ellipse ellipse4 = new Ellipse();
				ellipse4.Width = 3.0;
				ellipse4.Height = 4.4;
				ellipse4.Stroke = stroke2;
				ellipse4.StrokeThickness = 0.8;
				Canvas.SetLeft(ellipse4, 20.0 + random.NextDouble() * (num2 - 40.0));
				Canvas.SetTop(ellipse4, 6.0 + random.NextDouble() * 34.0);
				canvas.Children.Add(ellipse4);
			}
			for (int m = 0; m < 34; m++)
			{
				Ellipse ellipse5 = new Ellipse();
				ellipse5.Width = 1.8;
				ellipse5.Height = 1.8;
				ellipse5.Fill = fill2;
				Canvas.SetLeft(ellipse5, 10.0 + random.NextDouble() * (num2 - 20.0));
				Canvas.SetTop(ellipse5, 8.0 + random.NextDouble() * 32.0);
				canvas.Children.Add(ellipse5);
			}
		}

		private static System.Windows.Media.Color Mix(System.Windows.Media.Color c, double toWhite, int alpha)
		{
			double num = Math.Max(0.0, Math.Min(1.0, toWhite));
			byte r = (byte)Math.Round((double)(int)c.R + (double)(255 - c.R) * num);
			byte g = (byte)Math.Round((double)(int)c.G + (double)(255 - c.G) * num);
			byte b = (byte)Math.Round((double)(int)c.B + (double)(255 - c.B) * num);
			return System.Windows.Media.Color.FromArgb((byte)Math.Max(0, Math.Min(255, alpha)), r, g, b);
		}

		private static bool IsStartup()
		{
			return StartupHelper.IsEnabled();
		}

		private static void BuildMenuStyles()
		{
			string xamlText = "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\r\n                                       xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\r\n                TargetType=\"MenuItem\">\r\n                <Setter Property=\"Foreground\" Value=\"#F0FFFFFF\"/>\r\n                <Setter Property=\"FontFamily\" Value=\"Microsoft YaHei UI\"/>\r\n                <Setter Property=\"FontSize\" Value=\"12.5\"/>\r\n                <Setter Property=\"Background\" Value=\"Transparent\"/>\r\n                <Setter Property=\"Template\">\r\n                    <Setter.Value>\r\n                        <ControlTemplate TargetType=\"MenuItem\">\r\n                            <Border x:Name=\"bd\" CornerRadius=\"9\" Padding=\"12,7,26,8\" Background=\"Transparent\">\r\n                                <Grid>\r\n                                    <Grid.ColumnDefinitions>\r\n                                        <ColumnDefinition Width=\"18\"/>\r\n                                        <ColumnDefinition Width=\"*\"/>\r\n                                        <ColumnDefinition Width=\"14\"/>\r\n                                    </Grid.ColumnDefinitions>\r\n                                    <TextBlock x:Name=\"chk\" Grid.Column=\"0\" Text=\"✓\" Foreground=\"#FFA8C0\"\r\n                                               VerticalAlignment=\"Center\" Visibility=\"Collapsed\"/>\r\n                                    <ContentPresenter Grid.Column=\"1\" ContentSource=\"Header\" VerticalAlignment=\"Center\"/>\r\n                                    <TextBlock x:Name=\"arrow\" Grid.Column=\"2\" Text=\"›\" Foreground=\"#B0FFFFFF\"\r\n                                               HorizontalAlignment=\"Right\" VerticalAlignment=\"Center\"/>\r\n                                    <Popup x:Name=\"PART_Popup\" Placement=\"Right\" IsOpen=\"{TemplateBinding IsSubmenuOpen}\"\r\n                                           AllowsTransparency=\"True\" Focusable=\"False\" PopupAnimation=\"Fade\">\r\n                                        <Border Background=\"#F2181822\" BorderBrush=\"#40FFFFFF\" BorderThickness=\"1\"\r\n                                                CornerRadius=\"14\" Padding=\"6\" Margin=\"4,0,0,0\">\r\n                                            <StackPanel IsItemsHost=\"True\" KeyboardNavigation.DirectionalNavigation=\"Cycle\"/>\r\n                                        </Border>\r\n                                    </Popup>\r\n                                </Grid>\r\n                            </Border>\r\n                            <ControlTemplate.Triggers>\r\n                                <Trigger Property=\"IsHighlighted\" Value=\"True\">\r\n                                    <Setter TargetName=\"bd\" Property=\"Background\" Value=\"#33FFFFFF\"/>\r\n                                </Trigger>\r\n                                <Trigger Property=\"IsChecked\" Value=\"True\">\r\n                                    <Setter TargetName=\"chk\" Property=\"Visibility\" Value=\"Visible\"/>\r\n                                </Trigger>\r\n                                <Trigger Property=\"HasItems\" Value=\"False\">\r\n                                    <Setter TargetName=\"arrow\" Property=\"Visibility\" Value=\"Collapsed\"/>\r\n                                </Trigger>\r\n                                <Trigger Property=\"IsEnabled\" Value=\"False\">\r\n                                    <Setter Property=\"Opacity\" Value=\"0.4\"/>\r\n                                </Trigger>\r\n                            </ControlTemplate.Triggers>\r\n                        </ControlTemplate>\r\n                    </Setter.Value>\r\n                </Setter>\r\n                <Style.Triggers>\r\n                    <Trigger Property=\"Role\" Value=\"SubmenuHeader\">\r\n                        <Setter Property=\"FontWeight\" Value=\"SemiBold\"/>\r\n                    </Trigger>\r\n                </Style.Triggers>\r\n            </Style>";
			string xamlText2 = "<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\r\n                                       xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\r\n                TargetType=\"Separator\">\r\n                <Setter Property=\"Template\">\r\n                    <Setter.Value>\r\n                        <ControlTemplate TargetType=\"Separator\">\r\n                            <Border Height=\"1\" Background=\"#22FFFFFF\" Margin=\"10,5,10,5\"/>\r\n                        </ControlTemplate>\r\n                    </Setter.Value>\r\n                </Setter>\r\n            </Style>";
			_menuStyle = (Style)XamlReader.Parse("<Style xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"\r\n                                       xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"\r\n                TargetType=\"ContextMenu\">\r\n                <Setter Property=\"Template\">\r\n                    <Setter.Value>\r\n                        <ControlTemplate TargetType=\"ContextMenu\">\r\n                            <Border Background=\"#F2181822\" BorderBrush=\"#40FFFFFF\" BorderThickness=\"1\"\r\n                                    CornerRadius=\"14\" Padding=\"6\">\r\n                                <Border.Effect>\r\n                                    <DropShadowEffect Color=\"#000000\" BlurRadius=\"18\" ShadowDepth=\"2\" Opacity=\"0.55\"/>\r\n                                </Border.Effect>\r\n                                <ItemsPresenter/>\r\n                            </Border>\r\n                        </ControlTemplate>\r\n                    </Setter.Value>\r\n                </Setter>\r\n            </Style>");
			_menuItemStyle = (Style)XamlReader.Parse(xamlText);
			_menuSepStyle = (Style)XamlReader.Parse(xamlText2);
		}

		private System.Windows.Controls.ContextMenu MakeMenu()
		{
			try
			{
				if (_menuStyle == null)
				{
					BuildMenuStyles();
				}
			}
			catch
			{
			}
			System.Windows.Controls.ContextMenu contextMenu = new System.Windows.Controls.ContextMenu();
			if (_menuStyle != null)
			{
				contextMenu.Style = _menuStyle;
			}
			if (_menuItemStyle != null)
			{
				contextMenu.Resources[typeof(System.Windows.Controls.MenuItem)] = _menuItemStyle;
			}
			if (_menuSepStyle != null)
			{
				contextMenu.Resources[typeof(Separator)] = _menuSepStyle;
			}
			contextMenu.FontFamily = _ui;
			contextMenu.FontSize = 12.5;
			contextMenu.Opened += delegate
			{
				try
				{
					Native.SetWindowPos(new WindowInteropHelper(this).Handle, Native.HWND_NOTOPMOST, 0, 0, 0, 0, 19u);
				}
				catch
				{
				}
			};
			contextMenu.Closed += delegate
			{
				try
				{
					Native.KeepTopmost(new WindowInteropHelper(this).Handle);
				}
				catch
				{
				}
			};
			return contextMenu;
		}

		private void ApplyClockColor()
		{
			bool flag = _cfg.ClockColor == 1 || Theme.Dark;
			if (_clock != null)
			{
				_clock.Foreground = new SolidColorBrush(flag ? System.Windows.Media.Color.FromArgb(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue) : System.Windows.Media.Color.FromArgb(byte.MaxValue, 0, 0, 0));
			}
			if (_date != null)
			{
				_date.Foreground = new SolidColorBrush(flag ? System.Windows.Media.Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue) : System.Windows.Media.Color.FromArgb(byte.MaxValue, 20, 20, 20));
			}
			ApplyClockOutline(flag);
		}

		private void ApplyClockOutline(bool white)
		{
			DropShadowEffect dropShadowEffect = new DropShadowEffect();
			dropShadowEffect.Color = (white ? System.Windows.Media.Color.FromRgb(0, 0, 0) : System.Windows.Media.Color.FromRgb(byte.MaxValue, byte.MaxValue, byte.MaxValue));
			dropShadowEffect.BlurRadius = (white ? 1.6 : 1.0);
			dropShadowEffect.ShadowDepth = 0.0;
			dropShadowEffect.Opacity = (white ? 0.9 : 1.0);
			if (_clock != null)
			{
				_clock.Effect = dropShadowEffect;
			}
			DropShadowEffect dropShadowEffect2 = new DropShadowEffect();
			dropShadowEffect2.Color = dropShadowEffect.Color;
			dropShadowEffect2.BlurRadius = (white ? 1.3 : 0.9);
			dropShadowEffect2.ShadowDepth = 0.0;
			dropShadowEffect2.Opacity = dropShadowEffect.Opacity;
			if (_date != null)
			{
				_date.Effect = dropShadowEffect2;
			}
		}

		private void UpdateClock()
		{
			DateTime now = DateTime.Now;
			_clock.Text = now.ToString("HH:mm");
			string[] array = new string[7] { "星期日", "星期一", "星期二", "星期三", "星期四", "星期五", "星期六" };
			_date.Text = $"{now.Month}月{now.Day}日   {array[(int)now.DayOfWeek]}";
		}

		public void ForceSpectrumForTest()
		{
			_specForce = true;
			UpdateSpectrumWanted();
			ApplySpectrum();
		}

		public void OpenInstant()
		{
			ApplyOpenBounds();
			UpdateLayout();
			RefreshGlass();
			if (Environment.GetEnvironmentVariable("SIDEDRAWER_NOGLASS") == "1")
			{
				_glass.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(byte.MaxValue, 12, 12, 16));
			}
			_panelHost.CacheMode = new BitmapCache(1.0);
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_shift.X = 0.0;
			_overlay.Opacity = 1.0;
		}

		public void DragPreviewForTest()
		{
			if (FindSwapPair(out var first, out var second, out var firstItem))
			{
				_dragItem = firstItem;
				_dragTile = first;
				_dragStart = first.TranslatePoint(new System.Windows.Point(first.ActualWidth / 2.0, first.ActualHeight / 2.0), this);
				_dragFromX = Canvas.GetLeft(first);
				_dragFromY = Canvas.GetTop(first);
				BeginTileDrag(first);
				System.Windows.Point p = second.TranslatePoint(new System.Windows.Point(second.ActualWidth / 2.0, second.ActualHeight / 2.0), this);
				UpdateTileDrag(p);
				Program.Log("dragpreview " + firstItem.Name + " -> " + _dragCanSwap);
			}
		}

		public void DragSwapForTest()
		{
			if (FindSwapPair(out var _, out var second, out var firstItem) && second.Tag is Item item)
			{
				bool flag = SwapInGroup(firstItem.Path, item.Path);
				Program.Log("dragswap " + firstItem.Name + " <-> " + item.Name + " ok=" + flag);
				RebuildTiles();
			}
		}

		public void ArmExitForTest()
		{
			_exitArmed = true;
			ApplyExitButtonLook();
		}

		private bool FindSwapPair(out FrameworkElement first, out FrameworkElement second, out Item firstItem)
		{
			first = null;
			second = null;
			firstItem = null;
			if (_homeCanvas == null)
			{
				return false;
			}
			Dictionary<int, List<FrameworkElement>> dictionary = new Dictionary<int, List<FrameworkElement>>();
			foreach (UIElement child in _homeCanvas.Children)
			{
				if (!(child is FrameworkElement { Tag: Item { IsFolder: false } tag } frameworkElement))
				{
					continue;
				}
				int num = GroupIndexOfPath(tag.Path);
				if (num >= 0)
				{
					if (!dictionary.TryGetValue(num, out var value))
					{
						value = (dictionary[num] = new List<FrameworkElement>());
					}
					value.Add(frameworkElement);
				}
			}
			foreach (KeyValuePair<int, List<FrameworkElement>> item in dictionary)
			{
				if (item.Value.Count >= 2)
				{
					first = item.Value[0];
					second = item.Value[1];
					firstItem = first.Tag as Item;
					return firstItem != null;
				}
			}
			return false;
		}

		public void PreviewOpenFrameForTest(int mode, double t)
		{
			try
			{
				_overlay.BeginAnimation(UIElement.OpacityProperty, null);
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_panelScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
				_panelScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
				_shift.X = 0.0;
				_panelScale.ScaleX = 1.0;
				_panelScale.ScaleY = 1.0;
				_overlay.Opacity = 1.0;
				double num = Math.Max(0.0, Math.Min(1.0, t));
				switch (mode)
				{
				case 1:
					_panelScale.ScaleX = 0.02 + 0.98 * num;
					_overlay.Opacity = 0.35 + 0.65 * num;
					break;
				case 2:
					_shift.X = (0.0 - _panelW) * (1.0 - num);
					_overlay.Opacity = 0.35 + 0.65 * num;
					break;
				case 3:
					_overlay.Opacity = num;
					break;
				}
			}
			catch
			{
			}
		}

		public void SetAnimModeForTest(int mode)
		{
			_cfg.AnimMode = mode;
			Motion.Enabled = mode != 0;
		}

		public void OpenMenuForTest()
		{
			OpenMenuInPanel();
			base.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
			{
				try
				{
					ScrollViewer scrollViewer = FindScroll(_menuLayer);
					scrollViewer?.ScrollToVerticalOffset(Math.Max(0.0, scrollViewer.ScrollableHeight - 430.0));
				}
				catch
				{
				}
			});
		}

		private static ScrollViewer FindScroll(DependencyObject root)
		{
			if (root == null)
			{
				return null;
			}
			if (root is ScrollViewer result)
			{
				return result;
			}
			int childrenCount = VisualTreeHelper.GetChildrenCount(root);
			for (int i = 0; i < childrenCount; i++)
			{
				ScrollViewer scrollViewer = FindScroll(VisualTreeHelper.GetChild(root, i));
				if (scrollViewer != null)
				{
					return scrollViewer;
				}
			}
			return null;
		}

		public void TestThemeSwap()
		{
			try
			{
				int themeMode = _cfg.ThemeMode;
				_cfg.ThemeMode = 1;
				ApplyTheme(rebuild: true);
				_cfg.ThemeMode = 0;
				ApplyTheme(rebuild: true);
				_cfg.ThemeMode = 0;
				ApplyTheme(rebuild: true);
				_cfg.ThemeMode = themeMode;
				ApplyTheme(rebuild: true);
				Program.Log("theme swap ok");
			}
			catch (Exception ex)
			{
				Program.Log("theme swap failed: " + ex);
			}
		}

		public void OpenFirstFolder()
		{
			foreach (Item item in BuildHomeItems())
			{
				if (item.IsFolder)
				{
					OpenFolder(item);
					break;
				}
			}
		}

		public void DumpLayout()
		{
			Program.Log("### folder tiles = " + _folderWrap.Children.Count);
			for (int i = 0; i < _folderWrap.Children.Count; i++)
			{
				if (_folderWrap.Children[i] is FrameworkElement frameworkElement)
				{
					Item item = frameworkElement.Tag as Item;
					System.Windows.Controls.Image image = FindImage(frameworkElement);
					Program.Log(string.Format("{0,2} {1,-40} tile={2}x{3} img={4}", i, (item == null) ? "?" : item.Name, frameworkElement.ActualWidth.ToString("0"), frameworkElement.ActualHeight.ToString("0"), (image == null) ? "none" : (image.ActualWidth.ToString("0") + "x" + image.ActualHeight.ToString("0"))));
				}
			}
		}

		private static System.Windows.Controls.Image FindImage(DependencyObject root)
		{
			int childrenCount = VisualTreeHelper.GetChildrenCount(root);
			for (int i = 0; i < childrenCount; i++)
			{
				DependencyObject child = VisualTreeHelper.GetChild(root, i);
				if (child is System.Windows.Controls.Image result)
				{
					return result;
				}
				System.Windows.Controls.Image image = FindImage(child);
				if (image != null)
				{
					return image;
				}
			}
			return null;
		}

		public void DumpSmall()
		{
			Stack<DependencyObject> stack = new Stack<DependencyObject>();
			stack.Push(_root);
			int num = 0;
			while (stack.Count > 0 && num < 20)
			{
				DependencyObject reference = stack.Pop();
				int childrenCount = VisualTreeHelper.GetChildrenCount(reference);
				for (int i = 0; i < childrenCount; i++)
				{
					DependencyObject child = VisualTreeHelper.GetChild(reference, i);
					FrameworkElement frameworkElement = child as FrameworkElement;
					if (frameworkElement is System.Windows.Controls.Image && frameworkElement.ActualWidth > 0.0 && frameworkElement.ActualWidth < 24.0)
					{
						System.Windows.Point point = frameworkElement.PointToScreen(new System.Windows.Point(0.0, 0.0));
						Program.Log("SMALL " + frameworkElement.ActualWidth.ToString("0.0") + "x" + frameworkElement.ActualHeight.ToString("0.0") + " at " + point.X.ToString("0") + "," + point.Y.ToString("0") + "  " + Chain(frameworkElement));
						num++;
					}
					stack.Push(child);
				}
			}
		}

		private static string Chain(DependencyObject d)
		{
			string text = "";
			int num = 0;
			while (d != null && num++ < 12)
			{
				text = d.GetType().Name + " < " + text;
				d = VisualTreeHelper.GetParent(d);
			}
			return text;
		}

		public void DumpIcons()
		{
			foreach (Item item in BuildHomeItems())
			{
				Program.Log(Describe(item));
				foreach (Item child in item.Children)
				{
					Program.Log("   " + Describe(child));
				}
			}
		}

		private static string Describe(Item it)
		{
			string text = it.Name + "  folder=" + it.IsFolder;
			if (it.Icon is BitmapSource bitmapSource)
			{
				object obj = text;
				return string.Concat(obj, "  ", bitmapSource.PixelWidth, "x", bitmapSource.PixelHeight, " dpi=", bitmapSource.DpiX.ToString("0"), " fmt=", bitmapSource.Format);
			}
			return text + "  " + ((it.Icon == null) ? "null" : it.Icon.GetType().Name);
		}

		public void SaveShot(string path)
		{
			try
			{
				Program.Log("shot state mode=" + _cfg.AnimMode + " scaleX=" + _panelScale.ScaleX.ToString("0.###") + " shiftX=" + _shift.X.ToString("0.#") + " opacity=" + _overlay.Opacity.ToString("0.##"));
			}
			catch
			{
			}
			try
			{
				if (!ShotRaw)
				{
					if (_music != null && _music.IsShown)
					{
						_music.SnapIn();
					}
					if (_quick != null && _quick.IsShown)
					{
						_quick.SnapIn();
					}
				}
			}
			catch
			{
			}
			UpdateLayout();
			int num = (int)Math.Ceiling(base.ActualWidth);
			int num2 = (int)Math.Ceiling(base.ActualHeight);
			if (num < 2 || num2 < 2)
			{
				return;
			}
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext dc = drawingVisual.RenderOpen())
			{
				DrawWallpaper(dc, num, num2);
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num, num2, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			renderTargetBitmap.Render(_root);
			PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
			pngBitmapEncoder.Frames.Add(BitmapFrame.Create(renderTargetBitmap));
			using FileStream stream = File.Create(path);
			pngBitmapEncoder.Save(stream);
		}

		private void DrawWallpaper(DrawingContext dc, int w, int h)
		{
			try
			{
				string text = (string)Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop", "WallPaper", "");
				if (!string.IsNullOrEmpty(text) && File.Exists(text))
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.DecodePixelWidth = 1400;
					bitmapImage.UriSource = new Uri(text);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					dc.DrawImage(bitmapImage, new Rect(0.0, 0.0, w, h));
					return;
				}
			}
			catch
			{
			}
			dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(24, 24, 30)), null, new Rect(0.0, 0.0, w, h));
		}

		protected override void OnSourceInitialized(EventArgs e)
		{
			base.OnSourceInitialized(e);
			IntPtr handle = new WindowInteropHelper(this).Handle;
			int windowLong = Native.GetWindowLong(handle, -20);
			Native.SetWindowLong(handle, -20, windowLong | 0x80 | 0x8000000);
			HwndSource.FromHwnd(handle)?.AddHook(WndProc);
			_hotHandle = handle;
			RegisterHotkey();
		}

		private void RegisterHotkey()
		{
			if (_hotHandle == IntPtr.Zero)
			{
				return;
			}
			try
			{
				Native.UnregisterHotKey(_hotHandle, 1);
			}
			catch
			{
			}
			int hotMod = _cfg.HotMod;
			int hotVk = _cfg.HotVk;
			int num = hotMod;
			int num2 = hotVk;
			bool flag = false;
			try
			{
				flag = Native.RegisterHotKey(_hotHandle, 1, (uint)hotMod, (uint)hotVk);
			}
			catch
			{
			}
			if (!flag && (hotMod != 1 || hotVk != 32))
			{
				Program.Log("hotkey busy: " + HotkeyWindow.Describe(hotMod, hotVk));
				try
				{
					flag = Native.RegisterHotKey(_hotHandle, 1, 1u, 32u);
					num = 1;
					num2 = 32;
				}
				catch
				{
				}
			}
			if (!flag && (hotMod != 3 || hotVk != 68))
			{
				try
				{
					flag = Native.RegisterHotKey(_hotHandle, 1, 3u, 68u);
					num = 3;
					num2 = 68;
				}
				catch
				{
				}
			}
			Program.Log("hotkey " + (flag ? "ok " : "FAILED ") + HotkeyWindow.Describe(num, num2));
			if (_footerHint != null)
			{
				bool flag2 = num != hotMod || num2 != hotVk;
				_footerHint.Text = "右键设置    ·    " + (flag ? HotkeyWindow.Describe(num, num2) : HotkeyWindow.Describe(hotMod, hotVk)) + (flag2 ? " 呼出（原快捷键被占用）" : " 呼出");
			}
		}

		private void ChangeHotkey()
		{
			HotkeyWindow hotkeyWindow = new HotkeyWindow(_cfg.HotMod, _cfg.HotVk, Theme.Accent);
			hotkeyWindow.Owner = this;
			if (hotkeyWindow.ShowDialog().GetValueOrDefault())
			{
				_cfg.HotMod = hotkeyWindow.Modifiers;
				_cfg.HotVk = hotkeyWindow.VirtualKey;
				ConfigStore.Save(_cfg);
				RegisterHotkey();
			}
		}

		private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
		{
			if (msg == 522 && _tagScroll != null && _tagPanel != null && _tagPanel.Visibility == Visibility.Visible)
			{
				try
				{
					System.Windows.Point position = Mouse.GetPosition(_tagPanel);
					if (position.X >= 0.0 && position.Y >= 0.0 && position.X <= _tagPanel.ActualWidth && position.Y <= _tagPanel.ActualHeight)
					{
						int num = (int)((long)wParam >> 16);
						double num2 = _tagScroll.VerticalOffset + ((num > 0) ? (-60.0) : 60.0);
						if (num2 < 0.0)
						{
							num2 = 0.0;
						}
						if (num2 > _tagScroll.ScrollableHeight)
						{
							num2 = _tagScroll.ScrollableHeight;
						}
						_tagScroll.ScrollToVerticalOffset(num2);
						handled = true;
					}
				}
				catch
				{
				}
			}
			if (msg == 786)
			{
				Toggle();
				handled = true;
			}
			return IntPtr.Zero;
		}

		protected override void OnClosed(EventArgs e)
		{
			try
			{
				Native.UnregisterHotKey(new WindowInteropHelper(this).Handle, 1);
			}
			catch
			{
			}
			base.OnClosed(e);
		}
	}
	internal sealed class EdgeTabWindow : Window
	{
		public const double TabW = 32.0;

		public const double TabH = 368.0;

		private const double HotW = 26.0;

		private const double R = 14.0;

		private readonly DrawerWindow _owner;

		private Grid _root;

		private Grid _tab;

		private TranslateTransform _shift;

		private System.Windows.Controls.Image _backdrop;

		private DispatcherTimer _watch;

		private int _idle;

		private bool _visible;

		private double TabTop => (base.Height - 368.0) / 2.0;

		public bool IsTabVisible => _visible;

		public EdgeTabWindow(DrawerWindow owner)
		{
			_owner = owner;
			base.WindowStyle = WindowStyle.None;
			base.AllowsTransparency = true;
			base.Background = System.Windows.Media.Brushes.Transparent;
			base.Topmost = true;
			base.ShowInTaskbar = false;
			base.ShowActivated = false;
			base.ResizeMode = ResizeMode.NoResize;
			base.WindowStartupLocation = WindowStartupLocation.Manual;
			base.Title = "SideDrawerTab";
			base.UseLayoutRounding = true;
			TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
			Rect workArea = SystemParameters.WorkArea;
			base.Left = workArea.Left;
			base.Top = workArea.Top;
			base.Width = 38.0;
			base.Height = workArea.Height;
			Build();
			_watch = new DispatcherTimer();
			_watch.Interval = TimeSpan.FromMilliseconds(60.0);
			DispatcherTimer watch = _watch;
			EventHandler value = delegate
			{
				Watch();
			};
			watch.Tick += value;
			_watch.Start();
		}

		private void Build()
		{
			_root = new Grid();
			_root.Background = System.Windows.Media.Brushes.Transparent;
			base.Content = _root;
			_tab = new Grid();
			_tab.Width = 32.0;
			_tab.Height = 368.0;
			_tab.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			_tab.VerticalAlignment = VerticalAlignment.Center;
			_shift = new TranslateTransform(-40.0, 0.0);
			_tab.RenderTransform = _shift;
			_tab.Cursor = System.Windows.Input.Cursors.Hand;
			_tab.ToolTip = "点击展开侧边栏";
			Glass.Shadow(_tab, 26.0, 0.45, null);
			_root.Children.Add(_tab);
			Geometry geometry = Ribbon(32.0, 368.0, 16.0, 0.0);
			Grid grid = new Grid();
			grid.OpacityMask = Glass.Mask(geometry, 32.0, 368.0);
			_backdrop = new System.Windows.Controls.Image();
			_backdrop.Stretch = Stretch.Fill;
			grid.Children.Add(_backdrop);
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(1.0, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(96, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(26, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.55));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(44, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			rectangle.Fill = linearGradientBrush;
			grid.Children.Add(rectangle);
			System.Windows.Shapes.Rectangle rectangle2 = new System.Windows.Shapes.Rectangle();
			rectangle2.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(108, 8, 8, 16));
			grid.Children.Add(rectangle2);
			System.Windows.Shapes.Rectangle rectangle3 = new System.Windows.Shapes.Rectangle();
			ImageBrush imageBrush = new ImageBrush(Glass.Noise(64, 64, 5));
			imageBrush.TileMode = TileMode.Tile;
			imageBrush.Viewport = new Rect(0.0, 0.0, 64.0, 64.0);
			imageBrush.ViewportUnits = BrushMappingMode.Absolute;
			rectangle3.Fill = imageBrush;
			rectangle3.Opacity = 0.035;
			grid.Children.Add(rectangle3);
			System.Windows.Shapes.Rectangle rectangle4 = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush2 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush2.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush2.EndPoint = new System.Windows.Point(0.0, 1.0);
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(0, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.45));
			rectangle4.Fill = linearGradientBrush2;
			grid.Children.Add(rectangle4);
			_tab.Children.Add(grid);
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
			path.Data = geometry;
			System.Windows.Media.LinearGradientBrush linearGradientBrush3 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush3.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush3.EndPoint = new System.Windows.Point(1.0, 1.0);
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(215, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush3.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			path.Stroke = linearGradientBrush3;
			path.StrokeThickness = 1.0;
			_tab.Children.Add(path);
			TextBlock textBlock = new TextBlock();
			textBlock.Text = "\ue76c";
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
			textBlock.FontSize = 12.0;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			textBlock.Margin = new Thickness(0.0);
			textBlock.IsHitTestVisible = false;
			DropShadowEffect dropShadowEffect = new DropShadowEffect();
			dropShadowEffect.Color = Colors.Black;
			dropShadowEffect.BlurRadius = 6.0;
			dropShadowEffect.ShadowDepth = 0.0;
			dropShadowEffect.Opacity = 0.65;
			textBlock.Effect = dropShadowEffect;
			_tab.Children.Add(textBlock);
			_tab.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				HideNow();
				if (_owner != null)
				{
					_owner.OpenFromEdge();
				}
			};
		}

		private static Geometry TrackGeometry(double w, double h)
		{
			GeometryGroup geometryGroup = new GeometryGroup();
			double num = w - 15.0;
			double num2 = w - 5.0;
			geometryGroup.Children.Add(new LineGeometry(new System.Windows.Point(num, 8.0), new System.Windows.Point(num, h - 8.0)));
			geometryGroup.Children.Add(new LineGeometry(new System.Windows.Point(num2, 8.0), new System.Windows.Point(num2, h - 8.0)));
			for (double num3 = 14.0; num3 < h - 10.0; num3 += 20.0)
			{
				geometryGroup.Children.Add(new LineGeometry(new System.Windows.Point(num - 3.0, num3), new System.Windows.Point(num2 + 2.0, num3)));
			}
			geometryGroup.Freeze();
			return geometryGroup;
		}

		private static UIElement BuildTrack(double w, double h)
		{
			return new System.Windows.Shapes.Path
			{
				Data = TrackGeometry(w, h),
				Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				StrokeThickness = 1.0,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				IsHitTestVisible = false
			};
		}

		private static Geometry Ribbon(double w, double h, double r, double bow)
		{
			StreamGeometry streamGeometry = new StreamGeometry();
			using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
			{
				streamGeometryContext.BeginFigure(new System.Windows.Point(0.0, 0.0), isFilled: true, isClosed: true);
				streamGeometryContext.LineTo(new System.Windows.Point(w - r, 0.0), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(w, r), new System.Windows.Size(r, r), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(new System.Windows.Point(w, h - r), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.ArcTo(new System.Windows.Point(w - r, h), new System.Windows.Size(r, r), 0.0, isLargeArc: false, SweepDirection.Clockwise, isStroked: true, isSmoothJoin: false);
				streamGeometryContext.LineTo(new System.Windows.Point(0.0, h), isStroked: true, isSmoothJoin: false);
				streamGeometryContext.QuadraticBezierTo(new System.Windows.Point(bow, h / 2.0), new System.Windows.Point(0.0, 0.0), isStroked: true, isSmoothJoin: false);
			}
			streamGeometry.Freeze();
			return streamGeometry;
		}

		private void Watch()
		{
			if (_owner != null && _owner.IsOpen)
			{
				if (_visible)
				{
					HideNow();
				}
				_idle = 0;
			}
			else
			{
				if (!Native.GetCursorPos(out var pt))
				{
					return;
				}
				double[] array = Glass.Dpi(this);
				if (array[0] <= 0.0)
				{
					array[0] = 1.0;
				}
				if (array[1] <= 0.0)
				{
					array[1] = 1.0;
				}
				double num = (double)pt.X / array[0];
				double num2 = (double)pt.Y / array[1];
				bool flag = num2 >= TabTop - 40.0 && num2 <= TabTop + 368.0 + 40.0;
				bool num3 = num >= base.Left - 2.0 && num <= base.Left + 26.0 && flag;
				bool flag2 = _visible && num >= base.Left && num <= base.Left + 32.0 + 10.0 && num2 >= TabTop - 10.0 && num2 <= TabTop + 368.0 + 10.0;
				if (num3 || flag2)
				{
					_idle = 0;
					if (!_visible)
					{
						ShowTab();
					}
				}
				else
				{
					_idle += 60;
					if (_visible && _idle >= 420)
					{
						HideTab();
					}
				}
			}
		}

		public void ShowTab()
		{
			if (_visible)
			{
				return;
			}
			_visible = true;
			try
			{
				ImageSource imageSource = Glass.Backdrop(base.Left, base.Top + TabTop, 32.0, 368.0, this);
				if (imageSource != null)
				{
					_backdrop.Source = imageSource;
				}
			}
			catch
			{
			}
			try
			{
				Native.KeepTopmost(new WindowInteropHelper(this).Handle);
			}
			catch
			{
			}
			try
			{
				System.Windows.Point point = _tab.PointToScreen(new System.Windows.Point(0.0, 0.0));
				Program.Log("tab screen=" + point.X.ToString("0") + "," + point.Y.ToString("0") + " dpi=" + Glass.Dpi(this)[0].ToString("0.00") + " winTop=" + base.Top.ToString("0") + " winH=" + base.Height.ToString("0"));
			}
			catch
			{
			}
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_shift.X = -40.0;
			DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(280.0));
			doubleAnimation.EasingFunction = new BackEase
			{
				Amplitude = 0.22,
				EasingMode = EasingMode.EaseOut
			};
			_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
		}

		public void HideTab()
		{
			if (_visible)
			{
				_visible = false;
				DoubleAnimation doubleAnimation = new DoubleAnimation(-40.0, TimeSpan.FromMilliseconds(200.0));
				doubleAnimation.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
			}
		}

		public void HideNow()
		{
			_visible = false;
			_idle = 0;
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_shift.X = -40.0;
		}

		protected override void OnSourceInitialized(EventArgs e)
		{
			base.OnSourceInitialized(e);
			IntPtr handle = new WindowInteropHelper(this).Handle;
			int windowLong = Native.GetWindowLong(handle, -20);
			Native.SetWindowLong(handle, -20, windowLong | 0x80 | 0x8000000);
		}
	}
	internal class FolderDef
	{
		public string Name = "";

		public double Size;

		public double X = -1.0;

		public double Y = -1.0;

		public int Span = 1;

		public List<ItemCfg> Items = new List<ItemCfg>();
	}
	internal static class Glass
	{
		public static double[] Dpi(Visual v)
		{
			double num = 1.0;
			double num2 = 1.0;
			try
			{
				PresentationSource presentationSource = PresentationSource.FromVisual(v);
				if (presentationSource != null && presentationSource.CompositionTarget != null)
				{
					System.Windows.Media.Matrix transformToDevice = presentationSource.CompositionTarget.TransformToDevice;
					num = transformToDevice.M11;
					num2 = transformToDevice.M22;
				}
			}
			catch
			{
			}
			return new double[2] { num, num2 };
		}

		public static BitmapSource Capture(double left, double top, double w, double h, Visual dpiFrom)
		{
			double[] array = Dpi(dpiFrom);
			int sourceX = (int)Math.Round(left * array[0]);
			int sourceY = (int)Math.Round(top * array[1]);
			int num = (int)Math.Round(w * array[0]);
			int num2 = (int)Math.Round(h * array[1]);
			if (num < 4 || num2 < 4)
			{
				return null;
			}
			using Bitmap bitmap = new Bitmap(num, num2, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap))
			{
				graphics.CopyFromScreen(sourceX, sourceY, 0, 0, new System.Drawing.Size(num, num2), CopyPixelOperation.SourceCopy);
			}
			BitmapData bitmapData = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, num, num2), ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
			try
			{
				int stride = bitmapData.Stride;
				byte[] array2 = new byte[stride * num2];
				Marshal.Copy(bitmapData.Scan0, array2, 0, array2.Length);
				BitmapSource bitmapSource = BitmapSource.Create(num, num2, 96.0, 96.0, PixelFormats.Bgra32, null, array2, stride);
				bitmapSource.Freeze();
				return bitmapSource;
			}
			finally
			{
				bitmap.UnlockBits(bitmapData);
			}
		}

		public static BitmapSource RenderElement(FrameworkElement el, int w, int h)
		{
			el.Width = w;
			el.Height = h;
			el.Measure(new System.Windows.Size(w, h));
			el.Arrange(new Rect(0.0, 0.0, w, h));
			el.UpdateLayout();
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(w, h, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(el);
			renderTargetBitmap.Freeze();
			return renderTargetBitmap;
		}

		public static ImageSource BlurDown(BitmapSource src, int w, int h)
		{
			int num = 10;
			int num2 = Math.Max(2, w / num);
			int h2 = Math.Max(2, h / num);
			BitmapSource source = RenderElement(new System.Windows.Controls.Image
			{
				Source = src,
				Stretch = Stretch.Fill,
				Effect = new BlurEffect
				{
					KernelType = KernelType.Gaussian,
					Radius = Math.Max(4.0, Math.Min(14.0, (double)num2 / 4.0)),
					RenderingBias = RenderingBias.Quality
				}
			}, num2, h2);
			System.Windows.Controls.Image obj = new System.Windows.Controls.Image
			{
				Source = source,
				Stretch = Stretch.Fill
			};
			RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
			return RenderElement(obj, w, h);
		}

		public static ImageSource Backdrop(double left, double top, double w, double h, Visual dpiFrom)
		{
			try
			{
				BitmapSource bitmapSource = Capture(left, top, w, h, dpiFrom);
				if (bitmapSource == null)
				{
					return null;
				}
				return BlurDown(bitmapSource, (int)Math.Round(w), (int)Math.Round(h));
			}
			catch
			{
				return null;
			}
		}

		public static System.Windows.Media.Brush Mask(Geometry geo, double w, double h)
		{
			return new DrawingBrush
			{
				Drawing = new GeometryDrawing(System.Windows.Media.Brushes.White, null, geo),
				Viewbox = new Rect(0.0, 0.0, w, h),
				ViewboxUnits = BrushMappingMode.Absolute,
				Viewport = new Rect(0.0, 0.0, w, h),
				ViewportUnits = BrushMappingMode.Absolute,
				Stretch = Stretch.Fill
			};
		}

		public static ImageSource Noise(int w, int h, int seed)
		{
			Random random = new Random(seed);
			int num = w * 4;
			byte[] array = new byte[num * h];
			for (int i = 0; i < w * h; i++)
			{
				array[i * 4 + 2] = (array[i * 4 + 1] = (array[i * 4] = (byte)random.Next(0, 255)));
				array[i * 4 + 3] = byte.MaxValue;
			}
			BitmapSource bitmapSource = BitmapSource.Create(w, h, 96.0, 96.0, PixelFormats.Bgra32, null, array, num);
			bitmapSource.Freeze();
			return bitmapSource;
		}

		public static void Shadow(UIElement el, double blur, double opacity, System.Windows.Media.Color? color)
		{
			DropShadowEffect dropShadowEffect = new DropShadowEffect();
			dropShadowEffect.Color = (color.HasValue ? color.Value : Colors.Black);
			dropShadowEffect.BlurRadius = blur;
			dropShadowEffect.ShadowDepth = 0.0;
			dropShadowEffect.Opacity = opacity;
			el.Effect = dropShadowEffect;
		}
	}
	internal static class GpuMeter
	{
		private struct PdhFmtCounterValue
		{
			public uint CStatus;

			public double DoubleValue;
		}

		private struct PdhFmtCounterValueItem
		{
			public IntPtr Name;

			public PdhFmtCounterValue Value;
		}

		private const uint PdhFmtDouble = 512u;

		private const uint ErrorSuccess = 0u;

		private static IntPtr _query;

		private static IntPtr _counter;

		private static bool _failed;

		private static bool _primed;

		[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
		private static extern uint PdhOpenQueryW(string dataSource, IntPtr userData, out IntPtr query);

		[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
		private static extern uint PdhAddEnglishCounterW(IntPtr query, string path, IntPtr userData, out IntPtr counter);

		[DllImport("pdh.dll")]
		private static extern uint PdhCollectQueryData(IntPtr query);

		[DllImport("pdh.dll", CharSet = CharSet.Unicode)]
		private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize, out uint itemCount, IntPtr buffer);

		public static double[] Sample()
		{
			if (_failed)
			{
				return null;
			}
			try
			{
				if (_query == IntPtr.Zero)
				{
					uint num = PdhOpenQueryW(null, IntPtr.Zero, out _query);
					if (num != 0)
					{
						Program.Log("pdh open err " + num);
						_failed = true;
						return null;
					}
					uint num2 = PdhAddEnglishCounterW(_query, "\\GPU Engine(*)\\Utilization Percentage", IntPtr.Zero, out _counter);
					if (num2 != 0)
					{
						Program.Log("pdh add err " + num2);
						_failed = true;
						return null;
					}
					PdhCollectQueryData(_query);
					_primed = true;
					return null;
				}
				if (PdhCollectQueryData(_query) != 0)
				{
					return null;
				}
				if (!_primed)
				{
					_primed = true;
					return null;
				}
				uint bufferSize = 0u;
				uint itemCount = 0u;
				PdhGetFormattedCounterArrayW(_counter, 512u, ref bufferSize, out itemCount, IntPtr.Zero);
				if (bufferSize == 0 || itemCount == 0)
				{
					return null;
				}
				IntPtr intPtr = Marshal.AllocHGlobal((int)bufferSize);
				try
				{
					if (PdhGetFormattedCounterArrayW(_counter, 512u, ref bufferSize, out itemCount, intPtr) != 0)
					{
						return null;
					}
					Dictionary<string, double> dictionary = new Dictionary<string, double>();
					int num3 = Marshal.SizeOf(typeof(PdhFmtCounterValueItem));
					for (int i = 0; i < itemCount; i++)
					{
						PdhFmtCounterValueItem pdhFmtCounterValueItem = (PdhFmtCounterValueItem)Marshal.PtrToStructure(new IntPtr(intPtr.ToInt64() + (long)i * (long)num3), typeof(PdhFmtCounterValueItem));
						string text = Marshal.PtrToStringUni(pdhFmtCounterValueItem.Name);
						if (text == null || text.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0 || pdhFmtCounterValueItem.Value.CStatus != 0)
						{
							continue;
						}
						double doubleValue = pdhFmtCounterValueItem.Value.DoubleValue;
						if (!double.IsNaN(doubleValue) && !(doubleValue < 0.0))
						{
							string key = AdapterKey(text);
							if (!dictionary.ContainsKey(key))
							{
								dictionary[key] = 0.0;
							}
							dictionary[key] += doubleValue;
						}
					}
					if (dictionary.Count == 0)
					{
						return null;
					}
					List<double> list = new List<double>(dictionary.Values);
					list.Sort();
					list.Reverse();
					for (int j = 0; j < list.Count; j++)
					{
						if (list[j] > 100.0)
						{
							list[j] = 100.0;
						}
					}
					return new double[2]
					{
						list[0],
						(list.Count > 1) ? list[1] : (-1.0)
					};
				}
				finally
				{
					Marshal.FreeHGlobal(intPtr);
				}
			}
			catch
			{
				_failed = true;
				return null;
			}
		}

		private static string AdapterKey(string inst)
		{
			int num = inst.IndexOf("luid_", StringComparison.OrdinalIgnoreCase);
			if (num < 0)
			{
				return "0";
			}
			int num2 = inst.IndexOf("eng_", num, StringComparison.OrdinalIgnoreCase);
			if (num2 <= num)
			{
				return inst.Substring(num);
			}
			return inst.Substring(num, num2 - num);
		}
	}
	internal static class GpuTemp
	{
		private const int NvmlSuccess = 0;

		private const int SensorGpu = 0;

		private static int _valueTenths = -1;

		private static DateTime _stamp = DateTime.MinValue;

		private static bool _started;

		private static bool _logged;

		private static bool _unavailable;

		private static IntPtr _device = IntPtr.Zero;

		private static bool _inited;

		private static readonly object _lock = new object();

		public static double Value
		{
			get
			{
				if (_valueTenths >= 0)
				{
					return (double)_valueTenths / 10.0;
				}
				return -1.0;
			}
		}

		[DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern int nvmlInit_v2();

		[DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern int nvmlDeviceGetCount_v2(out uint count);

		[DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

		[DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
		private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);

		public static void Start()
		{
			lock (_lock)
			{
				if (_started)
				{
					return;
				}
				_started = true;
			}
			Thread thread = new Thread((ThreadStart)delegate
			{
				while (true)
				{
					try
					{
						double num = Sample();
						if (num > 0.0)
						{
							_valueTenths = (int)Math.Round(num * 10.0);
							_stamp = DateTime.Now;
							if (!_logged)
							{
								_logged = true;
								Program.Log("gpu temp " + num.ToString("0.0") + " via nvml");
							}
						}
						else if ((DateTime.Now - _stamp).TotalSeconds > 20.0)
						{
							_valueTenths = -1;
						}
					}
					catch (DllNotFoundException)
					{
						_unavailable = true;
						Program.Log("gpu temp off: nvml.dll not found");
						break;
					}
					catch (EntryPointNotFoundException)
					{
						_unavailable = true;
						Program.Log("gpu temp off: nvml entry missing");
						break;
					}
					catch
					{
					}
					try
					{
						Thread.Sleep(3000);
					}
					catch
					{
						break;
					}
				}
			});
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.BelowNormal;
			thread.Name = "DesktopWindowGpuTemp";
			thread.Start();
		}

		private static double Sample()
		{
			if (_unavailable)
			{
				return -1.0;
			}
			if (!_inited)
			{
				if (nvmlInit_v2() != 0)
				{
					_unavailable = true;
					Program.Log("gpu temp off: nvml init failed");
					return -1.0;
				}
				if (nvmlDeviceGetCount_v2(out var count) != 0 || count == 0)
				{
					_unavailable = true;
					Program.Log("gpu temp off: no device");
					return -1.0;
				}
				if (nvmlDeviceGetHandleByIndex_v2(0u, out _device) != 0)
				{
					_unavailable = true;
					Program.Log("gpu temp off: no handle");
					return -1.0;
				}
				_inited = true;
			}
			if (nvmlDeviceGetTemperature(_device, 0, out var temp) != 0)
			{
				return -1.0;
			}
			if (temp < 15 || temp > 115)
			{
				return -1.0;
			}
			return temp;
		}
	}
	internal class GroupDef
	{
		public string Name = "";

		public bool Expanded;

		public List<string> Items = new List<string>();
	}
	internal sealed class HotkeyWindow : Window
	{
		private readonly TextBlock _hint;

		private int _mods;

		private int _vk;

		private readonly Border _okBtn;

		public int Modifiers => _mods;

		public int VirtualKey => _vk;

		public HotkeyWindow(int mods, int vk, System.Windows.Media.Color accent)
		{
			base.WindowStyle = WindowStyle.None;
			base.AllowsTransparency = true;
			base.Background = System.Windows.Media.Brushes.Transparent;
			base.ShowInTaskbar = false;
			base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			base.Width = 380.0;
			base.Height = 190.0;
			base.Topmost = true;
			base.ResizeMode = ResizeMode.NoResize;
			Border border = new Border
			{
				CornerRadius = new CornerRadius(18.0),
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(246, 26, 26, 36)),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderThickness = new Thickness(1.0),
				Padding = new Thickness(22.0, 18.0, 22.0, 16.0)
			};
			StackPanel stackPanel = new StackPanel
			{
				Children = { (UIElement)new TextBlock
				{
					Text = "按下新的快捷键",
					FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
					FontSize = 13.0,
					Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(230, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
					Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
				} }
			};
			Border border2 = new Border
			{
				CornerRadius = new CornerRadius(12.0),
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderThickness = new Thickness(1.0),
				Padding = new Thickness(16.0, 12.0, 16.0, 12.0)
			};
			_hint = new TextBlock
			{
				Text = Describe(mods, vk),
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				FontSize = 18.0,
				FontWeight = FontWeights.SemiBold,
				Foreground = System.Windows.Media.Brushes.White,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Center
			};
			border2.Child = _hint;
			stackPanel.Children.Add(border2);
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
				Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
			};
			Border border3 = Btn("取消", primary: false, accent);
			_okBtn = Btn("确定", primary: true, accent);
			border3.MouseLeftButtonUp += delegate
			{
				base.DialogResult = false;
				Close();
			};
			_okBtn.MouseLeftButtonUp += delegate
			{
				if (_vk != 0)
				{
					base.DialogResult = true;
					Close();
				}
			};
			stackPanel2.Children.Add(border3);
			stackPanel2.Children.Add(_okBtn);
			stackPanel.Children.Add(stackPanel2);
			border.Child = stackPanel;
			base.Content = border;
			_mods = mods;
			_vk = vk;
			base.PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
			{
				e.Handled = true;
				Key key = ((e.Key == Key.System) ? e.SystemKey : e.Key);
				switch (key)
				{
				case Key.None:
				case Key.LWin:
				case Key.RWin:
				case Key.LeftShift:
				case Key.RightShift:
				case Key.LeftCtrl:
				case Key.RightCtrl:
				case Key.LeftAlt:
				case Key.RightAlt:
					break;
				case Key.Escape:
					base.DialogResult = false;
					Close();
					break;
				default:
				{
					int num = 0;
					if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
					{
						num |= 2;
					}
					if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
					{
						num |= 1;
					}
					if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
					{
						num |= 4;
					}
					if ((Keyboard.Modifiers & ModifierKeys.Windows) != 0)
					{
						num |= 8;
					}
					int num2 = KeyInterop.VirtualKeyFromKey(key);
					if (num2 != 0)
					{
						if (num == 0 && (num2 < 112 || num2 > 123))
						{
							_hint.Text = "请带上 Ctrl / Alt / Shift / Win";
						}
						else
						{
							_mods = num;
							_vk = num2;
							_hint.Text = Describe(num, num2);
						}
					}
					break;
				}
				}
			};
			base.Loaded += delegate
			{
				Focus();
			};
		}

		public static string Describe(int mods, int vk)
		{
			string text = "";
			if (((uint)mods & 2u) != 0)
			{
				text += "Ctrl + ";
			}
			if (((uint)mods & (true ? 1u : 0u)) != 0)
			{
				text += "Alt + ";
			}
			if (((uint)mods & 4u) != 0)
			{
				text += "Shift + ";
			}
			if (((uint)mods & 8u) != 0)
			{
				text += "Win + ";
			}
			return text + KeyName(vk);
		}

		private static string KeyName(int vk)
		{
			if (vk >= 65 && vk <= 90)
			{
				return ((char)vk).ToString();
			}
			if (vk >= 48 && vk <= 57)
			{
				return ((char)vk).ToString();
			}
			if (vk >= 96 && vk <= 105)
			{
				return "小键盘" + (vk - 96);
			}
			if (vk >= 112 && vk <= 123)
			{
				return "F" + (vk - 111);
			}
			return vk switch
			{
				32 => "空格", 
				13 => "回车", 
				9 => "Tab", 
				27 => "Esc", 
				192 => "`", 
				189 => "-", 
				187 => "=", 
				219 => "[", 
				221 => "]", 
				186 => ";", 
				222 => "'", 
				220 => "\\", 
				188 => ",", 
				190 => ".", 
				191 => "/", 
				37 => "←", 
				38 => "↑", 
				39 => "→", 
				40 => "↓", 
				33 => "PageUp", 
				34 => "PageDown", 
				35 => "End", 
				36 => "Home", 
				45 => "Insert", 
				46 => "Delete", 
				_ => "VK" + vk, 
			};
		}

		private Border Btn(string text, bool primary, System.Windows.Media.Color accent)
		{
			return new Border
			{
				CornerRadius = new CornerRadius(9.0),
				Padding = new Thickness(18.0, 7.0, 18.0, 8.0),
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				Background = new SolidColorBrush(primary ? System.Windows.Media.Color.FromArgb(235, accent.R, accent.G, accent.B) : System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderThickness = new Thickness(1.0),
				Child = new TextBlock
				{
					Text = text,
					FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
					FontSize = 13.0,
					Foreground = (primary ? new SolidColorBrush(System.Windows.Media.Color.FromArgb(byte.MaxValue, 24, 24, 30)) : System.Windows.Media.Brushes.White)
				}
			};
		}
	}
	internal static class IconCache
	{
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct SHFILEINFO
		{
			public IntPtr hIcon;

			public int iIcon;

			public uint dwAttributes;

			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
			public string szDisplayName;

			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
			public string szTypeName;
		}

		[ComImport]
		[Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		private interface IImageList
		{
			int Add(IntPtr hbmImage, IntPtr hbmMask, out int pi);

			int ReplaceIcon(int i, IntPtr hicon, out int pi);

			int SetOverlayImage(int iImage, int iOverlay);

			int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);

			int AddMasked(IntPtr hbmImage, int crMask, out int pi);

			int Draw(IntPtr pimldp);

			int Remove(int i);

			int GetIcon(int i, int flags, out IntPtr picon);
		}

		private const uint SHGFI_ICON = 256u;

		private const uint SHGFI_LARGEICON = 0u;

		private const uint SHGFI_SYSICONINDEX = 16384u;

		private const int SHIL_EXTRALARGE = 2;

		private const int SHIL_JUMBO = 4;

		private static readonly Dictionary<string, ImageSource> _cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

		private static readonly Dictionary<string, ImageSource> _sized = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);

		private static readonly object _lock = new object();

		[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, out SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

		[DllImport("shell32.dll")]
		private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool DestroyIcon(IntPtr hIcon);

		public static ImageSource Get(string path)
		{
			lock (_lock)
			{
				if (_cache.TryGetValue(path, out var value))
				{
					return value;
				}
			}
			try
			{
				string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(path);
				string text = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons", fileNameWithoutExtension + ".png");
				if (File.Exists(text))
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.UriSource = new Uri(text);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					lock (_lock)
					{
						_cache[path] = bitmapImage;
					}
					return bitmapImage;
				}
			}
			catch
			{
			}
			ImageSource imageSource = null;
			try
			{
				imageSource = LoadHighQuality(path);
			}
			catch
			{
			}
			if (imageSource == null)
			{
				try
				{
					imageSource = LoadFallback(path);
				}
				catch
				{
				}
			}
			if (imageSource == null)
			{
				imageSource = new DrawingImage();
			}
			else
			{
				try
				{
					ImageSource imageSource2 = Trim(imageSource);
					if (imageSource2 != null)
					{
						imageSource = imageSource2;
					}
				}
				catch
				{
				}
			}
			lock (_lock)
			{
				_cache[path] = imageSource;
				return imageSource;
			}
		}

		public static ImageSource GetSized(string path, double dip, double dpi)
		{
			if (string.IsNullOrEmpty(path))
			{
				return Get(path);
			}
			int num = (int)Math.Round(dip * ((dpi > 0.0) ? dpi : 1.0));
			if (num < 16)
			{
				num = 16;
			}
			if (num > 512)
			{
				num = 512;
			}
			string key = path + "|" + num;
			lock (_lock)
			{
				if (_sized.TryGetValue(key, out var value))
				{
					return value;
				}
			}
			ImageSource imageSource = Get(path);
			ImageSource imageSource2 = imageSource;
			try
			{
				if (imageSource is BitmapSource { PixelWidth: >2 } bitmapSource && Math.Abs(bitmapSource.PixelWidth - num) > 2)
				{
					DrawingVisual drawingVisual = new DrawingVisual();
					RenderOptions.SetBitmapScalingMode(drawingVisual, BitmapScalingMode.LowQuality);
					using (DrawingContext drawingContext = drawingVisual.RenderOpen())
					{
						drawingContext.DrawImage(bitmapSource, new Rect(0.0, 0.0, num, num));
					}
					RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(num, num, 96.0, 96.0, PixelFormats.Pbgra32);
					renderTargetBitmap.Render(drawingVisual);
					renderTargetBitmap.Freeze();
					imageSource2 = renderTargetBitmap;
				}
			}
			catch
			{
				imageSource2 = imageSource;
			}
			lock (_lock)
			{
				_sized[key] = imageSource2;
				return imageSource2;
			}
		}

		private static ImageSource Trim(ImageSource source)
		{
			if (!(source is BitmapSource bitmapSource))
			{
				return null;
			}
			BitmapSource bitmapSource2 = bitmapSource;
			if (bitmapSource.Format != PixelFormats.Bgra32 && bitmapSource.Format != PixelFormats.Pbgra32)
			{
				bitmapSource2 = new FormatConvertedBitmap(bitmapSource, PixelFormats.Bgra32, null, 0.0);
			}
			int pixelWidth = bitmapSource2.PixelWidth;
			int pixelHeight = bitmapSource2.PixelHeight;
			if (pixelWidth < 2 || pixelHeight < 2 || pixelWidth > 512 || pixelHeight > 512)
			{
				return bitmapSource;
			}
			int num = pixelWidth * 4;
			byte[] array = new byte[num * pixelHeight];
			bitmapSource2.CopyPixels(array, num, 0);
			int num2 = pixelWidth;
			int num3 = pixelHeight;
			int num4 = -1;
			int num5 = -1;
			for (int i = 0; i < pixelHeight; i++)
			{
				int num6 = i * num;
				for (int j = 0; j < pixelWidth; j++)
				{
					if (array[num6 + j * 4 + 3] > 20)
					{
						if (j < num2)
						{
							num2 = j;
						}
						if (j > num4)
						{
							num4 = j;
						}
						if (i < num3)
						{
							num3 = i;
						}
						if (i > num5)
						{
							num5 = i;
						}
					}
				}
			}
			if (num4 < 0)
			{
				return bitmapSource;
			}
			int num7 = num4 - num2 + 1;
			int num8 = num5 - num3 + 1;
			if ((double)num7 > (double)pixelWidth * 0.72 && (double)num8 > (double)pixelHeight * 0.72)
			{
				return bitmapSource;
			}
			int num9 = Math.Max(1, (int)((double)Math.Max(num7, num8) * 0.04));
			int num10 = Math.Max(0, num2 - num9);
			int num11 = Math.Max(0, num3 - num9);
			int num12 = Math.Min(pixelWidth - 1, num4 + num9);
			int num13 = Math.Min(pixelHeight - 1, num5 + num9);
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource2, new Int32Rect(num10, num11, num12 - num10 + 1, num13 - num11 + 1));
			croppedBitmap.Freeze();
			return croppedBitmap;
		}

		private static ImageSource FromHIcon(IntPtr h)
		{
			if (h == IntPtr.Zero)
			{
				return null;
			}
			try
			{
				BitmapSource bitmapSource = Imaging.CreateBitmapSourceFromHIcon(h, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
				bitmapSource.Freeze();
				return bitmapSource;
			}
			finally
			{
				DestroyIcon(h);
			}
		}

		private static int SysIndex(string path)
		{
			SHFILEINFO psfi = default(SHFILEINFO);
			SHGetFileInfo(path, 0u, out psfi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 16384u);
			return psfi.iIcon;
		}

		private static ImageSource LoadHighQuality(string path)
		{
			int num = SysIndex(path);
			if (num <= 0)
			{
				return null;
			}
			Guid riid = typeof(IImageList).GUID;
			int[] array = new int[2] { 4, 2 };
			foreach (int iImageList in array)
			{
				IImageList ppv = null;
				try
				{
					if (SHGetImageList(iImageList, ref riid, out ppv) == 0 && ppv != null && ppv.GetIcon(num, 1, out var picon) == 0 && picon != IntPtr.Zero)
					{
						ImageSource imageSource = FromHIcon(picon);
						if (imageSource != null)
						{
							return imageSource;
						}
					}
				}
				catch
				{
				}
				finally
				{
					if (ppv != null)
					{
						Marshal.ReleaseComObject(ppv);
					}
				}
			}
			return null;
		}

		private static ImageSource LoadFallback(string path)
		{
			SHFILEINFO psfi = default(SHFILEINFO);
			SHGetFileInfo(path, 0u, out psfi, (uint)Marshal.SizeOf(typeof(SHFILEINFO)), 256u);
			return FromHIcon(psfi.hIcon);
		}
	}
	internal sealed class InputBox : Window
	{
		private readonly System.Windows.Controls.TextBox _box;

		public string Value { get; private set; }

		public InputBox(string title, string initial)
		{
			base.WindowStyle = WindowStyle.None;
			base.AllowsTransparency = true;
			base.Background = System.Windows.Media.Brushes.Transparent;
			base.ShowInTaskbar = false;
			base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
			base.Width = 360.0;
			base.Height = 168.0;
			base.Topmost = true;
			base.ResizeMode = ResizeMode.NoResize;
			Border border = new Border
			{
				CornerRadius = new CornerRadius(18.0),
				Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(246, 26, 26, 36)),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderThickness = new Thickness(1.0),
				Padding = new Thickness(22.0, 18.0, 22.0, 16.0)
			};
			StackPanel stackPanel = new StackPanel();
			TextBlock element = new TextBlock
			{
				Text = title,
				FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
				FontSize = 13.0,
				Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(230, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
			};
			stackPanel.Children.Add(element);
			_box = new System.Windows.Controls.TextBox();
			_box.Text = initial ?? "";
			_box.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_box.FontSize = 15.0;
			_box.Padding = new Thickness(10.0, 8.0, 10.0, 8.0);
			_box.CaretBrush = System.Windows.Media.Brushes.White;
			_box.Foreground = System.Windows.Media.Brushes.White;
			_box.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_box.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(110, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_box.BorderThickness = new Thickness(1.0);
			stackPanel.Children.Add(_box);
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = System.Windows.Controls.Orientation.Horizontal,
				HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
				Margin = new Thickness(0.0, 14.0, 0.0, 0.0)
			};
			Border border2 = Btn("取消", primary: false);
			Border border3 = Btn("确定", primary: true);
			border2.MouseLeftButtonUp += delegate
			{
				base.DialogResult = false;
				Close();
			};
			border3.MouseLeftButtonUp += delegate
			{
				Value = _box.Text;
				base.DialogResult = true;
				Close();
			};
			stackPanel2.Children.Add(border2);
			stackPanel2.Children.Add(border3);
			stackPanel.Children.Add(stackPanel2);
			border.Child = stackPanel;
			base.Content = border;
			base.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
			{
				if (e.Key == Key.Return)
				{
					Value = _box.Text;
					base.DialogResult = true;
					Close();
				}
				else if (e.Key == Key.Escape)
				{
					base.DialogResult = false;
					Close();
				}
			};
			base.Loaded += delegate
			{
				_box.Focus();
				_box.SelectAll();
			};
		}

		private Border Btn(string text, bool primary)
		{
			return new Border
			{
				CornerRadius = new CornerRadius(9.0),
				Padding = new Thickness(18.0, 7.0, 18.0, 8.0),
				Margin = new Thickness(8.0, 0.0, 0.0, 0.0),
				Cursor = System.Windows.Input.Cursors.Hand,
				Background = new SolidColorBrush(primary ? System.Windows.Media.Color.FromArgb(235, 90, 110, 170) : System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(90, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				BorderThickness = new Thickness(1.0),
				Child = new TextBlock
				{
					Text = text,
					FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI"),
					FontSize = 13.0,
					Foreground = System.Windows.Media.Brushes.White
				}
			};
		}
	}
	internal class Item
	{
		public string Name;

		public string Path;

		public bool IsFolder;

		public int FolderIndex = -1;

		public double Size;

		public double X = -1.0;

		public double Y = -1.0;

		public int Span = 1;

		public ItemCfg Cfg;

		public List<Item> Children = new List<Item>();

		public ImageSource Icon;
	}
	internal class ItemCfg
	{
		public string Path = "";

		public double Size;

		public double X = -1.0;

		public double Y = -1.0;

		public int Span = 1;
	}
	internal class LyricLine
	{
		public double Time;

		public string Text = "";
	}
	internal static class Lyrics
	{
		private static readonly Dictionary<string, LyricLine[]> _cache;

		private static readonly object _lock;

		private static DateTime _lrclibCooldownUntil;

		static Lyrics()
		{
			_cache = new Dictionary<string, LyricLine[]>();
			_lock = new object();
			_lrclibCooldownUntil = DateTime.MinValue;
			try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			}
			catch
			{
			}
		}

		public static LyricLine[] Get(string title, string artist, double dur)
		{
			if (string.IsNullOrEmpty(title))
			{
				return new LyricLine[0];
			}
			string key = title + "\u0001" + artist;
			lock (_lock)
			{
				if (_cache.TryGetValue(key, out var value))
				{
					return value;
				}
			}
			string text = Clean(title);
			string artist2 = Clean(artist);
			Program.Log("lyric lookup title=[" + title + "] artist=[" + artist + "] dur=" + dur.ToString("0"));
			LyricLine[] array = new LyricLine[0];
			LyricLine[] array2 = LocalLrc(text, artist);
			if (array2 != null && array2.Length != 0)
			{
				lock (_lock)
				{
					_cache[key] = array2;
				}
				Program.Log("lyric result (local) lines=" + array2.Length + " for [" + text + "]");
				return array2;
			}
			try
			{
				array = Netease(text, artist2);
				Program.Log("netease lines=" + array.Length);
			}
			catch (Exception ex)
			{
				Program.Log("netease err: " + ex.Message);
			}
			if (array.Length == 0 && text.Length > 0)
			{
				try
				{
					array = Netease(text, "");
					Program.Log("netease(title only) lines=" + array.Length);
				}
				catch (Exception ex2)
				{
					Program.Log("netease2 err: " + ex2.Message);
				}
			}
			if (array.Length == 0)
			{
				try
				{
					array = QQ(text, artist2);
					Program.Log("qq lines=" + array.Length);
				}
				catch (Exception ex3)
				{
					Program.Log("qq err: " + ex3.Message);
				}
			}
			if (array.Length == 0 && _lrclibCooldownUntil < DateTime.Now)
			{
				try
				{
					array = LrclibGet(text, artist2, dur);
				}
				catch (Exception ex4)
				{
					Program.Log("lrclib get err: " + ex4.Message);
					MarkLrclibDown();
				}
				if (array.Length == 0)
				{
					try
					{
						array = LrclibSearch(text, artist2, dur);
					}
					catch (Exception ex5)
					{
						Program.Log("lrclib search err: " + ex5.Message);
						MarkLrclibDown();
					}
				}
			}
			lock (_lock)
			{
				_cache[key] = array;
			}
			Program.Log("lyric result lines=" + array.Length + " for [" + text + "]");
			return array;
		}

		private static void MarkLrclibDown()
		{
			_lrclibCooldownUntil = DateTime.Now.AddMinutes(10.0);
		}

		private static LyricLine[] LocalLrc(string title, string artist)
		{
			try
			{
				string text = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lyrics");
				if (!Directory.Exists(text))
				{
					return null;
				}
				string[] array = new string[3]
				{
					title + ".lrc",
					(title + " - " + artist).Trim() + ".lrc",
					artist + " - " + title + ".lrc"
				};
				foreach (string text2 in array)
				{
					if (string.IsNullOrWhiteSpace(text2) || text2.StartsWith(".lrc"))
					{
						continue;
					}
					string path = System.IO.Path.Combine(text, text2);
					if (!File.Exists(path))
					{
						string[] files = Directory.GetFiles(text, "*.lrc");
						foreach (string text3 in files)
						{
							if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(text3), System.IO.Path.GetFileNameWithoutExtension(text2), StringComparison.OrdinalIgnoreCase))
							{
								path = text3;
								break;
							}
						}
					}
					if (File.Exists(path))
					{
						LyricLine[] array2 = Parse(File.ReadAllText(path, Encoding.UTF8));
						if (array2.Length != 0)
						{
							Program.Log("local lrc hit: " + System.IO.Path.GetFileName(path));
							return array2;
						}
					}
				}
			}
			catch
			{
			}
			return null;
		}

		private static string Norm(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return "";
			}
			string text = s.ToLowerInvariant();
			StringBuilder stringBuilder = new StringBuilder();
			string text2 = text;
			foreach (char c in text2)
			{
				if (char.IsLetterOrDigit(c))
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}

		private static string Clean(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return "";
			}
			string input = s;
			input = Regex.Replace(input, "\\s*[\\(\\（\\[【][^\\)\\）\\]】]*[\\)\\）\\]】]", " ");
			string[] array = new string[8] { " - Remastered", " - Remaster", " - Live", " - Edit", " - Radio Edit", " - Single Version", " (From", " - From" };
			foreach (string value in array)
			{
				int num = input.IndexOf(value, StringComparison.OrdinalIgnoreCase);
				if (num > 0)
				{
					input = input.Substring(0, num);
				}
			}
			int num2 = input.IndexOf(" - ", StringComparison.Ordinal);
			if (num2 > 0)
			{
				input = input.Substring(0, num2);
			}
			input = input.Replace("—", "-").Replace("–", "-");
			return Regex.Replace(input, "\\s+", " ").Trim();
		}

		private static LyricLine[] LrclibGet(string title, string artist, double dur)
		{
			try
			{
				string text = "https://lrclib.net/api/get?track_name=" + Uri.EscapeDataString(title) + "&artist_name=" + Uri.EscapeDataString(artist ?? "");
				if (dur > 1.0)
				{
					text = text + "&duration=" + (int)Math.Round(dur);
				}
				string input = HttpGet(text);
				Dictionary<string, object> dictionary = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(input);
				if (dictionary != null && dictionary.ContainsKey("syncedLyrics") && dictionary["syncedLyrics"] != null)
				{
					return Parse(Convert.ToString(dictionary["syncedLyrics"]));
				}
			}
			catch (Exception ex)
			{
				Program.Log("lrclib get err: " + ex.Message);
			}
			return new LyricLine[0];
		}

		private static LyricLine[] LrclibSearch(string title, string artist, double dur)
		{
			try
			{
				string text = (title + " " + artist).Trim();
				if (text.Length == 0)
				{
					return new LyricLine[0];
				}
				string input = HttpGet("https://lrclib.net/api/search?q=" + Uri.EscapeDataString(text));
				List<Dictionary<string, object>> list = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(input);
				if (list == null || list.Count == 0)
				{
					return new LyricLine[0];
				}
				Dictionary<string, object> dictionary = null;
				double num = double.MaxValue;
				foreach (Dictionary<string, object> item in list)
				{
					if (item != null && item.ContainsKey("syncedLyrics") && item["syncedLyrics"] != null && !string.IsNullOrEmpty(Convert.ToString(item["syncedLyrics"])))
					{
						double result = 0.0;
						if (item.ContainsKey("duration") && item["duration"] != null)
						{
							double.TryParse(Convert.ToString(item["duration"]), out result);
						}
						double num2 = ((dur > 1.0 && result > 1.0) ? Math.Abs(result - dur) : 5.0);
						if (num2 < num)
						{
							num = num2;
							dictionary = item;
						}
					}
				}
				if (dictionary == null)
				{
					return new LyricLine[0];
				}
				Program.Log("lrclib search hit diff=" + num.ToString("0.0"));
				return Parse(Convert.ToString(dictionary["syncedLyrics"]));
			}
			catch (Exception ex)
			{
				Program.Log("lrclib search err: " + ex.Message);
			}
			return new LyricLine[0];
		}

		private static string HttpGet(string url)
		{
			return HttpGet(url, null);
		}

		private static string HttpGet(string url, string referer)
		{
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(url);
			httpWebRequest.Timeout = 5000;
			httpWebRequest.ReadWriteTimeout = 5000;
			httpWebRequest.UserAgent = "Mozilla/5.0 SideDrawer/1.1";
			httpWebRequest.Accept = "application/json";
			if (!string.IsNullOrEmpty(referer))
			{
				httpWebRequest.Referer = referer;
			}
			using HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			using StreamReader streamReader = new StreamReader(httpWebResponse.GetResponseStream(), Encoding.UTF8);
			return streamReader.ReadToEnd();
		}

		private static LyricLine[] QQ(string title, string artist)
		{
			try
			{
				JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
				string text = (title + " " + artist).Trim();
				if (text.Length == 0)
				{
					return new LyricLine[0];
				}
				string stringToEscape = "{\"req_1\":{\"method\":\"DoSearchForQQMusicDesktop\",\"module\":\"music.search.SearchCgiService\",\"param\":{\"num_per_page\":6,\"page_num\":1,\"query\":" + javaScriptSerializer.Serialize(text) + "}}}";
				string input = HttpGet("https://u.y.qq.com/cgi-bin/musicu.fcg?data=" + Uri.EscapeDataString(stringToEscape), "https://y.qq.com/");
				Dictionary<string, object> dictionary = javaScriptSerializer.Deserialize<Dictionary<string, object>>(input);
				if (dictionary == null)
				{
					return new LyricLine[0];
				}
				Dictionary<string, object> dictionary2 = (dictionary.ContainsKey("req_1") ? (dictionary["req_1"] as Dictionary<string, object>) : null);
				if (dictionary2 == null)
				{
					return new LyricLine[0];
				}
				Dictionary<string, object> dictionary3 = (dictionary2.ContainsKey("data") ? (dictionary2["data"] as Dictionary<string, object>) : null);
				if (dictionary3 == null)
				{
					return new LyricLine[0];
				}
				Dictionary<string, object> dictionary4 = (dictionary3.ContainsKey("body") ? (dictionary3["body"] as Dictionary<string, object>) : null);
				if (dictionary4 == null)
				{
					return new LyricLine[0];
				}
				Dictionary<string, object> dictionary5 = (dictionary4.ContainsKey("song") ? (dictionary4["song"] as Dictionary<string, object>) : null);
				if (dictionary5 == null || !dictionary5.ContainsKey("list"))
				{
					return new LyricLine[0];
				}
				if (!(dictionary5["list"] is IEnumerable enumerable))
				{
					return new LyricLine[0];
				}
				string text2 = Norm(title);
				string text3 = Norm(artist);
				foreach (object item in enumerable)
				{
					if (!(item is Dictionary<string, object> dictionary6) || !dictionary6.ContainsKey("mid"))
					{
						continue;
					}
					string text4 = Convert.ToString(dictionary6["mid"]);
					if (string.IsNullOrEmpty(text4))
					{
						continue;
					}
					string text5 = (dictionary6.ContainsKey("name") ? Convert.ToString(dictionary6["name"]) : "");
					string text6 = Norm(text5);
					if (text6.Length == 0)
					{
						continue;
					}
					bool flag = text6 == text2;
					bool flag2 = text2.Length >= 3 && text6.Length >= 3 && (text6.Contains(text2) || text2.Contains(text6));
					int num = Math.Abs(text6.Length - text2.Length);
					bool flag3 = flag || (flag2 && num <= 12);
					bool flag4 = false;
					if (text3.Length >= 2 && dictionary6.ContainsKey("singer") && dictionary6["singer"] is IEnumerable enumerable2)
					{
						foreach (object item2 in enumerable2)
						{
							if (item2 is Dictionary<string, object> dictionary7 && dictionary7.ContainsKey("name"))
							{
								string text7 = Norm(Convert.ToString(dictionary7["name"]));
								if (text7.Length != 0 && (text7.Contains(text3) || text3.Contains(text7)))
								{
									flag4 = true;
									break;
								}
							}
						}
					}
					if (!flag && (!flag3 || !flag4))
					{
						continue;
					}
					string url = "https://c.y.qq.com/lyric/fcgi-bin/fcg_query_lyric_new.fcg?songmid=" + text4 + "&format=json&nobase64=1";
					try
					{
						string text8 = HttpGet(url, "https://y.qq.com/");
						if (text8.StartsWith("MusicJsonCallback"))
						{
							int num2 = text8.IndexOf('(');
							if (num2 > 0)
							{
								text8 = text8.Substring(num2 + 1).TrimEnd(')', ';');
							}
						}
						Dictionary<string, object> dictionary8 = javaScriptSerializer.Deserialize<Dictionary<string, object>>(text8);
						if (dictionary8 == null || !dictionary8.ContainsKey("lyric") || dictionary8["lyric"] == null)
						{
							continue;
						}
						string text9 = Convert.ToString(dictionary8["lyric"]);
						if (!string.IsNullOrEmpty(text9))
						{
							text9 = text9.Replace("&apos;", "'").Replace("&quot;", "\"").Replace("&amp;", "&")
								.Replace("&lt;", "<")
								.Replace("&gt;", ">");
							LyricLine[] array = Parse(text9);
							if (array.Length != 0)
							{
								Program.Log("qq hit [" + text5 + "] exact=" + flag + " artist=" + flag4 + " lines=" + array.Length);
								return array;
							}
						}
					}
					catch
					{
					}
				}
			}
			catch (Exception ex)
			{
				Program.Log("qq err: " + ex.Message);
			}
			return new LyricLine[0];
		}

		private static LyricLine[] Netease(string title, string artist)
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			string text = (artist ?? "").Trim();
			int num = text.IndexOf('—');
			if (num > 0)
			{
				text = text.Substring(0, num);
			}
			num = text.IndexOf(" - ");
			if (num > 0)
			{
				text = text.Substring(0, num);
			}
			text = text.Trim(' ', '-', '—', '–');
			string text2 = (title + " " + text).Trim();
			Program.Log("netease q=" + text2);
			string text3 = HttpGet("https://music.163.com/api/search/get?s=" + Uri.EscapeDataString(text2) + "&type=1&limit=10");
			Program.Log("netease search len=" + text3.Length + " head=" + text3.Substring(0, Math.Min(120, text3.Length)));
			Dictionary<string, object> dictionary = javaScriptSerializer.Deserialize<Dictionary<string, object>>(text3);
			if (dictionary == null || !dictionary.ContainsKey("result") || dictionary["result"] == null)
			{
				return new LyricLine[0];
			}
			if (!(dictionary["result"] is Dictionary<string, object> dictionary2) || !dictionary2.ContainsKey("songs"))
			{
				return new LyricLine[0];
			}
			if (!(dictionary2["songs"] is IEnumerable enumerable))
			{
				Program.Log("netease no songs key");
				return new LyricLine[0];
			}
			int num2 = 0;
			foreach (object item in enumerable)
			{
				_ = item;
				num2++;
			}
			Program.Log("netease songs=" + num2);
			if (num2 == 0)
			{
				return new LyricLine[0];
			}
			foreach (object item2 in enumerable)
			{
				if (!(item2 is Dictionary<string, object> dictionary3) || !dictionary3.ContainsKey("id"))
				{
					continue;
				}
				string text4 = (dictionary3.ContainsKey("name") ? Convert.ToString(dictionary3["name"]) : "");
				if (text4.Length > 0 && title.Length > 0 && text4.IndexOf(title, StringComparison.OrdinalIgnoreCase) < 0 && title.IndexOf(text4, StringComparison.OrdinalIgnoreCase) < 0)
				{
					continue;
				}
				string text5 = Convert.ToString(dictionary3["id"]);
				string url = "https://music.163.com/api/song/lyric?id=" + text5 + "&lv=1&kv=1&tv=-1";
				try
				{
					Dictionary<string, object> dictionary4 = javaScriptSerializer.Deserialize<Dictionary<string, object>>(HttpGet(url));
					if (dictionary4 != null && dictionary4.ContainsKey("lrc") && dictionary4["lrc"] != null && dictionary4["lrc"] is Dictionary<string, object> dictionary5 && dictionary5.ContainsKey("lyric"))
					{
						LyricLine[] array = Parse(Convert.ToString(dictionary5["lyric"]));
						if (array.Length != 0)
						{
							return array;
						}
					}
				}
				catch
				{
				}
			}
			return new LyricLine[0];
		}

		private static LyricLine[] Parse(string lrc)
		{
			List<LyricLine> list = new List<LyricLine>();
			if (string.IsNullOrEmpty(lrc))
			{
				return list.ToArray();
			}
			string[] array = lrc.Replace("\r", "").Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length == 0)
				{
					continue;
				}
				while (text.StartsWith("["))
				{
					int num = text.IndexOf(']');
					if (num < 0)
					{
						break;
					}
					string s = text.Substring(1, num - 1);
					text = text.Substring(num + 1);
					if (TryTime(s, out var sec))
					{
						string text2 = text.Trim();
						if (text2.Length > 0)
						{
							LyricLine lyricLine = new LyricLine();
							lyricLine.Time = sec;
							lyricLine.Text = text2;
							list.Add(lyricLine);
						}
					}
				}
			}
			list.Sort((LyricLine a, LyricLine b) => a.Time.CompareTo(b.Time));
			return list.ToArray();
		}

		private static bool TryTime(string s, out double sec)
		{
			sec = 0.0;
			try
			{
				int num = s.IndexOf(':');
				if (num < 0)
				{
					return false;
				}
				int num2 = int.Parse(s.Substring(0, num));
				double num3 = double.Parse(s.Substring(num + 1), CultureInfo.InvariantCulture);
				sec = (double)(num2 * 60) + num3;
				return true;
			}
			catch
			{
				return false;
			}
		}
	}
	internal static class Motion
	{
		public static bool Enabled = true;
	}
	internal sealed class MusicPanel : Grid
	{
		public const double PW = 372.0;

		public const double PH = 488.0;

		private const double R = 26.0;

		public static double S = 1.0;

		private System.Windows.Shapes.Rectangle _veil;

		private Grid _card;

		private TranslateTransform _shift;

		private ScaleTransform _flip;

		private System.Windows.Controls.Image _backdrop;

		private System.Windows.Controls.Image _art;

		private TextBlock _artGlyph;

		private TextBlock _title;

		private TextBlock _artist;

		private TextBlock _lyric;

		private TextBlock _timeNow;

		private TextBlock _timeAll;

		private Grid _progress;

		private TextBlock _playGlyph;

		private DispatcherTimer _poll;

		private DispatcherTimer _lyricTick;

		private bool _busy;

		private bool _shown;

		private byte[] _lastArt;

		private string _lyricKey = "";

		private LyricLine[] _lyricLines;

		private double _basePos;

		private DateTime _baseStamp = DateTime.Now;

		private int _lyricIndex = -2;

		private bool _lastPlaying;

		private bool _idleShown;

		private static BitmapImage _idleArt;

		public bool IsShown => _shown;

		public static void SetScale(double s)
		{
			if (!(s <= 0.0))
			{
				S = s;
			}
		}

		public MusicPanel()
		{
			base.Width = 372.0;
			base.LayoutTransform = new ScaleTransform(S, S);
			base.Height = 488.0;
			base.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			base.VerticalAlignment = VerticalAlignment.Top;
			base.Margin = new Thickness(0.0, 26.0, 0.0, 0.0);
			base.Visibility = Visibility.Collapsed;
			_shift = new TranslateTransform(412.0, 0.0);
			_flip = new ScaleTransform(1.0, 1.0, 372.0, 0.0);
			base.RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)_flip,
					(Transform)_shift
				}
			};
			Build();
			_poll = new DispatcherTimer();
			_poll.Interval = TimeSpan.FromMilliseconds(1200.0);
			DispatcherTimer poll = _poll;
			EventHandler value = delegate
			{
				Pump();
			};
			poll.Tick += value;
			_lyricTick = new DispatcherTimer();
			_lyricTick.Interval = TimeSpan.FromMilliseconds(250.0);
			_lyricTick.Tick += delegate
			{
				SyncLyric();
			};
		}

		public void SetPos(double left, double top)
		{
			base.Margin = new Thickness(left, top, 0.0, 0.0);
		}

		private static BitmapImage IdleArt()
		{
			if (_idleArt != null)
			{
				return _idleArt;
			}
			try
			{
				string text = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "idle.jpg");
				if (File.Exists(text))
				{
					BitmapImage bitmapImage = new BitmapImage();
					bitmapImage.BeginInit();
					bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
					bitmapImage.UriSource = new Uri(text);
					bitmapImage.EndInit();
					bitmapImage.Freeze();
					_idleArt = bitmapImage;
				}
			}
			catch
			{
			}
			return _idleArt;
		}

		public bool IsPlayingNow()
		{
			return _lastPlaying;
		}

		public void SetPlayingFlag(bool v)
		{
			_lastPlaying = v;
		}

		public void SetVeil(int alpha)
		{
			if (_veil != null)
			{
				if (alpha < 0)
				{
					alpha = 0;
				}
				if (alpha > 200)
				{
					alpha = 200;
				}
				_veil.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)alpha, 10, 10, 16));
			}
		}

		private void Build()
		{
			_card = new Grid();
			_card.Width = 372.0;
			_card.Height = 488.0;
			base.Children.Add(_card);
			Glass.Shadow(_card, 40.0, 0.42, null);
			Grid grid = new Grid();
			if (Environment.GetEnvironmentVariable("SIDEDRAWER_NOMASK") != "1")
			{
				grid.OpacityMask = Glass.Mask(new RectangleGeometry(new Rect(0.0, 0.0, 372.0, 488.0), 26.0, 26.0), 372.0, 488.0);
			}
			_card.Children.Add(grid);
			_backdrop = new System.Windows.Controls.Image();
			_backdrop.Stretch = Stretch.Fill;
			grid.Children.Add(_backdrop);
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.3, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(42, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(13, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			rectangle.Fill = linearGradientBrush;
			grid.Children.Add(rectangle);
			_veil = new System.Windows.Shapes.Rectangle();
			_veil.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(44, 10, 10, 16));
			grid.Children.Add(_veil);
			System.Windows.Shapes.Rectangle rectangle2 = new System.Windows.Shapes.Rectangle();
			ImageBrush imageBrush = new ImageBrush(Glass.Noise(96, 96, 11));
			imageBrush.TileMode = TileMode.Tile;
			imageBrush.Viewport = new Rect(0.0, 0.0, 96.0, 96.0);
			imageBrush.ViewportUnits = BrushMappingMode.Absolute;
			rectangle2.Fill = imageBrush;
			rectangle2.Opacity = 0.03;
			grid.Children.Add(rectangle2);
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
			path.Data = new RectangleGeometry(new Rect(0.5, 0.5, 371.0, 487.0), 26.0, 26.0);
			System.Windows.Media.LinearGradientBrush linearGradientBrush2 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush2.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush2.EndPoint = new System.Windows.Point(1.0, 1.0);
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(160, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(54, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(100, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			path.Stroke = linearGradientBrush2;
			path.StrokeThickness = 1.0;
			grid.Children.Add(path);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Margin = new Thickness(28.0, 24.0, 28.0, 20.0);
			grid.Children.Add(stackPanel);
			Border border = new Border();
			border.Width = 176.0;
			border.Height = 176.0;
			border.CornerRadius = new CornerRadius(20.0);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(22, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(36, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.BorderThickness = new Thickness(1.0);
			border.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			border.ClipToBounds = true;
			Grid grid2 = new Grid();
			_artGlyph = new TextBlock();
			_artGlyph.Text = "\ue8d6";
			_artGlyph.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
			_artGlyph.FontSize = 42.0;
			_artGlyph.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(76, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_artGlyph.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			_artGlyph.VerticalAlignment = VerticalAlignment.Center;
			grid2.Children.Add(_artGlyph);
			_art = new System.Windows.Controls.Image();
			_art.Stretch = Stretch.UniformToFill;
			_art.Visibility = Visibility.Collapsed;
			grid2.Children.Add(_art);
			border.Child = grid2;
			stackPanel.Children.Add(border);
			_title = new TextBlock();
			_title.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_title.FontSize = 15.5;
			_title.FontWeight = FontWeights.SemiBold;
			_title.Foreground = System.Windows.Media.Brushes.White;
			_title.TextAlignment = TextAlignment.Center;
			_title.TextTrimming = TextTrimming.CharacterEllipsis;
			_title.Margin = new Thickness(0.0, 16.0, 0.0, 0.0);
			_title.Text = "未在播放";
			Glass.Shadow(_title, 6.0, 0.5, null);
			stackPanel.Children.Add(_title);
			_artist = new TextBlock();
			_artist.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_artist.FontSize = 11.5;
			_artist.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(160, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_artist.TextAlignment = TextAlignment.Center;
			_artist.TextTrimming = TextTrimming.CharacterEllipsis;
			_artist.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
			_artist.Text = "打开播放器开始播放";
			stackPanel.Children.Add(_artist);
			_lyric = new TextBlock();
			_lyric.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_lyric.FontSize = 12.5;
			_lyric.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_lyric.TextAlignment = TextAlignment.Center;
			_lyric.TextTrimming = TextTrimming.CharacterEllipsis;
			_lyric.Margin = new Thickness(0.0, 12.0, 0.0, 0.0);
			_lyric.Height = 20.0;
			_lyric.Text = "";
			Glass.Shadow(_lyric, 5.0, 0.6, null);
			stackPanel.Children.Add(_lyric);
			_progress = new Grid();
			_progress.Height = 4.0;
			_progress.Margin = new Thickness(0.0, 10.0, 0.0, 0.0);
			Border border2 = new Border();
			border2.CornerRadius = new CornerRadius(2.0);
			border2.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(28, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_progress.Children.Add(border2);
			Grid grid3 = new Grid();
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(0.0, GridUnitType.Star)
			});
			grid3.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(1.0, GridUnitType.Star)
			});
			Border border3 = new Border();
			border3.CornerRadius = new CornerRadius(2.0);
			border3.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(225, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			Grid.SetColumn(border3, 0);
			grid3.Children.Add(border3);
			_progress.Children.Add(grid3);
			_progress.Tag = grid3;
			stackPanel.Children.Add(_progress);
			Grid grid4 = new Grid();
			grid4.Margin = new Thickness(0.0, 7.0, 0.0, 0.0);
			_timeNow = new TextBlock();
			_timeNow.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_timeNow.FontSize = 10.0;
			_timeNow.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_timeNow.Text = "0:00";
			grid4.Children.Add(_timeNow);
			_timeAll = new TextBlock();
			_timeAll.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_timeAll.FontSize = 10.0;
			_timeAll.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_timeAll.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			_timeAll.Text = "0:00";
			grid4.Children.Add(_timeAll);
			stackPanel.Children.Add(grid4);
			StackPanel stackPanel2 = new StackPanel();
			stackPanel2.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel2.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			stackPanel2.Margin = new Thickness(0.0, 16.0, 0.0, 0.0);
			stackPanel2.Children.Add(RoundButton("\ue100", 42.0, 26, delegate
			{
				Smtc.Prev();
				DelayedPump(260);
			}));
			Border border4 = RoundButton("\ue768", 52.0, 72, delegate
			{
				Smtc.Toggle();
				DelayedPump(320);
			});
			border4.Margin = new Thickness(16.0, 0.0, 16.0, 0.0);
			_playGlyph = border4.Child as TextBlock;
			stackPanel2.Children.Add(border4);
			stackPanel2.Children.Add(RoundButton("\ue101", 42.0, 26, delegate
			{
				Smtc.Next();
				DelayedPump(260);
			}));
			stackPanel.Children.Add(stackPanel2);
			base.MouseEnter += delegate
			{
				_poll.Stop();
				_poll.Start();
			};
		}

		private Border RoundButton(string glyph, double size, int bgAlpha, Action onClick)
		{
			Border b = new Border();
			b.Width = size;
			b.Height = size;
			b.CornerRadius = new CornerRadius(size / 2.0);
			b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)bgAlpha, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			b.Cursor = System.Windows.Input.Cursors.Hand;
			TextBlock textBlock = new TextBlock();
			textBlock.Text = glyph;
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
			textBlock.FontSize = size * 0.34;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(242, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			b.Child = textBlock;
			int hover = Math.Min(255, bgAlpha + 36);
			b.MouseEnter += delegate
			{
				b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)hover, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			b.MouseLeave += delegate
			{
				b.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)bgAlpha, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				onClick();
			};
			return b;
		}

		public void Show(double screenLeft, double screenTop, Visual dpiFrom, PanelFx fx = PanelFx.Slide)
		{
			base.Visibility = Visibility.Visible;
			_shown = true;
			DispatcherTimer glassDelay = new DispatcherTimer();
			glassDelay.Interval = TimeSpan.FromMilliseconds(300.0);
			glassDelay.Tick += delegate
			{
				glassDelay.Stop();
				if (!_shown)
				{
					return;
				}
				try
				{
					ImageSource imageSource = Glass.Backdrop(screenLeft, screenTop, 372.0, 488.0, dpiFrom);
					if (imageSource != null)
					{
						_backdrop.Source = imageSource;
					}
				}
				catch
				{
				}
			};
			glassDelay.Start();
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			_flip.ScaleX = 1.0;
			BeginAnimation(UIElement.OpacityProperty, null);
			base.Opacity = 1.0;
			if (!Motion.Enabled)
			{
				_shift.X = 0.0;
			}
			else
			{
				switch (fx)
				{
				case PanelFx.Flip:
				{
					_shift.X = 0.0;
					_flip.ScaleX = 0.02;
					DoubleAnimation doubleAnimation2 = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(320.0));
					doubleAnimation2.EasingFunction = new CubicEase
					{
						EasingMode = EasingMode.EaseOut
					};
					_flip.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation2);
					FadeSelf(0.35, 1.0, 200);
					break;
				}
				case PanelFx.Fade:
					_shift.X = 0.0;
					base.Opacity = 0.0;
					FadeSelf(0.0, 1.0, 240);
					break;
				default:
				{
					_shift.X = 412.0;
					DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(380.0));
					doubleAnimation.BeginTime = TimeSpan.FromMilliseconds(90.0);
					doubleAnimation.EasingFunction = new BackEase
					{
						Amplitude = 0.14,
						EasingMode = EasingMode.EaseOut
					};
					_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
					break;
				}
				}
			}
			_poll.Start();
			_lyricTick.Start();
			Pump();
		}

		public void Hide(PanelFx fx = PanelFx.Slide)
		{
			if (!_shown)
			{
				return;
			}
			_shown = false;
			_poll.Stop();
			_lyricTick.Stop();
			if (!Motion.Enabled)
			{
				HideNow();
				return;
			}
			switch (fx)
			{
			case PanelFx.Flip:
			{
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_shift.X = 0.0;
				_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.02, TimeSpan.FromMilliseconds(250.0));
				doubleAnimation2.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation2.Completed += delegate
				{
					if (!_shown)
					{
						base.Visibility = Visibility.Collapsed;
					}
				};
				_flip.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation2);
				FadeSelf(1.0, 0.25, 220);
				return;
			}
			case PanelFx.Fade:
			{
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_shift.X = 0.0;
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200.0));
				doubleAnimation.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation.Completed += delegate
				{
					if (!_shown)
					{
						base.Visibility = Visibility.Collapsed;
					}
				};
				BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
				return;
			}
			}
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			_flip.ScaleX = 1.0;
			DoubleAnimation doubleAnimation3 = new DoubleAnimation(412.0, TimeSpan.FromMilliseconds(260.0));
			doubleAnimation3.EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseIn
			};
			doubleAnimation3.Completed += delegate
			{
				if (!_shown)
				{
					base.Visibility = Visibility.Collapsed;
				}
			};
			_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation3);
		}

		private void FadeSelf(double from, double to, int ms)
		{
			DoubleAnimation doubleAnimation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms));
			doubleAnimation.EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseOut
			};
			BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
		}

		public void SnapIn()
		{
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			BeginAnimation(UIElement.OpacityProperty, null);
			_flip.ScaleX = 1.0;
			base.Opacity = 1.0;
			_shift.X = 0.0;
		}

		public void HideNow()
		{
			_shown = false;
			_poll.Stop();
			_lyricTick.Stop();
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			BeginAnimation(UIElement.OpacityProperty, null);
			_flip.ScaleX = 1.0;
			base.Opacity = 1.0;
			if (_card != null)
			{
				_card.Effect = null;
			}
			_shift.X = 412.0;
			base.Visibility = Visibility.Collapsed;
		}

		private void Pump()
		{
			if (_busy || !_shown)
			{
				return;
			}
			_busy = true;
			ThreadPool.QueueUserWorkItem(delegate
			{
				TrackInfo info = Smtc.Read();
				try
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						_busy = false;
						Apply(info);
					});
				}
				catch
				{
					_busy = false;
				}
			});
		}

		private void DelayedPump(int ms)
		{
			DispatcherTimer t = new DispatcherTimer();
			t.Interval = TimeSpan.FromMilliseconds(ms);
			t.Tick += delegate
			{
				t.Stop();
				Pump();
			};
			t.Start();
		}

		private void Apply(TrackInfo ti)
		{
			if (ti == null || !ti.Has)
			{
				_title.Text = "未在播放";
				_artist.Text = "打开播放器开始播放";
				_lyric.Text = "";
				_art.Visibility = Visibility.Collapsed;
				_artGlyph.Visibility = Visibility.Visible;
				_timeNow.Text = "0:00";
				_timeAll.Text = "0:00";
				SetProgress(0.0);
				if (_playGlyph != null)
				{
					_playGlyph.Text = "\ue768";
				}
				_lyricLines = null;
				_lyricKey = "";
				return;
			}
			_title.Text = (string.IsNullOrEmpty(ti.Title) ? "未知曲目" : ti.Title);
			_artist.Text = ((!string.IsNullOrEmpty(ti.Artist)) ? ti.Artist : (string.IsNullOrEmpty(ti.Album) ? "—" : ti.Album));
			_timeNow.Text = Clock(ti.Pos);
			_timeAll.Text = Clock(ti.Dur);
			SetProgress((ti.Dur > 0.0) ? (ti.Pos / ti.Dur) : 0.0);
			bool flag = ti.Status == 4;
			SetPlayingFlag(flag);
			if (_playGlyph != null)
			{
				_playGlyph.Text = (flag ? "\ue769" : "\ue768");
			}
			_basePos = ti.Pos;
			_baseStamp = DateTime.Now;
			string text = ti.Title + "|" + ti.Artist;
			if (text != _lyricKey)
			{
				_lyricKey = text;
				_lyricLines = null;
				_lyricIndex = -2;
				_lyric.Text = "正在查找歌词…";
				string t2 = ti.Title;
				string a2 = ti.Artist;
				double d2 = ti.Dur;
				ThreadPool.QueueUserWorkItem(delegate
				{
					LyricLine[] lines = Lyrics.Get(t2, a2, d2);
					try
					{
						base.Dispatcher.BeginInvoke((Action)delegate
						{
							if (!(_lyricKey != t2 + "|" + a2))
							{
								_lyricLines = lines;
								_lyricIndex = -2;
								SyncLyric();
							}
						});
					}
					catch
					{
					}
				});
			}
			if (ti.Art != null && ti.Art.Length != 0)
			{
				if (_lastArt == null || _lastArt.Length != ti.Art.Length)
				{
					try
					{
						BitmapImage bitmapImage = new BitmapImage();
						bitmapImage.BeginInit();
						bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
						bitmapImage.StreamSource = new MemoryStream(ti.Art);
						bitmapImage.EndInit();
						bitmapImage.Freeze();
						_art.Source = bitmapImage;
						_art.Visibility = Visibility.Visible;
						_artGlyph.Visibility = Visibility.Collapsed;
						_lastArt = ti.Art;
						_idleShown = false;
					}
					catch
					{
					}
				}
			}
			else if (_lastArt != null || _art.Source == null || !_idleShown)
			{
				_lastArt = null;
				BitmapImage bitmapImage2 = IdleArt();
				if (bitmapImage2 != null)
				{
					_art.Source = bitmapImage2;
					_art.Visibility = Visibility.Visible;
					_artGlyph.Visibility = Visibility.Collapsed;
				}
				else
				{
					_art.Source = null;
					_art.Visibility = Visibility.Collapsed;
					_artGlyph.Visibility = Visibility.Visible;
				}
				_idleShown = true;
			}
		}

		private void SyncLyric()
		{
			if (!_shown || _lyricLines == null)
			{
				return;
			}
			if (_lyricLines.Length == 0)
			{
				if (_lyric.Text != "暂无歌词")
				{
					_lyric.Text = "暂无歌词";
				}
				return;
			}
			double num = _basePos + (DateTime.Now - _baseStamp).TotalSeconds;
			int num2 = -1;
			for (int i = 0; i < _lyricLines.Length && _lyricLines[i].Time <= num + 0.25; i++)
			{
				num2 = i;
			}
			if (num2 != _lyricIndex)
			{
				_lyricIndex = num2;
				_lyric.Text = ((num2 >= 0) ? _lyricLines[num2].Text : "");
			}
		}

		private void SetProgress(double ratio)
		{
			if (ratio < 0.0)
			{
				ratio = 0.0;
			}
			if (ratio > 1.0)
			{
				ratio = 1.0;
			}
			if (_progress.Tag is Grid grid)
			{
				grid.ColumnDefinitions[0].Width = new GridLength(ratio, GridUnitType.Star);
				grid.ColumnDefinitions[1].Width = new GridLength(1.0 - ratio, GridUnitType.Star);
			}
		}

		private static string Clock(double sec)
		{
			if (sec < 0.0 || double.IsNaN(sec))
			{
				sec = 0.0;
			}
			int num = (int)Math.Round(sec);
			return $"{num / 60}:{num % 60:00}";
		}
	}
	internal static class Native
	{
		public struct RECT
		{
			public int Left;

			public int Top;

			public int Right;

			public int Bottom;
		}

		public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

		public struct POINT
		{
			public int X;

			public int Y;
		}

		public struct MEMORYSTATUSEX
		{
			public uint dwLength;

			public uint dwMemoryLoad;

			public ulong ullTotalPhys;

			public ulong ullAvailPhys;

			public ulong ullTotalPageFile;

			public ulong ullAvailPageFile;

			public ulong ullTotalVirtual;

			public ulong ullAvailVirtual;

			public ulong ullAvailExtendedVirtual;
		}

		public const uint SWP_NOSIZE = 1u;

		public const uint SWP_NOMOVE = 2u;

		public const uint SWP_NOACTIVATE = 16u;

		public const int GWL_EXSTYLE = -20;

		public const int WS_EX_TOOLWINDOW = 128;

		public const int WS_EX_NOACTIVATE = 134217728;

		public const int WM_HOTKEY = 786;

		public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

		public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

		[DllImport("user32.dll")]
		public static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		public static extern IntPtr GetTopWindow(IntPtr hWnd);

		[DllImport("user32.dll")]
		public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

		[DllImport("user32.dll")]
		public static extern bool IsWindowVisible(IntPtr hWnd);

		[DllImport("user32.dll")]
		public static extern bool IsIconic(IntPtr hWnd);

		[DllImport("user32.dll")]
		public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

		[DllImport("kernel32.dll")]
		public static extern uint GetCurrentProcessId();

		[DllImport("dwmapi.dll")]
		private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int size);

		[DllImport("user32.dll")]
		private static extern bool GetLayeredWindowAttributes(IntPtr hwnd, out uint colorKey, out byte alpha, out uint flags);

		private static bool IsInvisibleLayered(IntPtr h)
		{
			try
			{
				int windowLong = GetWindowLong(h, -20);
				if (((uint)windowLong & 0x80u) != 0)
				{
					return true;
				}
				if ((windowLong & 0x80000) == 0)
				{
					return false;
				}
				if (!GetLayeredWindowAttributes(h, out var _, out var alpha, out var _))
				{
					return false;
				}
				return alpha == 0;
			}
			catch
			{
				return false;
			}
		}

		public static string ClassOf(IntPtr h)
		{
			StringBuilder stringBuilder = new StringBuilder(128);
			GetClassName(h, stringBuilder, 128);
			return stringBuilder.ToString();
		}

		private static bool IsCloaked(IntPtr h)
		{
			try
			{
				int value;
				return DwmGetWindowAttribute(h, 14, out value, 4) == 0 && value != 0;
			}
			catch
			{
				return false;
			}
		}

		private static bool IsDesktopClass(string cls)
		{
			switch (cls)
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
			case "SysShadow":
				return true;
			default:
				return false;
			}
		}

		public static bool DesktopOnlyBehind(IntPtr self, int left, int top, int right, int bottom, out string culprit)
		{
			culprit = null;
			IntPtr foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return true;
			}
			GetWindowThreadProcessId(foregroundWindow, out var pid);
			if (pid == GetCurrentProcessId())
			{
				return true;
			}
			if (IsIconic(foregroundWindow) || IsInvisibleLayered(foregroundWindow))
			{
				return true;
			}
			string text = ClassOf(foregroundWindow);
			if (IsDesktopClass(text))
			{
				return true;
			}
			if (!GetWindowRect(foregroundWindow, out var rect))
			{
				return true;
			}
			if (rect.Right <= left || rect.Left >= right || rect.Bottom <= top || rect.Top >= bottom)
			{
				return true;
			}
			culprit = text;
			return false;
		}

		[DllImport("user32.dll")]
		public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);

		[DllImport("user32.dll")]
		public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

		[DllImport("user32.dll")]
		public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

		[DllImport("user32.dll")]
		public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

		[DllImport("user32.dll")]
		public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

		[DllImport("user32.dll")]
		public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		[DllImport("user32.dll")]
		public static extern bool EnumWindows(EnumProc lpEnumFunc, IntPtr lParam);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr child, string cls, string win);

		public static IntPtr FindDefView()
		{
			IntPtr progman = IntPtr.Zero;
			EnumWindows(delegate(IntPtr h, IntPtr l)
			{
				StringBuilder stringBuilder = new StringBuilder(64);
				GetClassName(h, stringBuilder, 64);
				if (stringBuilder.ToString() == "Progman")
				{
					progman = h;
					return false;
				}
				return true;
			}, IntPtr.Zero);
			if (progman != IntPtr.Zero)
			{
				IntPtr intPtr = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
				if (intPtr != IntPtr.Zero)
				{
					return intPtr;
				}
			}
			return progman;
		}

		[DllImport("user32.dll")]
		public static extern int GetSystemMetrics(int n);

		[DllImport("user32.dll")]
		public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

		[DllImport("user32.dll")]
		public static extern bool GetCursorPos(out POINT pt);

		[DllImport("gdi32.dll")]
		public static extern bool DeleteObject(IntPtr hObject);

		[DllImport("user32.dll")]
		public static extern bool SetCursorPos(int X, int Y);

		[DllImport("user32.dll", SetLastError = true)]
		public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

		[DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
		public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

		[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
		public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

		[DllImport("kernel32.dll", SetLastError = true)]
		public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

		[DllImport("user32.dll", SetLastError = true)]
		public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

		public static void KeepTopmost(IntPtr h)
		{
			SetWindowPos(h, HWND_TOPMOST, 0, 0, 0, 0, 19u);
		}

		[DllImport("kernel32.dll")]
		public static extern bool GetSystemTimes(out ulong idleTime, out ulong kernelTime, out ulong userTime);

		[DllImport("user32.dll")]
		public static extern uint GetDpiForSystem();

		public static bool ForegroundIsFullscreen()
		{
			IntPtr foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return false;
			}
			StringBuilder stringBuilder = new StringBuilder(256);
			GetClassName(foregroundWindow, stringBuilder, 256);
			switch (stringBuilder.ToString())
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
				return false;
			default:
			{
				if (!GetWindowRect(foregroundWindow, out var rect))
				{
					return false;
				}
				int systemMetrics = GetSystemMetrics(0);
				int systemMetrics2 = GetSystemMetrics(1);
				if (rect.Left <= 0 && rect.Top <= 0 && rect.Right >= systemMetrics)
				{
					return rect.Bottom >= systemMetrics2;
				}
				return false;
			}
			}
		}
	}
	internal static class OrnateFrame
	{
		public static Canvas Create(double w, double h, double inset, System.Windows.Media.Color line, double opacity)
		{
			Canvas obj = new Canvas
			{
				Width = w,
				Height = h,
				IsHitTestVisible = false
			};
			SolidColorBrush solidColorBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(opacity * 255.0), line.R, line.G, line.B));
			Border element = new Border
			{
				Width = w - inset * 2.0,
				Height = h - inset * 2.0,
				CornerRadius = new CornerRadius(14.0),
				BorderThickness = new Thickness(1.2),
				BorderBrush = solidColorBrush,
				Background = System.Windows.Media.Brushes.Transparent
			};
			Canvas.SetLeft(element, inset);
			Canvas.SetTop(element, inset);
			obj.Children.Add(element);
			Border element2 = new Border
			{
				Width = w - 14.0,
				Height = h - 14.0,
				CornerRadius = new CornerRadius(16.0),
				BorderThickness = new Thickness(1.0),
				BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb((byte)(opacity * 90.0), line.R, line.G, line.B))
			};
			Canvas.SetLeft(element2, 7.0);
			Canvas.SetTop(element2, 7.0);
			obj.Children.Add(element2);
			double num = 20.0;
			double num2 = inset + num * 0.96;
			obj.Children.Add(Sakura(num2, num2, num, solidColorBrush, 225.0));
			obj.Children.Add(Sakura(w - num2, num2, num, solidColorBrush, 315.0));
			obj.Children.Add(Sakura(num2, h - num2, num, solidColorBrush, 135.0));
			obj.Children.Add(Sakura(w - num2, h - num2, num, solidColorBrush, 45.0));
			obj.Effect = new DropShadowEffect
			{
				Color = System.Windows.Media.Color.FromRgb(24, 6, 12),
				BlurRadius = 5.0,
				ShadowDepth = 1.0,
				Direction = 270.0,
				Opacity = 0.55
			};
			obj.CacheMode = new BitmapCache(1.0);
			return obj;
		}

		private static UIElement Tendril(double x0, double y0, double x1, double y1, int sx, int sy, System.Windows.Media.Brush stroke)
		{
			Canvas canvas = new Canvas();
			double num = Math.Min(x0, x1) - 24.0;
			double num2 = Math.Min(y0, y1) - 24.0;
			canvas.Width = Math.Abs(x1 - x0) + 70.0;
			canvas.Height = Math.Abs(y1 - y0) + 70.0;
			Canvas.SetLeft(canvas, num);
			Canvas.SetTop(canvas, num2);
			double num3 = x0 - num;
			double num4 = y0 - num2;
			double num5 = x1 - num;
			double num6 = y1 - num2;
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
			path.Data = Geometry.Parse(string.Format(CultureInfo.InvariantCulture, "M{0},{1} C{2},{3} {4},{5} {6},{7}", F(num3), F(num4), F(num3 + (num5 - num3) * 0.1), F(num4 + (num6 - num4) * 0.75), F(num3 + (num5 - num3) * 0.8), F(num4 + (num6 - num4) * 0.15), F(num5), F(num6)));
			path.Stroke = stroke;
			path.StrokeThickness = 1.0;
			path.StrokeLineJoin = PenLineJoin.Round;
			canvas.Children.Add(path);
			return canvas;
		}

		private static UIElement Sakura(double cx, double cy, double r, System.Windows.Media.Brush stroke, double spin)
		{
			Canvas canvas = new Canvas();
			canvas.Width = r * 2.0 + 10.0;
			canvas.Height = r * 2.0 + 10.0;
			double num = r + 5.0;
			string source = string.Format(CultureInfo.InvariantCulture, "M0,{0} C{1},{2} {3},{4} {5},{6} L0,{7} L{8},{6} C{9},{4} {10},{2} 0,{0} Z", F((0.0 - r) * 0.05), F((0.0 - r) * 0.5), F((0.0 - r) * 0.3), F((0.0 - r) * 0.95), F((0.0 - r) * 0.72), F((0.0 - r) * 0.28), F((0.0 - r) * 0.94), F((0.0 - r) * 0.74), F(r * 0.28), F(r * 0.95), F((0.0 - r) * 0.72), F(r * 0.5));
			for (int i = 0; i < 5; i++)
			{
				System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
				path.Data = Geometry.Parse(source);
				path.Stroke = stroke;
				path.StrokeThickness = 1.3;
				path.StrokeLineJoin = PenLineJoin.Round;
				path.Fill = null;
				path.RenderTransform = new RotateTransform((double)i * 72.0 + spin);
				Canvas.SetLeft(path, num);
				Canvas.SetTop(path, num);
				canvas.Children.Add(path);
			}
			Ellipse ellipse = new Ellipse();
			ellipse.Width = r * 0.3;
			ellipse.Height = r * 0.3;
			ellipse.Stroke = stroke;
			ellipse.StrokeThickness = 1.0;
			ellipse.Fill = null;
			Canvas.SetLeft(ellipse, num - r * 0.15);
			Canvas.SetTop(ellipse, num - r * 0.15);
			canvas.Children.Add(ellipse);
			Canvas.SetLeft(canvas, cx - num);
			Canvas.SetTop(canvas, cy - num);
			return canvas;
		}

		private static string F(double v)
		{
			return v.ToString("0.##", CultureInfo.InvariantCulture);
		}
	}
	internal enum PanelFx
	{
		Slide,
		Flip,
		Fade
	}
	internal static class Program
	{
		public static readonly string LogPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log.txt");

		// 正常启动主程序时才置位；诊断命令（--fx-apply/--shot 等）早退时不停引擎。
		internal static bool StopEngineOnExit;

		public static void Log(string msg)
		{
			try
			{
				File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + msg + Environment.NewLine, Encoding.UTF8);
			}
			catch
			{
			}
		}

		[STAThread]
		private static void Main(string[] args)
		{
			try
			{
				ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
			}
			catch
			{
			}
			AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
			{
				Log("UNHANDLED " + e.ExceptionObject);
			};
			AppDomain.CurrentDomain.ProcessExit += delegate
			{
				Log("PROCESS EXIT stopEngine=" + StopEngineOnExit);
				if (StopEngineOnExit)
				{
					TaskbarFxHost.Stop();
				}
			};
			Log("START v" + typeof(Program).Assembly.GetName().Version.ToString(3));
			if (args != null && args.Length >= 1 && string.Equals(args[0], "--wh-status", StringComparison.OrdinalIgnoreCase))
			{
				Program.Log("WHSTATUS running=" + TaskbarFxHost.IsRunning());
				return;
			}
			if (args != null && args.Length >= 1 && string.Equals(args[0], "--fx-apply", StringComparison.OrdinalIgnoreCase))
			{
				Cfg fxCfg = ConfigStore.Load();
				TaskbarFxHost.Apply(fxCfg);
				Program.Log("FXAPPLY running=" + TaskbarFxHost.IsRunning());
				return;
			}
			if (args != null && args.Length >= 2 && string.Equals(args[0], "--set-autostart", StringComparison.OrdinalIgnoreCase))
			{
				StartupHelper.SetEnabled(args[1] == "1");
				return;
			}
			bool createdNew;
			using Mutex obj2 = new Mutex(initiallyOwned: true, "DesktopWindow.Local.SingleInstance", out createdNew);
			if (!createdNew)
			{
				return;
			}
			if (args != null && args.Length >= 2 && args[0] == "--shot")
			{
				RunShot(args[1]);
				return;
			}
			StopEngineOnExit = true;
			try
			{
				// 自启时提升进程优先级，让引擎更早抢占资源、减少注入竞争。
				bool autostartLaunch = args != null && Array.Exists(args, delegate(string x)
				{
					return string.Equals(x, "--autostart", StringComparison.OrdinalIgnoreCase);
				});
				if (autostartLaunch)
				{
					Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.AboveNormal;
				}
				StartupHelper.Refresh();
			}
			catch (Exception ex)
			{
				Program.Log("autostart boost err=" + ex.Message);
			}
			System.Windows.Application application = new System.Windows.Application();
			application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
			application.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
			{
				Log("DISPATCHER " + e.Exception);
			};
			DrawerWindow window = new DrawerWindow();
			bool flag = false;
			bool flag2 = false;
			foreach (string a in args)
			{
				if (string.Equals(a, "--open", StringComparison.OrdinalIgnoreCase))
				{
					flag = true;
				}
				if (string.Equals(a, "--spec", StringComparison.OrdinalIgnoreCase))
				{
					flag2 = true;
				}
			}
			if (flag2)
			{
				window.ForceSpectrumForTest();
			}
			if (flag)
			{
				window.Loaded += delegate
				{
					try
					{
						window.Open();
					}
					catch (Exception ex)
					{
						Log("open failed: " + ex);
					}
				};
			}
			application.Run(window);
			GC.KeepAlive(obj2);
		}

		private static void RunShot(string path)
		{
			System.Windows.Application app = new System.Windows.Application();
			app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
			DrawerWindow w = new DrawerWindow();
			app.Startup += delegate
			{
				w.Show();
				w.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
				{
					try
					{
						bool shotRaw = path.IndexOf("mid", StringComparison.OrdinalIgnoreCase) >= 0;
						w.ShotRaw = shotRaw;
						int num = 0;
						if (path.IndexOf("flip", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							num = 1;
						}
						else if (path.IndexOf("slide", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							num = 2;
						}
						else if (path.IndexOf("seq", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							num = 3;
						}
						if (num != 0)
						{
							w.SetAnimModeForTest(num);
						}
						w.Open();
						if (path.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.PreviewOpenFrameForTest(num, 0.42);
						}
						if (path.IndexOf("closetest", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							DispatcherTimer closeTimer = new DispatcherTimer();
							closeTimer.Interval = TimeSpan.FromMilliseconds(320.0);
							closeTimer.Tick += delegate
							{
								closeTimer.Stop();
								try
								{
									w.CloseDrawer();
									Log("closetest ok");
								}
								catch (Exception ex3)
								{
									Log("closetest fail " + ex3);
								}
							};
							closeTimer.Start();
						}
						if (path.IndexOf("menu", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.OpenMenuForTest();
						}
						if (path.IndexOf("spectest", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.ForceSpectrumForTest();
						}
						if (path.IndexOf("swap", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.TestThemeSwap();
						}
						if (path.IndexOf("dragpreview", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.DragPreviewForTest();
						}
						if (path.IndexOf("dragswap", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.DragSwapForTest();
						}
						if (path.IndexOf("exitarm", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.ArmExitForTest();
						}
						if (path.IndexOf("folder", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.OpenFirstFolder();
						}
						if (path.IndexOf("info", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							w.DumpIcons();
						}
					}
					catch (Exception ex)
					{
						Log("instant failed: " + ex);
					}
					DispatcherTimer t = new DispatcherTimer();
					t.Interval = TimeSpan.FromMilliseconds((path.IndexOf("mid", StringComparison.OrdinalIgnoreCase) >= 0) ? 130.0 : ((path.IndexOf("slow", StringComparison.OrdinalIgnoreCase) >= 0) ? 1900.0 : 650.0));
					t.Tick += delegate
					{
						t.Stop();
						try
						{
							if (path.IndexOf("info", StringComparison.OrdinalIgnoreCase) >= 0)
							{
								w.DumpSmall();
							}
						}
						catch
						{
						}
						try
						{
							w.SaveShot(path);
							Log("shot saved " + path);
						}
						catch (Exception ex2)
						{
							Log("shot failed: " + ex2);
						}
						app.Shutdown();
					};
					t.Start();
				});
			};
			app.Run();
		}
	}
	internal static class PromptWindow
	{
		public static string Show(Window owner, string title, string initial)
		{
			Window w = new Window();
			w.Title = title;
			w.Width = 360.0;
			w.Height = 168.0;
			w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
			if (owner != null)
			{
				w.Owner = owner;
			}
			w.Topmost = true;
			w.ResizeMode = ResizeMode.NoResize;
			w.ShowInTaskbar = false;
			w.WindowStyle = WindowStyle.ToolWindow;
			Grid grid = new Grid();
			grid.Margin = new Thickness(16.0);
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(1.0, GridUnitType.Star)
			});
			System.Windows.Controls.TextBox box = new System.Windows.Controls.TextBox();
			box.Text = initial;
			box.FontSize = 14.0;
			box.Padding = new Thickness(6.0, 4.0, 6.0, 4.0);
			Grid.SetRow(box, 0);
			grid.Children.Add(box);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			stackPanel.VerticalAlignment = VerticalAlignment.Bottom;
			string result = null;
			System.Windows.Controls.Button button = new System.Windows.Controls.Button();
			button.Content = "确定";
			button.Width = 80.0;
			button.IsDefault = true;
			button.Margin = new Thickness(0.0, 0.0, 8.0, 0.0);
			button.Click += delegate
			{
				result = box.Text;
				try
				{
					w.DialogResult = true;
				}
				catch
				{
				}
			};
			System.Windows.Controls.Button button2 = new System.Windows.Controls.Button();
			button2.Content = "取消";
			button2.Width = 80.0;
			button2.IsCancel = true;
			button2.Click += delegate
			{
				try
				{
					w.DialogResult = false;
				}
				catch
				{
				}
			};
			stackPanel.Children.Add(button);
			stackPanel.Children.Add(button2);
			Grid.SetRow(stackPanel, 1);
			grid.Children.Add(stackPanel);
			w.Content = grid;
			w.Loaded += delegate
			{
				box.Focus();
				box.SelectAll();
			};
			if (!w.ShowDialog().GetValueOrDefault())
			{
				return null;
			}
			return result;
		}
	}
	internal sealed class QuickPanel : Grid
	{
		public const double PW = 372.0;

		public const double PH = 244.0;

		private const double R = 22.0;

		public static double S = 1.0;

		private readonly Cfg _cfg;

		private readonly Action _save;

		private readonly Action<string> _launch;

		private readonly Func<System.Windows.Controls.ContextMenu> _menuFactory;

		private Grid _card;

		private TranslateTransform _shift;

		private ScaleTransform _flip;

		private System.Windows.Controls.Image _backdrop;

		private System.Windows.Shapes.Rectangle _veil;

		private WrapPanel _chips;

		private StackPanel _list;

		private ScrollViewer _scroll;

		private TextBlock _empty;

		private bool _shown;

		private bool _busy;

		private DispatcherTimer _timer;

		private List<RecentFile> _recent = new List<RecentFile>();

		public bool IsShown => _shown;

		public static void SetScale(double s)
		{
			if (!(s <= 0.0))
			{
				S = s;
			}
		}

		public QuickPanel(Cfg cfg, Action save, Action<string> launch, Func<System.Windows.Controls.ContextMenu> menuFactory)
		{
			_cfg = cfg;
			_save = save;
			_launch = launch;
			_menuFactory = menuFactory;
			base.Width = 372.0;
			base.Height = 244.0;
			base.LayoutTransform = new ScaleTransform(S, S);
			base.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			base.VerticalAlignment = VerticalAlignment.Top;
			base.Margin = new Thickness(0.0, 0.0, 0.0, 0.0);
			base.Visibility = Visibility.Collapsed;
			base.Opacity = 0.0;
			_shift = new TranslateTransform(64.0, 0.0);
			_flip = new ScaleTransform(1.0, 1.0, 372.0, 0.0);
			base.RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)_flip,
					(Transform)_shift
				}
			};
			TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
			Build();
			_timer = new DispatcherTimer();
			_timer.Interval = TimeSpan.FromSeconds(15.0);
			_timer.Tick += delegate
			{
				Refresh();
			};
		}

		public void SetPos(double left, double top)
		{
			base.Margin = new Thickness(left, top, 0.0, 0.0);
		}

		private void Build()
		{
			_card = new Grid();
			_card.Width = 372.0;
			_card.Height = 244.0;
			base.Children.Add(_card);
			Glass.Shadow(_card, 34.0, 0.4, null);
			Grid grid = new Grid();
			if (Environment.GetEnvironmentVariable("SIDEDRAWER_NOMASK") != "1")
			{
				grid.OpacityMask = Glass.Mask(new RectangleGeometry(new Rect(0.0, 0.0, 372.0, 244.0), 22.0, 22.0), 372.0, 244.0);
			}
			_card.Children.Add(grid);
			_backdrop = new System.Windows.Controls.Image();
			_backdrop.Stretch = Stretch.Fill;
			grid.Children.Add(_backdrop);
			System.Windows.Shapes.Rectangle rectangle = new System.Windows.Shapes.Rectangle();
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.3, 1.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(42, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(13, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(24, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			rectangle.Fill = linearGradientBrush;
			grid.Children.Add(rectangle);
			_veil = new System.Windows.Shapes.Rectangle();
			_veil.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(58, 10, 10, 16));
			grid.Children.Add(_veil);
			System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
			path.Data = new RectangleGeometry(new Rect(0.5, 0.5, 371.0, 243.0), 22.0, 22.0);
			System.Windows.Media.LinearGradientBrush linearGradientBrush2 = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush2.StartPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush2.EndPoint = new System.Windows.Point(1.0, 1.0);
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.0));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(50, byte.MaxValue, byte.MaxValue, byte.MaxValue), 0.5));
			linearGradientBrush2.GradientStops.Add(new GradientStop(System.Windows.Media.Color.FromArgb(96, byte.MaxValue, byte.MaxValue, byte.MaxValue), 1.0));
			path.Stroke = linearGradientBrush2;
			path.StrokeThickness = 1.0;
			grid.Children.Add(path);
			Grid grid2 = new Grid();
			grid2.Margin = new Thickness(18.0, 13.0, 14.0, 10.0);
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = GridLength.Auto
			});
			grid2.RowDefinitions.Add(new RowDefinition
			{
				Height = new GridLength(1.0, GridUnitType.Star)
			});
			grid.Children.Add(grid2);
			Grid grid3 = new Grid();
			grid3.Height = 24.0;
			grid2.Children.Add(grid3);
			StackPanel stackPanel = new StackPanel();
			stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel.VerticalAlignment = VerticalAlignment.Center;
			grid3.Children.Add(stackPanel);
			System.Windows.Shapes.Path path2 = new System.Windows.Shapes.Path();
			path2.Data = Geometry.Parse("M1.2,4.3 L6.1,4.3 L7.5,6.1 L14.4,6.1 L14.4,12.8 L1.2,12.8 Z");
			path2.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			path2.StrokeThickness = 1.1;
			path2.StrokeLineJoin = PenLineJoin.Round;
			path2.VerticalAlignment = VerticalAlignment.Center;
			path2.Margin = new Thickness(1.0, 1.0, 8.0, 0.0);
			stackPanel.Children.Add(path2);
			TextBlock textBlock = new TextBlock();
			textBlock.Text = "快速访问";
			textBlock.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			textBlock.FontSize = 12.5;
			textBlock.FontWeight = FontWeights.SemiBold;
			textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(245, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock.VerticalAlignment = VerticalAlignment.Center;
			Glass.Shadow(textBlock, 5.0, 0.5, null);
			stackPanel.Children.Add(textBlock);
			StackPanel stackPanel2 = new StackPanel();
			stackPanel2.Orientation = System.Windows.Controls.Orientation.Horizontal;
			stackPanel2.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
			stackPanel2.VerticalAlignment = VerticalAlignment.Center;
			grid3.Children.Add(stackPanel2);
			stackPanel2.Children.Add(SmallButton("M0,5 L10,5 M5,0 L5,10", delegate
			{
				AddFolderDialog();
			}, "添加常用文件夹", glyphFont: false));
			stackPanel2.Children.Add(SmallButton("\ue72c", delegate
			{
				Refresh();
			}, "刷新最近打开", glyphFont: true));
			_chips = new WrapPanel();
			_chips.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
			_chips.MaxHeight = 64.0;
			Grid.SetRow(_chips, 1);
			grid2.Children.Add(_chips);
			System.Windows.Shapes.Rectangle rectangle2 = new System.Windows.Shapes.Rectangle();
			rectangle2.Height = 1.0;
			rectangle2.Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			rectangle2.Margin = new Thickness(0.0, 4.0, 2.0, 0.0);
			Grid.SetRow(rectangle2, 2);
			grid2.Children.Add(rectangle2);
			TextBlock textBlock2 = new TextBlock();
			textBlock2.Text = "最近打开";
			textBlock2.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			textBlock2.FontSize = 10.0;
			textBlock2.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(150, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			textBlock2.Margin = new Thickness(1.0, 6.0, 0.0, 2.0);
			Grid.SetRow(textBlock2, 3);
			grid2.Children.Add(textBlock2);
			_scroll = new ScrollViewer();
			_scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
			_scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
			_scroll.PanningMode = PanningMode.VerticalOnly;
			_scroll.ClipToBounds = true;
			_scroll.Margin = new Thickness(0.0, 0.0, 0.0, 2.0);
			_list = new StackPanel();
			_list.Margin = new Thickness(0.0, 0.0, 0.0, 0.0);
			_scroll.Content = _list;
			SmoothScroll.Attach(_scroll);
			Grid.SetRow(_scroll, 4);
			grid2.Children.Add(_scroll);
			_empty = new TextBlock();
			_empty.Text = "还没有最近打开的文件";
			_empty.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
			_empty.FontSize = 10.5;
			_empty.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(140, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			_empty.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
			_empty.Margin = new Thickness(0.0, 16.0, 0.0, 0.0);
			_empty.Visibility = Visibility.Collapsed;
			Grid.SetRow(_empty, 4);
			grid2.Children.Add(_empty);
		}

		private Border SmallButton(string glyph, Action onClick, string tip, bool glyphFont)
		{
			Border border = new Border();
			border.Width = 22.0;
			border.Height = 22.0;
			border.CornerRadius = new CornerRadius(11.0);
			border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			border.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
			border.Cursor = System.Windows.Input.Cursors.Hand;
			border.ToolTip = tip;
			if (glyphFont)
			{
				TextBlock textBlock = new TextBlock();
				textBlock.Text = glyph;
				textBlock.FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets");
				textBlock.FontSize = 10.5;
				textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(235, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				textBlock.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				border.Child = textBlock;
			}
			else
			{
				System.Windows.Shapes.Path path = new System.Windows.Shapes.Path();
				path.Data = Geometry.Parse(glyph);
				path.Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(240, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				path.StrokeThickness = 1.3;
				path.StrokeStartLineCap = PenLineCap.Round;
				path.StrokeEndLineCap = PenLineCap.Round;
				path.HorizontalAlignment = System.Windows.HorizontalAlignment.Center;
				path.VerticalAlignment = VerticalAlignment.Center;
				border.Child = path;
			}
			border.MouseEnter += delegate
			{
				border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(70, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			border.MouseLeave += delegate
			{
				border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(34, byte.MaxValue, byte.MaxValue, byte.MaxValue));
			};
			border.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
			{
				e.Handled = true;
				onClick();
			};
			return border;
		}

		private void RebuildChips()
		{
			if (_chips == null)
			{
				return;
			}
			_chips.Children.Clear();
			List<string> quickFolders = _cfg.QuickFolders;
			if (quickFolders == null)
			{
				return;
			}
			foreach (string item in quickFolders)
			{
				if (!string.IsNullOrEmpty(item) && Directory.Exists(item))
				{
					string path = item;
					Border border = new Border();
					border.CornerRadius = new CornerRadius(9.0);
					border.Padding = new Thickness(6.0, 3.0, 9.0, 3.0);
					border.Margin = new Thickness(0.0, 0.0, 6.0, 6.0);
					border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					border.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(26, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					border.BorderThickness = new Thickness(1.0);
					border.Cursor = System.Windows.Input.Cursors.Hand;
					border.ToolTip = path;
					StackPanel stackPanel = new StackPanel();
					stackPanel.Orientation = System.Windows.Controls.Orientation.Horizontal;
					System.Windows.Controls.Image image = new System.Windows.Controls.Image();
					image.Width = 16.0;
					image.Height = 16.0;
					image.Stretch = Stretch.Uniform;
					RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
					try
					{
						image.Source = IconCache.GetSized(path, 16.0, DpiOf());
					}
					catch
					{
					}
					image.VerticalAlignment = VerticalAlignment.Center;
					stackPanel.Children.Add(image);
					TextBlock textBlock = new TextBlock();
					textBlock.Text = FolderName(path);
					textBlock.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
					textBlock.FontSize = 10.5;
					textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(238, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					textBlock.VerticalAlignment = VerticalAlignment.Center;
					textBlock.Margin = new Thickness(5.0, 0.0, 0.0, 0.0);
					textBlock.MaxWidth = 60.0;
					textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
					stackPanel.Children.Add(textBlock);
					border.Child = stackPanel;
					border.MouseEnter += delegate
					{
						border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(60, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					};
					border.MouseLeave += delegate
					{
						border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, byte.MaxValue, byte.MaxValue, byte.MaxValue));
					};
					border.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
					{
						e.Handled = true;
						Open(path);
					};
					border.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
					{
						e.Handled = true;
						ShowFolderMenu(path);
					};
					_chips.Children.Add(border);
				}
			}
		}

		private void Refresh()
		{
			if (!_busy)
			{
				_busy = true;
				RecentFiles.Refresh(8, delegate(List<RecentFile> list)
				{
					_busy = false;
					_recent = list;
					RebuildRecent();
				});
			}
		}

		private void RebuildRecent()
		{
			if (_list == null)
			{
				return;
			}
			_list.Children.Clear();
			_empty.Visibility = ((_recent.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
			foreach (RecentFile item in _recent)
			{
				RecentFile entry = item;
				Border border = new Border();
				border.Height = 28.0;
				border.CornerRadius = new CornerRadius(8.0);
				border.Padding = new Thickness(6.0, 0.0, 8.0, 0.0);
				border.Background = System.Windows.Media.Brushes.Transparent;
				border.Cursor = System.Windows.Input.Cursors.Hand;
				border.ToolTip = entry.Target;
				Grid grid = new Grid();
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = new GridLength(24.0)
				});
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				});
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
				System.Windows.Controls.Image image = new System.Windows.Controls.Image();
				image.Width = 17.0;
				image.Height = 17.0;
				image.Stretch = Stretch.Uniform;
				image.VerticalAlignment = VerticalAlignment.Center;
				RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
				try
				{
					image.Source = IconCache.GetSized(entry.Target, 17.0, DpiOf());
				}
				catch
				{
				}
				grid.Children.Add(image);
				TextBlock textBlock = new TextBlock();
				textBlock.Text = entry.Name;
				textBlock.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
				textBlock.FontSize = 11.5;
				textBlock.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(242, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				textBlock.VerticalAlignment = VerticalAlignment.Center;
				textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
				textBlock.Margin = new Thickness(2.0, 0.0, 6.0, 0.0);
				Grid.SetColumn(textBlock, 1);
				grid.Children.Add(textBlock);
				TextBlock textBlock2 = new TextBlock();
				textBlock2.Text = Ago(entry.Time);
				textBlock2.FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
				textBlock2.FontSize = 9.5;
				textBlock2.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromArgb(120, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				textBlock2.VerticalAlignment = VerticalAlignment.Center;
				Grid.SetColumn(textBlock2, 2);
				grid.Children.Add(textBlock2);
				border.Child = grid;
				border.MouseEnter += delegate
				{
					border.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(44, byte.MaxValue, byte.MaxValue, byte.MaxValue));
				};
				border.MouseLeave += delegate
				{
					border.Background = System.Windows.Media.Brushes.Transparent;
				};
				border.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
				{
					e.Handled = true;
					Open(entry.Target);
				};
				border.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e)
				{
					e.Handled = true;
					ShowFileMenu(entry);
				};
				_list.Children.Add(border);
			}
		}

		private void Open(string path)
		{
			if (_launch != null)
			{
				_launch(path);
			}
		}

		private void ShowFolderMenu(string path)
		{
			System.Windows.Controls.ContextMenu obj = ((_menuFactory != null) ? _menuFactory() : new System.Windows.Controls.ContextMenu());
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
			menuItem.Header = "打开";
			menuItem.Click += delegate
			{
				Open(path);
			};
			obj.Items.Add(menuItem);
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
			menuItem2.Header = "在资源管理器中打开";
			menuItem2.Click += delegate
			{
				Reveal(path);
			};
			obj.Items.Add(menuItem2);
			obj.Items.Add(new Separator());
			System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
			menuItem3.Header = "从快速访问移除";
			menuItem3.Click += delegate
			{
				try
				{
					_cfg.QuickFolders.Remove(path);
					_save();
					RebuildChips();
				}
				catch
				{
				}
			};
			obj.Items.Add(menuItem3);
			obj.PlacementTarget = this;
			obj.IsOpen = true;
		}

		private void ShowFileMenu(RecentFile entry)
		{
			System.Windows.Controls.ContextMenu obj = ((_menuFactory != null) ? _menuFactory() : new System.Windows.Controls.ContextMenu());
			System.Windows.Controls.MenuItem menuItem = new System.Windows.Controls.MenuItem();
			menuItem.Header = "打开";
			menuItem.Click += delegate
			{
				Open(entry.Target);
			};
			obj.Items.Add(menuItem);
			System.Windows.Controls.MenuItem menuItem2 = new System.Windows.Controls.MenuItem();
			menuItem2.Header = "打开文件所在的位置";
			menuItem2.Click += delegate
			{
				Reveal(entry.Target);
			};
			obj.Items.Add(menuItem2);
			System.Windows.Controls.MenuItem menuItem3 = new System.Windows.Controls.MenuItem();
			menuItem3.Header = "复制文件路径";
			menuItem3.Click += delegate
			{
				try
				{
					System.Windows.Clipboard.SetText(entry.Target);
				}
				catch
				{
				}
			};
			obj.Items.Add(menuItem3);
			obj.PlacementTarget = this;
			obj.IsOpen = true;
		}

		private void Reveal(string path)
		{
			try
			{
				if (File.Exists(path))
				{
					Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"")
					{
						UseShellExecute = true
					});
				}
				else if (Directory.Exists(path))
				{
					Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"")
					{
						UseShellExecute = true
					});
				}
			}
			catch
			{
			}
		}

		public void AddFolderDialog()
		{
			try
			{
				using FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();
				folderBrowserDialog.Description = "选择要加入「快速访问」的文件夹";
				folderBrowserDialog.ShowNewFolderButton = true;
				if (folderBrowserDialog.ShowDialog() != DialogResult.OK)
				{
					return;
				}
				string selectedPath = folderBrowserDialog.SelectedPath;
				if (string.IsNullOrEmpty(selectedPath))
				{
					return;
				}
				if (_cfg.QuickFolders == null)
				{
					_cfg.QuickFolders = new List<string>();
				}
				foreach (string quickFolder in _cfg.QuickFolders)
				{
					if (string.Equals(quickFolder, selectedPath, StringComparison.OrdinalIgnoreCase))
					{
						return;
					}
				}
				_cfg.QuickFolders.Add(selectedPath);
				_save();
				RebuildChips();
			}
			catch
			{
			}
		}

		public void Show(double screenLeft, double screenTop, Visual dpiFrom, PanelFx fx = PanelFx.Slide)
		{
			base.Visibility = Visibility.Visible;
			_shown = true;
			RebuildChips();
			RebuildRecent();
			Refresh();
			DispatcherTimer glassDelay = new DispatcherTimer();
			glassDelay.Interval = TimeSpan.FromMilliseconds(300.0);
			glassDelay.Tick += delegate
			{
				glassDelay.Stop();
				if (!_shown)
				{
					return;
				}
				try
				{
					ImageSource imageSource = Glass.Backdrop(screenLeft, screenTop, 372.0, 244.0, dpiFrom);
					if (imageSource != null)
					{
						_backdrop.Source = imageSource;
					}
				}
				catch
				{
				}
			};
			glassDelay.Start();
			if (!Motion.Enabled)
			{
				SnapIn();
				_timer.Start();
				return;
			}
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			BeginAnimation(UIElement.OpacityProperty, null);
			_flip.ScaleX = 1.0;
			switch (fx)
			{
			case PanelFx.Flip:
			{
				_shift.X = 0.0;
				_flip.ScaleX = 0.02;
				DoubleAnimation doubleAnimation3 = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(320.0));
				doubleAnimation3.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				};
				_flip.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation3);
				DoubleAnimation animation2 = new DoubleAnimation(0.35, 1.0, TimeSpan.FromMilliseconds(200.0));
				BeginAnimation(UIElement.OpacityProperty, animation2);
				break;
			}
			case PanelFx.Fade:
			{
				_shift.X = 0.0;
				base.Opacity = 0.0;
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(240.0));
				doubleAnimation2.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseOut
				};
				BeginAnimation(UIElement.OpacityProperty, doubleAnimation2);
				break;
			}
			default:
			{
				_shift.X = 64.0;
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(300.0));
				doubleAnimation.EasingFunction = new BackEase
				{
					Amplitude = 0.16,
					EasingMode = EasingMode.EaseOut
				};
				_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation);
				DoubleAnimation animation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(220.0));
				BeginAnimation(UIElement.OpacityProperty, animation);
				break;
			}
			}
			_timer.Start();
		}

		public void Hide(PanelFx fx = PanelFx.Slide)
		{
			if (!_shown)
			{
				return;
			}
			_shown = false;
			_timer.Stop();
			if (!Motion.Enabled)
			{
				HideNow();
				return;
			}
			switch (fx)
			{
			case PanelFx.Flip:
			{
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_shift.X = 0.0;
				_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
				DoubleAnimation doubleAnimation2 = new DoubleAnimation(0.02, TimeSpan.FromMilliseconds(240.0));
				doubleAnimation2.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation2.Completed += delegate
				{
					if (!_shown)
					{
						base.Visibility = Visibility.Collapsed;
					}
				};
				_flip.BeginAnimation(ScaleTransform.ScaleXProperty, doubleAnimation2);
				DoubleAnimation animation = new DoubleAnimation(1.0, 0.2, TimeSpan.FromMilliseconds(200.0));
				BeginAnimation(UIElement.OpacityProperty, animation);
				return;
			}
			case PanelFx.Fade:
			{
				_shift.BeginAnimation(TranslateTransform.XProperty, null);
				_shift.X = 0.0;
				DoubleAnimation doubleAnimation = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(200.0));
				doubleAnimation.EasingFunction = new CubicEase
				{
					EasingMode = EasingMode.EaseIn
				};
				doubleAnimation.Completed += delegate
				{
					if (!_shown)
					{
						base.Visibility = Visibility.Collapsed;
					}
				};
				BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
				return;
			}
			}
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			_flip.ScaleX = 1.0;
			DoubleAnimation doubleAnimation3 = new DoubleAnimation(64.0, TimeSpan.FromMilliseconds(200.0));
			doubleAnimation3.EasingFunction = new CubicEase
			{
				EasingMode = EasingMode.EaseIn
			};
			doubleAnimation3.Completed += delegate
			{
				if (!_shown)
				{
					base.Visibility = Visibility.Collapsed;
				}
			};
			_shift.BeginAnimation(TranslateTransform.XProperty, doubleAnimation3);
			DoubleAnimation animation2 = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(180.0));
			BeginAnimation(UIElement.OpacityProperty, animation2);
		}

		public void SnapIn()
		{
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			BeginAnimation(UIElement.OpacityProperty, null);
			_flip.ScaleX = 1.0;
			_shift.X = 0.0;
			base.Opacity = 1.0;
		}

		public void HideNow()
		{
			_shown = false;
			_timer.Stop();
			_shift.BeginAnimation(TranslateTransform.XProperty, null);
			_flip.BeginAnimation(ScaleTransform.ScaleXProperty, null);
			BeginAnimation(UIElement.OpacityProperty, null);
			_flip.ScaleX = 1.0;
			_shift.X = 64.0;
			base.Opacity = 0.0;
			base.Visibility = Visibility.Collapsed;
		}

		private double DpiOf()
		{
			try
			{
				double[] array = Glass.Dpi(this);
				if (array[0] > 0.0)
				{
					return array[0];
				}
			}
			catch
			{
			}
			return 1.0;
		}

		private static string FolderName(string path)
		{
			try
			{
				string text = path.TrimEnd(System.IO.Path.DirectorySeparatorChar);
				string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
				string folderPath2 = Environment.GetFolderPath(Environment.SpecialFolder.Personal);
				string folderPath3 = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
				string folderPath4 = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
				string folderPath5 = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
				string b = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
				if (Same(text, folderPath))
				{
					return "桌面";
				}
				if (Same(text, b))
				{
					return "下载";
				}
				if (Same(text, folderPath2))
				{
					return "文档";
				}
				if (Same(text, folderPath3))
				{
					return "图片";
				}
				if (Same(text, folderPath4))
				{
					return "音乐";
				}
				if (Same(text, folderPath5))
				{
					return "视频";
				}
				string fileName = System.IO.Path.GetFileName(text);
				if (string.IsNullOrEmpty(fileName))
				{
					return text;
				}
				return fileName;
			}
			catch
			{
				return path;
			}
		}

		private static bool Same(string a, string b)
		{
			if (!string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b))
			{
				return string.Equals(a.TrimEnd(System.IO.Path.DirectorySeparatorChar), b.TrimEnd(System.IO.Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}

		private static string Ago(DateTime t)
		{
			DateTime now = DateTime.Now;
			if (t.Date == now.Date)
			{
				return t.ToString("HH:mm");
			}
			if (t.Date == now.Date.AddDays(-1.0))
			{
				return "昨天";
			}
			if ((now - t).TotalDays < 7.0)
			{
				return (int)(now - t).TotalDays + " 天前";
			}
			return t.ToString("M月d日");
		}
	}
	internal sealed class RecentFile
	{
		public string Target = "";

		public string Name = "";

		public DateTime Time;
	}
	internal static class RecentFiles
	{
		private static readonly object _lock = new object();

		private static List<RecentFile> _cache = new List<RecentFile>();

		private static DateTime _cacheStamp = DateTime.MinValue;

		private static bool _loading;

		public static List<RecentFile> Cached
		{
			get
			{
				lock (_lock)
				{
					return new List<RecentFile>(_cache);
				}
			}
		}

		public static void Refresh(int max, Action<List<RecentFile>> done)
		{
			DateTime now = DateTime.Now;
			lock (_lock)
			{
				if (_loading)
				{
					return;
				}
				if ((now - _cacheStamp).TotalSeconds < 2.0)
				{
					List<RecentFile> obj = new List<RecentFile>(_cache);
					if (done != null)
					{
						done(obj);
					}
					return;
				}
				_loading = true;
			}
			Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
			Thread thread = new Thread((ThreadStart)delegate
			{
				List<RecentFile> list = null;
				try
				{
					list = Read(max);
				}
				catch
				{
				}
				lock (_lock)
				{
					_loading = false;
					if (list != null)
					{
						_cache = list;
						_cacheStamp = DateTime.Now;
					}
					else
					{
						list = new List<RecentFile>(_cache);
					}
				}
				if (done != null)
				{
					try
					{
						dispatcher.BeginInvoke((Action)delegate
						{
							done(list);
						});
					}
					catch
					{
					}
				}
			});
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.BelowNormal;
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
		}

		private static List<RecentFile> Read(int max)
		{
			List<RecentFile> list = new List<RecentFile>();
			string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
			if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
			{
				return list;
			}
			FileInfo[] files;
			try
			{
				files = new DirectoryInfo(folderPath).GetFiles("*.lnk");
			}
			catch
			{
				return list;
			}
			Array.Sort(files, (FileInfo a, FileInfo b) => Stamp(b).CompareTo(Stamp(a)));
			object obj2 = null;
			Type type = null;
			try
			{
				type = Type.GetTypeFromProgID("WScript.Shell");
				if (type != null)
				{
					obj2 = Activator.CreateInstance(type);
				}
			}
			catch
			{
				obj2 = null;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int num = 0;
			FileInfo[] array = files;
			foreach (FileInfo fileInfo in array)
			{
				if (list.Count >= max || num++ > 160)
				{
					break;
				}
				string text = null;
				if (obj2 != null)
				{
					try
					{
						object obj4 = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj2, new object[1] { fileInfo.FullName });
						text = obj4.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, obj4, null) as string;
					}
					catch
					{
						text = null;
					}
				}
				string text2;
				string text3;
				if (string.IsNullOrEmpty(text))
				{
					text2 = fileInfo.FullName;
					text3 = System.IO.Path.GetFileNameWithoutExtension(fileInfo.Name);
				}
				else
				{
					if (!File.Exists(text))
					{
						continue;
					}
					text2 = text;
					text3 = System.IO.Path.GetFileName(text);
				}
				if (!string.IsNullOrEmpty(text2) && !string.IsNullOrEmpty(text3))
				{
					string text4 = text2.TrimEnd(System.IO.Path.DirectorySeparatorChar);
					if (!string.Equals(System.IO.Path.GetDirectoryName(text4), folderPath, StringComparison.OrdinalIgnoreCase) && hashSet.Add(text4))
					{
						RecentFile recentFile = new RecentFile();
						recentFile.Target = text2;
						recentFile.Name = text3;
						recentFile.Time = Stamp(fileInfo);
						list.Add(recentFile);
					}
				}
			}
			return list;
		}

		private static DateTime Stamp(FileInfo f)
		{
			DateTime dateTime = f.LastWriteTime;
			if (f.LastAccessTime > dateTime)
			{
				dateTime = f.LastAccessTime;
			}
			return dateTime;
		}
	}
	internal static class ScreenUtil
	{
		private struct RECT
		{
			public int Left;

			public int Top;

			public int Right;

			public int Bottom;
		}

		private struct MONITORINFO
		{
			public int cbSize;

			public RECT rcMonitor;

			public RECT rcWork;

			public uint dwFlags;
		}

		private const uint MONITOR_DEFAULTTONEAREST = 2u;

		[DllImport("user32.dll")]
		private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO mi);

		[DllImport("user32.dll")]
		private static extern uint GetDpiForWindow(IntPtr hwnd);

		public static System.Windows.Rect WorkAreaDIP(Visual v)
		{
			try
			{
				IntPtr intPtr = MonitorFromWindow((v is Window window) ? new WindowInteropHelper(window).Handle : IntPtr.Zero, 2u);
				if (intPtr != IntPtr.Zero)
				{
					MONITORINFO mi = default(MONITORINFO);
					mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
					if (GetMonitorInfo(intPtr, ref mi))
					{
						double num = 0.0;
						try
						{
							object value = Registry.GetValue("HKEY_CURRENT_USER\\Control Panel\\Desktop\\WindowMetrics", "AppliedDPI", 96);
							if (value != null)
							{
								num = Convert.ToDouble(value) / 96.0;
							}
						}
						catch
						{
						}
						if (num <= 0.5)
						{
							try
							{
								num = Glass.Dpi(v)[0];
							}
							catch
							{
								num = 1.0;
							}
						}
						if (num <= 0.1)
						{
							num = 1.0;
						}
						double x = (double)mi.rcWork.Left / num;
						double y = (double)mi.rcWork.Top / num;
						double num2 = (double)(mi.rcWork.Right - mi.rcWork.Left) / num;
						double num3 = (double)(mi.rcWork.Bottom - mi.rcWork.Top) / num;
						if (num2 > 100.0 && num3 > 100.0)
						{
							return new Rect(x, y, num2, num3);
						}
					}
				}
			}
			catch
			{
			}
			return SystemParameters.WorkArea;
		}
	}
	internal sealed class SmoothScroll
	{
		public static double Notch = 148.0;

		private readonly ScrollViewer _sv;

		private readonly DispatcherTimer _timer;

		private double _from;

		private double _target;

		private long _startStamp;

		private double _durationMs;

		private bool _running;

		private bool _selfScroll;

		private SmoothScroll(ScrollViewer sv)
		{
			_sv = sv;
			_target = sv.VerticalOffset;
			sv.PreviewMouseWheel += OnWheel;
			sv.ScrollChanged += OnScrollChanged;
			sv.Unloaded += delegate
			{
				Stop();
			};
			_timer = new DispatcherTimer(DispatcherPriority.Render);
			_timer.Interval = TimeSpan.FromMilliseconds(8.0);
			_timer.Tick += OnFrame;
		}

		public static SmoothScroll Attach(ScrollViewer sv)
		{
			if (sv == null)
			{
				return null;
			}
			return new SmoothScroll(sv);
		}

		public void Sync()
		{
			_target = _sv.VerticalOffset;
		}

		private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
		{
			if (_running && _selfScroll)
			{
				_selfScroll = false;
				return;
			}
			Stop();
			_target = _sv.VerticalOffset;
		}

		private void OnWheel(object sender, MouseWheelEventArgs e)
		{
			if (e.Handled)
			{
				return;
			}
			double num = Math.Max(0.0, _sv.ScrollableHeight);
			if (!(num <= 0.5))
			{
				double num2 = (_running ? _target : _sv.VerticalOffset);
				double num3 = num2 - Notch * ((double)e.Delta / 120.0);
				if (num3 < 0.0)
				{
					num3 = 0.0;
				}
				if (num3 > num)
				{
					num3 = num;
				}
				e.Handled = true;
				if (!(Math.Abs(num3 - num2) < 0.01))
				{
					_from = _sv.VerticalOffset;
					_target = num3;
					double num4 = Math.Abs(_target - _from);
					_durationMs = Math.Min(300.0, 100.0 + num4 * 0.45);
					_startStamp = Stopwatch.GetTimestamp();
					Start();
				}
			}
		}

		private void Start()
		{
			if (!_running)
			{
				_running = true;
				_timer.Start();
			}
		}

		private void Stop()
		{
			if (_running)
			{
				_running = false;
				_timer.Stop();
			}
		}

		private void OnFrame(object sender, EventArgs e)
		{
			if (_running)
			{
				double num = (double)(Stopwatch.GetTimestamp() - _startStamp) / (double)Stopwatch.Frequency * 1000.0;
				double num2 = ((_durationMs <= 1.0) ? 1.0 : Math.Min(1.0, num / _durationMs));
				double num3 = 1.0 - Math.Pow(1.0 - num2, 3.0);
				double num4 = _from + (_target - _from) * num3;
				double num5 = Math.Max(0.0, _sv.ScrollableHeight);
				if (num4 > num5)
				{
					num4 = num5;
				}
				ScrollTo(num4);
				if (num2 >= 1.0)
				{
					Stop();
				}
			}
		}

		private void ScrollTo(double value)
		{
			_selfScroll = true;
			_sv.ScrollToVerticalOffset(value);
		}
	}
	internal static class Smtc
	{
		private static GlobalSystemMediaTransportControlsSessionManager _mgr;

		private static readonly object _lock = new object();

		private static T Wait<T>(IAsyncOperation<T> op)
		{
			int num = 0;
			while (op.Status == AsyncStatus.Started && num++ < 400)
			{
				Thread.Sleep(10);
			}
			if (op.Status == AsyncStatus.Error)
			{
				throw op.ErrorCode;
			}
			return op.GetResults();
		}

		private static GlobalSystemMediaTransportControlsSessionManager Manager()
		{
			lock (_lock)
			{
				if (_mgr == null)
				{
					_mgr = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
				}
				return _mgr;
			}
		}

		private static GlobalSystemMediaTransportControlsSession Session()
		{
			try
			{
				return Manager()?.GetCurrentSession();
			}
			catch
			{
				return null;
			}
		}

		public static TrackInfo Read()
		{
			TrackInfo trackInfo = new TrackInfo();
			try
			{
				GlobalSystemMediaTransportControlsSession globalSystemMediaTransportControlsSession = Session();
				if (globalSystemMediaTransportControlsSession == null)
				{
					return trackInfo;
				}
				trackInfo.Has = true;
				try
				{
					GlobalSystemMediaTransportControlsSessionMediaProperties globalSystemMediaTransportControlsSessionMediaProperties = Wait(globalSystemMediaTransportControlsSession.TryGetMediaPropertiesAsync());
					if (globalSystemMediaTransportControlsSessionMediaProperties != null)
					{
						trackInfo.Title = globalSystemMediaTransportControlsSessionMediaProperties.Title ?? "";
						trackInfo.Artist = globalSystemMediaTransportControlsSessionMediaProperties.Artist ?? "";
						trackInfo.Album = globalSystemMediaTransportControlsSessionMediaProperties.AlbumTitle ?? "";
						IRandomAccessStreamReference thumbnail = globalSystemMediaTransportControlsSessionMediaProperties.Thumbnail;
						if (thumbnail != null)
						{
							trackInfo.Art = ReadStream(thumbnail);
						}
					}
				}
				catch
				{
				}
				try
				{
					GlobalSystemMediaTransportControlsSessionPlaybackInfo playbackInfo = globalSystemMediaTransportControlsSession.GetPlaybackInfo();
					trackInfo.Status = (int)playbackInfo.PlaybackStatus;
				}
				catch
				{
				}
				try
				{
					GlobalSystemMediaTransportControlsSessionTimelineProperties timelineProperties = globalSystemMediaTransportControlsSession.GetTimelineProperties();
					trackInfo.Dur = (timelineProperties.EndTime - timelineProperties.StartTime).TotalSeconds;
					trackInfo.Pos = (timelineProperties.Position - timelineProperties.StartTime).TotalSeconds;
				}
				catch
				{
				}
			}
			catch
			{
			}
			return trackInfo;
		}

		private static byte[] ReadStream(IRandomAccessStreamReference reference)
		{
			IRandomAccessStreamWithContentType randomAccessStreamWithContentType = null;
			DataReader dataReader = null;
			try
			{
				randomAccessStreamWithContentType = Wait(reference.OpenReadAsync());
				if (randomAccessStreamWithContentType == null || randomAccessStreamWithContentType.Size == 0L)
				{
					return null;
				}
				uint num = (uint)randomAccessStreamWithContentType.Size;
				dataReader = new DataReader(randomAccessStreamWithContentType);
				Wait(dataReader.LoadAsync(num));
				byte[] array = new byte[num];
				dataReader.ReadBytes(array);
				return array;
			}
			catch
			{
				return null;
			}
			finally
			{
				if (dataReader != null)
				{
					try
					{
						dataReader.Dispose();
					}
					catch
					{
					}
				}
				if (randomAccessStreamWithContentType != null)
				{
					try
					{
						randomAccessStreamWithContentType.Dispose();
					}
					catch
					{
					}
				}
			}
		}

		public static void Toggle()
		{
			try
			{
				Session()?.TryTogglePlayPauseAsync();
			}
			catch
			{
			}
		}

		public static void Next()
		{
			try
			{
				Session()?.TrySkipNextAsync();
			}
			catch
			{
			}
		}

		public static void Prev()
		{
			try
			{
				Session()?.TrySkipPreviousAsync();
			}
			catch
			{
			}
		}
	}
	internal static class Sorter
	{
		public const string Other = "其他";

		public static readonly string[] Categories = new string[11]
		{
			"游戏", "社交", "影音", "办公", "设计", "AI", "开发", "系统", "工具", "网络",
			"学习"
		};

		private static readonly Dictionary<string, string[]> Rules = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
		{
			["游戏"] = new string[79]
			{
				"steam", "epic games", "battle.net", "blizzard", "战网", "gog", "ubisoft", "uplay", "origin", "ea app",
				"ea games", "wegame", "riot", "league of legends", "英雄联盟", "valorant", "无畏契约", "minecraft", "我的世界", "原神",
				"genshin", "崩坏", "星穹铁道", "绝区零", "异环", "鸣潮", "明日方舟", "少女前线", "碧蓝航线", "幻塔",
				"三角洲", "永劫无间", "守望先锋", "overwatch", "cs2", "csgo", "dota", "apex", "pubg", "和平精英",
				"穿越火线", "地下城", "命运方舟", "逆水寒", "剑网", "仙剑", "古剑", "黑神话", "艾尔登", "elden",
				"赛博朋克", "cyberpunk", "巫师", "witcher", "荒野大镖客", "gta", "极限竞速", "forza", "启动器", "launcher",
				"mihoyo", "米哈游", "hoyoplay", "taptap", "dmm", "dlsite", "galgame", "加速器", "模拟器", "emulator",
				"rpcs3", "yuzu", "ryujinx", "修改器", "汉化", "对战平台", "faceit", "蒸汽平台", "游戏"
			},
			["社交"] = new string[38]
			{
				"qq", "tim", "wechat", "微信", "企业微信", "telegram", "discord", "whatsapp", "line", "钉钉",
				"dingtalk", "飞书", "feishu", "lark", "skype", "zoom", "微博", "weibo", "小红书", "贴吧",
				"知乎", "twitter", "instagram", "facebook", "threads", "mastodon", "kook", "yy语音", "语音", "陌陌",
				"soul", "探探", "交友", "聊天", "群", "会议", "腾讯会议", "teams"
			},
			["影音"] = new string[64]
			{
				"bilibili", "哔哩哔哩", "哔哩", "网易云音乐", "cloudmusic", "qq音乐", "酷狗", "kugou", "酷我", "kuwo",
				"spotify", "apple music", "foobar", "potplayer", "vlc", "mpv", "kmplayer", "优酷", "youku", "爱奇艺",
				"iqiyi", "腾讯视频", "芒果", "netflix", "抖音", "快手", "kuaishou", "youtube", "剪映", "capcut",
				"premiere", "达芬奇", "davinci", "vegas", "obs", "录屏", "录音", "audacity", "音频", "视频",
				"播放器", "音乐", "电影", "直播", "虎牙", "斗鱼", "喜马拉雅", "播客", "podcast", "电台",
				"字幕", "转码", "格式工厂", "handbrake", "音轨", "无损", "video", "music", "movie", "audio",
				"player", "网易云", "相册", "看图"
			},
			["办公"] = new string[50]
			{
				"word", "excel", "powerpoint", "wps", "office", "onenote", "outlook", "邮件", "foxmail", "网易邮箱",
				"notion", "obsidian", "印象笔记", "evernote", "石墨", "腾讯文档", "飞书文档", "有道云笔记", "acrobat", "pdf",
				"福昕", "扫描", "打印机", "传真", "记事本", "notepad", "日历", "calendar", "待办", "todo",
				"番茄", "清单", "表格", "文档", "幻灯片", "财务", "用友", "金蝶", "报销", "合同",
				"签名", "oa", "erp", "考勤", "打卡", "思维导图", "xmind", "mindmaster", "流程图", "visio"
			},
			["设计"] = new string[47]
			{
				"photoshop", "illustrator", "indesign", "after effects", "adobe", "blender", "maya", "3ds max", "3dsmax", "cinema 4d",
				"c4d", "nuke", "houdini", "zbrush", "substance", "marmoset", "keyshot", "figma", "sketch", "adobe xd",
				"coreldraw", "autocad", "solidworks", "rhino", "sketchup", "草图大师", "渲染", "render", "建模", "修图",
				"抠图", "绘图", "插画", "平面", "特效", "动画", "材质", "贴图", "painter", "krita",
				"gimp", "inkscape", "像素", "设计", "美术", "原画", "分镜"
			},
			["AI"] = new string[38]
			{
				"chatgpt", "gpt", "deepseek", "claude", "gemini", "grok", "copilot", "cursor", "ollama", "llama",
				"cherry studio", "workbuddy", "codebuddy", "trae", "comfyui", "stable diffusion", "midjourney", "sora", "豆包", "通义",
				"kimi", "文心", "混元", "星火", "智谱", "大模型", "智能体", "agent", "ai绘画", "即梦",
				"可灵", "海螺", "生图", "生视频", "提示词", "anthropic", "openai", "perplexity"
			},
			["开发"] = new string[62]
			{
				"visual studio", "vscode", "visual studio code", "rider", "intellij", "idea", "pycharm", "webstorm", "goland", "clion",
				"android studio", "unity", "unreal", "ue5", "godot", "github", "gitlab", "sourcetree", "svn", "docker",
				"postman", "apifox", "xshell", "finalshell", "putty", "mobaxterm", "securecrt", "navicat", "dbeaver", "datagrip",
				"redis", "mysql", "sqlserver", "python", "anaconda", "conda", "jupyter", "node", "java", "jdk",
				"maven", "gradle", "终端", "terminal", "powershell", "命令行", "调试", "debug", "编译器", "代码",
				"数据库", "服务器", "接口", "机器学习", "深度学习", "虚拟机", "vmware", "virtualbox", "wsl", "linux",
				"ubuntu", "开发"
			},
			["工具"] = new string[62]
			{
				"7-zip", "7zip", "winrar", "bandizip", "压缩", "解压", "everything", "火绒", "huorong", "geek uninstaller",
				"ccleaner", "驱动", "driver", "鲁大师", "优化", "清理", "截图", "snipaste", "pixpin", "输入法",
				"搜狗输入法", "微软拼音", "手心输入法", "计算器", "calculator", "词典", "翻译", "迅雷", "thunder", "idm",
				"下载", "网盘", "百度网盘", "阿里云盘", "夸克", "坚果云", "天翼云", "移动云盘", "剪贴板", "ditto",
				"鼠标", "键盘", "键位", "按键精灵", "定时", "关机", "工具箱", "toolbox", "解压缩", "u盘",
				"刻录", "测速", "亮度", "护眼", "f.lux", "桌面", "卸载", "工具", "管理器", "utilities",
				"utility", "便携"
			},
			["系统"] = new string[80]
			{
				"nvidia", "geforce", "amd", "radeon", "intel", "realtek", "nahimic", "控制面板", "control panel", "设置",
				"任务管理器", "task manager", "设备管理器", "磁盘管理", "分区", "diskgenius", "安全中心", "defender", "防火墙", "firewall",
				"windows update", "更新", "激活", "kms", "heu", "电源", "声音", "显示", "hdr", "校准",
				"性能", "afterburner", "华硕", "armoury", "微星", "msi center", "技嘉", "联想", "lenovo", "机械革命",
				"电竞控制台", "风扇", "显卡", "声卡", "网卡", "蓝牙", "驱动人生", "系统", "system", "备份",
				"还原", "重装", "引导", "bios", "注册表", "regedit", "组策略", "gpedit", "服务", "事件查看器",
				"壁纸", "wallpaper", "主题", "美化", "字体", "图标", "指针", "屏幕", "电脑管家", "安全卫士",
				"杀毒", "管家", "control center", "dlss", "windhawk", "swapper", "msi", "center", "硬件", "温度"
			},
			["网络"] = new string[45]
			{
				"clash", "flclash", "v2ray", "v2rayn", "verge", "代理", "vpn", "加速", "梯子", "shadowsocks",
				"ssr", "trojan", "wireguard", "浏览器", "browser", "edge", "chrome", "firefox", "opera", "brave",
				"360浏览器", "qq浏览器", "搜狗浏览器", "校园网", "拨号", "宽带", "路由", "抓包", "wireshark", "fiddler",
				"远程", "向日葵", "todesk", "anydesk", "teamviewer", "局域网", "ftp", "网速", "dns", "ping",
				"网络", "浏览器", "上网", "WiFi", "wifi"
			},
			["学习"] = new string[40]
			{
				"学习", "课程", "网课", "慕课", "mooc", "单词", "背单词", "百词斩", "扇贝", "anki",
				"论文", "知网", "cnki", "zotero", "endnote", "mendeley", "阅读", "阅读器", "小说", "kindle",
				"calibre", "电子书", "题库", "考试", "刷题", "作业", "数学", "物理", "化学", "英语",
				"四级", "六级", "考研", "网校", "学堂在线", "公开课", "ted", "coursera", "udemy", "学习通"
			}
		};

		private static readonly string[] Junk = new string[10] { "uninstall", "卸载", "readme", "说明", "更新日志", "changelog", "license", "许可", "打开方式", "desktop.ini" };

		private static readonly Dictionary<string, string[]> Cache = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

		public static string Classify(string shortcutPath)
		{
			try
			{
				string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(shortcutPath ?? "");
				if (string.IsNullOrEmpty(fileNameWithoutExtension))
				{
					return "其他";
				}
				string[] junk = Junk;
				foreach (string keyword in junk)
				{
					if (Hit(fileNameWithoutExtension, keyword))
					{
						return "其他";
					}
				}
				string[] array = TargetOf(shortcutPath);
				string text = array[0];
				string text2 = array[1];
				string text3 = ((!string.IsNullOrEmpty(text)) ? System.IO.Path.GetFileNameWithoutExtension(text) : "");
				string text4 = ((!string.IsNullOrEmpty(text)) ? System.IO.Path.GetDirectoryName(text) : "");
				System.IO.Path.GetExtension(shortcutPath ?? "").ToLowerInvariant();
				Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
				foreach (KeyValuePair<string, string[]> rule in Rules)
				{
					int num = 0;
					junk = rule.Value;
					foreach (string keyword2 in junk)
					{
						if (Hit(fileNameWithoutExtension, keyword2))
						{
							num += 12;
						}
						if (!string.IsNullOrEmpty(text3) && Hit(text3, keyword2))
						{
							num += 8;
						}
						if (!string.IsNullOrEmpty(text4) && Hit(text4, keyword2))
						{
							num += 6;
						}
						if (!string.IsNullOrEmpty(text2) && Hit(text2, keyword2))
						{
							num += 10;
						}
					}
					if (num > 0)
					{
						dictionary[rule.Key] = num;
					}
				}
				string text5 = (text ?? "").ToLowerInvariant();
				if (text5.IndexOf("steamapps", StringComparison.OrdinalIgnoreCase) >= 0 || text5.EndsWith("\\steam.exe", StringComparison.OrdinalIgnoreCase))
				{
					Bump(dictionary, "游戏", 8);
				}
				if (text5.IndexOf("\\tencent\\wechat", StringComparison.OrdinalIgnoreCase) >= 0 || text5.IndexOf("\\tencent\\qq", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Bump(dictionary, "社交", 6);
				}
				if (text5.IndexOf("\\adobe\\", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Bump(dictionary, "设计", 6);
				}
				if (text5.IndexOf("\\windows\\system32", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Bump(dictionary, "系统", 4);
				}
				string text6 = null;
				int num2 = 0;
				junk = Categories;
				foreach (string text7 in junk)
				{
					if (dictionary.TryGetValue(text7, out var value) && value > num2)
					{
						num2 = value;
						text6 = text7;
					}
				}
				if (text6 == null || num2 < 10)
				{
					return "其他";
				}
				return text6;
			}
			catch
			{
				return "其他";
			}
		}

		public static int Rank(string category)
		{
			if (string.IsNullOrEmpty(category) || category == "其他")
			{
				return 99;
			}
			int num = Array.IndexOf(Categories, category);
			if (num >= 0)
			{
				return num;
			}
			return 50;
		}

		private static void Bump(Dictionary<string, int> scores, string key, int add)
		{
			if (!scores.TryGetValue(key, out var value))
			{
				value = 0;
			}
			scores[key] = value + add;
		}

		private static bool Hit(string text, string keyword)
		{
			if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(keyword))
			{
				return false;
			}
			if (!IsAscii(keyword) || keyword.Length > 4)
			{
				return text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
			}
			int num = 0;
			while (num < text.Length)
			{
				int num2 = text.IndexOf(keyword, num, StringComparison.OrdinalIgnoreCase);
				if (num2 < 0)
				{
					return false;
				}
				bool num3 = num2 == 0 || !char.IsLetterOrDigit(text[num2 - 1]);
				bool flag = num2 + keyword.Length >= text.Length || !char.IsLetterOrDigit(text[num2 + keyword.Length]);
				if (num3 && flag)
				{
					return true;
				}
				num = num2 + keyword.Length;
			}
			return false;
		}

		private static bool IsAscii(string s)
		{
			for (int i = 0; i < s.Length; i++)
			{
				if (s[i] > '\u007f')
				{
					return false;
				}
			}
			return true;
		}

		private static string[] TargetOf(string shortcutPath)
		{
			if (string.IsNullOrEmpty(shortcutPath))
			{
				return new string[2] { "", "" };
			}
			if (Cache.TryGetValue(shortcutPath, out var value))
			{
				return value;
			}
			string[] array = new string[2] { "", "" };
			try
			{
				string text = System.IO.Path.GetExtension(shortcutPath).ToLowerInvariant();
				if (text == ".url")
				{
					string[] array2 = File.ReadAllLines(shortcutPath);
					for (int i = 0; i < array2.Length; i++)
					{
						string text2 = array2[i].Trim();
						if (text2.StartsWith("URL=", StringComparison.OrdinalIgnoreCase))
						{
							array[1] = text2.Substring(4);
							break;
						}
					}
				}
				else if (text == ".lnk")
				{
					Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
					if (typeFromProgID != null)
					{
						object target = Activator.CreateInstance(typeFromProgID);
						object obj = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, target, new object[1] { shortcutPath });
						if (obj != null)
						{
							array[0] = Convert.ToString(obj.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, obj, null)) ?? "";
							string text3 = Convert.ToString(obj.GetType().InvokeMember("Arguments", BindingFlags.GetProperty, null, obj, null)) ?? "";
							if (string.IsNullOrEmpty(array[0]) && text3.StartsWith("http", StringComparison.OrdinalIgnoreCase))
							{
								array[1] = text3;
							}
						}
					}
				}
			}
			catch
			{
			}
			Cache[shortcutPath] = array;
			return array;
		}
	}
	internal sealed class SpectrumPanel : Grid
	{
		private readonly List<Border> _bars = new List<Border>();

		private readonly double[] _val;

		private double[] _walk = new double[0];

		private readonly Random _rnd = new Random();

		private readonly double _maxH;

		private readonly double _idleH = 5.0;

		private readonly double _baseH;

		private DispatcherTimer _timer;

		private bool _playing;

		private int _mode = 1;

		private double _phase;

		private double _beat;

		private int _beatStamp;

		private int _tickCount;

		private double _fast;

		private double _slow;

		private System.Windows.Media.Color _accent;

		public SpectrumPanel(double width, double height)
		{
			base.Width = width;
			base.Height = height;
			base.HorizontalAlignment = System.Windows.HorizontalAlignment.Left;
			base.VerticalAlignment = VerticalAlignment.Top;
			base.IsHitTestVisible = false;
			TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
			double num = 22.0;
			double num2 = 2.6;
			double num3 = Math.Max(60.0, width - num * 2.0);
			int num4 = (int)Math.Round(num3 / 8.4);
			if (num4 < 20)
			{
				num4 = 20;
			}
			if (num4 > 56)
			{
				num4 = 56;
			}
			double num5 = Math.Max(2.0, (num3 - num2 * (double)(num4 - 1)) / (double)num4);
			_baseH = height - 22.0;
			_maxH = Math.Max(26.0, _baseH - 16.0);
			_val = new double[num4];
			_walk = new double[num4];
			for (int i = 0; i < num4; i++)
			{
				_walk[i] = _rnd.NextDouble() * 0.7;
			}
			for (int j = 0; j < num4; j++)
			{
				Border border = new Border
				{
					Width = num5,
					Height = _maxH,
					CornerRadius = new CornerRadius(Math.Min(3.2, num5 / 2.0)),
					HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
					VerticalAlignment = VerticalAlignment.Top,
					RenderTransformOrigin = new System.Windows.Point(0.5, 1.0)
				};
				border.RenderTransform = new ScaleTransform(1.0, _idleH / _maxH);
				border.Margin = new Thickness(num + (double)j * (num5 + num2), _baseH - _maxH, 0.0, 0.0);
				base.Children.Add(border);
				_bars.Add(border);
			}
			ApplyAccent(force: true);
			_timer = new DispatcherTimer(DispatcherPriority.Render);
			_timer.Interval = TimeSpan.FromMilliseconds(40.0);
			_timer.Tick += delegate
			{
				Tick();
			};
		}

		private void ApplyAccent(bool force)
		{
			System.Windows.Media.Color accent = Theme.Accent;
			if (force || !(accent == _accent))
			{
				_accent = accent;
				for (int i = 0; i < _bars.Count; i++)
				{
					_bars[i].Background = BarBrush(accent);
				}
			}
		}

		public void RefreshAccent()
		{
			ApplyAccent(force: false);
		}

		private static System.Windows.Media.Brush BarBrush(System.Windows.Media.Color accent)
		{
			System.Windows.Media.LinearGradientBrush linearGradientBrush = new System.Windows.Media.LinearGradientBrush();
			linearGradientBrush.StartPoint = new System.Windows.Point(0.0, 1.0);
			linearGradientBrush.EndPoint = new System.Windows.Point(0.0, 0.0);
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(150, accent), 0.0));
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(238, Lighten(accent, 0.45)), 0.5));
			linearGradientBrush.GradientStops.Add(new GradientStop(Theme.A(252, Lighten(accent, 0.86)), 1.0));
			linearGradientBrush.Freeze();
			return linearGradientBrush;
		}

		private static System.Windows.Media.Color Lighten(System.Windows.Media.Color c, double k)
		{
			double num = Math.Max(0.0, Math.Min(1.0, k));
			return System.Windows.Media.Color.FromRgb((byte)Math.Round((double)(int)c.R + (double)(255 - c.R) * num), (byte)Math.Round((double)(int)c.G + (double)(255 - c.G) * num), (byte)Math.Round((double)(int)c.B + (double)(255 - c.B) * num));
		}

		private void Tick()
		{
			if (!_playing)
			{
				for (int i = 0; i < _bars.Count; i++)
				{
					_val[i] = 0.0;
					((ScaleTransform)_bars[i].RenderTransform).ScaleY = _idleH / _maxH;
				}
				_timer.Stop();
			}
			else if (_mode == 1)
			{
				TickReal();
			}
			else
			{
				TickFake();
			}
		}

		private void Push(int i, double target)
		{
			if (target < 0.0)
			{
				target = 0.0;
			}
			if (target > 1.0)
			{
				target = 1.0;
			}
			double num = ((target > _val[i]) ? 0.66 : 0.3);
			_val[i] = _val[i] * (1.0 - num) + target * num;
			double num2 = _idleH + _val[i] * (_maxH - _idleH);
			((ScaleTransform)_bars[i].RenderTransform).ScaleY = num2 / _maxH;
		}

		private void TickFake()
		{
			int count = _bars.Count;
			for (int i = 0; i < count; i++)
			{
				double num = _walk[i] * 0.84 + _rnd.NextDouble() * 0.26;
				if (num > 1.0)
				{
					num = 1.0;
				}
				_walk[i] = num;
				double target = 0.05 + 0.62 * num + 0.33 * _rnd.NextDouble() * (0.35 + 0.65 * num);
				if (_rnd.NextDouble() < 0.05)
				{
					target = 0.86 + 0.14 * _rnd.NextDouble();
				}
				Push(i, target);
			}
		}

		private void TickReal()
		{
			_tickCount++;
			int tickCount = Environment.TickCount;
			bool hasData = AudioPeak.HasData;
			double num = (hasData ? AudioPeak.Level : 0.0);
			_fast = _fast * 0.55 + num * 0.45;
			_slow = _slow * 0.965 + num * 0.035;
			if (hasData && _fast > _slow * 1.5 && _fast > 0.05 && tickCount - _beatStamp > 170)
			{
				_beat = 1.0;
				_beatStamp = tickCount;
			}
			else if (hasData && tickCount - AudioPeak.LastBeat < 70 && tickCount - _beatStamp > 170)
			{
				_beat = 0.85;
				_beatStamp = tickCount;
			}
			else if (!hasData && tickCount - _beatStamp > 520)
			{
				_beat = 0.8;
				_beatStamp = tickCount;
			}
			_beat *= 0.87;
			double num2 = 0.5 / Math.Max(0.1, _slow);
			if (num2 > 2.2)
			{
				num2 = 2.2;
			}
			if (num2 < 0.55)
			{
				num2 = 0.55;
			}
			double num3 = Math.Pow(Math.Min(1.0, num * 1.15 * num2), 0.72);
			_phase += 0.2;
			int count = _bars.Count;
			double num4 = (double)(count - 1) / 2.0;
			for (int i = 0; i < count; i++)
			{
				double num5 = 0.5 + 0.5 * Math.Sin(_phase * 1.1 - (double)i * 0.28);
				double num6 = 1.0 - Math.Abs((double)i - num4) / (num4 + 2.0);
				double num7 = num3 * (0.45 + 0.55 * num5) * (0.62 + 0.38 * num6);
				double num8 = _beat * (0.62 * Math.Exp((0.0 - (double)i) / (num4 * 0.45)) + 0.42 * Math.Exp((0.0 - Math.Abs((double)i - num4 * 0.7)) / (num4 * 0.42)));
				double num9 = 0.06 + num7 * 0.9 + num8;
				num9 += (_rnd.NextDouble() - 0.5) * 0.05;
				Push(i, num9);
			}
		}

		public void SetMode(int mode)
		{
			int num = (_mode = ((mode == 1) ? 1 : 0));
			_timer.Interval = TimeSpan.FromMilliseconds((num == 1) ? 40.0 : 75.0);
			AudioPeak.SetEnabled(num == 1);
		}

		public void SetPlaying(bool playing)
		{
			_playing = playing;
			if (playing)
			{
				if (base.Visibility == Visibility.Visible && !_timer.IsEnabled)
				{
					ApplyAccent(force: false);
					_timer.Start();
				}
			}
			else
			{
				if (_timer.IsEnabled)
				{
					Tick();
				}
				_timer.Stop();
			}
		}

		public void ShowPanel()
		{
			base.Visibility = Visibility.Visible;
			ApplyAccent(force: false);
			BeginAnimation(UIElement.OpacityProperty, null);
			base.Opacity = 0.0;
			DoubleAnimation doubleAnimation = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(240.0));
			doubleAnimation.BeginTime = TimeSpan.FromMilliseconds(120.0);
			BeginAnimation(UIElement.OpacityProperty, doubleAnimation);
			_timer.Stop();
			DispatcherTimer kick = new DispatcherTimer();
			kick.Interval = TimeSpan.FromMilliseconds(420.0);
			kick.Tick += delegate
			{
				kick.Stop();
				if (_playing && base.Visibility == Visibility.Visible && !_timer.IsEnabled)
				{
					_timer.Start();
				}
			};
			kick.Start();
		}

		public void HidePanel()
		{
			_timer.Stop();
			base.Visibility = Visibility.Collapsed;
		}
	}
	internal class TagDef
	{
		public string Name = "";

		public List<ItemCfg> Items = new List<ItemCfg>();

		public List<TagFolder> Folders = new List<TagFolder>();
	}
	internal class TagFolder
	{
		public string Name = "";

		public List<ItemCfg> Items = new List<ItemCfg>();
	}
	internal static class Theme
	{
		public static bool Dark;

		public static System.Windows.Media.Color Accent = System.Windows.Media.Color.FromRgb(byte.MaxValue, 168, 192);

		public static System.Windows.Media.Color TextPrimary
		{
			get
			{
				if (!Dark)
				{
					return C(18, 18, 18);
				}
				return C(244, 244, 249);
			}
		}

		public static System.Windows.Media.Color TextSecondary
		{
			get
			{
				if (!Dark)
				{
					return C(46, 46, 46);
				}
				return C(206, 206, 218);
			}
		}

		public static System.Windows.Media.Color TextMuted
		{
			get
			{
				if (!Dark)
				{
					return A(90, 255, 255, 255);
				}
				return A(150, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color CardBg
		{
			get
			{
				if (!Dark)
				{
					return A(118, 255, 255, 255);
				}
				return A(26, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color CardBorder
		{
			get
			{
				if (!Dark)
				{
					return A(150, 255, 255, 255);
				}
				return A(44, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color WidgetBg
		{
			get
			{
				if (!Dark)
				{
					return A(112, 255, 255, 255);
				}
				return A(30, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color WidgetBorder
		{
			get
			{
				if (!Dark)
				{
					return A(140, 255, 255, 255);
				}
				return A(46, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color TileHover
		{
			get
			{
				if (!Dark)
				{
					return A(36, 255, 255, 255);
				}
				return A(30, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color BarTrack
		{
			get
			{
				if (!Dark)
				{
					return A(40, 255, 255, 255);
				}
				return A(28, 255, 255, 255);
			}
		}

		public static System.Windows.Media.Color BarFill
		{
			get
			{
				if (!Dark)
				{
					return A(200, Accent);
				}
				return A(235, Accent);
			}
		}

		public static System.Windows.Media.Color C(int r, int g, int b)
		{
			return System.Windows.Media.Color.FromRgb((byte)r, (byte)g, (byte)b);
		}

		public static System.Windows.Media.Color A(int a, int r, int g, int b)
		{
			return System.Windows.Media.Color.FromArgb((byte)Math.Max(0, Math.Min(255, a)), (byte)r, (byte)g, (byte)b);
		}

		public static System.Windows.Media.Color A(int a, System.Windows.Media.Color c)
		{
			return System.Windows.Media.Color.FromArgb((byte)Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
		}

		public static SolidColorBrush B(System.Windows.Media.Color c)
		{
			SolidColorBrush solidColorBrush = new SolidColorBrush(c);
			solidColorBrush.Freeze();
			return solidColorBrush;
		}

		public static System.Windows.Media.Color Shine(int a)
		{
			return A(Dark ? (a / 3) : a, 255, 255, 255);
		}

		public static bool SystemPrefersDark()
		{
			try
			{
				if (Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", 1) is int num)
				{
					return num == 0;
				}
			}
			catch
			{
			}
			return false;
		}
	}
	internal class TrackInfo
	{
		public bool Has;

		public string Title = "";

		public string Artist = "";

		public string Album = "";

		public int Status;

		public double Pos;

		public double Dur;

		public byte[] Art;
	}

	internal static class StartupHelper
	{
		public const string TaskName = "桌面之窗-开机启动";
		public const string RunValue = "桌面之窗";

		private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

		public static string ExePath()
		{
			try
			{
				string text = Assembly.GetEntryAssembly()?.Location;
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
			catch
			{
			}
			return Assembly.GetExecutingAssembly().Location;
		}

		public static bool IsEnabled()
		{
			if (TaskExists())
			{
				return true;
			}
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
				if (registryKey != null && registryKey.GetValue(RunValue) != null)
				{
					return true;
				}
			}
			catch
			{
			}
			return false;
		}

		public static void CleanLegacy()
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
				if (registryKey != null)
				{
					registryKey.DeleteValue("SideDrawer", throwOnMissingValue: false);
					if (registryKey.GetValue("DesktopWindow") is string text && text.IndexOf("DesktopWindow.exe", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						registryKey.DeleteValue("DesktopWindow", throwOnMissingValue: false);
					}
				}
			}
			catch
			{
			}
		}

		public static void SetEnabled(bool enabled)
		{
			CleanLegacy();
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(RunKey);
				if (enabled)
				{
					registryKey.SetValue(RunValue, "\"" + ExePath() + "\" --autostart");
				}
				else
				{
					registryKey.DeleteValue(RunValue, throwOnMissingValue: false);
					registryKey.DeleteValue("DesktopWindow", throwOnMissingValue: false);
				}
			}
			catch
			{
			}
			try
			{
				if (enabled)
				{
					// /TR 用标准写法：整段用引号包裹，exe 路径自带引号。
					// /RL HIGHEST 让用户级任务以最高优先级运行，登录早期即启动。
					string tr = "\"" + ExePath() + "\" --autostart";
					string command = "/Create /TN \"" + TaskName + "\" /TR " + tr + " /SC ONLOGON /RL HIGHEST /F";
					int rc = RunSchtasks(command);
					Program.Log("schtasks create rc=" + rc.ToString(CultureInfo.InvariantCulture));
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

		// 每次正常启动时调用：若自启已开启，用当前 exe 路径重写注册项，
		// 解决覆盖安装到新目录后 Run 项仍指向旧 exe 导致"自启失效"的问题。
		public static void Refresh()
		{
			try
			{
				if (!IsEnabled())
				{
					return;
				}
				using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey(RunKey))
				{
					registryKey.SetValue(RunValue, "\"" + ExePath() + "\" --autostart");
				}
				string tr = "\"" + ExePath() + "\" --autostart";
				RunSchtasks("/Create /TN \"" + TaskName + "\" /TR " + tr + " /SC ONLOGON /RL HIGHEST /F");
			}
			catch (Exception ex)
			{
				Program.Log("startup refresh err=" + ex.Message);
			}
		}

		private static bool TaskExists()
		{
			try
			{
				return RunSchtasks("/Query /TN \"" + TaskName + "\"") == 0;
			}
			catch
			{
				return false;
			}
		}

		private static int RunSchtasks(string args)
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
			string output = process.StandardOutput.ReadToEnd();
			string error = process.StandardError.ReadToEnd();
			process.WaitForExit(8000);
			if (process.ExitCode != 0)
			{
				Program.Log("schtasks " + args + " => " + process.ExitCode + " " + output + error);
			}
			return process.ExitCode;
		}
	}

	/// <summary>
	/// 内置便携 Windhawk：引擎与六个美化 mod 作为私有副本部署到用户目录，
	/// 不需要安装 Windhawk、不需要系统服务，也不写 HKLM 注册表。
	/// </summary>
	internal static class TaskbarFxHost
	{
		public const string DockModId = "taskbar-dock-animation";
		public const string GlassModId = "windows-11-taskbar-styler";
		public const string VolumeModId = "taskbar-volume-control";
		public const string StartMenuModId = "windows-11-start-menu-styler";
		public const string SettingsStylerModId = "windows-11-settings-styler";
		public const string MiddleClickModId = "taskbar-button-click";
		private static string _runtimeDir;

		private static string AppDir
		{
			get { return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
		}

		private static string RuntimeDir
		{
			get
			{
				if (_runtimeDir == null)
				{
					string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
					_runtimeDir = Path.Combine(local, "桌面之窗", "Windhawk");
				}
				return _runtimeDir;
			}
		}

		private static string EngineExe
		{
			get { return Path.Combine(RuntimeDir, "windhawk.exe"); }
		}

		public static void Apply(Cfg cfg)
		{
			try
			{
				SetMod(DockModId, cfg.TaskbarDockFx);
				SetMod(GlassModId, cfg.TaskbarGlassFx);
				SetMod(VolumeModId, cfg.VolumeControlFx);
				SetMod(StartMenuModId, cfg.StartMenuFx);
				SetMod(SettingsStylerModId, cfg.SettingsStylerFx);
				SetMod(MiddleClickModId, cfg.MiddleClickCloseFx);
				if (cfg.TaskbarDockFx || cfg.TaskbarGlassFx || cfg.VolumeControlFx || cfg.StartMenuFx ||
					cfg.SettingsStylerFx || cfg.MiddleClickCloseFx)
				{
					Start();
				}
				else
				{
					Stop();
				}
			}
			catch (Exception ex)
			{
				Program.Log("taskbarfx apply err=" + ex.Message);
			}
		}

		private static bool EnsureDeployed()
		{
			string source = Path.Combine(AppDir, "Windhawk");
			if (!Directory.Exists(source))
			{
				Program.Log("taskbarfx missing bundled engine: " + source);
				return false;
			}
			try
			{
				Directory.CreateDirectory(RuntimeDir);
				bool dataReady = File.Exists(Path.Combine(RuntimeDir, "Data", "settings.ini"));
				CopyTree(source, RuntimeDir, dataReady);
				RepairIniBoms();
			}
			catch (Exception ex)
			{
				Program.Log("taskbarfx deploy err=" + ex.Message);
			}
			return File.Exists(EngineExe);
		}

		// 自愈旧版本写入的双重 BOM：多余的 U+FEFF 会让引擎把 [Mod] 段名解析失败，
		// 导致 mod 无法加载。剥掉开头所有 BOM 后统一写一个。
		private static void RepairIniBoms()
		{
			try
			{
				string modsDir = Path.Combine(RuntimeDir, "Data", "Engine", "Mods");
				if (!Directory.Exists(modsDir))
				{
					return;
				}
				foreach (string file in Directory.GetFiles(modsDir, "*.ini"))
				{
					byte[] bytes = File.ReadAllBytes(file);
					int skip = 0;
					while (skip + 1 < bytes.Length && bytes[skip] == 0xFF && bytes[skip + 1] == 0xFE)
					{
						skip += 2;
					}
					if (skip == 2)
					{
						continue;
					}
					if (skip > 2)
					{
						byte[] fixedBytes = new byte[bytes.Length - skip + 2];
						fixedBytes[0] = 0xFF;
						fixedBytes[1] = 0xFE;
						System.Buffer.BlockCopy(bytes, skip, fixedBytes, 2, bytes.Length - skip);
						File.WriteAllBytes(file, fixedBytes);
						Program.Log("taskbarfx repaired ini bom: " + Path.GetFileName(file));
					}
				}
			}
			catch (Exception ex)
			{
				Program.Log("taskbarfx repair bom err=" + ex.Message);
			}
		}

		private static void CopyTree(string source, string dest, bool keepData)
		{
			foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
			{
				string rel = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar);
				string target = Path.Combine(dest, rel);
				// 升级时保留用户改过的 ini 配置，但新增的 ini（如新增 mod）仍要部署。
				if (keepData && rel.StartsWith("Data" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
					rel.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) && File.Exists(target))
				{
					continue;
				}
				Directory.CreateDirectory(Path.GetDirectoryName(target));
				FileInfo srcInfo = new FileInfo(file);
				if (File.Exists(target))
				{
					FileInfo dstInfo = new FileInfo(target);
					if (dstInfo.Length == srcInfo.Length && dstInfo.LastWriteTimeUtc == srcInfo.LastWriteTimeUtc)
					{
						continue;
					}
				}
				File.Copy(file, target, true);
			}
		}

		public static void Start()
		{
			try
			{
				if (!EnsureDeployed())
				{
					return;
				}
				if (IsRunning())
				{
					return;
				}
				ProcessStartInfo psi = new ProcessStartInfo(EngineExe, "-tray-only")
				{
					WorkingDirectory = RuntimeDir,
					UseShellExecute = false,
					CreateNoWindow = true,
					WindowStyle = ProcessWindowStyle.Hidden
				};
				using Process process = Process.Start(psi);
				Program.Log("taskbarfx engine start pid=" + (process == null ? "null" : process.Id.ToString(CultureInfo.InvariantCulture)));
			}
			catch (Exception ex)
			{
				Program.Log("taskbarfx start err=" + ex.Message);
			}
		}

		public static void Stop()
		{
			try
			{
				string exe = EngineExe;
				foreach (Process process in Process.GetProcessesByName("windhawk"))
				{
					try
					{
						if (string.Equals(process.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase))
						{
							process.Kill();
							Program.Log("taskbarfx engine stopped");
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

		public static bool IsRunning()
		{
			try
			{
				string exe = EngineExe;
				foreach (Process process in Process.GetProcessesByName("windhawk"))
				{
					try
					{
						if (string.Equals(process.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase))
						{
							return true;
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
			return false;
		}

		private static void SetMod(string id, bool enabled)
		{
			try
			{
				if (!EnsureDeployed())
				{
					return;
				}
				string path = Path.Combine(RuntimeDir, "Data", "Engine", "Mods", id + ".ini");
				if (!File.Exists(path))
				{
					Program.Log("taskbarfx mod ini missing " + id);
					return;
				}
				string text = File.ReadAllText(path);
				// 自愈：剥掉可能存在的多余 BOM 字符，避免 [Mod] 段解析失败导致 mod 无法加载。
				text = text.TrimStart('\ufeff');
				text = Regex.Replace(text, @"(?m)^Disabled=\d+", "Disabled=" + (enabled ? "0" : "1"));
				int stamp = (int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
				text = Regex.Replace(text, @"(?m)^SettingsChangeTime=\d+", "SettingsChangeTime=" + stamp.ToString(CultureInfo.InvariantCulture));
				File.WriteAllText(path, text, Encoding.Unicode);
				Program.Log("taskbarfx mod " + id + " => " + (enabled ? "on" : "off"));
			}
			catch (Exception ex)
			{
				Program.Log("taskbarfx mod " + id + " err=" + ex.Message);
			}
		}
	}

}
