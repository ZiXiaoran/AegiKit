using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace AegiKit
{
	/// <summary>
	/// Aegisub 界面探测。
	///
	/// v1.1 起，“方向按钮”的定位方式彻底换掉了：
	///   旧：枚举整个主窗口 → 按 Y/6 分行 → 取按钮最多的一行 → 找第一个 radio（靠 style 猜）
	///       → 取它左边第 2、1 颗。坐标一抖、界面一重排就会认错，且认错后可能藏到容器上，
	///       导致整排按钮消失且永不恢复。
	///   新：只在 SubsEditBox 内部找 → 用「时间(&amp;I)」的文字当锚点 → 取它在 Z-order（创建顺序）
	///       上的前两个兄弟。创建顺序不受缩放/重排/挤压影响，并且隐藏前会逐项校验。
	/// </summary>
	internal static class AegisubUi
	{
		public const string EditBoxWindowText = "SubsEditBox";

		public static string TargetExePath()
		{
			string directoryName = Path.GetDirectoryName(Application.ExecutablePath);
			string fileName = Path.GetFileName(Application.ExecutablePath);
			string result;
			try
			{
				string prefer = null;
				string loose = null;
				foreach (string path in Directory.GetFiles(directoryName, "*.exe"))
				{
					string name = Path.GetFileName(path);
					// 排除自身（本工具不是 Aegisub 主程序）
					if (string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase)) continue;
					if (name.IndexOf("aegikit", StringComparison.OrdinalIgnoreCase) >= 0) continue;
					if (string.Equals(name, "Aegisub.exe", StringComparison.OrdinalIgnoreCase))
						prefer = path;
					else if (loose == null && name.IndexOf("aegisub", StringComparison.OrdinalIgnoreCase) >= 0)
						loose = path;
				}
				string hit = prefer ?? loose;
				result = hit == null ? null : Path.GetFullPath(hit);
			}
			catch
			{
				result = null;
			}
			return result;
		}

		private static bool PathMatches(Process p, string target)
		{
			try
			{
				return string.Equals(Path.GetFullPath(p.MainModule.FileName), target, StringComparison.OrdinalIgnoreCase);
			}
			catch
			{
				return false;
			}
		}

		public static IntPtr FindMainWindow(string target, int pid)
		{
			if (pid > 0)
			{
				try
				{
					Process process = Process.GetProcessById(pid);
					if (process.MainWindowHandle != IntPtr.Zero && !Native.IsIconic(process.MainWindowHandle))
						return process.MainWindowHandle;
				}
				catch
				{
				}
				return IntPtr.Zero;
			}
			if (target == null) return IntPtr.Zero;

			string processName = Path.GetFileNameWithoutExtension(target);
			foreach (Process process in Process.GetProcessesByName(processName))
			{
				if (!PathMatches(process, target)) continue;
				if (process.MainWindowHandle != IntPtr.Zero && !Native.IsIconic(process.MainWindowHandle))
					return process.MainWindowHandle;
			}
			return IntPtr.Zero;
		}

		public static int PidOfWindow(IntPtr h)
		{
			int pid;
			Native.GetWindowThreadProcessId(h, out pid);
			return pid;
		}

		public static string ClassOf(IntPtr h)
		{
			StringBuilder sb = new StringBuilder(64);
			Native.GetClassName(h, sb, 64);
			return sb.ToString();
		}

		public static string TextOf(IntPtr h)
		{
			StringBuilder sb = new StringBuilder(256);
			Native.GetWindowTextW(h, sb, 256);
			return sb.ToString();
		}

		private static bool SizeOf(IntPtr h, out int w, out int ht)
		{
			Native.RECT r;
			w = 0;
			ht = 0;
			if (!Native.GetWindowRect(h, out r)) return false;
			w = r.R - r.L;
			ht = r.B - r.T;
			return true;
		}

		/// <summary>主窗口下的字幕编辑框（class=wxWindow, text=SubsEditBox）。</summary>
		public static IntPtr FindEditBox(IntPtr main)
		{
			if (main == IntPtr.Zero || !Native.IsWindow(main)) return IntPtr.Zero;
			IntPtr found = IntPtr.Zero;
			Native.EnumChildWindows(main, delegate(IntPtr h, IntPtr l)
			{
				if (ClassOf(h) != "wxWindow") return true;
				if (TextOf(h) != EditBoxWindowText) return true;
				found = h;
				return false;
			}, IntPtr.Zero);
			return found;
		}
		/// <summary>编辑框的直接子 Button，按 Z-order（创建顺序）排列。</summary>
		public static List<IntPtr> RowButtons(IntPtr editBox)
		{
			List<IntPtr> list = new List<IntPtr>();
			if (editBox == IntPtr.Zero || !Native.IsWindow(editBox)) return list;
			Native.EnumChildWindows(editBox, delegate(IntPtr h, IntPtr l)
			{
				if (Native.GetParent(h) != editBox) return true;
				if (ClassOf(h) != "Button") return true;
				list.Add(h);
				return true;
			}, IntPtr.Zero);
			return list;
		}

		private static bool IsAnchor(IntPtr h)
		{
			string text = TextOf(h).Replace("&", string.Empty).Trim();
			// 简体「时间」/ 繁体「時間」/ 英文「Time」，再加上通用兜底：任何以「時」开头的
			return text.StartsWith("时间", StringComparison.Ordinal)
				|| text.StartsWith("時間", StringComparison.Ordinal)
				|| text.StartsWith("時", StringComparison.Ordinal)
				|| text.StartsWith("Time", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// 两颗方向按钮的形态校验：与锚点同一行、更窄、近似方形。
		/// 全部用“相对锚点”的比例判断，避免受 DPI 虚拟化（150%/175%/200% 缩放）影响。
		/// </summary>
		private static bool LooksLikeDirectionButton(IntPtr h, IntPtr editBox, int anchorW, int anchorH, out string why)
		{
			why = "";
			if (!Native.IsWindow(h)) { why = "not window"; return false; }
			string cls = ClassOf(h);
			if (cls != "Button") { why = "class=" + cls; return false; }
			IntPtr parent = Native.GetParent(h);
			if (parent != editBox) { why = "parent=" + parent.ToString("X") + " expected=" + editBox.ToString("X"); return false; }
			int len = TextOf(h).Length;
			if (len != 0) { why = "textLen=" + len; return false; }
			int w, ht;
			if (!SizeOf(h, out w, out ht)) { why = "norect"; return false; }
			if (w < 6 || ht < 6) { why = "size " + w + "x" + ht; return false; }
			// 与 radio 同一行：高度差不超过 30%
			if (Math.Abs(ht - anchorH) > Math.Max(4, anchorH * 3 / 10)) { why = "height " + ht + " vs " + anchorH; return false; }
			// 方向按钮明显比 radio 窄，并且大致是方形的
			if (w >= anchorW) { why = "wider than anchor " + w + " vs " + anchorW; return false; }
			if (w > ht * 16 / 10 || ht > w * 16 / 10) { why = "aspect " + w + "x" + ht; return false; }
			return true;
		}

		/// <summary>
		/// 定位两颗方向按钮。找不到 / 校验不过一律返回 null（调用方必须“宁可不隐藏”）。
		/// </summary>
		public static IntPtr[] FindDirectionButtons(IntPtr editBox, out string reason)
		{
			reason = "";
			List<IntPtr> buttons = RowButtons(editBox);
			if (buttons.Count < 6) { reason = "row " + buttons.Count; return null; }

			int anchor = -1;
			for (int i = 0; i < buttons.Count; i++)
			{
				if (!IsAnchor(buttons[i])) continue;
				anchor = i;
				break;
			}
			if (anchor < 0) { reason = "no anchor"; return null; }
			// 锚点前面必须正好还有两颗按钮可当方向按钮
			if (anchor < 2) { reason = "anchor " + anchor; return null; }

			IntPtr first = buttons[anchor - 2];
			IntPtr second = buttons[anchor - 1];
			int aw, ah;
			if (!SizeOf(buttons[anchor], out aw, out ah)) { reason = "no anchor rect"; return null; }
			if (aw < 20 || ah < 10) { reason = "anchor size " + aw + "x" + ah; return null; }

			string why1, why2;
			if (!LooksLikeDirectionButton(first, editBox, aw, ah, out why1)) { reason = "first: " + why1; return null; }
			if (!LooksLikeDirectionButton(second, editBox, aw, ah, out why2)) { reason = "second: " + why2; return null; }

			reason = "ok";
			return new IntPtr[] { first, second };
		}

		/// <summary>
		/// 页面布局探针：返回整行按钮、锚点位置、构建类型，以及方向按钮 / 新按钮句柄。
		/// 原版与 Mod 1.4 的差别：Mod 1.4 在 ✓ 后面多插了一颗按钮，
		/// 因此锚点前面的“窄按钮”数量为 12（原版）或 13（Mod 1.4）。
		/// </summary>
		public static RowProbe ProbeRow(IntPtr editBox)
		{
			RowProbe probe = new RowProbe();
			probe.Buttons = RowButtons(editBox);
			if (probe.Buttons.Count < 6) { probe.Reason = "row " + probe.Buttons.Count; return probe; }

			int anchor = -1;
			for (int i = 0; i < probe.Buttons.Count; i++)
			{
				if (!IsAnchor(probe.Buttons[i])) continue;
				anchor = i;
				break;
			}
			if (anchor < 2) { probe.Reason = "anchor " + anchor; return probe; }
			probe.AnchorIndex = anchor;

			// 统计锚点之前（从第 2 颗起）的窄按钮数量
			int narrow = 0;
			int w, ht;
			for (int i = 2; i < anchor; i++)
			{
				if (!SizeOf(probe.Buttons[i], out w, out ht)) continue;
				if (w > 10 && ht > 10 && w < 90 && Math.Abs(w - ht) <= 8 && TextOf(probe.Buttons[i]).Length == 0)
					narrow++;
			}

			if (narrow >= 13 && anchor >= 4)
			{
				probe.Build = EditBuild.Mod14;
				probe.PrevButton = probe.Buttons[anchor - 3];
				probe.Direction = new IntPtr[] { probe.Buttons[anchor - 2], probe.Buttons[anchor - 1] };
				probe.Reason = "mod14";
			}
			else if (narrow == 12 && anchor >= 3)
			{
				probe.Build = EditBuild.Original;
				probe.Direction = new IntPtr[] { probe.Buttons[anchor - 2], probe.Buttons[anchor - 1] };
				probe.Reason = "original";
			}
			else
			{
				probe.Reason = "unknown narrow=" + narrow;
			}
			return probe;
		}

		/// <summary>诊断用：把编辑框里的按钮顺序和文字转储成一行。</summary>
		public static string Dump(IntPtr editBox)
		{
			StringBuilder sb = new StringBuilder();
			List<IntPtr> btns = RowButtons(editBox);
			sb.Append("n=").Append(btns.Count);
			for (int i = 0; i < btns.Count && i < 24; i++)
			{
				string t = TextOf(btns[i]);
				sb.Append(" [").Append(i).Append("]='").Append(t).Append("'");
				sb.Append('#').Append(t.Length > 0 ? ((int)t[0]).ToString("X4") : "----");
				if (IsAnchor(btns[i])) sb.Append('*');
			}
			return sb.ToString();
		}


		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

		private const uint BM_CLICK = 0x00F5;
		private const uint BM_GETCHECK = 0x00F0;

		/// <summary>找到编辑框里“时间/帧”这类单选按钮（按文字前缀匹配）。</summary>
		public static IntPtr FindRadioByPrefix(IntPtr main, string prefix)
		{
			IntPtr editBox = FindEditBox(main);
			if (editBox == IntPtr.Zero) return IntPtr.Zero;
			IntPtr found = IntPtr.Zero;
			Native.EnumChildWindows(editBox, delegate(IntPtr h, IntPtr l)
			{
				if (ClassOf(h) != "Button") return true;
				string t = TextOf(h).Replace("&", string.Empty).Trim();
				if (!t.StartsWith(prefix)) return true;
				found = h;
				return false;
			}, IntPtr.Zero);
			return found;
		}

		public static bool IsButtonEnabled(IntPtr h)
		{
			return h != IntPtr.Zero && Native.IsWindowEnabled(h);
		}

		public static bool IsButtonChecked(IntPtr h)
		{
			return h != IntPtr.Zero && SendMessage(h, BM_GETCHECK, IntPtr.Zero, IntPtr.Zero) != IntPtr.Zero;
		}

		public static void ClickButton(IntPtr h)
		{
			if (h != IntPtr.Zero) SendMessage(h, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
		}

		public static void SetVisible(IntPtr[] handles, bool visible)
		{
			if (handles == null) return;
			foreach (IntPtr h in handles)
			{
				if (h == IntPtr.Zero || !Native.IsWindow(h)) continue;
				Native.ShowWindow(h, visible ? 5 : 0);
			}
		}

		/// <summary>无条件设置可见性（回滚用）。</summary>
		public static void ForceVisible(IntPtr h, bool visible)
		{
			if (h == IntPtr.Zero || !Native.IsWindow(h)) return;
			Native.ShowWindow(h, visible ? 5 : 0);
		}
	}
}
