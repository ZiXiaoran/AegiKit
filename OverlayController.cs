using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace AegiKit
{
	// Token: 0x0200001A RID: 26
	internal static class OverlayController
	{
		// Token: 0x06000098 RID: 152 RVA: 0x0000527C File Offset: 0x0000347C
		public static void Start(IntPtr mainWindow, int pid, string assdrawPath)
		{
			if (!(mainWindow == IntPtr.Zero))
			{
				string iconPath = Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName), "assdraw-icon.png");
				try
				{
					Ov32.SetProcessDpiAwarenessContext(new IntPtr(-4));
				}
				catch
				{
				}
				Thread thread = new Thread(new ThreadStart(delegate
				{
					try
					{
						new OverlayWin32().Run(mainWindow, pid, assdrawPath, iconPath);
					}
					catch
					{
					}
				}));
				thread.IsBackground = true;
				thread.SetApartmentState(ApartmentState.STA);
				thread.Start();
			}
		}

		// Token: 0x06000099 RID: 153 RVA: 0x00005334 File Offset: 0x00003534
		public static void Sync()
		{
		}
	}
}
