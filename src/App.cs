using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;

[assembly: AssemblyTitle("Kiểm Định Máy")]
[assembly: AssemblyProduct("Kiểm Định Máy")]
[assembly: AssemblyDescription("Kiểm tra laptop, PC cũ trước khi mua")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.6", FrameworkDisplayName = ".NET Framework 4.6")]

namespace KiemDinh
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] a)
        {
            try
            {
                string inject = Arg(a, "--inject="); Scanner.FakeNoWmi = inject == "nowmi";
                if (a.Contains("--selftest")) return SelfTest(a, inject);
                if (!Lock(6000)) { MessageBox.Show("App đang mở sẵn ở cửa sổ khác.", "Kiểm Định Máy"); return 0; }
                var app = new Application();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    Log(e.Exception); e.Handled = true;
                    MessageBox.Show("Có lỗi ở mục này, các mục khác vẫn dùng được.\n\n" + e.Exception.Message, "Kiểm Định Máy");
                };
                foreach (var n in Arg(a, "--same=").Split('|')) if (n != "") Util.Same.Add(n);
                app.Run(new MainWindow(Arg(a, "--page=")));
                return 0;
            }
            catch (Exception e)
            {
                Log(e); MessageBox.Show("Không mở được app trên máy này.\n\n" + e.Message, "Kiểm Định Máy"); return 1;
            }
        }
        // Chỉ cho một cửa sổ: hai bản chạy song song sẽ xóa nhật ký sập máy của nhau
        static Mutex one;
        public static bool Lock(int ms)
        {
            try { one = new Mutex(false, "KiemDinhMay"); return one.WaitOne(ms); }
            catch (AbandonedMutexException) { return true; }
            catch (UnauthorizedAccessException) { return false; }
        }
        public static void Unlock() { try { one.ReleaseMutex(); one.Dispose(); } catch { } }
        static string Arg(string[] a, string k) { var v = a.FirstOrDefault(s => s.StartsWith(k)); return v == null ? "" : v.Substring(k.Length); }
        public static void Log(Exception e) { try { File.AppendAllText(Path.Combine(Util.ReportsDir(), "loi-app.txt"), DateTime.Now + "\n" + e + "\n\n"); } catch { } }

        // KiemDinhMay.exe --selftest [--sec=10] [--inject=cpu|ram|vram|gpu|nowmi] --out=ket-qua.txt
        static int SelfTest(string[] a, string inject)
        {
            int sec; if (!int.TryParse(Arg(a, "--sec="), out sec)) sec = 10;
            string only = Arg(a, "--only="); var b = new StringBuilder(); var s = new Session(); var x = new Ctx { Inject = inject == "nowmi" ? "" : inject };
            var t = System.Diagnostics.Stopwatch.StartNew();
            Scanner.Run(s, x); b.AppendLine("SCAN " + t.Elapsed.TotalSeconds.ToString("0.0") + "s " + s.Title);
            foreach (var r in s.Specs.Concat(s.Raw)) b.AppendLine("  " + r.K + " = " + r.V);
            foreach (var f in s.ScanFindings) b.AppendLine("  [" + f.Level + "] " + f.Title + " | " + f.Detail);
            foreach (var k in StressPlan.Keys)
            {
                if (only != "" && !only.Split(',').Contains(k)) continue;
                t.Restart(); StressPlan.RunOne(s, k, sec, x); var c = s.C(k);
                b.AppendLine(k.ToUpper() + " " + t.Elapsed.TotalSeconds.ToString("0.0") + "s [" + c.Status + "] " + c.Detail + string.Join("", c.Extra.Select(f => " {" + f.Level + ": " + f.Title + "}").ToArray()));
            }
            var v = s.Judge(); b.AppendLine("VERDICT " + v.Title + " | " + v.Text); b.AppendLine("REPORT " + Report.Save(s));
            File.WriteAllText(Arg(a, "--out=") == "" ? "selftest.txt" : Arg(a, "--out="), b.ToString(), Encoding.UTF8);
            return v.Fails;
        }
    }

    public static class StressPlan
    {
        public static readonly string[] Keys = { "disk", "ram", "cpu", "vram", "gpu", "combo" };
        // giây cho từng bài theo mức: Nhanh, Tiêu chuẩn, Kỹ
        static readonly int[,] sec = { { 20, 40, 120 }, { 45, 120, 420 }, { 45, 120, 300 }, { 60, 210, 600 }, { 60, 210, 600 }, { 45, 120, 300 } };
        public static int Sec(string k, int level) { return sec[Array.IndexOf(Keys, k), level]; }
        public static int Total(int level) { int t = 0; foreach (var k in Keys) t += Sec(k, level); return t; }

        public static void RunOne(Session s, string key, int secs, Ctx x)
        {
            var c = s.C(key); DateTime from = DateTime.Now; bool bat = Util.OnBattery();
            if (c.Status == Lv.Fail || c.Extra.Any(f => f.Level == Lv.Fail)) c.Past = (c.Detail + " " + string.Join(" ", c.Extra.Where(f => f.Level == Lv.Fail).Select(f => f.Title + ".").ToArray())).Trim();
            var aged = c.Aged(); c.Status = Lv.None; c.Detail = c.Hint = ""; c.Extra = new List<Finding>();
            Util.JournalStart(s.Serial, c.Name); Outcome o = null;
            using (var w = new Timer(_ => { if (Util.OnBattery()) bat = true; }, null, 1000, 1000))
            try
            {
                switch (key)
                {
                    case "disk": o = Stress.Disk(x, secs, s.Disks); break;
                    case "ram": o = Stress.Ram(x, secs); break;
                    case "cpu": o = Stress.Cpu(x, secs); break;
                    default: o = Gpu.RunAll(x, secs, key, s); break;
                }
            }
            catch (Exception e) { Program.Log(e); o = new Outcome(Lv.None, "Không chạy được: " + e.Message); }
            finally { Util.JournalEnd(); }
            if (o == null) o = new Outcome(Lv.None, "Đã dừng giữa chừng.");      // vẫn xem Windows có ghi lỗi trước lúc dừng không
            bool weak = bat && (key == "cpu" || key == "gpu" || key == "combo");
            if (weak) o.Extra.RemoveAll(f => f.Cat == "Nhiệt độ" && !f.Title.Contains("nóng tới"));      // tụt tốc độ có thể do pin, còn nhiệt độ đo được vẫn là thật
            if (weak && o.Status == Lv.Pass) { o.Status = Lv.None; o.Detail = "Máy chạy bằng pin trong lúc test nên CPU và card bị giảm sức. " + o.Detail; c.Hint = "Cắm sạc rồi chạy lại."; }
            // lỗi Windows ghi lại đúng trong lúc chạy tải
            var ev = Scanner.ReadEvents(from);
            if (ev.WheaFatal > 0) { o.Status = Lv.Fail; o.Detail = "Windows ghi " + ev.WheaFatal + " lỗi phần cứng nặng (WHEA) trong lúc chạy. " + o.Detail; }
            else if (ev.WheaFixed > 0) o.Extra.Add(new Finding(Lv.Warn, c.Name, "Windows ghi lỗi phần cứng tự sửa khi đang chạy: " + c.Name, ev.WheaFixed + " lỗi WHEA."));
            if (ev.Gpu > 0 && o.Status != Lv.Fail) { o.Status = Lv.Fail; o.Detail = "Driver card bị treo trong lúc chạy, card không ổn định. " + o.Detail; }
            if (o.Status == Lv.Fail) c.Hint = "";
            c.Status = o.Status; c.Detail = o.Detail; c.Extra = o.Extra; c.AddAged(aged);
        }
    }
}
