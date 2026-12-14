using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace AegiKit
{
	internal enum EditBuild
	{
		Unknown,
		Original,
		Mod14
	}

	internal sealed class RowProbe
	{
		public List<IntPtr> Buttons = new List<IntPtr>();
		public int AnchorIndex = -1;
		public EditBuild Build = EditBuild.Unknown;
		public IntPtr PrevButton = IntPtr.Zero;
		public IntPtr[] Direction;
		public string Reason = "";
	}

	/// <summary>
	/// 外部控制版：由 AegiKit 直接显示/隐藏编辑框按钮，并在隐藏「上一行」时
	/// 把右侧两颗方向按钮左移收拢（wx 不会因为外部 ShowWindow 而重排）。
	/// </summary>
	internal static class EditBoxToolbar
	{
		public static RowProbe Probe(IntPtr main)
		{
			IntPtr editBox = AegisubUi.FindEditBox(main);
			if (editBox == IntPtr.Zero) return null;
			if (!Native.IsWindowVisible(editBox)) return null;
			Native.RECT er;
			if (!Native.GetWindowRect(editBox, out er)) return null;
			if (er.R - er.L < 120 || er.B - er.T < 60) return null;
			return AegisubUi.ProbeRow(editBox);
		}

		public static void Apply(IntPtr main, bool hideOld, bool enableNew)
		{
			RowProbe probe = Probe(main);
			if (probe == null) return;

			// 只做显隐，不移动任何按钮：官方版也能生效，且不会和 wx 布局抢位置造成抽搐
			AegisubUi.SetVisible(probe.Direction, !hideOld);
			if (probe.Build == EditBuild.Mod14)
				AegisubUi.ForceVisible(probe.PrevButton, enableNew);
		}

		public static void Restore(IntPtr main)
		{
			RowProbe probe = Probe(main);
			if (probe == null) return;
			AegisubUi.ForceVisible(probe.PrevButton, true);
			AegisubUi.SetVisible(probe.Direction, true);
			if (probe.Build != EditBuild.Mod14) return;

			Native.RECT pr, dr;
			if (!Native.GetWindowRect(probe.PrevButton, out pr)) return;
			if (!Native.GetWindowRect(probe.Direction[0], out dr)) return;
			int diff = (pr.L + (pr.R - pr.L)) - dr.L;
			if (Math.Abs(diff) <= (pr.R - pr.L) + 8) Shift(probe.Direction, diff, pr.T);
		}

		private static void Shift(IntPtr[] handles, int dx, int refScreenY)
		{
			foreach (IntPtr h in handles)
			{
				Native.RECT r;
				if (!Native.GetWindowRect(h, out r)) continue;
				IntPtr parent = Native.GetParent(h);
				if (parent == IntPtr.Zero) continue;

				Native.POINT pt;
				pt.X = r.L + dx;
				pt.Y = refScreenY;
				if (!Native.ScreenToClient(parent, ref pt)) continue;
				Native.SetWindowPos(h, IntPtr.Zero, pt.X, pt.Y, 0, 0,
					Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);

				Native.RECT r2;
				if (Native.GetWindowRect(h, out r2) && r2.T != refScreenY)
				{
					pt.Y += refScreenY - r2.T;
					Native.SetWindowPos(h, IntPtr.Zero, pt.X, pt.Y, 0, 0,
						Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
				}
			}
		}
	}
}
