// Bài chạy tải CPU, RAM, ổ cứng. Mọi bài đều có đối chiếu kết quả, không chỉ làm nóng máy.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace KiemDinh
{
    public class Outcome { public Lv Status; public string Detail; public List<Finding> Extra = new List<Finding>(); public Outcome(Lv s, string d) { Status = s; Detail = d; } }

    public static unsafe class Stress
    {
        // ---------------- CPU ----------------
        static ulong Kernel(int kind, ulong seed)
        {
            ulong h = seed * 0x9E3779B97F4A7C15UL + 1;
            if (kind == 0)
            {
                for (int i = 0; i < 400000; i++) { h ^= h >> 27; h *= 0x94D049BB133111EBUL; h ^= h >> 31; h += (ulong)i; }
                return h;
            }
            if (kind == 1)
            {
                double a = 1.0 + (seed & 1023) / 1024.0, b = 0.5, c = 1.25, d = 2.0;
                for (int i = 0; i < 200000; i++)
                {
                    // luôn giữ số trong [1, 2) để không tràn: mỗi vòng đều là phép tính thật
                    a = a * 1.618033988 + b * 0.37; b = b * 1.324717957 + c * 0.29; c = Math.Sqrt(c * d + 0.7); d = d * 1.4142135 / a + 0.5;
                    a -= (long)a - 1; b -= (long)b - 1; c -= (long)c - 1; d -= (long)d - 1;
                }
                return h ^ (ulong)BitConverter.DoubleToInt64Bits(a + b) ^ (ulong)BitConverter.DoubleToInt64Bits(c - d);
            }
            // nhân ma trận nằm vừa cache L2: tải cả bộ nhớ đệm
            const int N = 96; var m = new double[N * N]; var r = new double[N * N];
            for (int i = 0; i < m.Length; i++) { h = h * 6364136223846793005UL + 1442695040888963407UL; m[i] = (h >> 44) / 1048576.0; }
            fixed (double* pm = m) fixed (double* pr = r)
                for (int i = 0; i < N; i++) for (int k = 0; k < N; k++)
                    { double v = pm[i * N + k]; double* src = pm + k * N; double* dst = pr + i * N; for (int j = 0; j < N; j++) dst[j] += v * src[j]; }
            for (int i = 0; i < r.Length; i++) h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(r[i])) * 1099511628211UL;
            return h;
        }

        public class CpuLoad
        {
            public long Errors, Work; int[] done = new int[0]; volatile bool stop; readonly List<Thread> th = new List<Thread>();
            public void Start(string inject)
            {
                var re = new ulong[3, 8];
                for (int k = 0; k < 3; k++) for (int s = 0; s < 8; s++) re[k, s] = Kernel(k, (ulong)s + 1);
                done = new int[Environment.ProcessorCount];
                for (int t = 0; t < Environment.ProcessorCount; t++)
                {
                    int id = t;
                    var w = new Thread(() =>
                    {
                        int i = id;
                        while (!stop)
                        {
                            int k = i % 3, s = (i / 3) % 8; ulong v = Kernel(k, (ulong)s + 1);
                            if (inject == "cpu" && id == 0 && i > 50) v ^= 1;
                            if (v != re[k, s]) Interlocked.Increment(ref Errors);
                            Interlocked.Increment(ref Work); i++; done[id]++;
                        }
                    }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                    try { w.Start(); } catch { Stop(); throw; } th.Add(w);
                }
            }
            // luồng chạy ưu tiên thấp: máy quá bận thì có nhân gần như chưa tính gì, không được coi là đạt. 72 = làm đủ 24 phép ba lần
            public bool Full { get { return done.All(n => n >= 72); } }
            public const string Busy = "Máy đang bận việc khác nên CPU chưa được kiểm đủ. Đóng bớt chương trình rồi chạy lại.";
            public void Stop() { stop = true; foreach (var t in th) t.Join(); }
        }

        // Theo dõi tốc độ theo thời gian: so đoạn đầu với đoạn cuối để biết có tụt hiệu năng khi nóng không
        public class Rate
        {
            readonly List<double> v = new List<double>(); double last; double lastT = -1;
            public void Add(double t, double total) { if (lastT >= 0 && t - lastT >= 0.9) { v.Add((total - last) / (t - lastT)); last = total; lastT = t; } else if (lastT < 0) { last = total; lastT = t; } }
            public int DropPct()
            {
                if (v.Count < 20) return -1;      // chưa đủ số liệu thì không được nói là ổn định
                int n = Math.Min(20, v.Count / 4);
                double a = Med(v.Skip(2).Take(n)), b = Med(v.Skip(v.Count - n));
                return a <= 0 ? 0 : (int)Math.Round((1 - b / a) * 100);
            }
            static double Med(IEnumerable<double> s) { var l = s.OrderBy(q => q).ToList(); return l[l.Count / 2]; }
        }

        public static string SpeedText(int drop) { return drop < 0 ? "." : drop > 5 ? ", tốc độ giảm " + drop + "% khi nóng." : ", tốc độ ổn định."; }

        // % tốc độ so với xung gốc do Windows đo; dưới 100 khi chạy tải là CPU đang bị ghìm
        public class CpuClock : IDisposable
        {
            volatile bool end; readonly Thread th; readonly List<double> v = new List<double>();
            public CpuClock()
            {
                th = new Thread(() =>
                {
                    while (!end)
                    {
                        foreach (var o in Scanner.Q("SELECT PercentProcessorPerformance FROM Win32_PerfFormattedData_Counters_ProcessorInformation WHERE Name='_Total'")) { double p = Scanner.N(o, "PercentProcessorPerformance"); if (p > 0) lock (v) v.Add(p); }
                        for (int i = 0; i < 20 && !end; i++) Thread.Sleep(100);
                    }
                }) { IsBackground = true }; th.Start();
            }
            public double Late() { lock (v) { if (v.Count < 6) return -1; return v.Skip(v.Count / 2).Average(); } }
            public void Dispose() { end = true; th.Join(5000); }
            public void AddTo(Outcome o, bool judge = true)
            {
                double p = Late(); if (p < 0) return; o.Detail += " CPU chạy ở " + Math.Round(p) + "% xung gốc.";
                if (p < 70 && judge) o.Extra.Add(new Finding(Lv.Warn, "Nhiệt độ", "CPU bị ghìm còn " + Math.Round(p) + "% xung gốc", "Quá nóng, hoặc sạc không đủ công suất. Nên vệ sinh, thay keo."));
            }
        }

        public static Outcome Cpu(Ctx x, int sec)
        {
            x.Set(0, "Chuẩn bị");
            var c = new CpuLoad(); var r = new Rate(); CpuClock clk = null;
            try
            {
            c.Start(x.Inject); var sw = Stopwatch.StartNew(); clk = new CpuClock();
            while (sw.Elapsed.TotalSeconds < sec && !x.Cancel && c.Errors == 0)
            {
                Thread.Sleep(250); r.Add(sw.Elapsed.TotalSeconds, c.Work);
                x.Set(sw.Elapsed.TotalSeconds / sec, Environment.ProcessorCount + " luồng chạy hết công suất, " + c.Errors + " lỗi");
            }
            }
            finally { c.Stop(); if (clk != null) clk.Dispose(); }
            if (c.Errors > 0) return new Outcome(Lv.Fail, "CPU tính sai " + c.Errors + " lần. CPU, RAM hoặc main không ổn định.");
            if (x.Cancel) return null;
            if (!c.Full) return new Outcome(Lv.None, CpuLoad.Busy);
            int drop = r.DropPct();
            var o = new Outcome(Lv.Pass, "Chạy " + Span(sec) + ", 0 lỗi tính toán" + SpeedText(drop)); clk.AddTo(o);
            if (drop >= 50) o.Extra.Add(new Finding(Lv.Warn, "Nhiệt độ", "CPU tụt " + drop + "% tốc độ khi nóng", "Tản nhiệt kém. Cần vệ sinh, thay keo tản nhiệt."));
            return o;
        }
        public static string Span(int sec) { return sec >= 60 ? Math.Round(sec / 60.0, 1) + " phút" : sec + " giây"; }

        // ---------------- RAM ----------------
        static ulong Pat(int mode, ulong i, ulong seed)
        {
            switch (mode)
            {
                case 0: { ulong z = (i + seed) * 0x9E3779B97F4A7C15UL; return z ^ (z >> 29); }
                case 1: { ulong z = (i + seed) * 0x9E3779B97F4A7C15UL; return ~(z ^ (z >> 29)); }
                case 2: return (i & 1) == 0 ? 0UL : ulong.MaxValue;
                case 3: return (i & 1) == 0 ? 0xAAAAAAAAAAAAAAAAUL : 0x5555555555555555UL;
                default: return 1UL << (int)((i + seed) & 63);
            }
        }
        public static Outcome Ram(Ctx x, int sec)
        {
            var ms = new Native.MEMORYSTATUSEX(); Native.GlobalMemoryStatusEx(ms);
            // máy 4 GB chừa ít hơn, nếu không thì không bao giờ kiểm được
            long keep = ms.total < 6UL << 30 ? Math.Max(400L << 20, (long)(ms.total / 8)) : Math.Max(800L << 20, (long)(ms.total / 16)); long want = (long)ms.avail - keep;
            if (x.Inject != "") want = Math.Min(want, 512L << 20);
            const int CH = 64 << 20; var blocks = new List<IntPtr>();
            try
            {
                while ((long)blocks.Count * CH + CH <= want)
                {
                    var p = Native.VirtualAlloc(IntPtr.Zero, (UIntPtr)CH, 0x3000, 4);
                    if (p == IntPtr.Zero) break; blocks.Add(p);
                }
                if (blocks.Count < 4) return new Outcome(Lv.None, "RAM trống quá ít. Đóng bớt chương trình rồi chạy lại.");
                double gb = blocks.Count * 64.0 / 1024; if (x.Inject == "" && gb < ms.total / 1073741824.0 * 0.2) return new Outcome(Lv.None, "RAM trống quá ít, chỉ kiểm được " + Math.Round(gb, 1) + " GB. Đóng trình duyệt và các chương trình khác rồi chạy lại.");
                string cover = Math.Round(gb, 1) + " / " + Math.Round(ms.total / 1073741824.0) + " GB";
                long errors = 0; int pass = 0; int nt = Math.Max(1, Math.Min(Environment.ProcessorCount, 16)); var sw = Stopwatch.StartNew();
                // luôn làm trọn ít nhất một lượt ghi + đọc lại trên toàn bộ vùng nhớ
                while ((pass == 0 || sw.Elapsed.TotalSeconds < sec) && !x.Cancel && errors == 0)
                {
                    int mode = pass % 5; ulong seed = (ulong)pass * 7919UL + 13;
                    for (int phase = 0; phase < 2 && !x.Cancel; phase++)
                    {
                        int next = -1; int ph = phase; var ts = new List<Thread>(); bool halt = false;
                        try
                        {
                            for (int t = 0; t < nt; t++)
                            {
                                var w = new Thread(() =>
                                {
                                    int b;
                                    while (!halt && (b = Interlocked.Increment(ref next)) < blocks.Count && !x.Cancel)
                                    {
                                        ulong* p = (ulong*)blocks[b]; ulong off = (ulong)b * (CH / 8); long n = CH / 8, e = 0;
                                        if (ph == 0) for (long i = 0; i < n; i++) p[i] = Pat(mode, off + (ulong)i, seed);
                                        else for (long i = 0; i < n; i++) if (p[i] != Pat(mode, off + (ulong)i, seed)) e++;
                                        if (e > 0) Interlocked.Add(ref errors, e);
                                    }
                                }, 256 << 10) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                                try { w.Start(); } catch { if (ts.Count == 0) throw; break; }      // thiếu tài nguyên: các luồng đã chạy vẫn làm hết việc
                                ts.Add(w);
                            }
                            foreach (var t in ts)
                                while (!t.Join(200)) x.Set(Math.Min(0.99, sw.Elapsed.TotalSeconds / sec), "Đang " + (ph == 0 ? "ghi" : "đọc lại") + " " + cover + ", lượt " + (pass + 1) + ", " + errors + " lỗi");
                        }
                        finally { halt = true; foreach (var t in ts) t.Join(); }      // không luồng nào được chạm vùng nhớ sau khi trả lại
                        if (x.Inject == "ram" && phase == 0) ((ulong*)blocks[1])[12345] ^= 4;
                    }
                    pass++;
                }
                if (errors > 0) return new Outcome(Lv.Fail, "RAM đọc sai " + errors + " ô nhớ. Một thanh RAM, khe cắm hoặc main bị lỗi.");
                if (x.Cancel) return null;
                var ok = new Outcome(Lv.Pass, "Kiểm tra " + cover + " (phần còn lại Windows đang dùng), " + pass + " lượt, 0 lỗi."); int pct = (int)(gb * 1073741824.0 / ms.total * 100);
                if (pct < 50 && x.Inject == "") ok.Extra.Add(new Finding(Lv.Info, "RAM", "Mới kiểm được " + pct + "% RAM, phần còn lại Windows đang dùng", "Đây không phải lỗi máy. Đóng trình duyệt và các chương trình khác rồi chạy lại để kiểm được nhiều hơn.") { Limit = true });
                return ok;
            }
            finally { foreach (var p in blocks) Native.VirtualFree(p, UIntPtr.Zero, 0x8000); }
        }

        // ---------------- Ổ cứng: chỉ đọc ----------------
        public static Outcome Disk(Ctx x, int sec, List<DiskInfo> disks)
        {
            var l = disks.Where(d => !d.External && d.Size > 0).ToList();
            if (!disks.Any(d => !d.External)) return new Outcome(Lv.None, "Không thấy ổ cứng trong máy.");
            if (!Util.IsAdmin()) return new Outcome(Lv.None, "Cần mở app bằng quyền Admin để đọc thử ổ cứng.");
            var txt = new List<string>(); Lv worst = Lv.Pass; bool skipped = false; var slow = new List<Finding>();
            foreach (var d in disks.Where(q => !q.External && q.Size == 0)) { skipped = true; txt.Add(d.Model + ": Windows không báo dung lượng, chưa đọc thử được."); }
            for (int k = 0; k < l.Count && !x.Cancel; k++)
            {
                var d = l[k]; var r = new Reader { Disk = d, Sec = sec / (double)l.Count, Seed = k }; var th = new Thread(r.Run) { IsBackground = true }; th.Start(); double since = 0; long seen = -1; bool hung = false;
                // ổ hỏng có thể treo rất lâu trong một lệnh đọc, nên đọc ở luồng riêng và không đứng chờ nó
                while (!th.Join(250))
                {
                    r.Cancel = x.Cancel; if (r.Calls != seen) { seen = r.Calls; since = 0; } else since += 0.25;
                    x.Set((k + Math.Min(1, r.Time / r.Sec)) / l.Count, d.Model + ": đã đọc " + Math.Round(r.Bytes / 1e9, 1) + " GB rải khắp ổ, " + r.Err + " lỗi" + (since > 3 ? ", ổ phản hồi chậm" : ""));
                    if (x.Cancel && since > 2) break; if (since > 30) { r.Cancel = true; hung = true; break; }
                }
                if (hung) { txt.Add(d.Model + ": treo hơn 30 giây khi đọc, ổ hỏng."); worst = Lv.Fail; continue; }
                if (x.Cancel)
                {
                    if (r.Err > 0) { txt.Add(d.Model + ": " + r.Err + " lỗi đọc trước khi bấm Dừng."); worst = Lv.Fail; }
                    else if (r.Slow > 2 || Math.Max(since, r.Max) > 10) slow.Add(new Finding(Lv.Warn, "Ổ cứng", "Ổ đọc chậm bất thường: " + d.Model, Math.Max(since, r.Max) > 10 ? "Một lệnh đọc treo hơn 10 giây trước khi bấm Dừng." : r.Slow + " chỗ đọc rất chậm trước khi bấm Dừng."));
                    break;
                }
                if (r.Err == 0 && (r.Denied || r.Bytes == 0)) { txt.Add(d.Model + ": Windows không cho đọc trực tiếp."); skipped = true; continue; }
                double mbs = r.Busy > 0 ? r.Counted / r.Busy / 1e6 : 0, min = d.Bus == 8 ? 0 : d.Bus == 17 ? 300 : d.Media == 4 ? 100 : d.Media == 3 ? 25 : 0;
                txt.Add(d.Model + ": đọc " + Math.Round(r.Bytes / 1e9, 1) + " GB, khoảng " + Math.Round(mbs) + " MB/s" + (mbs < min ? " (chậm bất thường)" : "") + ", " + r.Err + " lỗi" + (r.Slow > 0 ? ", " + r.Slow + " chỗ đọc rất chậm" : "") + (r.Max > 10 ? ", có lúc treo " + Math.Round(r.Max) + " giây" : "") + ".");
                if (r.Err > 0) worst = Lv.Fail; else if (r.Slow > 2 || r.Max > 10 || mbs < min) slow.Add(new Finding(Lv.Warn, "Ổ cứng", "Ổ đọc chậm bất thường: " + d.Model, txt.Last()));
            }
            if (x.Cancel && worst != Lv.Fail) { if (slow.Count == 0) return null; skipped = true; txt.Insert(0, "Đã dừng giữa chừng."); }
            var all = new Outcome(skipped && worst != Lv.Fail ? Lv.None : worst, string.Join(" ", txt.ToArray())); all.Extra.AddRange(slow); return all;
        }

        class Reader
        {
            public DiskInfo Disk; public double Sec, Time, Busy, Max; public int Seed, Err, Slow; public long Bytes, Counted, Calls; public bool Denied; public volatile bool Cancel;
            public void Run()
            {
                const int BUF = 4 << 20; IntPtr buf = Native.VirtualAlloc(IntPtr.Zero, (UIntPtr)BUF, 0x3000, 4); if (buf == IntPtr.Zero) return;
                try
                {
                    using (var h = Native.CreateFile(@"\\.\PhysicalDrive" + Disk.Index, 0x80000000, 3, IntPtr.Zero, 3, 0x20000000, IntPtr.Zero))
                    {
                        if (h.IsInvalid) { Denied = true; return; }
                        var sw = Stopwatch.StartNew(); long span = Math.Max(0, (long)Disk.Size - 17L * BUF); int n = Seed;
                        while (sw.Elapsed.TotalSeconds < Sec && !Cancel && Err < 5)
                        {
                            // nhảy tới một vùng rải đều khắp ổ rồi đọc liền 64 MB
                            long pos = (long)(((n * 0.6180339887) % 1.0) * span) / BUF * BUF; n++;
                            for (int i = 0; i < 16 && !Cancel; i++)
                            {
                                int got = 0; var t = Stopwatch.StartNew();
                                bool ok = Native.SetFilePointerEx(h, pos + (long)i * BUF, IntPtr.Zero, 0) && Native.ReadFile(h, buf, BUF, out got, IntPtr.Zero); int e = ok ? 0 : Marshal.GetLastWin32Error();
                                double dt = t.Elapsed.TotalSeconds; Max = Math.Max(Max, dt); Calls++; Time = sw.Elapsed.TotalSeconds;
                                if (e == 5 || e == 87 || e == 1 || e == 50) { Denied = true; return; }      // bị từ chối, không phải ổ hỏng
                                if (!ok || got == 0) { Err++; break; }
                                if (dt > 1.5) Slow++; Bytes += got; if (i > 0) { Busy += dt; Counted += got; }
                            }
                        }
                    }
                }
                finally { Native.VirtualFree(buf, UIntPtr.Zero, 0x8000); }
            }
        }
    }
}
