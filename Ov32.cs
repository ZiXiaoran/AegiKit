using System;
using System.Runtime.InteropServices;
using System.Text;
using Accessibility;

namespace AegiKit
{
	// Token: 0x0200000C RID: 12
	internal static class Ov32
	{
		// Token: 0x06000042 RID: 66
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern ushort RegisterClassW(ref Ov32.WNDCLASS wc);

		// Token: 0x06000043 RID: 67
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern IntPtr CreateWindowExW(uint ex, string cls, string title, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);

		// Token: 0x06000044 RID: 68
		[DllImport("user32.dll")]
		public static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);

		// Token: 0x06000045 RID: 69
		[DllImport("user32.dll")]
		public static extern bool DestroyWindow(IntPtr h);

		// Token: 0x06000046 RID: 70
		[DllImport("user32.dll")]
		public static extern bool GetMessageW(out Ov32.MSG m, IntPtr h, uint min, uint max);

		// Token: 0x06000047 RID: 71
		[DllImport("user32.dll")]
		public static extern bool TranslateMessage(ref Ov32.MSG m);

		// Token: 0x06000048 RID: 72
		[DllImport("user32.dll")]
		public static extern IntPtr DispatchMessageW(ref Ov32.MSG m);

		// Token: 0x06000049 RID: 73
		[DllImport("user32.dll")]
		public static extern void PostQuitMessage(int code);

		// Token: 0x0600004A RID: 74
		[DllImport("user32.dll")]
		public static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr cb);

		// Token: 0x0600004B RID: 75
		[DllImport("winmm.dll")]
		public static extern uint timeBeginPeriod(uint ms);

		// Token: 0x0600004C RID: 76
		[DllImport("winmm.dll")]
		public static extern uint timeEndPeriod(uint ms);

		// Token: 0x0600004D RID: 77
		[DllImport("user32.dll")]
		public static extern bool KillTimer(IntPtr h, IntPtr id);

		// Token: 0x0600004E RID: 78
		[DllImport("user32.dll")]
		public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

		// Token: 0x0600004F RID: 79
		[DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
		public static extern IntPtr SetWindowLongPtr(IntPtr h, int index, IntPtr value);

		// Token: 0x06000050 RID: 80
		[DllImport("oleacc.dll")]
		public static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IAccessible acc);

		// Token: 0x06000051 RID: 81
		[DllImport("user32.dll")]
		public static extern bool ShowWindow(IntPtr h, int cmd);

		// Token: 0x06000052 RID: 82
		[DllImport("user32.dll")]
		public static extern bool IsWindow(IntPtr h);

		// Token: 0x06000053 RID: 83
		[DllImport("user32.dll")]
		public static extern bool IsWindowVisible(IntPtr h);

		// Token: 0x06000054 RID: 84
		[DllImport("user32.dll")]
		public static extern bool IsIconic(IntPtr h);

		// Token: 0x06000055 RID: 85
		[DllImport("user32.dll")]
		public static extern bool IsWindowEnabled(IntPtr h);

		// Token: 0x06000056 RID: 86
		[DllImport("user32.dll")]
		public static extern bool GetWindowRect(IntPtr h, out Ov32.RECT r);

		// Token: 0x06000057 RID: 87
		[DllImport("user32.dll")]
		public static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

		// Token: 0x06000058 RID: 88
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		public static extern int GetClassName(IntPtr h, StringBuilder s, int n);

		// Token: 0x06000059 RID: 89
		[DllImport("user32.dll")]
		public static extern bool EnumWindows(Ov32.EnumProc cb, IntPtr l);

		// Token: 0x0600005A RID: 90
		[DllImport("user32.dll")]
		public static extern bool EnumChildWindows(IntPtr p, Ov32.EnumProc cb, IntPtr l);

		// Token: 0x0600005B RID: 91
		[DllImport("user32.dll")]
		public static extern bool SetProcessDpiAwarenessContext(IntPtr ctx);

		// Token: 0x0600005C RID: 92
		[DllImport("user32.dll")]
		public static extern bool TrackMouseEvent(ref Ov32.TRACKMOUSEEVENT t);

		// Token: 0x0600005D RID: 93
		[DllImport("user32.dll")]
		public static extern IntPtr SetCursor(IntPtr h);

		// Token: 0x0600005E RID: 94
		[DllImport("user32.dll")]
		public static extern IntPtr LoadCursorW(IntPtr inst, IntPtr name);

		// Token: 0x0600005F RID: 95
		[DllImport("kernel32.dll")]
		public static extern IntPtr GetModuleHandle(string m);

		// Token: 0x06000060 RID: 96
		[DllImport("user32.dll")]
		public static extern IntPtr GetDC(IntPtr h);

		// Token: 0x06000061 RID: 97
		[DllImport("user32.dll")]
		public static extern int ReleaseDC(IntPtr h, IntPtr dc);

		// Token: 0x06000062 RID: 98
		[DllImport("gdi32.dll")]
		public static extern IntPtr CreateCompatibleDC(IntPtr dc);

		// Token: 0x06000063 RID: 99
		[DllImport("gdi32.dll")]
		public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

		// Token: 0x06000064 RID: 100
		[DllImport("gdi32.dll")]
		public static extern bool DeleteObject(IntPtr obj);

		// Token: 0x06000065 RID: 101
		[DllImport("gdi32.dll")]
		public static extern bool DeleteDC(IntPtr dc);

		// Token: 0x06000066 RID: 102
		[DllImport("user32.dll")]
		public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dstDc, ref Ov32.POINT dst, ref Ov32.SIZE size, IntPtr srcDc, ref Ov32.POINT src, int key, ref Ov32.BLENDFUNCTION blend, int flags);

		// Token: 0x06000067 RID: 103
		[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
		public static extern int ExtractIconEx(string file, int index, out IntPtr large, out IntPtr small, int n);

		// Token: 0x04000026 RID: 38
		public const int WM_TIMER = 275;

		// Token: 0x04000027 RID: 39
		public const int WM_LBUTTONUP = 514;

		// Token: 0x04000028 RID: 40
		public const int WM_MOUSEMOVE = 512;

		// Token: 0x04000029 RID: 41
		public const int WM_MOUSELEAVE = 675;

		// Token: 0x0400002A RID: 42
		public const int WM_SETCURSOR = 32;

		// Token: 0x0400002B RID: 43
		public const int IDC_ARROW = 32512;

		// Token: 0x0200000D RID: 13
		// (Invoke) Token: 0x06000069 RID: 105
		public delegate IntPtr WndProc(IntPtr h, uint msg, IntPtr w, IntPtr l);

		// Token: 0x0200000E RID: 14
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		public struct WNDCLASS
		{
			// Token: 0x0400002C RID: 44
			public uint style;

			// Token: 0x0400002D RID: 45
			public Ov32.WndProc lpfnWndProc;

			// Token: 0x0400002E RID: 46
			public int cbClsExtra;

			// Token: 0x0400002F RID: 47
			public int cbWndExtra;

			// Token: 0x04000030 RID: 48
			public IntPtr hInstance;

			// Token: 0x04000031 RID: 49
			public IntPtr hIcon;

			// Token: 0x04000032 RID: 50
			public IntPtr hCursor;

			// Token: 0x04000033 RID: 51
			public IntPtr hbrBackground;

			// Token: 0x04000034 RID: 52
			public string lpszMenuName;

			// Token: 0x04000035 RID: 53
			public string lpszClassName;
		}

		// Token: 0x0200000F RID: 15
		public struct POINT
		{
			// Token: 0x0600006C RID: 108 RVA: 0x00003867 File Offset: 0x00001A67
			public POINT(int x, int y)
			{
				this.X = x;
				this.Y = y;
			}

			// Token: 0x04000036 RID: 54
			public int X;

			// Token: 0x04000037 RID: 55
			public int Y;
		}

		// Token: 0x02000010 RID: 16
		public struct SIZE
		{
			// Token: 0x0600006D RID: 109 RVA: 0x00003878 File Offset: 0x00001A78
			public SIZE(int x, int y)
			{
				this.CX = x;
				this.CY = y;
			}

			// Token: 0x04000038 RID: 56
			public int CX;

			// Token: 0x04000039 RID: 57
			public int CY;
		}

		// Token: 0x02000011 RID: 17
		public struct RECT
		{
			// Token: 0x0400003A RID: 58
			public int L;

			// Token: 0x0400003B RID: 59
			public int T;

			// Token: 0x0400003C RID: 60
			public int R;

			// Token: 0x0400003D RID: 61
			public int B;
		}

		// Token: 0x02000012 RID: 18
		[StructLayout(LayoutKind.Sequential, Pack = 1)]
		public struct BLENDFUNCTION
		{
			// Token: 0x0400003E RID: 62
			public byte BlendOp;

			// Token: 0x0400003F RID: 63
			public byte BlendFlags;

			// Token: 0x04000040 RID: 64
			public byte SourceConstantAlpha;

			// Token: 0x04000041 RID: 65
			public byte AlphaFormat;
		}

		// Token: 0x02000013 RID: 19
		public struct MSG
		{
			// Token: 0x04000042 RID: 66
			public IntPtr hwnd;

			// Token: 0x04000043 RID: 67
			public uint message;

			// Token: 0x04000044 RID: 68
			public IntPtr wParam;

			// Token: 0x04000045 RID: 69
			public IntPtr lParam;

			// Token: 0x04000046 RID: 70
			public uint time;

			// Token: 0x04000047 RID: 71
			public Ov32.POINT pt;
		}

		// Token: 0x02000014 RID: 20
		public struct TRACKMOUSEEVENT
		{
			// Token: 0x04000048 RID: 72
			public uint cbSize;

			// Token: 0x04000049 RID: 73
			public uint dwFlags;

			// Token: 0x0400004A RID: 74
			public IntPtr hwndTrack;

			// Token: 0x0400004B RID: 75
			public uint dwHoverTime;
		}

		// Token: 0x02000015 RID: 21
		// (Invoke) Token: 0x0600006F RID: 111
		public delegate bool EnumProc(IntPtr h, IntPtr l);
	}
}
