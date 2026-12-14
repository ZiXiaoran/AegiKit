using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AegiKit
{
	internal class MainForm : Form
	{
		private CheckBox chkHide;
		private CheckBox chkToolbar;

		private CheckBox chkPrev;
		private CheckBox chkFrame;
		private CheckBox chkAdjust;
		private static IntPtr timeModeFor = IntPtr.Zero;
		private Label lblPath;
		private Button btnVersion;
		private Label lblVersionInfo;
		private Label lblVersionStatus;
		/// <summary>切换进行中，防止重入</summary>
		private bool _switching;
		/// <summary>哈希还没算完时为 false，此时切换按钮不可用</summary>
		private bool versionReady;
		private global::System.Windows.Forms.Timer timer;
		private static Mutex _instanceMutex;
		private static Mutex _singleInstance;

		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern bool SetForegroundWindow(IntPtr hWnd);
		[System.Runtime.InteropServices.DllImport("user32.dll")]
		private static extern bool BringWindowToTop(IntPtr hWnd);

		public MainForm()
		{
			Settings.Load();
			VersionSwitch.Init();
			this.Text = "AegiKit v1.4.1 — 一个Aegisub小工具 By ZiXiaoran";
			base.ShowInTaskbar = true;
			base.FormBorderStyle = FormBorderStyle.FixedSingle;
			base.MaximizeBox = false;
			base.StartPosition = FormStartPosition.CenterScreen;
			base.ClientSize = new Size(580, 364);
			base.AutoScaleMode = AutoScaleMode.Dpi;
			base.AutoScaleDimensions = new SizeF(96f, 96f);
			this.Font = new Font("Microsoft YaHei", 9f);
			try
			{
				base.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
			}
			catch
			{
			}

			this.chkHide = new CheckBox();
			this.chkHide.Location = new Point(16, 14);
			this.chkHide.AutoSize = true;
			this.chkHide.Text = "隐藏字幕编辑框中“改变文本方向”的两个按钮";
			this.chkHide.Checked = Settings.HideDirection;
			base.Controls.Add(this.chkHide);

			this.chkToolbar = new CheckBox();
			this.chkToolbar.Location = new Point(16, 48);
			this.chkToolbar.AutoSize = true;
			this.chkToolbar.Text = "启用 ASSDraw3 悬浮窗";
			this.chkToolbar.Checked = Settings.ToolbarEnabled;
			base.Controls.Add(this.chkToolbar);

			this.chkPrev = new CheckBox();
			this.chkPrev.Location = new Point(16, 116);
			this.chkPrev.AutoSize = true;
			this.chkPrev.Text = "启用“移动到上一字幕行”按钮（仅对 Mod 版生效）";
			this.chkPrev.Checked = Settings.PrevButtonEnabled;
			base.Controls.Add(this.chkPrev);

			this.chkFrame = new CheckBox();
			this.chkFrame.Location = new Point(16, 82);
			this.chkFrame.AutoSize = true;
			this.chkFrame.Text = "打开字幕时，加载视频的默认计时方式设置为“帧”";
			this.chkFrame.Checked = Settings.TimeMode == "frame";
			base.Controls.Add(this.chkFrame);

			this.chkAdjust = new CheckBox();
			this.chkAdjust.Location = new Point(16, 150);
			this.chkAdjust.AutoSize = true;
			this.chkAdjust.Text = "启用“滚轮更改时间帧/边距值”功能（仅对 Mod 版生效）";
			this.chkAdjust.Checked = Settings.WheelAdjust;
			base.Controls.Add(this.chkAdjust);


			Label hint = new Label();
			hint.SetBounds(16, 188, 540, 20);
			hint.AutoSize = false;
			hint.ForeColor = Color.Gray;
			hint.Text = "勾选后立即生效，此窗口可随时关闭";
			base.Controls.Add(hint);

			this.lblPath = new Label();
			this.lblPath.SetBounds(16, 220, 540, 40);
			this.lblPath.ForeColor = Color.DimGray;
			this.lblPath.AutoSize = false;
			this.lblPath.AutoEllipsis = true;
			string target = AegisubUi.TargetExePath();
			this.lblPath.Text = target == null
				? "程序路径：× 同目录下没有找到 Aegisub.exe"
				: ("程序路径：" + target);
			ToolTip tip = new ToolTip();
			tip.SetToolTip(this.lblPath, this.lblPath.Text);
			base.Controls.Add(this.lblPath);

			// ---- 版本切换 ----
			this.btnVersion = new Button();
			this.btnVersion.SetBounds(16, 264, 132, 30);
			this.btnVersion.Text = "切换版本";
			this.btnVersion.Click += delegate { this.OnSwitchVersion(); };
			base.Controls.Add(this.btnVersion);

			this.lblVersionInfo = new Label();
			this.lblVersionInfo.SetBounds(160, 270, 404, 20);
			this.lblVersionInfo.AutoSize = false;
			this.lblVersionInfo.Text = "在 " + VersionSwitch.OfficialName + " 原版和改版中进行更换。";
			base.Controls.Add(this.lblVersionInfo);

			this.lblVersionStatus = new Label();
			this.lblVersionStatus.SetBounds(16, 306, 540, 20);
			this.lblVersionStatus.AutoSize = false;
			this.lblVersionStatus.ForeColor = Color.DimGray;
			base.Controls.Add(this.lblVersionStatus);

			this.RefreshVersionStatus();

			this.chkHide.CheckedChanged += delegate { this.OnOptionChanged(); };
			this.chkToolbar.CheckedChanged += delegate { this.OnOptionChanged(); };
			this.chkPrev.CheckedChanged += delegate { this.OnOptionChanged(); };
			this.chkFrame.CheckedChanged += delegate { this.OnOptionChanged(); };
			this.chkAdjust.CheckedChanged += delegate { this.OnOptionChanged(); };

			this.timer = new global::System.Windows.Forms.Timer();
			this.timer.Interval = 800;
			this.timer.Tick += delegate { this.Apply(); };
			this.timer.Start();
		}

		/// <summary>
		/// 启动时后台算哈希：先把窗口显示出来，状态显示"读取中…"、按钮置灰，
		/// 算完再回填（77MB 在冷盘上要 0.3~1 秒，不挡住启动）。
		/// </summary>
		private void RefreshVersionStatus()
		{
			string target = AegisubUi.TargetExePath();
			if (target == null)
			{
				this.ApplyVersionState(AegisubVersion.Unknown, null, true);
				return;
			}

			this.lblVersionStatus.Text = "当前主程序版本：读取中…";
			this.lblVersionStatus.ForeColor = Color.DimGray;
			this.btnVersion.Enabled = false;

			System.Threading.ThreadPool.QueueUserWorkItem(delegate
			{
				string hash;
				AegisubVersion v = VersionSwitch.Detect(target, out hash);
				try
				{
					string detectedHash = hash;
					this.BeginInvoke((MethodInvoker)delegate
					{
						this.ApplyVersionState(v, target, false, detectedHash);
					});
				}
				catch
				{
					// 窗口已关闭
				}
			});
		}

		private void ApplyVersionState(AegisubVersion v, string target, bool notFound)
		{
			this.ApplyVersionState(v, target, notFound, null);
		}

		private void ApplyVersionState(AegisubVersion v, string target, bool notFound, string hash)
		{
			this.versionReady = false;
			if (notFound)
			{
				// 主程序没了：仍然允许点「切换版本」，点了会把改版补回这个目录
				this.lblVersionStatus.Text = "未找到Aegisub主程序";
				this.lblVersionStatus.ForeColor = Color.Firebrick;
				this.versionReady = true;
				this.btnVersion.Enabled = !_switching;
				return;
			}

			this.versionReady = true;
			this.btnVersion.Enabled = !_switching;
			if (v == AegisubVersion.Unknown)
			{
				this.lblVersionStatus.Text = "当前主程序版本可能不受支持";
				this.lblVersionStatus.ForeColor = Color.Firebrick;
			}
			else if (v == AegisubVersion.Mod && hash != null &&
					 hash.ToLowerInvariant() != VersionSwitch.LatestModHash)
			{
				string oldName = VersionSwitch.ModNameForHash(hash) ?? "旧的 Aegisub Mod";
				this.lblVersionStatus.Text = "点击「切换版本」以更新 Mod 版本为 " +
					(VersionSwitch.VersionOfName(VersionSwitch.LatestModName) ?? VersionSwitch.LatestModName);
				this.lblVersionStatus.ForeColor = Color.DarkOrange;
			}
			else
			{
				this.lblVersionStatus.Text = "当前主程序版本：" + VersionSwitch.DisplayName(v);
				this.lblVersionStatus.ForeColor = Color.DimGray;
			}
		}

		/// <summary>
		/// 主程序被删了：点「切换版本」时把改版补回当前目录。
		/// </summary>
		private void RestoreMissingMainProgram()
		{
			string dir = Path.GetDirectoryName(Application.ExecutablePath);
			string target = Path.Combine(dir, "Aegisub.exe");

			if (!VersionSwitch.HasArchive(AegisubVersion.Mod))
			{
				MessageBox.Show(this, "切换失败：备份文件已丢失。\r\n\r\n" + VersionSwitch.FileFor(AegisubVersion.Mod),
					"AegiKit", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			string ask = "本地目录没有Aegisub。\r\n\r\n点击“确定”会在这里生成 " +
				VersionSwitch.DisplayName(AegisubVersion.Mod) + "。";
			if (MessageBox.Show(this, ask, "AegiKit", MessageBoxButtons.OKCancel,
					MessageBoxIcon.Question) != DialogResult.OK)
				return;

			string tmp = target + ".switching";
			Cursor prev = Cursor.Current;
			Cursor.Current = Cursors.WaitCursor;
			this.UseWaitCursor = true;
			this.btnVersion.Enabled = false;
			CrashLog.W("restore start: target=" + target);
			try
			{
				if (File.Exists(tmp)) File.Delete(tmp);
				VersionSwitch.Extract(VersionSwitch.FileFor(AegisubVersion.Mod), tmp);
				if (VersionSwitch.Detect(tmp) != AegisubVersion.Mod)
				{
					File.Delete(tmp);
					throw new InvalidDataException("备份文件已丢失。");
				}
				File.Move(tmp, target);
				CrashLog.W("restore done: " + target);
			}
			catch (Exception ex)
			{
				try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
				Cursor.Current = prev;
				this.UseWaitCursor = false;
				this.btnVersion.Enabled = true;
				MessageBox.Show(this, "生成失败：" + ex.Message, "AegiKit",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			Cursor.Current = prev;
			this.UseWaitCursor = false;
			this.btnVersion.Enabled = true;

			// 主程序回来了：重算一次状态（同时刷新路径显示）
			string newTarget = AegisubUi.TargetExePath();
			this.lblPath.Text = newTarget == null ? "程序路径：× 同目录下没有找到 Aegisub.exe" : ("程序路径：" + newTarget);
			this.RefreshVersionStatus();

			MessageBox.Show(this, "已生成：" + VersionSwitch.DisplayName(AegisubVersion.Mod), "AegiKit",
				MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		/// <summary>切换原版 / 改版（覆盖式，先确认）</summary>
		private void OnSwitchVersion()
		{
			// 防重入：双击 / 确认框关闭后落点穿透，都可能让这里连跑两遍
			// （连跑两遍 = 切过去又切回来，用户会以为没生效）
			if (_switching)
				return;
			_switching = true;
			try
			{
				DoSwitchVersion();
			}
			finally
			{
				_switching = false;
				this.btnVersion.Enabled = true;
			}
		}

		private void DoSwitchVersion()
		{
			if (!versionReady)
				return;

			string target = AegisubUi.TargetExePath();
			if (target == null)
			{
				RestoreMissingMainProgram();
				return;
			}

			string curHash;
			AegisubVersion cur = VersionSwitch.Detect(target, out curHash);
			// 判定目标：官方 -> 改版；当前已是最新改版 -> 官方；
			// 旧版改版 -> 更新到最新改版（而不是切回官方）
			bool oldMod = cur == AegisubVersion.Mod && curHash != VersionSwitch.LatestModHash;
			AegisubVersion want;
			if (cur == AegisubVersion.Official) want = AegisubVersion.Mod;
			else if (cur == AegisubVersion.Mod && !oldMod) want = AegisubVersion.Official;
			else want = AegisubVersion.Mod;

			if (VersionSwitch.IsRunning(target))
			{
				MessageBox.Show(this, "Aegisub正在运行，请退出后再试。", "AegiKit",
					MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}

			if (!VersionSwitch.HasArchive(want))
			{
				MessageBox.Show(this, "切换失败：备份文件已丢失。\r\n\r\n" + VersionSwitch.FileFor(want),
					"AegiKit", MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			string ask;
			if (cur == AegisubVersion.Unknown)
			{
				string backupName = VersionSwitch.PlannedUnknownPath(curHash);
				ask = string.Format("将 未知的版本 切换到 {0}？\r\n\r\n该版本会被移动到：\r\n{1}",
					VersionSwitch.DisplayName(want), backupName);
			}
			else
			{
				// 用"实际检测到的版本名"，而不是最新版的名字
				string fromName = cur == AegisubVersion.Mod
					? (VersionSwitch.ModNameForHash(curHash) ?? VersionSwitch.DisplayName(cur))
					: VersionSwitch.DisplayName(cur);
				ask = string.Format("将 {0} 切换到 {1}？", fromName, VersionSwitch.DisplayName(want));
			}

			if (MessageBox.Show(this, ask, "AegiKit", MessageBoxButtons.OKCancel,
					MessageBoxIcon.Question) != DialogResult.OK)
				return;

			string tmp = target + ".switching";
			bool needCompress = cur != AegisubVersion.Unknown && !VersionSwitch.HasArchive(cur);

			// 空间预检：要同时容纳「临时解压文件」+（首次还要）「压缩备份」+ 余量
			try
			{
				string root = Path.GetPathRoot(Path.GetFullPath(target));
				if (!string.IsNullOrEmpty(root))
				{
					long targetSize = new FileInfo(target).Length;
					long need = targetSize + (needCompress ? targetSize / 3 : 0) + 32L * 1024 * 1024;
					long free = new DriveInfo(root).AvailableFreeSpace;
					if (free < need)
					{
						MessageBox.Show(this,
							string.Format("磁盘空间不足：需要 {0:N0} MB，可用 {1:N0} MB。", need / 1024 / 1024, free / 1024 / 1024),
							"AegiKit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
						return;
					}
				}
			}
			catch
			{
				// 拿不到空间信息就继续，靠后面的异常兜底
			}

			Cursor prev = Cursor.Current;
			Cursor.Current = Cursors.WaitCursor;
			this.UseWaitCursor = true;
			this.btnVersion.Enabled = false;
			CrashLog.W(string.Format("switch start: cur={0} want={1} target={2} archive={3} compress={4}",
				cur, want, target, VersionSwitch.FileFor(want), needCompress));
			string movedUnknown = null;
			try
			{
				// 切换前自动备份当前版本（首次从原版切改版时，原版就是在这里被保留下来的）
				if (needCompress)
				{
					VersionSwitch.Compress(target, VersionSwitch.FileFor(cur));
					CrashLog.W("switch: compress done -> " + VersionSwitch.FileFor(cur));
				}

				// 解压目标版本到临时文件，校验哈希后再原子替换，避免半个文件
				if (File.Exists(tmp)) File.Delete(tmp);
				VersionSwitch.Extract(VersionSwitch.FileFor(want), tmp);
				CrashLog.W("switch: extract done, size=" + new FileInfo(tmp).Length);
				if (VersionSwitch.Detect(tmp) != want)
				{
					File.Delete(tmp);
					throw new InvalidDataException("备份文件已丢失。");
				}
				CrashLog.W("switch: temp verified");

				// 未知版本：先挪到 versions\ 留档（不压缩），再替换
				if (cur == AegisubVersion.Unknown)
				{
					movedUnknown = VersionSwitch.MoveUnknown(target, curHash);
					CrashLog.W("switch: unknown moved -> " + movedUnknown);
				}

				// 已知的旧版 Mod：替换前留一份不压缩备份（只保留最近 2 个旧版本）
				if (cur == AegisubVersion.Mod && curHash != VersionSwitch.LatestModHash)
				{
					string oldVer = VersionSwitch.VersionOfName(VersionSwitch.ModNameForHash(curHash));
					string backup = VersionSwitch.BackupOldVersion(target, oldVer);
					CrashLog.W("switch: old version backup -> " + backup);
				}
				// File.Replace 是 NTFS 上的原子替换：要么换成功，要么原文件原样保留
				try
				{
					File.Replace(tmp, target, null);
				}
				catch (PlatformNotSupportedException)
				{
					File.Copy(tmp, target, true);
					File.Delete(tmp);
				}
				catch (IOException)
				{
					File.Copy(tmp, target, true);
					File.Delete(tmp);
				}

				// 换完再验一次，确认落盘内容正确（杀软可能刚写完还在扫，读不开时 retry）
				AegisubVersion after = VersionSwitch.Detect(target);
				if (after != want)
				{
					CrashLog.W(string.Format("switch verify failed: got={0} want={1} size={2}",
						after, want, new FileInfo(target).Length));
					throw new InvalidDataException("文件校验不通过。");
				}
				CrashLog.W("switch: replaced, detected=" + after);
			}
			catch (Exception ex)
			{
				try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }

				// 如果已经挪走了未知版本、但替换没成功，把它挪回原位，别让用户"没有主程序"
				if (movedUnknown != null && !File.Exists(target))
				{
					try
					{
						File.Move(movedUnknown, target);
						CrashLog.W("switch: rollback unknown -> " + target);
					}
					catch { }
				}

				Cursor.Current = prev;
				this.UseWaitCursor = false;
				MessageBox.Show(this, "切换失败：" + ex.Message, "AegiKit",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			Cursor.Current = prev;
			this.UseWaitCursor = false;

			this.RefreshVersionStatus();
			MessageBox.Show(this, "已切换为：" + VersionSwitch.DisplayName(want), "AegiKit",
				MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		private void OnOptionChanged()
		{
			Settings.HideDirection = this.chkHide.Checked;
			Settings.ToolbarEnabled = this.chkToolbar.Checked;
			Settings.PrevButtonEnabled = this.chkPrev.Checked;
			Settings.TimeMode = this.chkFrame.Checked ? "frame" : "time";
			Settings.WheelAdjust = this.chkAdjust.Checked;
			Settings.Save();
			Settings.Notify();
			// 立即应用一次（后台助手随后会按 ini 持续校正）
			string tk = AegisubUi.TargetExePath();
			if (tk != null)
			{
				IntPtr hMain = AegisubUi.FindMainWindow(tk, 0);
				if (hMain != IntPtr.Zero) EditBoxToolbar.Apply(hMain, Settings.HideDirection, Settings.PrevButtonEnabled);
			}
		}

		/// <summary>
		/// 默认计时方式：每个 Aegisub 实例只处理一次（启动/首次发现窗口时），
		/// 之后用户手动切换不再干预。「帧」不可用时直接放弃。
		/// </summary>
		internal static void ApplyDefaultTimeMode(IntPtr main)
		{
			if (main == IntPtr.Zero) return;
			IntPtr radTime = AegisubUi.FindRadioByPrefix(main, "时间");
			IntPtr radFrame = AegisubUi.FindRadioByPrefix(main, "帧");
			if (radTime == IntPtr.Zero || radFrame == IntPtr.Zero) return;
			if (timeModeFor == main) return;

			if (Settings.TimeMode == "frame")
			{
				if (!AegisubUi.IsButtonEnabled(radFrame)) return;   // 帧不可用：本次实例放弃
				if (!AegisubUi.IsButtonChecked(radFrame)) AegisubUi.ClickButton(radFrame);
			}
			else
			{
				if (!AegisubUi.IsButtonChecked(radTime)) AegisubUi.ClickButton(radTime);
			}
			timeModeFor = main;
		}

		private void Apply()
		{
			string target = AegisubUi.TargetExePath();
			if (target == null) return;
			IntPtr main = AegisubUi.FindMainWindow(target, 0);
			if (main == IntPtr.Zero) return;
			EditBoxToolbar.Apply(main, Settings.HideDirection, Settings.PrevButtonEnabled);
			MainForm.ApplyDefaultTimeMode(main);
			MainForm.EnsureHelper(main);
		}

		private static readonly HashSet<string> _logged = new HashSet<string>();
		private static void LogOnce(string msg)
		{
			if (_logged.Add(msg)) CrashLog.W("guard: " + msg);
		}

		/// <summary>
		/// v1.1 核心：定位 → 快照 → 隐藏 → 事务校验（任何附带变化立即整体回滚）。
		internal static void ApplyGuard(IntPtr main, bool wantHide)
		{
			if (main == IntPtr.Zero || !Native.IsWindow(main)) return;

			IntPtr editBox = AegisubUi.FindEditBox(main);
			if (editBox == IntPtr.Zero) { LogOnce("no editbox"); return; }
			if (!Native.IsWindowVisible(editBox)) { LogOnce("editbox invisible"); return; }

			Native.RECT er;
			if (!Native.GetWindowRect(editBox, out er)) { LogOnce("no editbox rect"); return; }
			int boxWidth = er.R - er.L;
			int boxHeight = er.B - er.T;
			// 编辑框被视频面板挤出去（缩放 500%+ 时会出现）——这时布局正在剧烈变化，
			// 本轮什么都不做，等它稳定下来再处理，避免把行内控件状态改乱。
			if (boxWidth < 120 || boxHeight < 60) { LogOnce("squeezed " + boxWidth + "x" + boxHeight); return; }

			string reason;
			IntPtr[] pair = AegisubUi.FindDirectionButtons(editBox, out reason);
			if (pair == null) { LogOnce("pair not found (" + reason + ")"); return; }

			List<IntPtr> row = AegisubUi.RowButtons(editBox);
			if (row.Count < 6) { LogOnce("row too small " + row.Count); return; }

			bool anyVisible = Native.IsWindowVisible(pair[0]) || Native.IsWindowVisible(pair[1]);
			if (wantHide == !anyVisible) { LogOnce("already desired (want=" + wantHide + ")"); return; }

			Dictionary<IntPtr, bool> snapshot = new Dictionary<IntPtr, bool>();
			foreach (IntPtr h in row) snapshot[h] = Native.IsWindowVisible(h);

			AegisubUi.SetVisible(pair, !wantHide);

			bool collateral = false;
			foreach (IntPtr h in row)
			{
				if (h == pair[0] || h == pair[1]) continue;
				if (Native.IsWindowVisible(h) != snapshot[h])
				{
					collateral = true;
					break;
				}
			}
			bool notReached = Native.IsWindowVisible(pair[0]) == wantHide
				|| Native.IsWindowVisible(pair[1]) == wantHide;

			if (collateral || notReached)
			{
				foreach (KeyValuePair<IntPtr, bool> kv in snapshot)
					AegisubUi.ForceVisible(kv.Key, kv.Value);
				CrashLog.W(string.Format("guard rollback: collateral={0} notReached={1}", collateral, notReached));
			}
		}

		private static void EnsureHelper(IntPtr main)
		{
			if (!Settings.HideDirection && !Settings.ToolbarEnabled) return;
			int pid = AegisubUi.PidOfWindow(main);
			if (pid == 0) return;

			string mutexName = "AegiKitHelper_" + pid;
			try
			{
				Mutex existing;
				if (Mutex.TryOpenExisting(mutexName, out existing))
				{
					existing.Dispose();
					return;
				}
			}
			catch
			{
			}
			try
			{
				Process.Start(new ProcessStartInfo(Application.ExecutablePath,
					"--sync --wait --watch --toolbar --pid " + pid)
				{
					UseShellExecute = false,
					CreateNoWindow = true
				});
			}
			catch
			{
			}
		}

		private static int RunCli(string[] args)
		{
			string command = args[0].TrimStart('-').ToLowerInvariant();
			bool wait = false;
			bool watch = false;
			bool toolbar = false;
			int pid = 0;

			for (int i = 1; i < args.Length; i++)
			{
				string a = args[i].TrimStart('-').ToLowerInvariant();
				if (a == "wait") wait = true;
				else if (a == "watch") watch = true;
				else if (a == "toolbar") toolbar = true;
				else if (a == "pid" && i + 1 < args.Length)
				{
					int.TryParse(args[i + 1], out pid);
					i++;
				}
			}

			string target = AegisubUi.TargetExePath();
			if (target == null && pid == 0) return 2;

			Settings.Load();
			if (command == "hide")
			{
				Settings.HideDirection = true;
				Settings.Save();
				Settings.Notify();
			}
			else if (command == "show")
			{
				Settings.HideDirection = false;
				Settings.Save();
				Settings.Notify();
			}
			else if (command == "toggle")
			{
				Settings.HideDirection = !Settings.HideDirection;
				Settings.Save();
				Settings.Notify();
			}
			else if (command != "sync")
			{
				return 4;
			}

			IntPtr main = AegisubUi.FindMainWindow(target, pid);

			if (main == IntPtr.Zero && wait)
			{
				for (int i = 0; i < 6000 && main == IntPtr.Zero; i++)
				{
					Thread.Sleep(100);
					if (pid > 0)
					{
						try { Process.GetProcessById(pid); }
						catch { break; }
					}
					main = AegisubUi.FindMainWindow(target, pid);
				}
			}
			if (main == IntPtr.Zero) return 12;

			bool createdNew = false;
			try
			{
				// 必须持有到进程退出，否则同 PID 会重复拉起
				MainForm._instanceMutex = new Mutex(true, "AegiKitHelper_" + pid, out createdNew);
				if (!createdNew) return 0;
			}
			catch
			{
			}

			if (toolbar)
			{
				string appDir = null;
				if (!string.IsNullOrEmpty(target))
				{
					appDir = Path.GetDirectoryName(target);
				}
				else if (pid > 0)
				{
					try { appDir = Path.GetDirectoryName(Process.GetProcessById(pid).MainModule.FileName); }
					catch { }
				}
				if (appDir == null) appDir = Path.GetDirectoryName(Application.ExecutablePath);
				OverlayController.Start(main, pid, AssDrawLocator.Resolve(appDir));
				watch = true;
			}

			EditBoxToolbar.Apply(main, Settings.HideDirection, Settings.PrevButtonEnabled);
			MainForm.ApplyDefaultTimeMode(main);

			if (!watch) return Settings.HideDirection ? 10 : 11;

			IntPtr processHandle = IntPtr.Zero;
			IntPtr reloadEvent = IntPtr.Zero;
			try
			{
				if (pid > 0) processHandle = Native.OpenProcess(0x00100000, false, pid); // SYNCHRONIZE
				reloadEvent = Native.CreateEvent(IntPtr.Zero, false, false, "AegiKitReload");

				IntPtr[] handles = processHandle != IntPtr.Zero
					? new IntPtr[] { processHandle, reloadEvent }
					: new IntPtr[] { reloadEvent };

				int ticks = 0;
				for (;;)
				{
					ticks++;
					uint result = Native.MsgWaitForMultipleObjectsEx((uint)handles.Length, handles, 100, 0x04FF, 0);
					if (processHandle != IntPtr.Zero && result == 0) break;
					if (result < handles.Length)
					{
						Native.ResetEvent(reloadEvent);
						Settings.Load();
					}
					else if (result == (uint)handles.Length)
					{
						Native.MSG msg;
						while (Native.PeekMessage(out msg, IntPtr.Zero, 0, 0, 1))
						{
							Native.TranslateMessage(ref msg);
							Native.DispatchMessage(ref msg);
						}
					}
					else if (result == 0xFFFFFFFF)
					{
						Thread.Sleep(200);
					}

					if (ticks % 2 == 0) Settings.Load();   // 让后台守护进程尽快跟随前台开关

					if (!Native.IsWindow(main))
					{
						main = AegisubUi.FindMainWindow(target, pid);
						if (main == IntPtr.Zero) break;
					}

					EditBoxToolbar.Apply(main, Settings.HideDirection, Settings.PrevButtonEnabled);
			MainForm.ApplyDefaultTimeMode(main);
					OverlayController.Sync();
				}
			}
			finally
			{
				if (processHandle != IntPtr.Zero) Native.CloseHandle(processHandle);
				if (reloadEvent != IntPtr.Zero) Native.CloseHandle(reloadEvent);
			}
			return 0;
		}

		[STAThread]
		private static int Main(string[] args)
		{
			AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
			{
				CrashLog.W("UNHANDLED: " + e.ExceptionObject + " || " + Environment.StackTrace);
			};
			Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
			{
				CrashLog.W("THREAD: " + e.Exception);
			};

			if (args.Length > 0)
			{
				// 助手模式才声明 DPI 感知：否则 GetWindowRect 拿到的是被系统虚拟化过的坐标
				// （175% 缩放下 23x25 会变成 40x43），尺寸判断会失准。
				// GUI 窗口保持“不感知”，交给系统整体缩放，避免控件被裁切。
				try { Ov32.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
				try { return MainForm.RunCli(args); }
				catch (Exception ex)
				{
					CrashLog.W("cli: " + ex);
					return 99;
				}
			}

			// 同一会话只允许一个 GUI 实例：第二次启动时把已存在的窗口提到最前
			bool createdNew;
			_singleInstance = new Mutex(true, @"Local\AegiKit_GuiSingleInstance", out createdNew);
			if (!createdNew)
			{
				ActivateExistingInstance();
				return 0;
			}

			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			try
			{
				Application.Run(new MainForm());
			}
			catch (Exception ex)
			{
				CrashLog.W("gui: " + ex);
			}
			finally
			{
				try { _singleInstance.ReleaseMutex(); } catch { }
				try { _singleInstance.Dispose(); } catch { }
			}
			return 0;
		}

		/// <summary>把已经在运行的 AegiKit 窗口提到最前（而不是再开一个）</summary>
		private static void ActivateExistingInstance()
		{
			int self = Process.GetCurrentProcess().Id;
			for (int attempt = 0; attempt < 10; attempt++)
			{
				try
				{
					foreach (Process p in Process.GetProcessesByName("AegiKit"))
					{
						if (p.Id == self) continue;
						IntPtr h = p.MainWindowHandle;
						if (h == IntPtr.Zero) continue;
						if (Native.IsIconic(h))
							Native.ShowWindow(h, 9); // SW_RESTORE
						SetForegroundWindow(h);
						BringWindowToTop(h);
						return;
					}
				}
				catch
				{
				}
				System.Threading.Thread.Sleep(200);
			}
		}
	}
}
