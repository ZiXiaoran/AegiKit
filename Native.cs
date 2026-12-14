using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AegiKit
{
	// Token: 0x02000003 RID: 3
	internal static class Native
	{
		// Token: 0x06000003 RID: 3
		[DllImport("user32.dll")]
		public static extern bool EnumChildWindows(IntPtr parent, Native.EnumProc cb, IntPtr l);

		// Token: 0x06000004 RID: 4
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int GetClassName(IntPtr h, StringBuilder s, int n);

		// Token: 0x06000005 RID: 5
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);

		// Token: 0x06000006 RID: 6
		[DllImport("user32.dll")]
		public static extern bool GetWindowRect(IntPtr h, out Native.RECT r);

		// Token: 0x06000007 RID: 7
		[DllImport("user32.dll")]
		public static extern int GetWindowLong(IntPtr h, int i);

		[DllImport("user32.dll")]
		public static extern IntPtr GetParent(IntPtr h);

		// Token: 0x06000008 RID: 8
		[DllImport("user32.dll")]
		public static extern bool ShowWindow(IntPtr h, int cmd);

		// Token: 0x06000009 RID: 9
		[DllImport("user32.dll")]
		public static extern bool IsWindowVisible(IntPtr h);

		// Token: 0x0600000A RID: 10
		[DllImport("user32.dll")]
		public static extern bool IsIconic(IntPtr h);

		// Token: 0x0600000B RID: 11
		[DllImport("user32.dll")]
		public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

		// 移动子窗口（用于把按钮左移收拢）
		[DllImport("user32.dll")]
		public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

		public const uint SWP_NOSIZE = 0x0001;
		public const uint SWP_NOMOVE = 0x0002;
		public const uint SWP_NOZORDER = 0x0004;
		public const uint SWP_NOACTIVATE = 0x0010;

		// 屏幕坐标 -> 父窗口客户区坐标（SetWindowPos 移动子窗口时用）
		[DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref POINT pt);

		public struct POINT { public int X; public int Y; }

		// Token: 0x0600000C RID: 12
		[DllImport("user32.dll")]
		public static extern bool IsWindow(IntPtr h);

		// Token: 0x0600000D RID: 13
		[DllImport("user32.dll")]
		public static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, Native.WinEventDelegate cb, uint pid, uint tid, uint flags);

		// Token: 0x0600000E RID: 14
		[DllImport("user32.dll")]
		public static extern bool UnhookWinEvent(IntPtr hook);

		// Token: 0x0600000F RID: 15
		[DllImport("user32.dll")]
		public static extern int GetMessage(out Native.MSG m, IntPtr h, uint min, uint max);

		// Token: 0x06000010 RID: 16
		[DllImport("user32.dll")]
		public static extern bool PeekMessage(out Native.MSG m, IntPtr h, uint min, uint max, uint remove);

		// Token: 0x06000011 RID: 17
		[DllImport("user32.dll")]
		public static extern bool TranslateMessage(ref Native.MSG m);

		// Token: 0x06000012 RID: 18
		[DllImport("user32.dll")]
		public static extern IntPtr DispatchMessage(ref Native.MSG m);

		// Token: 0x06000013 RID: 19
		[DllImport("user32.dll")]
		public static extern uint MsgWaitForMultipleObjectsEx(uint count, IntPtr[] handles, uint ms, uint mask, uint flags);

		// Token: 0x06000014 RID: 20
		[DllImport("kernel32.dll")]
		public static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

		// Token: 0x06000015 RID: 21
		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		public static extern IntPtr CreateEvent(IntPtr attr, bool manual, bool initial, string name);

		// Token: 0x06000016 RID: 22
		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		public static extern IntPtr OpenEvent(uint access, bool inherit, string name);

		// Token: 0x06000017 RID: 23
		[DllImport("kernel32.dll")]
		public static extern bool SetEvent(IntPtr h);

		// Token: 0x06000018 RID: 24
		[DllImport("kernel32.dll")]
		public static extern bool ResetEvent(IntPtr h);

		// Token: 0x06000019 RID: 25
		[DllImport("kernel32.dll")]
		public static extern bool CloseHandle(IntPtr h);

		// Token: 0x0600001A RID: 26
		[DllImport("user32.dll")]
		public static extern IntPtr GetForegroundWindow();

		// Token: 0x02000004 RID: 4
		// (Invoke) Token: 0x0600001C RID: 28
		public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

		// Token: 0x02000005 RID: 5
		// (Invoke) Token: 0x06000020 RID: 32
		public delegate void WinEventDelegate(IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time);

		// Token: 0x02000006 RID: 6
		public struct MSG
		{
			// Token: 0x04000003 RID: 3
			public IntPtr hwnd;

			// Token: 0x04000004 RID: 4
			public uint message;

			// Token: 0x04000005 RID: 5
			public IntPtr wParam;

			// Token: 0x04000006 RID: 6
			public IntPtr lParam;

			// Token: 0x04000007 RID: 7
			public uint time;

			// Token: 0x04000008 RID: 8
			public int x;

			// Token: 0x04000009 RID: 9
			public int y;

			// Token: 0x0400000A RID: 10
			public uint lPrivate;
		}

		// Token: 0x02000007 RID: 7
		public struct RECT
		{
			// Token: 0x0400000B RID: 11
			public int L;

			// Token: 0x0400000C RID: 12
			public int T;

			// Token: 0x0400000D RID: 13
			public int R;

			// Token: 0x0400000E RID: 14
			public int B;
		}
			[DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
}
}