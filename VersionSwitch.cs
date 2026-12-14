using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AegiKit
{
	/// <summary>Aegisub 主程序版本</summary>
	internal enum AegisubVersion
	{
		Unknown,
		Official,
		Mod
	}

	/// <summary>versions\manifest.json 的一条记录</summary>
	[Serializable]
	public class ManifestItem
	{
		public string kind { get; set; }
		public string name { get; set; }
		public string file { get; set; }
		public string hash { get; set; }
		/// <summary>同 kind 有多条时，标记哪一条是当前发布的最新版本</summary>
		public bool latest { get; set; }
	}

	[Serializable]
	public class ManifestRoot
	{
		public int schema { get; set; }
		public List<ManifestItem> versions { get; set; }
	}

	/// <summary>
	/// 原版 / 改版 的识别与切换。
	/// 识别完全基于 SHA256，不认文件名、不认大小，防止拿别的 Aegisub 冒充。
	/// 版本信息优先读 versions\manifest.json（发布新改版只改这个文件），
	/// 读不到就回退到内置常量。
	/// 备份以 gzip 存放（约原体积 42%）：只依赖 .NET 内置的 GZipStream（4.0 即有），
	/// 且资源管理器不能双击打开，避免用户手动解压/替换备份造成版本混乱。
	/// </summary>
	internal static class VersionSwitch
	{
		// ---- 内置兜底（manifest.json 缺失/损坏时使用）----
		public const string DefaultOfficialName = "Aegisub sgnB 3.5.6";
		public const string DefaultModName = "Aegisub sgnB 3.5.6 Mod v1.3";
		public const string DefaultOfficialHash = "3f6b66c4047d09c66403a1f23928746309426df56a8a0f4840b8bf72fbf4e3d2";
		public const string DefaultModHash = "B49D4BAE195BA7D69EAEA8D5CBDB5EE0CF01232B39DAAA8C8F2BC768A3B08FA6";
		public const string DefaultOfficialFile = "Aegisub-3.5.6-original.exe.gz";
		public const string DefaultModFile = "Aegisub-3.5.6-mod.exe.gz";

		// ---- 当前生效的版本信息（Init 之后由 manifest 决定）----
		static string officialName = DefaultOfficialName;
		static string modName = DefaultModName;
		static string officialHash = DefaultOfficialHash;
		static string modHash = DefaultModHash;
		static string officialFile = DefaultOfficialFile;
		static string modFile = DefaultModFile;
		static bool manifestLoaded;
		/// <summary>已发布过的所有 Mod 版本（用于识别"旧版 Mod"）</summary>
		static readonly List<ManifestItem> modHistory = new List<ManifestItem>();

		public static bool ManifestLoaded { get { return manifestLoaded; } }

		public static string OfficialName { get { return officialName; } }
		public static string ModName { get { return modName; } }
		public static string LatestModName { get { return modName; } }
		public static string LatestModHash { get { return modHash; } }

		/// <summary>已知的 Mod 哈希返回对应版本名，未知返回 null</summary>
		public static string ModNameForHash(string hash)
		{
			if (string.IsNullOrEmpty(hash)) return null;
			string h = hash.ToLowerInvariant();
			if (h == modHash) return modName;
			foreach (ManifestItem item in modHistory)
			{
				if (item != null && item.hash != null &&
					item.hash.ToLowerInvariant() == h && !string.IsNullOrEmpty(item.name))
					return item.name;
			}
			return null;
		}

		public static string StorageDir
		{
			get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "versions"); }
		}

		public static string ManifestPath
		{
			get { return Path.Combine(StorageDir, "manifest.json"); }
		}

		public static string OfficialFile
		{
			get { return Path.Combine(StorageDir, officialFile); }
		}

		public static string ModFile
		{
			get { return Path.Combine(StorageDir, modFile); }
		}

		/// <summary>读取 versions\manifest.json；缺失或解析失败则保留内置兜底</summary>
		public static void Init()
		{
			manifestLoaded = false;
			try
			{
				if (!File.Exists(ManifestPath)) return;

				string json = File.ReadAllText(ManifestPath, Encoding.UTF8);
				ManifestRoot root = new JavaScriptSerializer().Deserialize<ManifestRoot>(json);
				if (root == null || root.versions == null) return;

				string oName = null, oHash = null, oFile = null;
				string mName = null, mHash = null, mFile = null;

				modHistory.Clear();
				ManifestItem latestMod = null;

				foreach (ManifestItem item in root.versions)
				{
					if (item == null) continue;
					string kind = (item.kind ?? "").Trim().ToLowerInvariant();
					if (!IsSha256(item.hash)) continue;
					if (kind == "official")
					{
						oName = item.name; oHash = item.hash; oFile = item.file;
					}
					else if (kind == "mod")
					{
						modHistory.Add(item);
						if (item.latest) latestMod = item;
						else if (latestMod == null) latestMod = item; // 没有标记时退化为最后一条
						else latestMod = item;                      // 多条目时以最后出现的为准
					}
				}

				if (latestMod != null)
				{
					mName = latestMod.name; mHash = latestMod.hash; mFile = latestMod.file;
				}

				if (oHash != null) { officialHash = oHash.ToLowerInvariant(); }
				if (mHash != null) { modHash = mHash.ToLowerInvariant(); }
				if (!string.IsNullOrEmpty(oName)) officialName = oName;
				if (!string.IsNullOrEmpty(mName)) modName = mName;
				if (!string.IsNullOrEmpty(oFile)) officialFile = oFile;
				if (!string.IsNullOrEmpty(mFile)) modFile = mFile;
				manifestLoaded = true;
			}
			catch
			{
				// 任何异常都回退到内置常量
			}
		}

		static bool IsSha256(string s)
		{
			if (string.IsNullOrEmpty(s) || s.Length != 64) return false;
			foreach (char c in s)
			{
				bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
				if (!hex) return false;
			}
			return true;
		}

		public static string FileFor(AegisubVersion v)
		{
			return v == AegisubVersion.Mod ? ModFile : OfficialFile;
		}

		public static string DisplayName(AegisubVersion v)
		{
			if (v == AegisubVersion.Official) return officialName;
			if (v == AegisubVersion.Mod) return modName;
			return "未知的版本";
		}

		/// <summary>流式计算 SHA256，避免把 77MB 整个读进内存</summary>
		public static string Sha256(string path)
		{
			using (SHA256 sha = SHA256.Create())
			using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				byte[] hash = sha.ComputeHash(fs);
				return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
			}
		}

		/// <summary>按哈希判断文件属于哪个版本；无法识别时返回 Unknown</summary>
		public static AegisubVersion Detect(string path, out string hashOut)
		{
			hashOut = null;
			if (string.IsNullOrEmpty(path) || !File.Exists(path)) return AegisubVersion.Unknown;

			// 刚写完的 exe 可能正被杀软/索引服务占用，读不开时重试几次，
			// 不要把它误判成"校验不通过"。
			for (int attempt = 0; attempt < 5; attempt++)
			{
				try
				{
					string h = Sha256(path);
					hashOut = h;
					if (h == officialHash) return AegisubVersion.Official;
					if (h == modHash) return AegisubVersion.Mod;
					foreach (ManifestItem item in modHistory)
					{
						if (item != null && item.hash != null &&
							item.hash.ToLowerInvariant() == h)
							return AegisubVersion.Mod;
					}
					return AegisubVersion.Unknown;
				}
				catch (IOException)
				{
					System.Threading.Thread.Sleep(250);
				}
				catch (UnauthorizedAccessException)
				{
					System.Threading.Thread.Sleep(250);
				}
			}
			return AegisubVersion.Unknown;
		}

		public static AegisubVersion Detect(string path)
		{
			string ignored;
			return Detect(path, out ignored);
		}

		/// <summary>备份是否存在（只判断文件，不算哈希）</summary>
		public static bool HasArchive(AegisubVersion v)
		{
			return File.Exists(FileFor(v));
		}

		/// <summary>把 exe 压成 .gz（约 42% 体积）</summary>
		public static void Compress(string exePath, string gzPath)
		{
			string dir = Path.GetDirectoryName(gzPath);
			if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
				Directory.CreateDirectory(dir);

			string tmp = gzPath + ".tmp";
			using (FileStream inFs = File.OpenRead(exePath))
			using (FileStream outFs = File.Create(tmp))
			using (GZipStream gz = new GZipStream(outFs, CompressionMode.Compress, false))
				inFs.CopyTo(gz);

			if (File.Exists(gzPath)) File.Delete(gzPath);
			File.Move(tmp, gzPath);
		}

		/// <summary>解压到指定路径</summary>
		public static void Extract(string gzPath, string outPath)
		{
			using (FileStream inFs = File.OpenRead(gzPath))
			using (GZipStream gz = new GZipStream(inFs, CompressionMode.Decompress, false))
			using (FileStream outFs = File.Create(outPath))
				gz.CopyTo(outFs);
		}

		/// <summary>
		/// 预先算出「未知版本」会被移动到哪个路径（用于确认框提示，不实际移动）。
		/// </summary>
		public static string PlannedUnknownPath(string hash)
		{
			string tag = (string.IsNullOrEmpty(hash) || hash.Length < 8) ? "unknown" : hash.Substring(0, 8);
			string baseName = "Aegisub-" + tag;

			string dest = Path.Combine(StorageDir, baseName + ".exe");
			int n = 2;
			while (File.Exists(dest))
			{
				dest = Path.Combine(StorageDir, baseName + "-" + n + ".exe");
				n++;
			}
			return dest;
		}

		/// <summary>
		/// 把无法识别的 exe 移到 versions\ 下留档（不压缩，直接改名移动）。
		/// 返回移动后的完整路径。
		/// </summary>
		// ------------------------------------------------------------------
		// 旧版本备份（不压缩）：Aegisub Mod - Old（1.3）.exe
		// 只保留最近 2 个旧版本（0.2 邻近），更旧的自动删除，用户也可手动删。
		// ------------------------------------------------------------------
		public const int OldBackupKeep = 2;

		public static string OldBackupPrefix { get { return "Aegisub Mod - Old（"; } }
		public static string OldBackupSuffix { get { return "）.exe"; } }

		/// <summary>从 "Aegisub sgnB 3.5.6 Mod v1.3" 里取出 "1.3"</summary>
		public static string VersionOfName(string name)
		{
			if (string.IsNullOrEmpty(name)) return null;
			int i = name.LastIndexOf("Mod v", StringComparison.OrdinalIgnoreCase);
			if (i < 0) return null;
			string v = name.Substring(i + 5).Trim();
			return v.Length == 0 ? null : v;
		}

		/// <summary>把 "1.3" / "1.12" 解析成可比较的元组</summary>
		static int[] ParseVersion(string v)
		{
			if (string.IsNullOrEmpty(v)) return new int[] { 0 };
			string[] parts = v.Split('.');
			int[] r = new int[parts.Length];
			for (int i = 0; i < parts.Length; i++)
			{
				int n;
				if (!int.TryParse(parts[i], out n)) n = 0;
				r[i] = n;
			}
			return r;
		}

		static int CompareVersion(string a, string b)
		{
			int[] x = ParseVersion(a), y = ParseVersion(b);
			int len = Math.Max(x.Length, y.Length);
			for (int i = 0; i < len; i++)
			{
				int p = i < x.Length ? x[i] : 0;
				int q = i < y.Length ? y[i] : 0;
				if (p != q) return p.CompareTo(q);
			}
			return 0;
		}

		/// <summary>旧版本备份目录：<程序目录>\versions\old backup</summary>
		public static string OldBackupDir(string appDir)
		{
			return Path.Combine(Path.Combine(appDir, "versions"), "old backup");
		}

		public static string OldBackupPath(string dir, string version)
		{
			return Path.Combine(dir, OldBackupPrefix + version + OldBackupSuffix);
		}

		/// <summary>保留最近 OldBackupKeep 个旧版本备份，其余删除</summary>
		public static void PruneOldBackups(string dir)
		{
			try
			{
				string[] files = Directory.GetFiles(dir, OldBackupPrefix + "*" + OldBackupSuffix);
				Array.Sort(files, delegate(string a, string b)
				{
					return CompareVersion(VersionOfFile(b), VersionOfFile(a));
				});
				for (int i = OldBackupKeep; i < files.Length; i++)
				{
					try { File.Delete(files[i]); } catch { }
				}
			}
			catch { }
		}

		static string VersionOfFile(string path)
		{
			string n = Path.GetFileNameWithoutExtension(path);
			if (n.StartsWith(OldBackupPrefix)) n = n.Substring(OldBackupPrefix.Length);
			else return null;
			return n.Replace("）", "");
		}

		/// <summary>替换前把当前（已知旧版）exe 另存为不压缩备份，并裁剪旧备份</summary>
		public static string BackupOldVersion(string targetPath, string version)
		{
			if (string.IsNullOrEmpty(version)) return null;
			string dir = OldBackupDir(Path.GetDirectoryName(Path.GetFullPath(targetPath)));
			string dst = OldBackupPath(dir, version);
			try
			{
				if (!Directory.Exists(dir))
					Directory.CreateDirectory(dir);
				if (!File.Exists(dst))
					File.Copy(targetPath, dst, false);
				PruneOldBackups(dir);
			}
			catch { }
			return dst;
		}

		public static string MoveUnknown(string targetPath, string hash)
		{
			string dest = PlannedUnknownPath(hash);

			if (!Directory.Exists(StorageDir))
				Directory.CreateDirectory(StorageDir);

			File.Move(targetPath, dest);
			return dest;
		}

		/// <summary>目标程序是否正在运行（运行中无法覆盖 exe）</summary>
		public static bool IsRunning(string target)
		{
			string full = Path.GetFullPath(target);
			string name = Path.GetFileName(target);
			Process[] all;
			try
			{
				all = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name));
			}
			catch
			{
				return false;
			}
			foreach (Process p in all)
			{
				try
				{
					string path = p.MainModule.FileName;
					if (string.Equals(Path.GetFullPath(path), full, StringComparison.OrdinalIgnoreCase))
						return true;
				}
				catch
				{
					// 拿不到路径（权限/位数）时，保守认为是它
					return true;
				}
			}
			return false;
		}
	}
}
