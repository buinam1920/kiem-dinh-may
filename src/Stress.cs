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
                for (int i = 0; i < 300000; i++)
                {
                    a = a * 1.0000001 + b * 0.3; b = b * 0.9999999 - c * 0.2; c = c * 0.7 + d * 0.1; d = d * 0.8 + Math.Sqrt(a * a + 1.0) * 0.05;
                    if (a > 1e6) a = a / 1e6 + 1;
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
            public long Errors, Work; volatile bool stop; Thread[] th;
            public void Start(string inject)
            {
                var re = new ulong[3, 8];
                for (int k = 0; k < 3; k++) for (int s = 0; s < 8; s++) re[k, s] = Kernel(k, (ulong)s + 1);
                th = new Thread[Environment.ProcessorCount];
                for (int t = 0; t < th.Length; t++)
                {
                    int id = t;
                    th[t] = new Thread(() =>
                    {
                        int i = id;
                        while (!stop)
                        {
                            int k = i % 3, s = (i / 3) % 8; ulong v = Kernel(k, (ulong)s + 1);
                            if (inject == "cpu" && id == 0 && i > 50) v ^= 1;
                            if (v != re[k, s]) Interlocked.Increment(ref Errors);
                            Interlocked.Increment(ref Work); i++;
                        }
                    }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                    th[t].Start();
                }
            }
            public void Stop() { stop = true; foreach (var t in th) t.Join(); }
        }

        // Theo dõi tốc độ theo thời gian: so đoạn đầu với đoạn cuối để biết có tụt hiệu năng khi nóng không
        public class Rate
        {
            readonly List<double> v = new List<double>(); double last; double lastT = -1;
            public void Add(double t, double total) { if (lastT >= 0 && t - lastT >= 0.9) { v.Add((total - last) / (t - lastT)); last = total; lastT = t; } else if (lastT < 0) { last = total; lastT = t; } }
            public int DropPct()
            {
                if (v.Count < 40) return 0;
                int n = Math.Min(20, v.Count / 4);
                double a = Med(v.Skip(2).Take(n)), b = Med(v.Skip(v.Count - n));
                return a <= 0 ? 0 : (int)Math.Round((1 - b / a) * 100);
            }
            static double Med(IEnumerable<double> s) { var l = s.OrderBy(q => q).ToList(); return l[l.Count / 2]; }
        }

        public static Outcome Cpu(Ctx x, int sec)
        {
            x.Set(0, "Chuẩn bị");
            var c = new CpuLoad(); var r = new Rate(); c.Start(x.Inject); var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalSeconds < sec && !x.Cancel && c.Errors == 0)
            {
                Thread.Sleep(250); r.Add(sw.Elapsed.TotalSeconds, c.Work);
                x.Set(sw.Elapsed.TotalSeconds / sec, Environment.ProcessorCount + " luồng chạy hết công suất, " + c.Errors + " lỗi");
            }
            c.Stop();
            if (c.Errors > 0) return new Outcome(Lv.Fail, "CPU tính sai " + c.Errors + " lần. CPU, RAM hoặc main không ổn định.");
            if (x.Cancel) return null;
            int drop = r.DropPct();
            var o = new Outcome(Lv.Pass, "Chạy " + Span(sec) + ", 0 lỗi tính toán" + (drop > 5 ? ", tốc độ giảm " + drop + "% khi nóng." : ", tốc độ ổn định."));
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
            long keep = Math.Max(800L << 20, (long)(ms.total / 16)); long want = (long)ms.avail - keep;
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
                double gb = blocks.Count * 64.0 / 1024; string cover = Math.Round(gb, 1) + " / " + Math.Round(ms.total / 1073741824.0) + " GB";
                long errors = 0; int pass = 0; int nt = Math.Max(1, Math.Min(Environment.ProcessorCount, 16)); var sw = Stopwatch.StartNew();
                // luôn làm trọn ít nhất một lượt ghi + đọc lại trên toàn bộ vùng nhớ
                while ((pass == 0 || sw.Elapsed.TotalSeconds < sec) && !x.Cancel && errors == 0)
                {
                    int mode = pass % 5; ulong seed = (ulong)pass * 7919UL + 13;
                    for (int phase = 0; phase < 2 && !x.Cancel; phase++)
                    {
                        int next = -1; int ph = phase; var ts = new Thread[nt];
                        for (int t = 0; t < nt; t++)
                        {
                            ts[t] = new Thread(() =>
                            {
                                int b;
                                while ((b = Interlocked.Increment(ref next)) < blocks.Count && !x.Cancel)
                                {
                                    ulong* p = (ulong*)blocks[b]; ulong off = (ulong)b * (CH / 8); long n = CH / 8, e = 0;
                                    if (ph == 0) for (long i = 0; i < n; i++) p[i] = Pat(mode, off + (ulong)i, seed);
                                    else for (long i = 0; i < n; i++) if (p[i] != Pat(mode, off + (ulong)i, seed)) e++;
                                    if (e > 0) Interlocked.Add(ref errors, e);
                                }
                            }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
                            ts[t].Start();
                        }
                        foreach (var t in ts)
                            while (!t.Join(200)) x.Set(Math.Min(0.99, sw.Elapsed.TotalSeconds / sec), "Đang " + (ph == 0 ? "ghi" : "đọc lại") + " " + cover + ", lượt " + (pass + 1) + ", " + errors + " lỗi");
                        if (x.Inject == "ram" && phase == 0) ((ulong*)blocks[1])[12345] ^= 4;
                    }
                    pass++;
                }
                if (errors > 0) return new Outcome(Lv.Fail, "RAM đọc sai " + errors + " ô nhớ. Một thanh RAM, khe cắm hoặc main bị lỗi.");
                if (x.Cancel) return null;
                if (gb < ms.total / 1073741824.0 * 0.2) return new Outcome(Lv.None, "Chỉ kiểm được " + cover + ", chưa đủ kết luận. Đóng trình duyệt và các chương trình khác rồi chạy lại.");
                return new Outcome(Lv.Pass, "Kiểm tra " + cover + " (phần còn lại Windows đang dùng), " + pass + " lượt, 0 lỗi." + (gb < ms.total / 1073741824.0 * 0.4 ? " Mới kiểm được ít: nên đóng bớt chương trình rồi chạy lại." : ""));
            }
            finally { foreach (var p in blocks) Native.VirtualFree(p, UIntPtr.Zero, 0x8000); }
        }

        // ---------------- Ổ cứng: chỉ đọc ----------------
        public static Outcome Disk(Ctx x, int sec, List<DiskInfo> disks)
        {
            var l = disks.Where(d => !d.IsUsb && d.Size > 0).ToList();
            if (l.Count == 0) return new Outcome(Lv.None, "Không thấy ổ cứng trong máy.");
            if (!Util.IsAdmin()) return new Outcome(Lv.None, "Cần mở app bằng quyền Admin để đọc thử ổ cứng.");
            const int BUF = 4 << 20; IntPtr buf = Native.VirtualAlloc(IntPtr.Zero, (UIntPtr)BUF, 0x3000, 4);
            var txt = new List<string>(); Lv worst = Lv.Pass;
            try
            {
                for (int k = 0; k < l.Count && !x.Cancel; k++)
                {
                    var d = l[k]; double each = sec / (double)l.Count; int err = 0, slow = 0; long bytes = 0; double busy = 0; var rnd = new Random(1234 + k);
                    using (var h = Native.CreateFile(@"\\.\PhysicalDrive" + d.Index, 0x80000000, 3, IntPtr.Zero, 3, 0x20000000, IntPtr.Zero))
                    {
                        if (h.IsInvalid) { txt.Add(d.Model + ": không mở được để đọc."); if (worst == Lv.Pass) worst = Lv.None; continue; }
                        var sw = Stopwatch.StartNew(); long span = (long)d.Size - 64L * BUF; int n = 0;
                        while (sw.Elapsed.TotalSeconds < each && !x.Cancel && err < 5)
                        {
                            // mỗi lượt: nhảy tới một vùng rải đều khắp ổ rồi đọc liền 64 MB
                            long pos = (long)(((n * 0.6180339887) % 1.0) * Math.Max(0, span)) / BUF * BUF; n++;
                            for (int i = 0; i < 16 && !x.Cancel; i++)
                            {
                                int got; var t = Stopwatch.StartNew();
                                bool ok = Native.SetFilePointerEx(h, pos + (long)i * BUF, IntPtr.Zero, 0) && Native.ReadFile(h, buf, BUF, out got, IntPtr.Zero) && got > 0;
                                double dt = t.Elapsed.TotalSeconds;
                                if (!ok) { err++; break; }
                                if (dt > 1.5) slow++;
                                bytes += BUF; if (i > 0) busy += dt;
                            }
                            x.Set((k + Math.Min(1, sw.Elapsed.TotalSeconds / each)) / l.Count, d.Model + ": đã đọc " + Math.Round(bytes / 1e9, 1) + " GB rải khắp ổ, " + err + " lỗi");
                        }
                        double mbs = busy > 0 ? bytes * 15.0 / 16 / busy / 1e6 : 0;
                        txt.Add(d.Model + ": đọc " + Math.Round(bytes / 1e9, 1) + " GB, khoảng " + Math.Round(mbs) + " MB/s, " + err + " lỗi" + (slow > 0 ? ", " + slow + " chỗ đọc rất chậm" : "") + ".");
                        if (err > 0) worst = Lv.Fail;
                        else if (slow > 2 && worst != Lv.Fail) worst = Lv.Warn;
                    }
                }
            }
            finally { Native.VirtualFree(buf, UIntPtr.Zero, 0x8000); }
            if (x.Cancel && worst != Lv.Fail) return null;
            return new Outcome(worst, string.Join(" ", txt.ToArray()));
        }
    }
}
