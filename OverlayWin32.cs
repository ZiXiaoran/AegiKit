using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using Accessibility;

namespace AegiKit
{
	// Token: 0x02000019 RID: 25
	internal class OverlayWin32
	{
		// Token: 0x0600008A RID: 138 RVA: 0x00004108 File Offset: 0x00002308
		public void Run(IntPtr mainWnd, int pid, string assdrawPath, string iconPath)
		{
			this.main = mainWnd;
			this.pid = pid;
			this.assdraw = assdrawPath;
			this.icon = AssDrawLocator.LoadIcon(this.assdraw, iconPath);
			OverlayWin32.proc = new Ov32.WndProc(OverlayWin32.WndProc);
			Ov32.WNDCLASS wndclass = default(Ov32.WNDCLASS);
			wndclass.lpfnWndProc = OverlayWin32.proc;
			wndclass.hInstance = Ov32.GetModuleHandle(null);
			wndclass.lpszClassName = this.clsName;
			wndclass.hCursor = Ov32.LoadCursorW(IntPtr.Zero, new IntPtr(32512));
			Ov32.RegisterClassW(ref wndclass);
			this.hwnd = Ov32.CreateWindowExW(134742144U, this.clsName, "ASSDraw3", 2147483648U, 0, 0, 24, 24, IntPtr.Zero, IntPtr.Zero, wndclass.hInstance, IntPtr.Zero);
			if (!(this.hwnd == IntPtr.Zero))
			{
				try
				{
					Ov32.SetWindowLongPtr(this.hwnd, -8, this.main);
				}
				catch
				{
				}
				OverlayWin32.inst = this;
				Ov32.timeBeginPeriod(1U);
				Ov32.SetTimer(this.hwnd, new IntPtr(1), 10U, IntPtr.Zero);
				Ov32.SetTimer(this.hwnd, new IntPtr(2), 50U, IntPtr.Zero);
				Ov32.MSG msg;
				while (Ov32.GetMessageW(out msg, IntPtr.Zero, 0U, 0U))
				{
					Ov32.TranslateMessage(ref msg);
					Ov32.DispatchMessageW(ref msg);
				}
			}
		}

		// Token: 0x0600008B RID: 139 RVA: 0x0000428C File Offset: 0x0000248C
		private static IntPtr WndProc(IntPtr h, uint msg, IntPtr w, IntPtr l)
		{
			IntPtr intPtr;
			if (OverlayWin32.inst == null || h != OverlayWin32.inst.hwnd)
			{
				intPtr = Ov32.DefWindowProcW(h, msg, w, l);
			}
			else
			{
				try
				{
					if (msg <= 275U)
					{
						if (msg == 32U)
						{
							Ov32.SetCursor(Ov32.LoadCursorW(IntPtr.Zero, new IntPtr(32512)));
							return (IntPtr)1;
						}
						if (msg == 275U)
						{
							if (w == (IntPtr)1)
							{
								OverlayWin32.inst.Animate();
							}
							else if (w == (IntPtr)2)
							{
								OverlayWin32.inst.Layout();
							}
							return IntPtr.Zero;
						}
					}
					else
					{
						switch (msg)
						{
						case 512U:
							if (!OverlayWin32.inst.hover && !OverlayWin32.inst.DialogOpen())
							{
								OverlayWin32.inst.hover = true;
								Ov32.TRACKMOUSEEVENT trackmouseevent = default(Ov32.TRACKMOUSEEVENT);
								trackmouseevent.cbSize = (uint)Marshal.SizeOf(typeof(Ov32.TRACKMOUSEEVENT));
								trackmouseevent.dwFlags = 2U;
								trackmouseevent.hwndTrack = h;
								Ov32.TrackMouseEvent(ref trackmouseevent);
								OverlayWin32.inst.Render();
							}
							return IntPtr.Zero;
						case 513U:
							break;
						case 514U:
							if (!OverlayWin32.inst.DialogOpen())
							{
								AssDrawLocator.Launch(OverlayWin32.inst.assdraw);
							}
							return IntPtr.Zero;
						default:
							if (msg == 675U)
							{
								OverlayWin32.inst.hover = false;
								OverlayWin32.inst.Render();
								return IntPtr.Zero;
							}
							break;
						}
					}
				}
				catch
				{
				}
				intPtr = Ov32.DefWindowProcW(h, msg, w, l);
			}
			return intPtr;
		}

		// Token: 0x0600008C RID: 140 RVA: 0x00004470 File Offset: 0x00002670
		private bool DialogOpen()
		{
			bool flag;
			if (!Ov32.IsWindowEnabled(this.main))
			{
				flag = true;
			}
			else
			{
				OverlayWin32._dlgFound = false;
				OverlayWin32._dlgMain = this.main;
				OverlayWin32._dlgSelf = this.hwnd;
				OverlayWin32._dlgPid = this.pid;
				Ov32.EnumWindows(OverlayWin32._enumDlg, IntPtr.Zero);
				flag = OverlayWin32._dlgFound;
			}
			return flag;
		}

		// Token: 0x0600008D RID: 141 RVA: 0x000044D4 File Offset: 0x000026D4
		private IntPtr FindMainToolbar()
		{
			OverlayWin32._tbMain = this.main;
			OverlayWin32._tbBest = IntPtr.Zero;
			OverlayWin32._tbBestTop = int.MaxValue;
			Ov32.EnumChildWindows(this.main, OverlayWin32._enumTb, IntPtr.Zero);
			return OverlayWin32._tbBest;
		}

		// Token: 0x0600008E RID: 142 RVA: 0x00004520 File Offset: 0x00002720
		private int ContentRight(IntPtr tb, Rectangle tbRect)
		{
			int num;
			if (tbRect == this.cachedTbRect && this.cachedContentRight > 0)
			{
				num = this.cachedContentRight;
			}
			else
			{
				int num2 = -1;
				try
				{
					Guid guid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
					IAccessible accessible;
					if (Ov32.AccessibleObjectFromWindow(tb, 4294967292U, ref guid, out accessible) == 0 && accessible != null)
					{
						int accChildCount = accessible.accChildCount;
						for (int i = 1; i <= accChildCount; i++)
						{
							try
							{
								int num3;
								int num4;
								int num5;
								int num6;
								accessible.accLocation(out num3, out num4, out num5, out num6, i);
								if (num5 > 0 && num3 + num5 > num2)
								{
									num2 = num3 + num5;
								}
							}
							catch
							{
							}
						}
					}
				}
				catch
				{
				}
				this.cachedTbRect = tbRect;
				this.cachedContentRight = num2;
				num = num2;
			}
			return num;
		}

		// Token: 0x0600008F RID: 143 RVA: 0x00004630 File Offset: 0x00002830
		private void Layout()
		{
			try
			{
				if (!Ov32.IsWindow(this.main))
				{
					this.wantVisible = false;
				}
				else
				{
					int num;
					Ov32.GetWindowThreadProcessId(this.main, out num);
					if (this.pid > 0 && num != this.pid)
					{
						this.wantVisible = false;
					}
					else if (Ov32.IsIconic(this.main))
					{
						this.wasIconic = true;
						this.wantVisible = false;
					}
					else if (this.wasIconic)
					{
						this.wasIconic = false;
						this.lastMainChange = DateTime.Now;
						this.wantVisible = false;
					}
					else
					{
						this.iniTick++;
						if (this.iniTick % 10 == 0)
						{
							Settings.Load();
						}
						Ov32.RECT rect;
						if (!Settings.ToolbarEnabled)
						{
							this.wantVisible = false;
						}
						else if (!Ov32.GetWindowRect(this.main, out rect))
						{
							this.wantVisible = false;
						}
						else
						{
							Rectangle rectangle = Rectangle.FromLTRB(rect.L, rect.T, rect.R, rect.B);
							if (rectangle != this.lastMainRect)
							{
								this.lastMainRect = rectangle;
								this.lastMainChange = DateTime.Now;
								this.wantVisible = false;
							}
							else if ((DateTime.Now - this.lastMainChange).TotalMilliseconds < 120.0)
							{
								this.wantVisible = false;
							}
							else
							{
								if (this.toolbar == IntPtr.Zero || !Ov32.IsWindow(this.toolbar))
								{
									this.toolbar = this.FindMainToolbar();
								}
								Ov32.RECT rect2;
								if (this.toolbar == IntPtr.Zero || !Ov32.IsWindowVisible(this.toolbar))
								{
									this.wantVisible = false;
								}
								else if (!Ov32.GetWindowRect(this.toolbar, out rect2))
								{
									this.wantVisible = false;
								}
								else
								{
									int num2 = rect2.B - rect2.T;
									if (num2 <= 0)
									{
										this.wantVisible = false;
									}
									else
									{
										int num3 = num2 - 6;
										if (num3 < 16)
										{
											num3 = 16;
										}
										if (num3 > 96)
										{
											num3 = 96;
										}
										Rectangle rectangle2 = Rectangle.FromLTRB(rect2.L, rect2.T, rect2.R, rect2.B);
										int num4 = this.ContentRight(this.toolbar, rectangle2);
										if (num4 > 0 && rect2.R - num4 < num3 + 8)
										{
											this.wantVisible = false;
										}
										else
										{
											this.cx = rect2.R - num3 - 4;
											this.cy = rect2.T + (num2 - num3) / 2;
											this.cw = (this.ch = num3);
											Ov32.SetWindowPos(this.hwnd, IntPtr.Zero, this.cx, this.cy, this.cw, this.ch, 20U);
											this.wantVisible = true;
										}
									}
								}
							}
						}
					}
				}
			}
			catch
			{
				this.wantVisible = false;
			}
		}

		// Token: 0x06000090 RID: 144 RVA: 0x000049B0 File Offset: 0x00002BB0
		private void Animate()
		{
			int num = (this.wantVisible ? 255 : 0);
			if (num != this.targetAlpha)
			{
				this.fadeFrom = this.alpha;
				this.fadeStart = DateTime.Now;
				this.targetAlpha = num;
			}
			if (this.alpha != this.targetAlpha)
			{
				double num2 = (DateTime.Now - this.fadeStart).TotalMilliseconds / 100.0;
				if (num2 >= 1.0)
				{
					this.alpha = this.targetAlpha;
				}
				else
				{
					this.alpha = this.fadeFrom + (int)Math.Round((double)(this.targetAlpha - this.fadeFrom) * num2);
				}
				if (this.alpha < 0)
				{
					this.alpha = 0;
				}
				if (this.alpha > 255)
				{
					this.alpha = 255;
				}
				if (this.alpha == 0)
				{
					if (this.shown)
					{
						Ov32.ShowWindow(this.hwnd, 0);
						this.shown = false;
					}
				}
				else
				{
					if (!this.shown)
					{
						Ov32.ShowWindow(this.hwnd, 4);
						this.shown = true;
					}
					Ov32.SetWindowPos(this.hwnd, IntPtr.Zero, this.cx, this.cy, this.cw, this.ch, 20U);
					this.Render();
				}
			}
		}

		// Token: 0x06000091 RID: 145 RVA: 0x00004B3C File Offset: 0x00002D3C
		private void Render()
		{
			if (this.alpha > 0)
			{
				int num = ((this.cw > 0) ? this.cw : 24);
				if (this.frame == null || this.frame.Width != num || this.frame.Height != num)
				{
					if (this.frame != null)
					{
						this.frame.Dispose();
					}
					this.frame = new Bitmap(num, num, PixelFormat.Format32bppArgb);
				}
				using (Graphics graphics = Graphics.FromImage(this.frame))
				{
					graphics.Clear(Color.Transparent);
					graphics.SmoothingMode = SmoothingMode.AntiAlias;
					graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
					graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
					if (this.hover)
					{
						using (GraphicsPath graphicsPath = OverlayWin32.Rounded(new Rectangle(0, 0, num - 1, num - 1), 4))
						{
							using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(70, 120, 175, 235)))
							{
								using (Pen pen = new Pen(Color.FromArgb(110, 90, 150, 220)))
								{
									graphics.FillPath(solidBrush, graphicsPath);
									graphics.DrawPath(pen, graphicsPath);
								}
							}
						}
					}
					if (this.icon != null)
					{
						int num2 = Math.Max(1, num / 12);
						graphics.DrawImage(this.icon, new Rectangle(num2, num2, num - num2 * 2, num - num2 * 2));
					}
					else
					{
						using (Font font = new Font("Segoe UI", (float)num * 0.5f, FontStyle.Bold))
						{
							using (SolidBrush solidBrush = new SolidBrush(Color.FromArgb(200, 102, 51, 51)))
							{
								using (StringFormat stringFormat = new StringFormat())
								{
									stringFormat.Alignment = StringAlignment.Center;
									stringFormat.LineAlignment = StringAlignment.Center;
									graphics.DrawString("A", font, solidBrush, new Rectangle(0, 0, num, num), stringFormat);
								}
							}
						}
					}
				}
				this.Push(this.frame, this.alpha);
			}
		}

		// Token: 0x06000092 RID: 146 RVA: 0x00004E78 File Offset: 0x00003078
		private static GraphicsPath Rounded(Rectangle r, int radius)
		{
			GraphicsPath graphicsPath = new GraphicsPath();
			int num = radius * 2;
			graphicsPath.AddArc(r.X, r.Y, num, num, 180f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Y, num, num, 270f, 90f);
			graphicsPath.AddArc(r.Right - num, r.Bottom - num, num, num, 0f, 90f);
			graphicsPath.AddArc(r.X, r.Bottom - num, num, num, 90f, 90f);
			graphicsPath.CloseFigure();
			return graphicsPath;
		}

		// Token: 0x06000093 RID: 147 RVA: 0x00004F28 File Offset: 0x00003128
		private void Push(Bitmap bmp, int opacity)
		{
			IntPtr dc = Ov32.GetDC(IntPtr.Zero);
			IntPtr intPtr = Ov32.CreateCompatibleDC(dc);
			IntPtr intPtr2 = IntPtr.Zero;
			IntPtr intPtr3 = IntPtr.Zero;
			try
			{
				intPtr2 = bmp.GetHbitmap(Color.FromArgb(0));
				intPtr3 = Ov32.SelectObject(intPtr, intPtr2);
				Ov32.SIZE size = new Ov32.SIZE(bmp.Width, bmp.Height);
				Ov32.POINT point = new Ov32.POINT(0, 0);
				Ov32.POINT point2 = new Ov32.POINT(this.cx, this.cy);
				Ov32.BLENDFUNCTION blendfunction = default(Ov32.BLENDFUNCTION);
				blendfunction.BlendOp = 0;
				blendfunction.BlendFlags = 0;
				blendfunction.SourceConstantAlpha = (byte)Math.Max(0, Math.Min(255, opacity));
				blendfunction.AlphaFormat = 1;
				Ov32.UpdateLayeredWindow(this.hwnd, dc, ref point2, ref size, intPtr, ref point, 0, ref blendfunction, 2);
			}
			finally
			{
				if (intPtr3 != IntPtr.Zero)
				{
					Ov32.SelectObject(intPtr, intPtr3);
				}
				if (intPtr2 != IntPtr.Zero)
				{
					Ov32.DeleteObject(intPtr2);
				}
				if (intPtr != IntPtr.Zero)
				{
					Ov32.DeleteDC(intPtr);
				}
				if (dc != IntPtr.Zero)
				{
					Ov32.ReleaseDC(IntPtr.Zero, dc);
				}
			}
		}

		// Token: 0x04000059 RID: 89
		private IntPtr hwnd;

		// Token: 0x0400005A RID: 90
		private IntPtr main;

		// Token: 0x0400005B RID: 91
		private int pid;

		// Token: 0x0400005C RID: 92
		private string assdraw;

		// Token: 0x0400005D RID: 93
		private Bitmap icon;

		// Token: 0x0400005E RID: 94
		private Bitmap frame;

		// Token: 0x0400005F RID: 95
		private bool hover;

		// Token: 0x04000060 RID: 96
		private bool wantVisible;

		// Token: 0x04000061 RID: 97
		private bool shown;

		// Token: 0x04000062 RID: 98
		private int alpha;

		// Token: 0x04000063 RID: 99
		private int targetAlpha;

		// Token: 0x04000064 RID: 100
		private IntPtr toolbar;

		// Token: 0x04000065 RID: 101
		private int cx;

		// Token: 0x04000066 RID: 102
		private int cy;

		// Token: 0x04000067 RID: 103
		private int cw;

		// Token: 0x04000068 RID: 104
		private int ch;

		// Token: 0x04000069 RID: 105
		private string clsName = "AegiKitOverlay32";

		// Token: 0x0400006A RID: 106
		private static OverlayWin32 inst;

		// Token: 0x0400006B RID: 107
		private static Ov32.WndProc proc;

		// Token: 0x0400006C RID: 108
		private static bool _dlgFound;

		// Token: 0x0400006D RID: 109
		private static IntPtr _dlgMain;

		// Token: 0x0400006E RID: 110
		private static IntPtr _dlgSelf;

		// Token: 0x0400006F RID: 111
		private static Ov32.EnumProc _enumDlg = delegate(IntPtr h, IntPtr l)
		{
			bool flag;
			if (h == OverlayWin32._dlgMain || h == OverlayWin32._dlgSelf)
			{
				flag = true;
			}
			else if (!Ov32.IsWindowVisible(h))
			{
				flag = true;
			}
			else
			{
				int num;
				Ov32.GetWindowThreadProcessId(h, out num);
				if (num != OverlayWin32._dlgPid)
				{
					flag = true;
				}
				else
				{
					OverlayWin32._dlgFound = true;
					flag = false;
				}
			}
			return flag;
		};

		// Token: 0x04000070 RID: 112
		private static int _dlgPid;

		// Token: 0x04000071 RID: 113
		private static IntPtr _tbMain;

		// Token: 0x04000072 RID: 114
		private static IntPtr _tbBest;

		// Token: 0x04000073 RID: 115
		private static int _tbBestTop;

		// Token: 0x04000074 RID: 116
		private static Ov32.EnumProc _enumTb = delegate(IntPtr h, IntPtr l)
		{
			StringBuilder stringBuilder = new StringBuilder(64);
			Ov32.GetClassName(h, stringBuilder, 64);
			bool flag2;
			Ov32.RECT rect;
			if (stringBuilder.ToString().IndexOf("ToolbarWindow32", StringComparison.OrdinalIgnoreCase) < 0)
			{
				flag2 = true;
			}
			else if (!Ov32.GetWindowRect(h, out rect))
			{
				flag2 = true;
			}
			else
			{
				if (rect.B > rect.T && rect.T < OverlayWin32._tbBestTop)
				{
					OverlayWin32._tbBestTop = rect.T;
					OverlayWin32._tbBest = h;
				}
				flag2 = true;
			}
			return flag2;
		};

		// Token: 0x04000075 RID: 117
		private int iniTick;

		// Token: 0x04000076 RID: 118
		private bool wasIconic;

		// Token: 0x04000077 RID: 119
		private Rectangle lastMainRect = Rectangle.Empty;

		// Token: 0x04000078 RID: 120
		private DateTime lastMainChange = DateTime.MinValue;

		// Token: 0x04000079 RID: 121
		private Rectangle cachedTbRect;

		// Token: 0x0400007A RID: 122
		private int cachedContentRight = -1;

		// Token: 0x0400007B RID: 123
		private DateTime fadeStart = DateTime.Now;

		// Token: 0x0400007C RID: 124
		private int fadeFrom = 0;
	}
}
