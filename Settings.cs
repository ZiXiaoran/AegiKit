using System;
using System.IO;
using System.Windows.Forms;

namespace AegiKit
{
	// Token: 0x0200000A RID: 10
	internal static class Settings
	{
		// Token: 0x0600002E RID: 46 RVA: 0x000027FC File Offset: 0x000009FC
		public static void Load()
		{
			try
			{
				if (File.Exists(Settings.IniPath))
				{
					bool? flag = null;
					bool? flag2 = null;
					foreach (string text in File.ReadAllLines(Settings.IniPath))
					{
						string text2 = text.Trim();
						if (text2.StartsWith("hide_direction=", StringComparison.OrdinalIgnoreCase))
						{
							flag = new bool?(text2.EndsWith("1"));
						}
						else if (text2.StartsWith("toolbar=", StringComparison.OrdinalIgnoreCase))
						{
							flag2 = new bool?(text2.EndsWith("1"));
						}
						else if (text2.Equals("hidden=1", StringComparison.OrdinalIgnoreCase))
						{
							flag = new bool?(true);
						}
						else if (text2.Equals("hidden=0", StringComparison.OrdinalIgnoreCase))
						{
							flag = new bool?(false);
						}
						else if (text2.StartsWith("prev_button=", StringComparison.OrdinalIgnoreCase))
						{
							Settings.PrevButtonEnabled = text2.EndsWith("1");
						}
						else if (text2.StartsWith("time_mode=", StringComparison.OrdinalIgnoreCase))
						{
							Settings.TimeMode = text2.EndsWith("frame", StringComparison.OrdinalIgnoreCase) ? "frame" : "time";
						}
						else if (text2.StartsWith("wheel_adjust=", StringComparison.OrdinalIgnoreCase))
						{
							Settings.WheelAdjust = text2.EndsWith("1");
						}
						{
						}
					}
					if (flag != null)
					{
						Settings.HideDirection = flag.Value;
					}
					if (flag2 != null)
					{
						Settings.ToolbarEnabled = flag2.Value;
					}
				}
			}
			catch
			{
			}
		}

		// Token: 0x0600002F RID: 47 RVA: 0x00002954 File Offset: 0x00000B54
		public static void Save()
		{
			try
			{
				string text = Settings.IniPath + ".tmp";
				File.WriteAllText(text, string.Concat(new string[]
				{
					"hide_direction=",
					Settings.HideDirection ? "1" : "0",
					"\r\ntoolbar=",
					Settings.ToolbarEnabled ? "1" : "0",
					"\r\nprev_button=",
					Settings.PrevButtonEnabled ? "1" : "0",
					"\r\ntime_mode=",
					Settings.TimeMode,
					"\r\nwheel_adjust=",
					Settings.WheelAdjust ? "1" : "0",
					"\r\n"
				}));
				if (File.Exists(Settings.IniPath))
				{
					File.Replace(text, Settings.IniPath, null);
				}
				else
				{
					File.Move(text, Settings.IniPath);
				}
			}
			catch
			{
			}
		}

		public static void Notify()
		{
			try
			{
				IntPtr intPtr = Native.OpenEvent(2U, false, "AegiKitReload");
				if (intPtr != IntPtr.Zero)
				{
					Native.SetEvent(intPtr);
					Native.CloseHandle(intPtr);
				}
			}
			catch
			{
			}
		}

		// Token: 0x0400001A RID: 26
		public static readonly string IniPath = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "AegiKit.ini");

		// Token: 0x0400001B RID: 27
		public static bool HideDirection = true;

		// Token: 0x0400001C RID: 28
		public static bool ToolbarEnabled = true;

		/// <summary>是否显示 Mod 1.4 的「移动到上一字幕行」按钮</summary>
		public static bool PrevButtonEnabled = true;
		public static string TimeMode = "time";

		/// <summary>滚轮微调：滚轮改帧号/图层/边距，Alt 为 10 倍步长</summary>
		public static bool WheelAdjust = true;

		/// <summary>音频条是否启用平滑滚动（滚轮/换行时轻微缓动）</summary>
	}
}
