using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace AegiKit
{
	// Token: 0x02000002 RID: 2
	internal static class CrashLog
	{
		// Token: 0x06000001 RID: 1 RVA: 0x00002050 File Offset: 0x00000250
		public static void W(string m)
		{
			try
			{
				string text = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "crash.log");
				string text2 = DateTime.Now.ToString("HH:mm:ss.fff ") + (m ?? "").Replace("\r", " ").Replace("\n", " | ");
				List<string> list = new List<string>();
				if (File.Exists(text))
				{
					foreach (string text3 in File.ReadAllLines(text))
					{
						if (text3.Length > 0 && text3 != CrashLog.Header)
						{
							list.Add(text3);
						}
					}
				}
				list.Add(text2);
				while (list.Count > 10)
				{
					list.RemoveAt(0);
				}
				List<string> list2 = new List<string>();
				list2.Add(CrashLog.Header);
				list2.AddRange(list);
				File.WriteAllLines(text, list2.ToArray());
			}
			catch
			{
			}
		}

		// Token: 0x04000001 RID: 1
		private const int Keep = 10;

		// Token: 0x04000002 RID: 2
		private static readonly string Header = "# 只保留最近 " + 10 + " 条记录（超出自动丢弃最旧的）";
	}
}
