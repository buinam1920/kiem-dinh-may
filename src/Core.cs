// Mô hình dữ liệu + cách ra kết luận. Biên dịch bằng csc.exe có sẵn của .NET Framework (C# 5).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Text;

namespace KiemDinh
{
    public enum Lv { None, Pass, Info, Warn, Fail, NA }

    public class Finding
    {
        public Lv Level; public string Cat; public string Title; public string Detail;
        public string Dev = "";   // mã PCI của card bị lỗi
        public bool Keep;     // quét lại cũng không được xóa
        public bool Limit;    // giới hạn của bài test, không phải lỗi máy
        public bool Soft;     // chỉ dựa vào dấu vết cũ trong Windows
        public bool Own;      // nguồn gốc chưa rõ: không phải thứ để trả giá
        public Finding(Lv l, string c, string t, string d) { Level = l; Cat = c; Title = t; Detail = d; }
    }

    // Một mục phải kiểm (tự động hoặc do người dùng chấm)
    public class Check
    {
        public string Key, Name, Detail = "", Note = "", Head = "", Choice = "";
        public string Past = "";      // lỗi nặng ở lần chạy trước; chạy lại đạt cũng không xóa
        public Lv Status = Lv.None;
        public bool Manual;
        public List<Finding> Extra = new List<Finding>();   // cảnh báo kèm theo (nhiệt, tụt xung...)
        public Check(string k, string n, bool manual) { Key = k; Name = n; Manual = manual; }
        // mức hiển thị: đã từng lỗi thì không bao giờ hiện xanh
        public Lv Shown { get { return Past != "" || Extra.Any(f => f.Level == Lv.Fail) ? Lv.Fail : Status; } }
        public bool Done { get { return Status != Lv.None; } }
    }

    public class Row { public string K, V; public Row(string k, string v) { K = k; V = v; } }

    public class DiskInfo
    {
        public DiskInfo Copy() { return (DiskInfo)MemberwiseClone(); }
        public int Index; public string Model = ""; public ulong Size; public int Bus; public int Media; public int Health = -1; public System.Management.ManagementObject Wmi;
        // không phải ổ trong máy: USB, thẻ nhớ, ổ ảo
        public bool External { get { return Bus == 7 || Bus == 12 || Bus == 14 || Bus == 15; } }
        public bool SmartOk, NoWear, Worn; public Lv Result; public string SmartText = "";
        public string BusName
        {
            get
            {
                switch (Bus) { case 17: return "NVMe"; case 11: return "SATA"; case 7: return "USB"; case 8: return "RAID"; case 3: return "ATA"; case 10: return "SAS"; case 12: return "SD"; case 13: return "MMC"; }
                return "Bus " + Bus;
            }
        }
    }

    public class Session
    {
        public DateTime Started = DateTime.Now;
        public string Title = "Máy chưa quét";
        public string Model = "PC", Serial = "";
        public bool IsLaptop, IsDesktop, Scanned;      // cả hai đều false: chưa biết loại máy
        public bool KindSure;   // loại máy do phần cứng khai, không phải do người dùng chọn
        public bool Desk { get { return IsDesktop && !IsLaptop; } }
        public bool OwnOk;      // lần quét này có thật sự hỏi được máy có thuộc công ty không
        public List<Row> Specs = new List<Row>();
        public List<Row> Raw = new List<Row>();
        public List<DiskInfo> Disks = new List<DiskInfo>();
        public List<Finding> ScanFindings = new List<Finding>();
        public List<Finding> Carry = new List<Finding>();      // sập nguồn lần chạy trước
        public List<Check> Checks = new List<Check>();
        public string Price = "";
        public int Swell;              // pin phồng: 0 chưa xem, 1 không, 2 có
        public List<GpuAdapter> Gpus = new List<GpuAdapter>();
        public bool HiddenSoft;        // chỉ dựa vào dấu vết cũ, người dùng có thể bác bỏ
        public string Dismissed = "";  // dấu vết card mà người dùng đã bác bỏ
        // phải hỏi pin phồng trước khi chạy tải, trừ khi đã biết là máy bàn
        public bool AskSwell { get { return Swell == 0 && !Desk; } }
        public void Dismiss()
        {
            Dismissed = HiddenGpu; HiddenGpu = ""; HiddenSoft = false;
            foreach (var f in ScanFindings.Where(q => q.Soft)) { f.Level = Lv.Info; f.Title = f.Title.Replace("Chưa thể test card", "Có dấu vết card cũ"); f.Detail = "Bạn đã xác nhận máy này không có card đó."; }
        }
        public string HiddenGpu = "";  // card có trong máy nhưng bị tắt, thiếu driver

        public Session()
        {
            Checks.Add(new Check("match", "Cấu hình đúng tin rao", true));
            Checks.Add(new Check("smart", "Sức khỏe ổ cứng (SMART)", false));
            Checks.Add(new Check("battery", "Pin", false));
            Checks.Add(new Check("disk", "Đọc thử ổ cứng", false));
            Checks.Add(new Check("ram", "RAM", false));
            Checks.Add(new Check("cpu", "CPU chạy tải", false));
            Checks.Add(new Check("vram", "Bộ nhớ card đồ họa (VRAM)", false));
            Checks.Add(new Check("gpu", "Card đồ họa chạy tải", false));
            Checks.Add(new Check("combo", "CPU + card cùng lúc (nguồn, tản nhiệt)", false));
            Checks.Add(new Check("screen", "Màn hình", true));
            Checks.Add(new Check("keys", "Bàn phím", true));
            Checks.Add(new Check("touch", "Chuột / touchpad", true));
            Checks.Add(new Check("audio", "Loa và micro", true));
            Checks.Add(new Check("cam", "Webcam", true));
            Checks.Add(new Check("ports", "Cổng, sạc, Wi-Fi", true));
            Checks.Add(new Check("body", "Ngoại hình", true));
        }
        public Check C(string key) { return Checks.First(c => c.Key == key); }

        public List<Finding> AllFindings()
        {
            var l = new List<Finding>();
            l.AddRange(Carry);
            l.AddRange(ScanFindings);
            if (Swell == 2 && !C("body").Choice.StartsWith("Pin phồng")) l.Add(new Finding(Lv.Fail, "Pin", "Pin bị phồng, có nguy cơ cháy nổ", "Ngừng sạc và ngừng dùng máy. Chỉ xem tiếp khi đã thay pin."));
            foreach (var c in Checks)
            {
                if (c.Status == Lv.Fail || c.Status == Lv.Warn || c.Status == Lv.Pass)
                {
                    string d = c.Detail;
                    if (c.Note.Trim() != "") d = (d == "" ? "" : d + " ") + "Ghi chú: " + c.Note.Trim();
                    string t = c.Head != "" ? c.Head : c.Name + (c.Status == Lv.Pass ? ": tốt" : c.Status == Lv.Warn ? ": có vấn đề nhẹ" : ": LỖI");
                    l.Add(new Finding(c.Status, c.Name, t, d));
                }
                if (c.Past != "" && c.Status != Lv.Fail) l.Add(new Finding(Lv.Fail, c.Name, c.Name + ": đã lỗi ở lần chạy trước", c.Past + " Lỗi lúc có lúc không vẫn là lỗi phần cứng."));
                l.AddRange(c.Extra);
            }
            return l;
        }
        public List<Check> Missing() { return Checks.Where(c => !c.Done).ToList(); }

        public Verdict Judge()
        {
            var f = AllFindings();
            var v = new Verdict();
            v.Fails = f.Count(x => x.Level == Lv.Fail);
            v.Warns = f.Count(x => x.Level == Lv.Warn);
            v.Missing = Missing();
            bool started = Checks.Any(c => c.Done && c.Key != "smart" && c.Key != "battery");
            if (v.Fails > 0)
            {
                v.Level = Lv.Fail; v.Title = "Không nên mua";
                v.Text = "Có " + v.Fails + " lỗi nặng. Chỉ cân nhắc nếu người bán sửa xong rồi cho kiểm tra lại từ đầu.";
            }
            else if (f.Any(x => x.Own))
            {
                v.Level = Lv.Fail; v.Title = "Chưa được trả tiền";
                v.Text = "Máy có dấu hiệu chưa thuộc quyền người bán. Chỉ mua khi họ gỡ xong quản lý trước mặt bạn và có giấy tờ rõ ràng.";
            }
            else if (v.Missing.Count > 0)
            {
                v.Level = v.Warns > 0 ? Lv.Warn : Lv.Info;
                v.Title = started ? "Chưa kiểm tra đủ" : (v.Warns > 0 ? "Quét nhanh: có điểm cần chú ý" : "Quét nhanh: chưa thấy lỗi");
                v.Text = "Còn " + v.Missing.Count + " mục chưa kiểm tra" + (v.Warns > 0 ? ", và có " + v.Warns + " cảnh báo" : "") + ". Chưa nên trả tiền.";
            }
            else if (v.Warns > 0)
            {
                v.Level = Lv.Warn; v.Title = "Mua được nếu giảm giá";
                v.Text = "Đã kiểm tra đủ, không có lỗi nặng, nhưng có " + v.Warns + " điểm nên dùng để trả giá.";
            }
            else
            {
                v.Level = Lv.Pass; v.Title = "Đạt, có thể mua";
                v.Text = "Đã kiểm tra đủ và không phát hiện lỗi. Nhớ hỏi thời gian bảo hành hoặc bao test.";
            }
            if (v.Level == Lv.Pass || v.Level == Lv.Warn) foreach (var q in f.Where(z => z.Limit)) v.Text += " Lưu ý: " + q.Title.Substring(0, 1).ToLower() + q.Title.Substring(1) + ".";
            return v;
        }
    }

    public class Verdict { public Lv Level; public string Title, Text; public int Fails, Warns; public List<Check> Missing; }

    // Cầu nối giữa bài test chạy nền và giao diện
    public class Ctx
    {
        public volatile bool Cancel;
        public double Progress;              // 0..1
        public string Live = "";
        public string Inject = "";           // chỉ dùng để tự kiểm app: cố tình tạo lỗi
        public void Set(double p, string s) { Progress = p; Live = s; }
    }

    public static class Util
    {
        public static string ExeDir { get { return AppDomain.CurrentDomain.BaseDirectory; } }

        public static bool IsAdmin()
        {
            try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
            catch { return false; }
        }

        static string repDir;
        public static bool ReportsOnUsb;
        public static string ReportsDir()
        {
            if (repDir != null) return repDir;
            foreach (var d in new[] { Path.Combine(ExeDir, "bao-cao"), Path.Combine(Path.GetTempPath(), "KiemDinhMay-bao-cao") })
            {
                try
                {
                    Directory.CreateDirectory(d);
                    string p = Path.Combine(d, "." + Guid.NewGuid().ToString("N"));
                    File.WriteAllText(p, "x"); File.Delete(p);
                    ReportsOnUsb = d.StartsWith(ExeDir, StringComparison.OrdinalIgnoreCase);
                    repDir = d; return d;
                }
                catch { }
            }
            repDir = Path.GetTempPath();
            return repDir;
        }

        // Chạy lệnh hệ thống, đọc output, có giới hạn thời gian
        public static string Run(string exe, string args, int ms, out int code)
        {
            code = -1;
            try
            {
                var si = new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using (var p = new Process { StartInfo = si })
                {
                    var sb = new StringBuilder();
                    DataReceivedEventHandler h = (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
                    p.OutputDataReceived += h; p.ErrorDataReceived += h;
                    p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    if (!p.WaitForExit(ms)) { try { p.Kill(); } catch { } return ""; }
                    p.WaitForExit();
                    code = p.ExitCode;
                    lock (sb) return sb.ToString();
                }
            }
            catch { return ""; }
        }

        public static string GB(double bytes) { return Math.Round(bytes / 1073741824.0, bytes > 20e9 ? 0 : 1) + " GB"; }

        // ---- Nhật ký: nếu máy sập giữa bài test thì lần mở sau biết ngay ----
        static string FileFor(string kind, string serial) { return Path.Combine(ReportsDir(), kind + "-" + System.Text.RegularExpressions.Regex.Replace(Id(serial), @"[^\w]+", "_") + ".txt"); }   // mỗi máy một file
        static string journal;
        static bool mine;      // chỉ xóa nhật ký do chính lần mở này tạo ra
        static string Id(string serial) { return Environment.MachineName + "/" + serial; }
        static void Write(string path, string text)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough))
            { var b = Encoding.UTF8.GetBytes(text); fs.Write(b, 0, b.Length); fs.Flush(true); }
        }
        public static void JournalStart(string serial, string test)
        { try { mine = true; journal = FileFor("dang-test", serial); Write(journal, Id(serial) + "\n" + test + "\n" + DateTime.UtcNow.Ticks); } catch { } }
        public static void JournalEnd() { if (mine) try { File.Delete(journal); mine = false; } catch { } }

        // Lỗi sập được chuyển sang file riêng và giữ lại tới khi người dùng xác nhận đó là do mình tắt máy
        public static Finding JournalCheck(ref string serial)
        {
            try
            {
                // vừa khởi động lại Windows có khi chưa cho đọc serial: cùng tên máy mà một bên trống serial thì vẫn là máy này
                foreach (var f in Directory.GetFiles(ReportsDir(), "*.txt").Where(z => Path.GetFileName(z).StartsWith("dang-test-") || Path.GetFileName(z).StartsWith("sap-may-")).OrderByDescending(z => z))
                {
                    string id = File.ReadAllLines(f).FirstOrDefault() ?? "", me = Id(""); if (!id.StartsWith(me)) continue;
                    string had = id.Substring(me.Length); if (had == serial || had != "" && serial != "") continue;
                    if (serial == "") { serial = had; break; }
                    string to = FileFor(Path.GetFileName(f).StartsWith("dang") ? "dang-test" : "sap-may", serial);
                    if (!File.Exists(to)) File.WriteAllText(to, Id(serial) + File.ReadAllText(f).Substring(me.Length)); File.Delete(f);
                }
                string JournalPath = FileFor("dang-test", serial), CrashPath = FileFor("sap-may", serial);
                if (!mine && File.Exists(JournalPath))
                {
                    var j = File.ReadAllText(JournalPath).Split('\n');
                    if (j.Length >= 3 && j[0] == Id(serial))
                    {
                        var at = new DateTime(long.Parse(j[2]), DateTimeKind.Utc);
                        bool reboot = DateTime.UtcNow - TimeSpan.FromMilliseconds(Native.GetTickCount64()) > at;
                        if (reboot || !File.Exists(CrashPath)) Write(CrashPath, j[0] + "\n" + j[1] + "\n" + j[2] + "\n" + (reboot ? "1" : "0"));
                        File.Delete(JournalPath);
                    }
                }
                if (!File.Exists(CrashPath)) return null;
                var l = File.ReadAllText(CrashPath).Split('\n');
                if (l.Length < 4 || l[0] != Id(serial)) return null;
                var when = new DateTime(long.Parse(l[2]), DateTimeKind.Utc).ToLocalTime().ToString("HH:mm dd/MM/yyyy");
                if (l[3] == "1") return new Finding(Lv.Fail, "Sập máy", "Máy tự tắt hoặc khởi động lại khi đang chạy bài: " + l[1], "Lúc " + when + ". Thường do nguồn yếu, quá nhiệt, hoặc lỗi main, card, RAM.");
                return new Finding(Lv.Warn, "Dừng đột ngột", "Lần trước app bị đóng đột ngột khi đang chạy bài: " + l[1], "Lúc " + when + ". Hãy chạy lại bài này cho chắc.");
            }
            catch { return null; }
        }
        public static void CrashForget(string serial) { try { File.Delete(FileFor("sap-may", serial)); } catch { } }

        public static bool OnBattery() { Native.POWER p; return Native.GetSystemPowerStatus(out p) && p.AC == 0; }
    }
}
