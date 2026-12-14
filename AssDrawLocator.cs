using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace AegiKit
{
	// Token: 0x02000016 RID: 22
	internal static class AssDrawLocator
	{
		// Token: 0x06000072 RID: 114 RVA: 0x0000388C File Offset: 0x00001A8C
		private static bool NameStarts(string path, string prefix)
		{
			return Path.GetFileName(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
		}

		// Token: 0x06000073 RID: 115 RVA: 0x000038AC File Offset: 0x00001AAC
		public static string Resolve(string dir)
		{
			string text;
			if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
			{
				text = null;
			}
			else
			{
				try
				{
					foreach (string text2 in Directory.GetFiles(dir))
					{
						if (AssDrawLocator.NameStarts(text2, "assdraw") && text2.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
						{
							return text2;
						}
					}
				}
				catch
				{
				}
				try
				{
					foreach (string text2 in Directory.GetFiles(dir))
					{
						if (AssDrawLocator.NameStarts(text2, "assdraw") && text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
						{
							return text2;
						}
					}
				}
				catch
				{
				}
				try
				{
					foreach (string text3 in Directory.GetDirectories(dir))
					{
						foreach (string text2 in Directory.GetFiles(text3))
						{
							if (AssDrawLocator.NameStarts(text2, "assdraw") && text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
							{
								return text2;
							}
						}
					}
				}
				catch
				{
				}
				text = null;
			}
			return text;
		}

		// Token: 0x06000074 RID: 116
		[DllImport("user32.dll")]
		private static extern bool AllowSetForegroundWindow(int pid);

		// Token: 0x06000075 RID: 117
		[DllImport("user32.dll")]
		private static extern bool SetForegroundWindow(IntPtr h);

		// Token: 0x06000076 RID: 118
		[DllImport("user32.dll")]
		private static extern bool ShowWindow(IntPtr h, int cmd);

		// Token: 0x06000077 RID: 119
		[DllImport("user32.dll")]
		private static extern bool IsWindowEnabled(IntPtr h);

		// Token: 0x06000078 RID: 120 RVA: 0x00003A3C File Offset: 0x00001C3C
		private static IntPtr FindProcessDialog(int pid)
		{
			AssDrawLocator._dlgPid2 = pid;
			AssDrawLocator._dlgFound2 = IntPtr.Zero;
			try
			{
				AssDrawLocator.EnumWindows(AssDrawLocator._dlgCb, IntPtr.Zero);
			}
			catch
			{
			}
			return AssDrawLocator._dlgFound2;
		}

		// Token: 0x06000079 RID: 121
		[DllImport("user32.dll")]
		private static extern bool EnumWindows(AssDrawLocator.EnumProc cb, IntPtr l);

		// Token: 0x0600007A RID: 122
		[DllImport("user32.dll")]
		private static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);

		// Token: 0x0600007B RID: 123
		[DllImport("user32.dll", CharSet = CharSet.Unicode)]
		private static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);

		// Token: 0x0600007C RID: 124
		[DllImport("user32.dll")]
		private static extern bool IsWindowVisible(IntPtr h);

		// Token: 0x0600007D RID: 125
		[DllImport("user32.dll")]
		private static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

		// Token: 0x0600007E RID: 126
		[DllImport("user32.dll")]
		private static extern bool GetWindowRect(IntPtr h, out AssDrawLocator.RECT32 r);

		// Token: 0x0600007F RID: 127 RVA: 0x00003A90 File Offset: 0x00001C90
		private static IntPtr FindAppMainWindow(int pid)
		{
			AssDrawLocator._scanPid = (IntPtr)pid;
			AssDrawLocator._scanBest = IntPtr.Zero;
			AssDrawLocator._scanBestArea = -1L;
			try
			{
				AssDrawLocator.EnumWindows(AssDrawLocator._scanCb, IntPtr.Zero);
			}
			catch
			{
			}
			return AssDrawLocator._scanBest;
		}

		// Token: 0x06000080 RID: 128 RVA: 0x00003AF0 File Offset: 0x00001CF0
		private static int ShortcutWindowStyle(string lnkPath)
		{
			int num;
			try
			{
				if (string.IsNullOrEmpty(lnkPath) || !lnkPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
				{
					num = 1;
				}
				else
				{
					Type typeFromProgID = Type.GetTypeFromProgID("WScript.Shell");
					if (typeFromProgID == null)
					{
						num = 1;
					}
					else
					{
						object obj = Activator.CreateInstance(typeFromProgID);
						object obj2 = typeFromProgID.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, obj, new object[] { lnkPath });
						object obj3 = obj2.GetType().InvokeMember("WindowStyle", BindingFlags.GetProperty, null, obj2, null);
						num = Convert.ToInt32(obj3);
					}
				}
			}
			catch
			{
				num = 1;
			}
			return num;
		}

		// Token: 0x06000081 RID: 129 RVA: 0x00003BA8 File Offset: 0x00001DA8
		public static void Launch(string path)
		{
			if (!string.IsNullOrEmpty(path) && File.Exists(path))
			{
				try
				{
					Process.Start(new ProcessStartInfo(path)
					{
						UseShellExecute = true,
						WorkingDirectory = Path.GetDirectoryName(path)
					});
				}
				catch
				{
				}
			}
		}

		// Token: 0x06000082 RID: 130 RVA: 0x00003C0C File Offset: 0x00001E0C
		public static Bitmap LoadIcon(string exePath, string pngPath)
		{
			try
			{
				Assembly executingAssembly = Assembly.GetExecutingAssembly();
				using (Stream manifestResourceStream = executingAssembly.GetManifestResourceStream("assdraw-icon.png"))
				{
					if (manifestResourceStream != null)
					{
						using (Image image = Image.FromStream(manifestResourceStream))
						{
							return new Bitmap(image);
						}
					}
				}
			}
			catch
			{
			}
			try
			{
				if (!string.IsNullOrEmpty(pngPath) && File.Exists(pngPath))
				{
					using (FileStream fileStream = new FileStream(pngPath, FileMode.Open, FileAccess.Read))
					{
						using (Image image = Image.FromStream(fileStream))
						{
							return new Bitmap(image);
						}
					}
				}
			}
			catch
			{
			}
			Bitmap bitmap;
			try
			{
				string text = exePath;
				if (text != null && text.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
				{
					try
					{
						string directoryName = Path.GetDirectoryName(text);
						foreach (string text2 in Directory.GetFiles(directoryName))
						{
							if (AssDrawLocator.NameStarts(text2, "assdraw") && text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
							{
								text = text2;
								break;
							}
						}
						if (text == exePath)
						{
							foreach (string text3 in Directory.GetDirectories(directoryName))
							{
								foreach (string text2 in Directory.GetFiles(text3))
								{
									if (AssDrawLocator.NameStarts(text2, "assdraw") && text2.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
									{
										text = text2;
										break;
									}
								}
							}
						}
					}
					catch
					{
					}
				}
				IntPtr intPtr;
				IntPtr intPtr2;
				int num = Ov32.ExtractIconEx(text, 0, out intPtr, out intPtr2, 1);
				if (num <= 0)
				{
					bitmap = null;
				}
				else
				{
					IntPtr intPtr3 = ((intPtr2 != IntPtr.Zero) ? intPtr2 : intPtr);
					if (intPtr3 == IntPtr.Zero)
					{
						bitmap = null;
					}
					else
					{
						using (Icon icon = Icon.FromHandle(intPtr3))
						{
							bitmap = icon.ToBitmap();
						}
					}
				}
			}
			catch
			{
				bitmap = null;
			}
			return bitmap;
		}

		// Token: 0x0400004C RID: 76
		private static int _dlgPid2;

		// Token: 0x0400004D RID: 77
		private static IntPtr _dlgFound2;

		// Token: 0x0400004E RID: 78
		private static AssDrawLocator.EnumProc _dlgCb = delegate(IntPtr h, IntPtr l)
		{
			int num;
			AssDrawLocator.GetWindowThreadProcessId(h, out num);
			bool flag;
			if (num != AssDrawLocator._dlgPid2)
			{
				flag = true;
			}
			else if (!AssDrawLocator.IsWindowVisible(h))
			{
				flag = true;
			}
			else
			{
				StringBuilder stringBuilder = new StringBuilder(64);
				AssDrawLocator.GetClassNameW(h, stringBuilder, 64);
				if (stringBuilder.ToString() != "#32770")
				{
					flag = true;
				}
				else
				{
					AssDrawLocator._dlgFound2 = h;
					flag = false;
				}
			}
			return flag;
		};

		// Token: 0x0400004F RID: 79
		private static IntPtr _scanPid;

		// Token: 0x04000050 RID: 80
		private static IntPtr _scanBest;

		// Token: 0x04000051 RID: 81
		private static long _scanBestArea;

		// Token: 0x04000052 RID: 82
		private static AssDrawLocator.EnumProc _scanCb = delegate(IntPtr h, IntPtr l)
		{
			int num2;
			AssDrawLocator.GetWindowThreadProcessId(h, out num2);
			bool flag2;
			if (num2 != (int)AssDrawLocator._scanPid)
			{
				flag2 = true;
			}
			else if (!AssDrawLocator.IsWindowVisible(h))
			{
				flag2 = true;
			}
			else
			{
				StringBuilder stringBuilder2 = new StringBuilder(64);
				AssDrawLocator.GetClassNameW(h, stringBuilder2, 64);
				AssDrawLocator.RECT32 rect;
				if (stringBuilder2.ToString() != "wxWindowNR")
				{
					flag2 = true;
				}
				else if (!AssDrawLocator.GetWindowRect(h, out rect))
				{
					flag2 = true;
				}
				else
				{
					long num3 = (long)(rect.R - rect.L) * (long)(rect.B - rect.T);
					if (num3 > AssDrawLocator._scanBestArea)
					{
						AssDrawLocator._scanBestArea = num3;
						AssDrawLocator._scanBest = h;
					}
					flag2 = true;
				}
			}
			return flag2;
		};

		// Token: 0x02000017 RID: 23
		// (Invoke) Token: 0x06000087 RID: 135
		private delegate bool EnumProc(IntPtr h, IntPtr l);

		// Token: 0x02000018 RID: 24
		private struct RECT32
		{
			// Token: 0x04000055 RID: 85
			public int L;

			// Token: 0x04000056 RID: 86
			public int T;

			// Token: 0x04000057 RID: 87
			public int R;

			// Token: 0x04000058 RID: 88
			public int B;
		}
	}
}
