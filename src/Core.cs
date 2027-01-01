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
        public string Key, Name, Detail = "", Note = "", Head = "", Choice = "", Hint = "";      // Hint: việc nên thử thêm, chỉ hiện khi an toàn
        public string Past = "";      // lỗi nặng ở lần chạy trước; chạy lại đạt cũng không xóa
        public Lv Status = Lv.None;
        public bool Manual;
        public List<Finding> Extra = new List<Finding>();   // cảnh báo kèm theo (nhiệt, tụt xung...)
        public Check(string k, string n, bool manual) { Key = k; Name = n; Manual = manual; }
        // mức hiển thị: đã từng lỗi thì không bao giờ hiện xanh
        public Lv Shown { get { return Past != "" || Extra.Any(f => f.Level == Lv.Fail) ? Lv.Fail : Status == Lv.Pass && Extra.Any(f => f.Level == Lv.Warn) ? Lv.Warn : Status; } }
        // pin: số liệu Windows đẹp nhưng có cảnh báo khác thì không được khẳng định "Pin tốt"
        public string Title { get { return Past != "" && Status == Lv.Pass ? "Lần này chưa thấy lỗi" : Shown == Lv.Warn ? Head.Replace("Pin tốt, còn", "Windows báo pin còn").Replace("Pin ổn", "Dùng thử pin ổn").Replace("Ổ cứng khỏe", "Các chỉ số khác của ổ bình thường") : Head; } }
        public bool Done { get { return Status != Lv.None; } }
        // cảnh báo đã đo được ở lần chạy trước: chạy lại không được làm nó biến mất
        public List<Finding> Aged()
        {
            const string tag = " (lần chạy trước)"; var l = Extra.Where(f => f.Level == Lv.Warn).ToList();
            if (Status == Lv.Warn && !Manual) l.Add(new Finding(Lv.Warn, Name, Head != "" ? Head : Name + ": có vấn đề nhẹ", Detail));
            return l.Select(f => f.Title.EndsWith(tag) ? f : new Finding(Lv.Warn, f.Cat, f.Title + tag, f.Detail)).ToList();
        }
        public void AddAged(List<Finding> old)
        {
            // bỏ số đo khi so, trừ ổ cứng: số ở đó là tên ổ
            Func<string, string> num = z => System.Text.RegularExpressions.Regex.Replace(z, @"\d+([.,]\d+)?", "#"); Func<Finding, string> key = z => { string t = z.Title.Replace(" (lần chạy trước)", ""); return z.Cat == "Ổ cứng" ? t : num(t); };
            foreach (var f in old) if (!Extra.Any(e => key(e) == key(f)) && !(Status == Lv.Warn && key(f) == num(Name + ": có vấn đề nhẹ"))) Extra.Add(f);
        }
    }

    // Theo dõi việc sạc ở trang Cổng, mỗi nhịp 1,5 giây. Mọi kết luận chỉ tính cho lượt cắm hiện tại: rút ra là làm lại từ đầu
    public class ChargeWatch
    {
        bool off; int low = -1, peak = -1, idle;      // off: đã thấy rút sạc; peak: mức pin lúc ngừng nạp; idle: số nhịp cắm mà không nạp
        public bool Keep;      // máy không nên rút sạc: đừng khuyên xả pin
        public bool Ok;        // đã thấy pin nạp
        public bool Full;      // pin gần đầy nên không nạp: bình thường, nhưng chưa chứng minh được sạc
        public bool Wait;      // vừa cắm, Windows có thể báo trễ
        public bool Bad;       // pin thấp mà không nạp, hoặc cắm điện mà pin vẫn tụt
        public bool Sure;      // Bad đủ chắc để đưa vào kết luận: pin tụt, hoặc thấp mà khoảng 10 giây vẫn không nạp
        public bool Good;      // đang nạp thật
        public bool Pass { get { return Ok || off && Full; } }
        public bool Lost { get { return Bad || off && idle > 0 && !Pass; } }
        public string Feed(int line, int flag, int pct)
        {
            string head = (line == 1 ? "Đang cắm sạc" : line == 0 ? "Đang dùng pin" : "Không rõ có cắm sạc không") + ", pin " + (pct > 100 ? "?" : pct.ToString()) + "%";
            Full = Wait = Bad = Sure = Good = false;
            if (line == 0) { off = true; Ok = false; low = peak = -1; idle = 0; }
            if (line != 1 || flag == 255 || pct > 100) return head;
            if ((flag & 8) != 0)
            {
                idle = 0; peak = pct; if (off || low >= 0 && pct > low) Ok = true; if (low < 0 || pct < low) low = pct;
                Good = Ok; return head + ", đang nạp" + (Ok ? ". Sạc hoạt động đúng" : "");
            }
            idle++; if (peak < 0 && idle >= 3) peak = pct;
            bool drop = pct <= peak - 2; Full = !drop && pct >= 95; Bad = drop || pct < 50 && idle >= 3; Sure = drop || Bad && idle >= 7; if (Bad) { Ok = false; low = -1; }
            Wait = !Bad && !Full && idle < 3 && (pct < 50 || off && !Ok);
            return head + (drop ? ". Đang cắm điện mà pin vẫn tụt: sạc yếu, sạc hỏng hoặc đầu cắm chập chờn" : Bad ? ". Pin thấp mà không nạp: có thể hỏng sạc, hỏng pin hoặc sạc yếu"
                : Wait ? ". Đang chờ pin nạp, đợi vài giây" : Full ? ". Có điện vào. Pin gần đầy nên không nạp thêm" : Ok ? ". Lúc nãy pin có nạp, giờ tạm ngừng. Nhiều máy tự ngừng ở khoảng 80%"
                : ". Có điện vào nhưng pin chưa nạp" + (Keep ? "" : ". Có thể hãng giới hạn mức sạc: dùng pin xuống dưới 50% rồi cắm lại mới biết chắc"));
        }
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
        public List<string> Inner;      // ổ trong máy ở lần quét gần nhất đọc được danh sách
        public double RamAll, RamUse, RamStick;
        public bool HasBat;     // Windows có thấy pin (của laptop, hoặc của bộ lưu điện cắm vào máy bàn)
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
        public double Best = -1;       // % của viên pin khỏe nhất, -1: không đọc được
        // pin không đủ giữ máy: rút sạc là tắt ngay, mất hết kết quả đang làm
        public bool WeakBat { get { var b = C("battery"); return b.Choice != "Pin ổn" && (Best >= 0 && Best < 15 || b.Head == Scanner.DeadBat || b.Extra.Any(f => f.Title == Scanner.DeadBat)); } }
        // Mọi chỗ định bảo người dùng rút sạc đều hỏi ở đây trước. Rỗng: rút được
        public string KeepPlug { get { Native.POWER p; bool ok = Native.GetSystemPowerStatus(out p); return PlugNote(ok ? p.Flag : 255, ok ? p.Pct : 255); } }
        public string PlugNote(int flag, int pct)
        {
            string h = C("battery").Head; if (h == NoBat || h == "Laptop không nhận pin") return "Máy không có pin: đừng rút sạc, máy sẽ tắt ngay.";
            if (flag != 255 && (flag & 128) != 0) return "Windows không thấy pin. Nếu đây là laptop thì đừng rút sạc, máy có thể tắt ngay.";
            if (WeakBat) return "Đừng rút sạc khi đang kiểm tra, máy có thể tắt ngay. Làm xong hết rồi hãy rút thử: tắt ngay là pin hỏng.";
            if (flag == 255 || pct > 100) return "Chưa đọc được mức pin: cứ giữ nguyên sạc. Làm xong các mục khác rồi hãy rút sạc 5 phút để thử pin.";
            return pct < 20 ? "Pin đang gần cạn (" + pct + "%). Sạc được 20% rồi hãy rút sạc để thử." : "";
        }
        public const string NoBat = "Laptop không có pin";
        public bool Charged, ChargeFull, NeedCharge;      // đã thử sạc đạt; máy có pin nên phải thử sạc
        public int Bats;               // số viên pin Windows thấy
        public string Late = "";       // card rời hiện ra sau khi quét: phải quét lại mới được test tiếp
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

        // pin phồng thì không được hiện bất kỳ lời khuyên nào bảo cắm sạc hay dùng pin
        public string Say(Check c) { if (c.Key == "battery" && IsLaptop && Swell != 2 && (WeakBat || c.Hint != "")) { string k = KeepPlug; return (c.Detail + " " + (k != "" ? k : c.Hint)).Trim(); } return Swell == 2 || c.Hint == "" || c.Key == "battery" && !IsLaptop ? c.Detail : (c.Detail + " " + c.Hint).Trim(); }

        public List<Finding> AllFindings()
        {
            var l = new List<Finding>();
            l.AddRange(Carry);
            l.AddRange(ScanFindings);
            var port = C("ports"); if (NeedCharge && !Charged && !Desk && Swell != 2 && port.Done && port.Status != Lv.Fail && port.Extra.Count == 0) l.Add(new Finding(Lv.Info, "Sạc", "Chưa thử được sạc pin", "App chưa thấy % pin tăng khi cắm sạc, hoặc chưa thử rút ra cắm lại.") { Limit = true });
            if (Charged && ChargeFull && !Desk && Swell != 2 && port.Status == Lv.Pass) l.Add(new Finding(Lv.Info, "Sạc", "Pin gần đầy nên chưa thấy sạc nạp vào pin", "Máy có nhận điện từ sạc.") { Limit = true });
            const string stop = "Ngừng sạc và ngừng dùng máy. Chỉ xem tiếp khi đã thay pin."; bool puff = C("body").Choice.StartsWith("Pin phồng");
            if (Swell == 2 && !puff) l.Add(new Finding(Lv.Fail, "Pin", "Pin bị phồng, có nguy cơ cháy nổ", stop));
            foreach (var c in Checks)
            {
                if (c.Status == Lv.Fail || c.Status == Lv.Warn || c.Status == Lv.Pass)
                {
                    string d = c.Key == "body" && puff ? stop : Say(c);
                    if (c.Note.Trim() != "") d = (d == "" ? "" : d + " ") + "Ghi chú: " + c.Note.Trim();
                    string t = c.Head != "" ? c.Title : c.Name + (c.Status == Lv.Pass ? ": tốt" : c.Status == Lv.Warn ? ": có vấn đề nhẹ" : ": LỖI");
                    l.Add(new Finding(c.Status, c.Name, t, d));
                }
                if (c.Past != "" && c.Status != Lv.Fail) l.Add(new Finding(Lv.Fail, c.Name, c.Name + ": đã lỗi ở lần chạy trước", c.Past + " Lỗi lúc có lúc không vẫn là lỗi phần cứng."));
                l.AddRange(Swell == 2 && c.Key == "ports" ? c.Extra.Select(x => new Finding(x.Level, x.Cat, x.Title, "App đã thấy lúc kiểm.")) : c.Extra);      // pin phồng: không khuyên thử sạc nữa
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
            bool blind = C("smart").Choice == "Không xem được"; string all = blind || f.Any(x => x.Limit) ? "Đã làm hết các mục kiểm được" : "Đã kiểm tra đủ";
            bool pass = f.Any(x => x.Cat == "BIOS" && x.Level == Lv.Warn); const string bios = " Phải rõ mật khẩu BIOS rồi mới trả tiền.";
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
                v.Text = "Còn " + v.Missing.Count + " mục chưa kiểm tra" + (v.Warns > 0 ? ", và có " + v.Warns + " cảnh báo" : "") + ". Chưa nên trả tiền." + (pass ? bios : "");
                if (!Util.IsAdmin() && v.Missing.All(c => c.Key == "smart" || c.Key == "disk")) v.Text += " Chỉ còn phần ổ cứng, cần quyền Admin. Người bán không cho thì coi như chưa biết ổ tốt hay hỏng, hãy tính sẵn tiền thay ổ.";
                else if (Util.IsAdmin() && v.Missing.Count == 1 && v.Missing[0].Key == "disk" && v.Missing[0].Detail != "" && !v.Missing[0].Detail.StartsWith("Đã dừng")) v.Text += " Máy này không cho đọc thử ổ cứng, chạy lại thường cũng không khác. Hãy tính sẵn tiền thay ổ.";
            }
            else if (v.Warns > 0)
            {
                v.Level = Lv.Warn; v.Title = pass ? "Khoan trả tiền" : "Mua được nếu giảm giá";
                v.Text = all + (blind ? ", chưa thấy lỗi nặng nhưng CHƯA biết sức khỏe ổ cứng. Hãy tính sẵn tiền thay ổ. Có " : ", không có lỗi nặng, nhưng có ") + v.Warns + (pass ? " điểm cần chú ý." + bios : " điểm nên dùng để trả giá.");
            }
            else
            {
                v.Level = Lv.Pass; v.Title = "Đạt, có thể mua";
                v.Text = all + " và không phát hiện lỗi. Nhớ hỏi thời gian bảo hành hoặc bao test.";
            }
            if (Swell == 2) v.Text = "Pin phồng, có nguy cơ cháy nổ: ngừng sạc, tắt máy, không kiểm tra tiếp. " + v.Text;
            if (v.Level == Lv.Pass || v.Level == Lv.Warn) foreach (var q in f.Where(z => z.Limit).Select(z => z.Title).Distinct()) v.Text += " Lưu ý: " + q.Substring(0, 1).ToLower() + q.Substring(1) + ".";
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
        static string Id(string serial) { return Environment.MachineName + "/" + Known(serial); }
        // serial mặc định của hãng main ("To be filled by O.E.M.", toàn số 0...) giống nhau ở nhiều máy nên coi như không có
        public static string Known(string s)
        {
            s = (s ?? "").Trim(); var x = System.Text.RegularExpressions.RegexOptions.IgnoreCase;
            return s.Length < 4 || System.Text.RegularExpressions.Regex.IsMatch(s, @"filled|default|serial|O\.?E\.?M|^not |^none|unknown|invalid|^n/a|chassis|^(.)\1*$|^0?123456789?0?$", x) ? "" : s;
        }
        static void Write(string path, string text)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 4096, FileOptions.WriteThrough))
            { var b = Encoding.UTF8.GetBytes(text); fs.Write(b, 0, b.Length); fs.Flush(true); }
        }
        public static void JournalStart(string serial, string test)
        { try { mine = true; journal = FileFor("dang-test", serial); if (Known(serial) == "") journal = journal.Replace(".txt", DateTime.UtcNow.Ticks + ".txt"); Write(journal, Id(serial) + "\n" + test + "\n" + DateTime.UtcNow.Ticks); } catch { } }
        public static void JournalEnd() { if (mine) try { File.Delete(journal); mine = false; } catch { } }

        // Lỗi sập được chuyển sang file riêng và giữ lại tới khi người dùng xác nhận đó là do mình tắt máy
        static readonly HashSet<string> skip = new HashSet<string>(); public static readonly HashSet<string> Same = new HashSet<string>();      // Same: người dùng xác nhận đúng là máy này
        public static List<Finding> JournalCheck(string serial)
        {
            var shown = new List<Finding>();
            try
            {
                // Vừa khởi động lại Windows có khi chưa cho đọc serial. Cùng tên máy mà một bên trống serial thì chỉ là "có thể": báo nhẹ, không sửa file
                Func<string, bool> ours = f => { string id = File.ReadAllLines(f).FirstOrDefault() ?? "", me = Id(""); return id == Id(serial) || id == me || Known(serial) == "" && id.StartsWith(me); };
                Func<string[], bool> late = z => DateTime.UtcNow - TimeSpan.FromMilliseconds(Native.GetTickCount64()) > new DateTime(long.Parse(z[2]), DateTimeKind.Utc);      // máy đã khởi động lại sau khi bắt đầu bài test
                if (!mine) foreach (var f in Directory.GetFiles(ReportsDir(), "dang-test-*.txt"))
                    try
                    {
                        var j = File.ReadAllText(f).Split('\n'); if (Known(serial) == "" || j[0] != Id(serial)) continue;      // của máy khác, hoặc chưa chắc: để nguyên file
                        string to = Path.Combine(ReportsDir(), "sap-may-" + Path.GetFileName(f).Substring(10));
                        if (j.Length >= 3) { bool reboot = late(j); if (reboot || !File.Exists(to)) Write(to, j[0] + "\n" + j[1] + "\n" + j[2] + "\n" + (reboot ? "1" : "0")); }
                        File.Delete(f);
                    }
                    catch { }
                foreach (var f in Directory.GetFiles(ReportsDir(), "*.txt").Where(z => Path.GetFileName(z).StartsWith("sap-may-") || Path.GetFileName(z).StartsWith("dang-test-") && !(mine && z == journal)))
                    try
                    {
                        if (!ours(f)) continue;
                        var l = File.ReadAllText(f).Split('\n'); if (l.Length < 3) continue;
                        string when = "Lúc " + new DateTime(long.Parse(l[2]), DateTimeKind.Utc).ToLocalTime().ToString("HH:mm dd/MM/yyyy") + ". "; bool down = l.Length > 3 ? l[3] == "1" : late(l), sure = l[0] == Id(serial) && Known(serial) != "" || Same.Contains(Path.GetFileName(f));
                        if (skip.Contains((sure ? "!" : "?") + f)) continue;      // bỏ qua lúc chưa chắc thì khi đã chắc vẫn phải báo
                        string why = down ? "Thường do nguồn yếu, quá nhiệt, hoặc lỗi main, card, RAM." : "Hãy chạy lại bài này cho chắc.";
                        shown.Add(!sure ? new Finding(Lv.Warn, down ? "Sập máy" : "Dừng đột ngột", "Có thể máy này từng " + (down ? "sập" : "bị đóng app đột ngột") + " khi đang chạy bài: " + l[1], when + "Trùng tên máy nhưng không đối chiếu được số serial. " + why)
                            : down ? new Finding(Lv.Fail, "Sập máy", "Máy tự tắt hoặc khởi động lại khi đang chạy bài: " + l[1], when + why)
                            : new Finding(Lv.Warn, "Dừng đột ngột", "Lần trước app bị đóng đột ngột khi đang chạy bài: " + l[1], when + why));
                        shown[shown.Count - 1].Dev = f; shown[shown.Count - 1].Soft = !sure;
                    }
                    catch { }
            }
            catch { }
            return shown;
        }
        // file của máy khác thì chỉ ẩn trong lần mở này, không xóa bằng chứng của máy đó
        public static void CrashForget(Finding f, bool mineToo) { skip.Add("?" + f.Dev); if (mineToo) skip.Add("!" + f.Dev); if (mineToo) try { File.Delete(f.Dev); } catch { } }

        public static bool OnBattery() { Native.POWER p; return Native.GetSystemPowerStatus(out p) && p.AC == 0; }
    }
}
