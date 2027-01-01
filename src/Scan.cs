// Quét nhanh: cấu hình, pin, SMART, lịch sử lỗi Windows. Chỉ đọc, không ghi gì vào máy.
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32.SafeHandles;

namespace KiemDinh
{
    public static class Scanner
    {
        public static bool FakeNoWmi;   // tự kiểm: giả lập Windows hỏng WMI
        static List<ManagementBaseObject> Q(string wql, string ns)
        {
            if (FakeNoWmi) return new List<ManagementBaseObject>();
            try
            {
                var o = new EnumerationOptions { Timeout = TimeSpan.FromSeconds(15), ReturnImmediately = true, Rewindable = false };
                using (var s = new ManagementObjectSearcher(new ManagementScope(ns), new ObjectQuery(wql), o))
                    return s.Get().Cast<ManagementBaseObject>().ToList();
            }
            catch { return new List<ManagementBaseObject>(); }
        }
        public static List<ManagementBaseObject> Q(string wql) { return Q(wql, @"root\cimv2"); }
        public static string S(ManagementBaseObject o, string p) { try { var v = o[p]; return v == null ? "" : Regex.Replace(v.ToString(), @"\s+", " ").Trim(); } catch { return ""; } }
        public static double N(ManagementBaseObject o, string p) { try { var v = o[p]; return v == null ? 0 : Convert.ToDouble(v); } catch { return 0; } }

        static void Try(Ctx x, int i, string s, Action a) { x.Set(i / 8.0, s); try { a(); } catch (Exception e) { Program.Log(e); } }

        public static void Run(Session s, Ctx x)
        {
            s.Specs.Clear(); s.Raw.Clear(); s.Disks.Clear(); s.ScanFindings.Clear();
            ManagementBaseObject cs = null, bios = null, bb = null, os = null;
            // Mỗi phần đứng riêng: Windows hỏng phần nào thì chỉ thiếu phần đó
            Try(x, 0, "Đọc tên máy và BIOS", () =>
            {
                cs = Q("SELECT * FROM Win32_ComputerSystem").FirstOrDefault(); bios = Q("SELECT * FROM Win32_BIOS").FirstOrDefault();
                bb = Q("SELECT * FROM Win32_BaseBoard").FirstOrDefault(); os = Q("SELECT * FROM Win32_OperatingSystem").FirstOrDefault();
                string man = cs == null ? "" : S(cs, "Manufacturer"), model = cs == null ? "" : S(cs, "Model");
                if (model == "" || Regex.IsMatch(model, "System Product Name|To be filled|Default string", RegexOptions.IgnoreCase))
                { man = bb == null ? "" : S(bb, "Manufacturer"); model = bb == null ? "PC" : S(bb, "Product"); }
                s.Model = model; s.Title = (man + " " + model).Trim();
                s.Serial = bios == null ? "" : S(bios, "SerialNumber");
                // 1 = đang đặt; nhiều máy không báo (2, 3) nên chỉ tin đúng số này
                if (cs != null && S(cs, "AdminPasswordStatus") == "1") s.ScanFindings.Add(new Finding(Lv.Warn, "BIOS", "Windows báo máy có mật khẩu BIOS", "Nhờ người bán khởi động lại, mở BIOS, vào mục Security xem dòng Admin hoặc Supervisor Password, nên làm trước khi kiểm tiếp. Dòng đó phải ghi Not Set hoặc Disabled, chỉ mở được BIOS là chưa đủ. Nếu còn mật khẩu thì phải xóa trước khi trả tiền, không thì có thể không cài lại được Windows."));
                foreach (var e in Q("SELECT ChassisTypes FROM Win32_SystemEnclosure"))
                {
                    var ct = e["ChassisTypes"] as ushort[];
                    if (ct != null && ct.Any(c => new[] { 8, 9, 10, 11, 12, 14, 30, 31, 32 }.Contains((int)c))) s.IsLaptop = true;
                    if (ct != null && ct.Any(c => new[] { 3, 4, 5, 6, 7, 13, 15, 16, 24, 34, 35, 36 }.Contains((int)c))) s.IsDesktop = true;
                }
                // loại máy do BIOS khai cho Windows: 2 = máy xách tay, 1 và 3 = máy bàn
                int pt = cs == null ? 0 : (int)N(cs, "PCSystemType"); if (pt == 2) s.IsLaptop = true; if (pt == 1 || pt == 3) s.IsDesktop = true; if (s.IsLaptop) s.IsDesktop = false;
            });
            s.KindSure = s.IsLaptop || s.IsDesktop; s.Carry.AddRange(Util.JournalCheck(s.Serial));
            Try(x, 1, "Đọc CPU và RAM", () =>
            {
                foreach (var c in Q("SELECT * FROM Win32_Processor"))
                    s.Specs.Add(new Row("CPU", S(c, "Name") + " (" + S(c, "NumberOfCores") + " nhân, " + S(c, "NumberOfLogicalProcessors") + " luồng)"));
                Ram(s);
            });
            Try(x, 2, "Đọc card đồ họa và màn hình", () => { GpuInfo(s); RamCheck(s); });
            Try(x, 3, "Đọc sức khỏe ổ cứng", () => DisksScan(s));
            Try(x, 4, "Đọc pin", () => Battery(s));
            Try(x, 5, "Tìm card bị tắt hoặc giấu", () => HiddenCards(s));
            Try(x, 5, "Tìm thiết bị lỗi driver", () => Devices(s));
            Try(x, 6, "Đọc lịch sử lỗi của Windows", () => Events(s));
            Try(x, 7, "Kiểm tra máy có thuộc công ty không", () => Ownership(s, cs));

            s.Raw.Add(new Row("Số serial", s.Serial));
            if (bb != null) s.Raw.Add(new Row("Mainboard", S(bb, "Manufacturer") + " " + S(bb, "Product")));
            if (bios != null) s.Raw.Add(new Row("BIOS", S(bios, "SMBIOSBIOSVersion")));
            if (os != null)
            {
                s.Raw.Add(new Row("Windows", S(os, "Caption") + " (build " + S(os, "BuildNumber") + ")"));
                try { s.Raw.Add(new Row("Ngày cài Windows", ManagementDateTimeConverter.ToDateTime(S(os, "InstallDate")).ToString("dd/MM/yyyy"))); } catch { }
            }
            s.Scanned = true;
            x.Set(1, "Xong");
        }

        static void Ram(Session s)
        {
            var d = Q("SELECT * FROM Win32_PhysicalMemory").Where(a => N(a, "Capacity") >= 256 << 20 && !new[] { 9, 11 }.Contains((int)N(a, "SMBIOSMemoryType"))).ToList();      // vài máy văn phòng khai cả chip BIOS như một thanh RAM
            int slots = (int)Q("SELECT MemoryDevices FROM Win32_PhysicalMemoryArray WHERE Use = 3").Sum(a => N(a, "MemoryDevices"));
            slots = Math.Max(slots, d.Count);
            double total = d.Sum(a => N(a, "Capacity"));
            var types = new Dictionary<int, string> { { 24, "DDR3" }, { 26, "DDR4" }, { 30, "LPDDR4" }, { 34, "DDR5" }, { 35, "LPDDR5" } };
            string t = "";
            if (d.Count > 0) types.TryGetValue((int)N(d[0], "SMBIOSMemoryType"), out t);
            double sp = d.Count == 0 ? 0 : d.Min(a => N(a, "ConfiguredClockSpeed"));
            var m = new Native.MEMORYSTATUSEX(); Native.GlobalMemoryStatusEx(m); if (total > 0 && m.total > 0) { s.RamAll = total; s.RamUse = m.total; s.RamStick = d.Min(a => N(a, "Capacity")); } if (total == 0) total = m.total;
            s.Specs.Add(new Row("RAM", Util.GB(total) + (string.IsNullOrEmpty(t) ? "" : " " + t) + (sp > 0 ? " " + sp + " MT/s" : "") + (d.Count == 0 ? ", không đọc được số thanh" : ", " + d.Count + " thanh / " + slots + " khe")));
            foreach (var a in d)
                s.Raw.Add(new Row("RAM " + S(a, "DeviceLocator"), Util.GB(N(a, "Capacity")) + " " + S(a, "ConfiguredClockSpeed") + " MT/s " + S(a, "Manufacturer") + " " + S(a, "PartNumber")));
            if (d.Count == 1 && slots >= 2)
                s.ScanFindings.Add(new Finding(Lv.Warn, "RAM", "Chỉ lắp 1 thanh RAM", "Máy chơi game sẽ chậm hơn khi lắp 2 thanh. Tính thêm tiền một thanh RAM khi trả giá."));
            if (d.Select(a => S(a, "PartNumber")).Distinct().Count() > 1)
                s.ScanFindings.Add(new Finding(Lv.Info, "RAM", "Các thanh RAM khác loại nhau", "Thường là đã nâng cấp. Bài test RAM sẽ cho biết chúng có chạy ổn cùng nhau không."));
        }

        // Thiếu gần trọn một thanh: thanh, khe hoặc kênh RAM không chạy. Trừ phần BIOS cắt cho card tích hợp (máy Ryzen có khi 2-4 GB)
        public static void RamCheck(Session s)
        {
            double miss = s.RamAll - s.RamUse, min = s.RamStick * 0.9, own = s.Gpus.Where(g => g.Uma != 0).Sum(g => (double)g.Dedicated); if (s.RamStick <= 0 || miss < min) return;
            string use = Util.GB(s.RamUse); foreach (var r in s.Specs.Where(q => q.K == "RAM")) r.V += " (Windows dùng được " + use + ")";
            if (s.Gpus.Count == 0 || miss - own < min) return;      // không hỏi được card thì không biết phần nào là của card
            s.ScanFindings.Add(new Finding(Lv.Warn, "RAM", "Windows chỉ dùng được " + use + " trong " + Util.GB(s.RamAll) + " RAM", "Một thanh RAM, khe cắm hoặc main có thể đã hỏng; đôi khi do cài đặt BIOS. Yêu cầu người bán sửa cho nhận đủ rồi hãy mua.") { Keep = true });
        }

        static void GpuInfo(Session s)
        {
            List<GpuAdapter> ad;
            try { ad = Gpu.List(); } catch { ad = new List<GpuAdapter>(); }
            if (ad.Count == 0) { System.Threading.Thread.Sleep(2000); try { ad = Gpu.List(); } catch { } }      // driver đang khởi động lại thì chờ một nhịp
            s.Gpus = ad; var wmi = Q("SELECT * FROM Win32_VideoController");
            foreach (var g in ad)
                s.Specs.Add(new Row(g.IsDiscrete ? "Card rời" : "Card tích hợp", g.Name + (g.IsDiscrete ? ", " + Util.GB(g.Dedicated) + " VRAM" : "")));
            if (ad.Count == 0) foreach (var g in wmi) s.Specs.Add(new Row("Card đồ họa", S(g, "Name")));
            if (wmi.Any(g => S(g, "Name").Contains("Microsoft Basic Display")))
                s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Chưa cài driver card đồ họa", "Chưa thể test card. Yêu cầu người bán cài driver rồi kiểm tra lại."));
            foreach (var g in wmi)
                s.Raw.Add(new Row("Driver " + S(g, "Name"), S(g, "DriverVersion")));

            int code; string smi = NvSmi.Path();
            if (smi != null && ad.Any(a => a.Vendor == 0x10DE))
            {
                string o = Util.Run(smi, "--query-gpu=name,vbios_version,power.max_limit,pcie.link.gen.max,pcie.link.width.max --format=csv,noheader,nounits", 12000, out code);
                if (code != 0) s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Card NVIDIA không phản hồi", "Driver lỗi, hoặc card đã bị tháo/tắt/mất kết nối. " + o.Trim()) { Keep = true });
                else foreach (var ln in o.Split('\n'))
                    {
                        var p = ln.Split(',').Select(q => q.Trim()).ToArray(); if (p.Length < 5) continue;
                        double w; bool hw = double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out w);
                        s.Raw.Add(new Row("VBIOS " + p[0], p[1]));
                        if (hw) s.Specs.Add(new Row("Công suất card tối đa", Math.Round(w) + " W"));
                        if (hw && s.IsLaptop && p[0].Contains("RTX") && w <= 60)
                            s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Bản card công suất thấp (" + Math.Round(w) + " W)", p[0] + " trên máy này yếu hơn đáng kể so với bản công suất cao. So giá với máy cùng công suất."));
                    }
            }

            try
            {
                var cur = new Native.DEVMODE(); cur.size = (ushort)System.Runtime.InteropServices.Marshal.SizeOf(typeof(Native.DEVMODE));
                if (Native.EnumDisplaySettings(null, -1, ref cur))
                {
                    uint max = cur.hz; var m = new Native.DEVMODE(); m.size = cur.size;
                    for (int i = 0; Native.EnumDisplaySettings(null, i, ref m); i++) if (m.w == cur.w && m.h == cur.h && m.hz > max) max = m.hz;
                    s.Specs.Add(new Row("Màn hình chính", cur.w + " x " + cur.h + ", " + cur.hz + " Hz" + (max > cur.hz + 1 ? " (hỗ trợ tới " + max + " Hz)" : "")));
                }
            }
            catch { }
        }

        // ---------------- Ổ cứng ----------------
        static void DisksScan(Session s)
        {
            foreach (var d in Q("SELECT * FROM MSFT_PhysicalDisk", @"root\Microsoft\Windows\Storage"))
            {
                int idx; if (!int.TryParse(S(d, "DeviceId"), out idx)) continue;
                s.Disks.Add(new DiskInfo { Index = idx, Model = S(d, "FriendlyName"), Size = (ulong)N(d, "Size"), Bus = (int)N(d, "BusType"), Media = (int)N(d, "MediaType"), Health = (int)N(d, "HealthStatus"), Wmi = d as ManagementObject });
            }
            if (s.Disks.Count == 0)
                foreach (var d in Q("SELECT * FROM Win32_DiskDrive"))
                    s.Disks.Add(new DiskInfo { Index = (int)N(d, "Index"), Model = S(d, "Model"), Size = (ulong)N(d, "Size"), Bus = S(d, "InterfaceType") == "USB" ? 7 : 0 });

            var inner = s.Disks.Where(d => !d.External).OrderBy(d => d.Index).ToList();
            var sm = s.C("smart"); sm.Extra.Clear(); sm.Status = Lv.None; sm.Detail = sm.Head = "";
            if (inner.Count == 0) { sm.Head = "Không đọc được ổ cứng"; sm.Detail = "Windows không cho xem thông tin ổ."; return; }
            Lv worst = Lv.Pass; int read = 0; bool worn = false; var notes = new List<string>();
            foreach (var d in inner)
            {
                s.Specs.Add(new Row(d.Bus == 8 ? "Ổ cứng (RAID/Optane)" : d.Media == 3 ? "Ổ HDD" : d.Media == 4 || d.Bus == 17 ? "Ổ SSD" : "Ổ cứng", d.Model + ", " + Math.Round(d.Size / 1e9) + " GB, " + d.BusName));
                // ổ hỏng có thể kẹt trong driver: hỏi ở luồng riêng trên một bản sao, quá hạn thì bỏ qua để không treo cả lần quét
                var z = d.Copy(); Lv r = Lv.None; var th = new System.Threading.Thread(() => { try { z.Result = Health(z); } catch { } }) { IsBackground = true }; th.Start();
                if (th.Join(15000)) { r = z.Result; d.SmartOk = z.SmartOk; d.NoWear = z.NoWear; d.Worn = z.Worn; d.Media = z.Media; d.SmartText = z.SmartText; }
                else { d.SmartText = "ổ không trả lời sau 15 giây."; s.ScanFindings.Add(new Finding(Lv.Warn, "Ổ cứng", "Ổ cứng phản hồi bất thường: " + d.Model, "Hỏi sức khỏe ổ mà sau 15 giây không có trả lời. Chạy bài Đọc thử ổ cứng bằng quyền Admin để biết chắc.")); }
                bool known = r != Lv.None; if (d.Health == 2) { r = Lv.Fail; known = true; } else if (d.Health == 1 && r != Lv.Fail) r = Lv.Warn;
                if (d.Health == 1 || d.Health == 2) d.SmartText = "Windows báo ổ có vấn đề. " + d.SmartText;
                if (r == Lv.Warn && (!d.NoWear || d.Health == 1)) worn = true; if (known) read++; if (r > worst) worst = r;
                notes.Add(d.Model + ": " + (d.SmartText == "" ? "không đọc được." : d.SmartText));
                if (d.SmartText != "") s.Raw.Add(new Row("SMART " + d.Model, d.SmartText));
            }
            sm.Detail = string.Join(" ", notes.ToArray()); string warn = inner.Any(d => d.Worn) ? "Ổ cứng đã hao mòn" : worn ? "Ổ cứng có cảnh báo" : "Không rõ độ hao mòn của ổ cứng";
            if (worst == Lv.Fail || read == inner.Count) { sm.Status = worst; sm.Head = worst == Lv.Pass ? "Ổ cứng khỏe" : worst == Lv.Warn ? warn : "Ổ cứng sắp hỏng"; return; }
            sm.Head = read == 0 ? "Chưa đọc được sức khỏe ổ cứng" : "Chưa đọc được hết các ổ cứng";
            if (worst == Lv.Warn) sm.Extra.Add(new Finding(Lv.Warn, sm.Name, warn, sm.Detail));
            bool why = inner.Any(d => d.SmartText != ""); sm.Detail = (!Util.IsAdmin() ? "Cần mở app bằng quyền Admin. " : why ? "" : "Ổ này không cho đọc trực tiếp, thường do chế độ RAID. ") + (why ? sm.Detail : "");
        }

        // Nguồn dự phòng của Windows khi không hỏi thẳng ổ được (RAID, Intel VMD)
        static Lv Counter(DiskInfo d)
        {
            try
            {
                foreach (ManagementObject o in d.Wmi.GetRelated("MSFT_StorageReliabilityCounter"))
                {
                    Lv r = Reliability(d, o["Wear"], o["ReadErrorsUncorrected"], o["WriteErrorsUncorrected"], N(o, "PowerOnHours")); if (r != Lv.None) return r;
                }
            }
            catch { }
            return Lv.None;
        }
        // lỗi xét trước, đủ chỉ số xét sau. Wear = 0 ở ổ không phải NVMe thường chỉ là "không biết"
        public static Lv Reliability(DiskInfo d, object we, object re, object wr, double hours)
        {
            Func<object, double> n = v => v == null ? 0 : Convert.ToDouble(v); bool hdd = d.Media == 3; double wear = hdd ? 0 : n(we), err = n(re) + n(wr);
            if (err == 0 && wear < 80 && (re == null || !hdd && we == null)) return Lv.None;
            d.Worn = wear >= 80; d.SmartOk = true; d.NoWear = !hdd && err == 0 && wear == 0 && d.Bus != 17;
            d.SmartText = (hdd ? "" : wear > 0 || d.Bus == 17 && we != null ? "còn " + Math.Max(0, 100 - wear) + "% tuổi thọ, " : "không rõ tuổi thọ, ") + (hours > 0 ? "chạy " + hours + " giờ, " : "") + (err == 0 && re == null ? "không rõ số lỗi đọc." : err == 0 && wr == null ? "0 lỗi đọc không sửa được, không rõ số lỗi ghi." : err + " lỗi đọc ghi không sửa được.");
            return err > 0 ? Lv.Fail : d.NoWear || wear >= 80 ? Lv.Warn : Lv.Pass;
        }

        static Lv Health(DiskInfo d)
        {
            Lv r = Smart(d); if (!d.SmartOk) return Counter(d); if (!d.NoWear) return r;
            // ổ không tự báo tuổi thọ: hỏi thêm Windows
            string t = d.SmartText; d.NoWear = false; Lv q = Counter(d);
            if (q == Lv.None || d.NoWear) { d.NoWear = true; d.SmartText = t; return r; }
            d.SmartText = t + " Windows ghi nhận: " + d.SmartText; return q;
        }

        static Lv Smart(DiskInfo d)
        {
            try
            {
                foreach (uint acc in new uint[] { 0xC0000000, 0 })
                    using (var h = Native.CreateFile(@"\\.\PhysicalDrive" + d.Index, acc, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                    {
                        if (h.IsInvalid) continue;
                        Lv r = Nvme(h, d); if (d.SmartOk) return r;
                        if (acc != 0) { r = Ata(h, d); if (d.SmartOk) return r; }
                    }
            }
            catch { }
            return Lv.None;
        }

        static Lv Nvme(SafeFileHandle h, DiskInfo d)
        {
            foreach (uint prop in new uint[] { 50, 49 }) { Lv r = Nvme(h, d, prop); if (d.SmartOk) return r; }
            return Lv.None;
        }
        static Lv Nvme(SafeFileHandle h, DiskInfo d, uint prop)
        {
            var b = new byte[8 + 40 + 512]; int ret;
            Action<int, uint> put = (o, v) => Array.Copy(BitConverter.GetBytes(v), 0, b, o, 4);
            put(0, prop); put(4, 0); put(8, 3); put(12, 2); put(16, 2); put(20, 0); put(24, 40); put(28, 512);
            if (!Native.DeviceIoControl(h, 0x2D1400, b, b.Length, b, b.Length, out ret, IntPtr.Zero) || ret < 48 + 200) return Lv.None;
            var log = new byte[512]; Array.Copy(b, 48, log, 0, 512);
            return ParseNvme(log, d);
        }
        public static Lv ParseNvme(byte[] g, DiskInfo d)
        {
            int temp = BitConverter.ToUInt16(g, 1) - 273;
            if (temp < -20 || temp > 130) return Lv.None;      // dữ liệu rác
            int used = g[5]; ulong wr = BitConverter.ToUInt64(g, 48), hrs = BitConverter.ToUInt64(g, 128), media = BitConverter.ToUInt64(g, 160);
            d.SmartOk = true;
            d.SmartText = "còn " + Math.Max(0, 100 - used) + "% tuổi thọ, chạy " + hrs + " giờ, đã ghi " + Math.Round(wr * 512000.0 / 1e12, 1) + " TB, " + temp + "°C";
            if (media > 0) d.SmartText += ", " + media + " LỖI DỮ LIỆU";
            if (g[0] != 0) d.SmartText += ", ổ BÁO ĐỘNG (mã " + g[0] + ")";
            d.SmartText += ".";
            d.Worn = used >= 80; if (media > 0 || (g[0] & ~2) != 0) return Lv.Fail;
            return used >= 80 || g[0] != 0 ? Lv.Warn : Lv.Pass;
        }

        static Lv Ata(SafeFileHandle h, DiskInfo d)
        {
            var i = new byte[33]; var o = new byte[16 + 512]; int ret;
            BitConverter.GetBytes(512).CopyTo(i, 0);
            i[4] = 0xD0; i[5] = 1; i[6] = 1; i[7] = 0x4F; i[8] = 0xC2; i[9] = 0xA0; i[10] = 0xB0; i[12] = (byte)d.Index;
            if (!Native.DeviceIoControl(h, 0x7C088, i, i.Length, o, o.Length, out ret, IntPtr.Zero) || ret < 16 + 362) return Lv.None;
            var t = new byte[512]; Array.Copy(o, 16, t, 0, 512);
            return ParseAta(t, d);
        }
        // Mã SMART chứa tuổi thọ SSD (giá trị chuẩn hóa, 100 = mới), theo bảng của smartmontools. Cùng một mã nhưng mỗi hãng một nghĩa
        // (E9 là tuổi thọ ở Intel, là lượng đã ghi ở WD; CA là tuổi thọ ở Crucial, là cờ trạng thái ở Samsung), nên hãng lạ thì coi là không rõ
        static int LifeCode(string model)
        {
            Func<string, bool> m = r => Regex.IsMatch(model, r, RegexOptions.IgnoreCase);
            return m(@"^SAMSUNG|^MZ[-7N]") ? 0xB1 : m(@"^(Crucial|Micron|CT\d+\w*SSD|MTFD)") ? 0xCA : m(@"^INTEL") ? 0xE9 : m(@"^(KINGSTON|PNY|Patriot|Corsair|GIGABYTE|GP-GSTFS|SPCC|Silicon Power|GOODRAM|Apacer)") ? 0xE7 : 0;
        }
        public static Lv ParseAta(byte[] t, DiskInfo d)
        {
            var v = new Dictionary<int, ulong>(); int life = -1, code = d.Media == 3 ? 0 : LifeCode(d.Model);
            for (int k = 0; k < 30; k++)
            {
                int p = 2 + k * 12; if (t[p] == 0) continue;
                ulong raw = 0; for (int j = 5; j >= 0; j--) raw = raw << 8 | t[p + 5 + j];
                v[t[p]] = raw;
                if (t[p] == code && t[p + 3] <= 100) life = t[p + 3];
            }
            if (d.Media != 3 && d.Media != 4 && (v.ContainsKey(3) || v.ContainsKey(0x0A)) && life < 0) d.Media = 3;      // có chỉ số trục quay: là ổ HDD
            bool hdd = d.Media == 3;
            Func<int, ulong> g = id => v.ContainsKey(id) ? v[id] : 0;
            int re = hdd || v.ContainsKey(5) ? 5 : 0xC4, un = hdd || v.ContainsKey(0xC6) ? 0xC6 : 0xBB;      // nhiều SSD (như Kingston) báo lỗi ở mã C4 và BB thay cho 05 và C6
            ulong real = g(re) & 0xFFFFFFFF, pend = g(0xC5) & 0xFFFFFFFF, unc = g(un) & 0xFFFFFFFF;
            // dấu hiệu hỏng xét trước; không có dấu hiệu hỏng mà thiếu chỉ số chính thì không được kết luận tốt
            ulong fix = un != 0xBB && (hdd || code != 0) ? g(0xBB) & 0xFFFFFFFF : 0;      // BB đếm lỗi đã báo lên máy, có thể khác 0 dù C6 bằng 0
            bool bad = pend > 0 || unc > 0 || real > 0 || fix > 0;
            if (!bad && (hdd ? !(v.ContainsKey(5) && v.ContainsKey(0xC5)) : !(v.ContainsKey(re) || v.ContainsKey(0xC5) || v.ContainsKey(un)) && (life < 0 || life > 20))) { d.SmartText = (life >= 0 ? "còn khoảng " + life + "% tuổi thọ, nhưng " : "") + "ổ không đưa đủ chỉ số để kết luận."; return Lv.None; }
            d.SmartOk = true; d.NoWear = !hdd && life < 0 && !bad; var tx = new List<string>();
            if (!hdd) tx.Add(life >= 0 ? "còn khoảng " + life + "% tuổi thọ" : "không rõ tuổi thọ"); if (v.ContainsKey(9)) tx.Add("chạy " + (g(9) & 0xFFFFFF) + " giờ");
            if (v.ContainsKey(re)) tx.Add(real + " sector đã thay"); if (v.ContainsKey(0xC5)) tx.Add(pend + " sector chờ thay"); if (v.ContainsKey(un)) tx.Add(unc + " sector không đọc được"); if (fix > 0) tx.Add(fix + " lần đọc ghi lỗi không sửa được");
            d.SmartText = string.Join(", ", tx.ToArray()) + ".";
            d.Worn = life >= 0 && life <= 20; if (hdd && (pend > 0 || unc > 0 || real >= 50)) return Lv.Fail;
            return bad || d.NoWear || (life >= 0 && life <= 20) ? Lv.Warn : Lv.Pass;
        }

        // ---------------- Pin ----------------
        static void Battery(Session s)
        {
            var c = s.C("battery"); c.Status = Lv.None; c.Head = c.Detail = "";
            Native.POWER pw; bool known = Native.GetSystemPowerStatus(out pw) && pw.Flag != 255; bool has = known && (pw.Flag & 128) == 0 || Q("SELECT Name FROM Win32_Battery").Count > 0;
            if (!has)
            {
                if (s.IsLaptop && known) { c.Status = Lv.Warn; c.Head = "Laptop không nhận pin"; c.Detail = "Pin chết, lỏng cáp hoặc đã bị tháo. Tính tiền thay pin khi trả giá."; }
                else if (s.IsDesktop && known) { c.Status = Lv.NA; c.Detail = "Máy bàn."; }
                else c.Head = s.IsLaptop ? "Windows không báo trạng thái pin" : "Không biết máy có pin không";
                return;
            }
            // BIOS khai máy bàn mà lại có pin: có thể là bộ lưu điện cắm USB, có thể là laptop khai sai. Để người dùng trả lời
            s.HasBat = true; if (s.IsDesktop) s.IsDesktop = s.KindSure = false; else s.IsLaptop = s.KindSure = true;
            string f = Path.Combine(Util.ReportsDir(), "pin-" + Guid.NewGuid().ToString("N") + ".xml"); int code;
            try { Util.Run("powercfg", "/batteryreport /xml /output \"" + f + "\"", 20000, out code); BatteryXml(s, XDocument.Load(f)); }
            catch { c.Status = Lv.None; c.Head = "Không đọc được độ chai pin"; c.Hint = "Rút sạc dùng thử vài phút, xem pin tụt nhanh không rồi tự chấm."; }
            finally { try { File.Delete(f); } catch { } }
        }
        public const string DeadBat = "Pin có thể đã chết";
        public static void BatteryXml(Session s, XDocument doc)
        {
            var c = s.C("battery"); Lv worst = Lv.Pass; var txt = new List<string>(); double low = 100, best = 0; int read = 0, dead = 0; bool zeros = false;
            var bats = doc.Descendants().Where(e => e.Name.LocalName == "Battery" && e.Parent != null && e.Parent.Name.LocalName == "Batteries").ToList();
            if (bats.Count == 0) throw new Exception("no battery"); s.Bats = bats.Count;
            foreach (var b in bats)
            {
                Func<string, double> n = k => { var e = b.Elements().FirstOrDefault(z => z.Name.LocalName == k); double r; return e != null && double.TryParse(e.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : -1; };      // -1: không có số liệu, khác với pin báo đúng số 0
                double des = n("DesignCapacity"), full = n("FullChargeCapacity"), cyc = Math.Max(0, n("CycleCount"));
                if (des <= 0 || full <= 0) { if (full == 0) { zeros = true; if (des != 0) dead++; } continue; } read++;      // cả hai số đều 0: thường là Windows không có số liệu
                double pct = Math.Min(100, Math.Round(full / des * 100)); low = Math.Min(low, pct); best = Math.Max(best, pct); if (pct < 78) worst = Lv.Warn;
                txt.Add("Còn giữ được " + Math.Round(full / 1000) + " / " + Math.Round(des / 1000) + " Wh" + (cyc > 0 ? ", " + cyc + " lần sạc." : ".") + (full >= des && cyc == 0 ? " Số liệu như pin mới tinh, có thể pin không tự báo đúng." : "")); if (full >= des && cyc == 0) c.Hint = "Rút sạc dùng thử 5 phút cho chắc.";
            }
            const string zero = "Windows thấy viên pin nhưng dung lượng sạc đầy là 0. Nên tính tiền thay pin khi trả giá.";
            if (read > 0 || zeros) s.Best = best;
            if (read == 0 && dead > 0) { c.Status = Lv.Warn; c.Head = DeadBat; c.Detail = zero; return; }
            if (read == 0) throw new Exception("no capacity");
            s.Specs.Add(new Row("Pin", "còn " + low + "% so với lúc mới"));
            c.Status = worst; c.Head = (low < 60 ? "Pin chai nặng, còn " : worst == Lv.Warn ? "Pin đã chai, còn " : "Pin tốt, còn ") + low + "%";
            c.Detail = string.Join(" ", txt.ToArray()) + (low < 60 ? " Nên tính tiền thay pin khi trả giá." : "");
            if (read == bats.Count) return;
            // laptop hai pin: giữ số đã đo được, viên kia phải dùng thử mới biết
            c.Detail += " Mới đọc được " + read + "/" + bats.Count + " viên pin."; c.Hint = "Rút sạc dùng thử vài phút, xem pin tụt nhanh không.";
            if (worst == Lv.Pass) { c.Status = Lv.None; c.Head = "Chưa đọc được hết các viên pin"; }
            // nằm trong Extra để người dùng chấm "Pin ổn" thì kết luận vẫn nhắc: viên tốt có thể gánh thay viên hỏng
            if (dead > 0) c.Extra.Add(new Finding(Lv.Warn, "Pin", "Một viên pin có thể đã chết", zero));
            else c.Extra.Add(new Finding(Lv.Info, "Pin", "Còn " + (bats.Count - read) + " viên pin chưa đọc được", "Windows không báo dung lượng. Pin còn lại vẫn chạy được nên dùng thử vài phút chưa chắc thấy lỗi.") { Limit = true });
        }

        // ---------------- Card đồ họa bị tắt, gỡ driver hoặc giấu ----------------
        static void HiddenCards(Session s)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var ad = s.Gpus; s.HiddenGpu = ""; s.HiddenSoft = false; bool disc = ad.Any(a => a.IsDiscrete);
            var pci = Q("SELECT DeviceID, Name, HardwareID, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE 'PCI%'");
            foreach (var d in pci)
            {
                var hw = d["HardwareID"] as string[]; if (hw == null || !hw.Any(h => h.Contains("&CC_03"))) continue;
                string id = S(d, "DeviceID"), n = S(d, "Name"); int c = (int)N(d, "ConfigManagerErrorCode"); var part = id.Split('\\'); if (part.Length < 2 || part[1].Length < 17) continue; if (c == 45) continue; seen.Add(part[1].Substring(0, 17));      // mã 45: không còn cắm trong máy
                bool nv = id.Contains("VEN_10DE"), amd = id.Contains("VEN_1002"); if (!nv && !amd && !id.Contains("VEN_8086")) continue; bool arc = Arc(id); if (n == "") n = (nv ? "NVIDIA" : amd ? "AMD" : "Intel") + " chưa rõ tên";      // thiếu driver thì Windows có thể không có tên
                bool dead = c != 0 || n.Contains("Basic Display") || (nv || amd || arc) && !ad.Any(a => a.Dev.Equals(part[1].Substring(0, 17), StringComparison.OrdinalIgnoreCase)); if (!dead) continue;
                string why = c == 22 ? "Card đang bị tắt trong Device Manager." : "Card chưa có driver hoặc driver lỗi" + (c == 0 ? "." : " (mã " + c + ").");
                // có card rời đang chạy tốt thì card tích hợp không dùng được chỉ là chuyện nhỏ (Intel còn có thể khai thêm một thiết bị phụ)
                bool minor = !nv && !arc && (amd ? disc && !Discrete(n) : disc || ad.Any(a => a.Vendor == 0x8086));
                if (c == 43 && !minor) { s.ScanFindings.Add(new Finding(Lv.Fail, "Card đồ họa", "Card đồ họa báo lỗi 43: " + n, "Windows đã ngắt card vì nó báo hỏng.") { Dev = part[1].Substring(0, 17).ToUpperInvariant() }); s.HiddenGpu = n; }
                else if (minor) s.ScanFindings.Add(new Finding(Lv.Info, "Card đồ họa", "Card tích hợp không hoạt động: " + n, why) { Limit = disc });
                else Hide(s, n, why);
            }
            // Card từng chạy trong máy nhưng giờ không thấy (tắt ở chế độ tiết kiệm, tháo ra, hoặc chết hẳn)
            using (var root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\PCI"))
                if (root != null) foreach (var k in root.GetSubKeyNames())
                    {
                        bool nv = k.StartsWith("VEN_10DE", StringComparison.OrdinalIgnoreCase), amd = k.StartsWith("VEN_1002", StringComparison.OrdinalIgnoreCase);
                        if (!nv && !amd && !Arc(k) || k.Length < 17 || seen.Contains(k.Substring(0, 17)) || pci.Count == 0 && ad.Any(a => a.Dev.Equals(k.Substring(0, 17), StringComparison.OrdinalIgnoreCase))) continue;
                        using (var dev = root.OpenSubKey(k))
                            if (dev != null) foreach (var ins in dev.GetSubKeyNames()) using (var r = dev.OpenSubKey(ins))
                                    {
                                        var hw = r == null ? null : r.GetValue("HardwareID") as string[]; if (hw == null || !hw.Any(h => h.Contains("&CC_03"))) continue;
                                        string n = (r.GetValue("DeviceDesc") ?? k).ToString(); n = n.Substring(n.LastIndexOf(';') + 1).Trim(); if (n == "") n = k.Substring(0, 17); if (amd && !Discrete(n)) break;
                                        if (!s.Desk && !disc) { if (s.HiddenGpu == "") s.HiddenSoft = true; Hide(s, n, "Máy từng chạy card này nhưng giờ không thấy. Tắt chế độ tiết kiệm (Eco, iGPU only) trong phần mềm của hãng."); s.ScanFindings[s.ScanFindings.Count - 1].Soft = true; }
                                        else s.ScanFindings.Add(new Finding(Lv.Info, "Card đồ họa", "Máy từng có card khác: " + n, "Hỏi người bán vì sao đổi card."));
                                        seen.Add(k.Substring(0, 17)); break;
                                    }
                    }
        }
        // card rời Intel Arc A/B, phân biệt bằng mã thiết bị vì tên "Arc" cũng dùng cho card tích hợp
        static bool Arc(string id) { return Regex.IsMatch(id, @"VEN_8086&DEV_(56[9ABC]|E2[012])", RegexOptions.IgnoreCase); }
        static bool Discrete(string n) { return !Regex.IsMatch(n, @"\bR[2-9] Graphics\s*$|HD \d{4}[DG]\b", RegexOptions.IgnoreCase) && Regex.IsMatch(n, @"\b(RX(?! Vega (\d|1[01])\b)|R[579]|HD|Pro W?X?\d+\w*|XT|RX\d{3,4}\w*|FirePro|Radeon(\(TM\))? (5[2-5]\d|6[1-3]\d)X?)\b", RegexOptions.IgnoreCase); }
        static void Hide(Session s, string n, string why)
        { if (s.HiddenGpu == "") s.HiddenGpu = n; s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Chưa thể test card: " + n, why + " Yêu cầu người bán bật lên rồi bấm Quét lại.")); }

        // ---------------- Thiết bị lỗi ----------------
        static void Devices(Session s)
        {
            foreach (var d in Q("SELECT Name, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
            {
                int c = (int)N(d, "ConfigManagerErrorCode"); string n = S(d, "Name"), cl = S(d, "PNPClass");
                if (c == 45 || n == "") continue;
                if (cl == "Display") continue;      // card đồ họa xét riêng ở HiddenCards
                if (c == 22) s.ScanFindings.Add(new Finding(Lv.Info, "Thiết bị", "Thiết bị đang bị tắt: " + n, "Hỏi người bán vì sao tắt."));
                else s.ScanFindings.Add(new Finding(Lv.Info, "Thiết bị", "Thiết bị thiếu driver hoặc lỗi: " + n, "Mã lỗi " + c + ". Thường chỉ cần cài driver; hãy thử chức năng liên quan."));
            }
        }

        // ---------------- Lịch sử lỗi ----------------
        public class Ev { public int WheaFatal, WheaFixed, Gpu, Bsod, Power, Bad; public double Days = -1; }

        static int Count(string provider, string cond, DateTime since, List<DateTime> times, ref int bad)
        {
            string q = "*[System[Provider[@Name='" + provider + "'] and " + cond + " and TimeCreated[@SystemTime>='" + since.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) + "']]]";
            int n = 0;
            try
            {
                using (var r = new EventLogReader(new EventLogQuery("System", PathType.LogName, q)))
                    for (EventRecord e = r.ReadEvent(); e != null && n < 200; e = r.ReadEvent())
                        using (e) { n++; if (times != null && e.TimeCreated.HasValue) times.Add(e.TimeCreated.Value); }
            }
            catch (EventLogNotFoundException) { }
            catch { bad++; }
            return n;
        }
        public static Ev ReadEvents(DateTime since)
        {
            var e = new Ev();
            e.WheaFatal = Count("Microsoft-Windows-WHEA-Logger", "(Level=1 or Level=2)", since, null, ref e.Bad);
            e.WheaFixed = Count("Microsoft-Windows-WHEA-Logger", "(Level=3)", since, null, ref e.Bad);
            var t = new List<DateTime>();
            // chỉ tính đúng sự kiện "driver ngừng phản hồi và đã khôi phục"; các cảnh báo driver khác là bình thường
            Count("Display", "(EventID=4101)", since, t, ref e.Bad); Count("nvlddmkm", "(EventID=153)", since, t, ref e.Bad);
            t.Sort(); DateTime last = DateTime.MinValue;
            foreach (var d in t) if ((d - last).TotalSeconds > 120) { e.Gpu++; last = d; }   // nhiều dòng log của một lần treo = 1 đợt
            e.Bsod = Count("Microsoft-Windows-WER-SystemErrorReporting", "(EventID=1001)", since, null, ref e.Bad);
            e.Power = Count("Microsoft-Windows-Kernel-Power", "(EventID=41)", since, null, ref e.Bad);
            return e;
        }
        static void Events(Session s)
        {
            var e = ReadEvents(DateTime.Now.AddDays(-30)); var F = s.ScanFindings;
            try { using (var r = new EventLogReader(new EventLogQuery("System", PathType.LogName))) using (var f = r.ReadEvent()) if (f != null && f.TimeCreated.HasValue) e.Days = (DateTime.Now - f.TimeCreated.Value).TotalDays; }
            catch { }
            s.Raw.Add(new Row("Lịch sử lỗi 30 ngày", "phần cứng nặng " + e.WheaFatal + ", phần cứng tự sửa " + e.WheaFixed + ", treo driver card " + e.Gpu + ", màn hình xanh " + e.Bsod + ", mất nguồn " + e.Power));
            if (e.Days >= 0) s.Raw.Add(new Row("Nhật ký Windows có từ", Math.Round(e.Days) + " ngày trước"));
            if (e.Bad > 0 || e.Days < 0) F.Add(new Finding(Lv.Info, "Lịch sử lỗi", "Không đọc được đầy đủ nhật ký Windows", "Dựa vào các bài chạy tải để kết luận.") { Limit = true });
            else if (e.Days < 3) F.Add(new Finding(Lv.Warn, "Lịch sử lỗi", "Nhật ký Windows mới có " + Math.Round(e.Days, 1) + " ngày", "Máy vừa cài lại Windows hoặc vừa bị xóa nhật ký, nên không thấy được lỗi cũ. Bắt buộc chạy đủ phần Chạy tải."));
            if (e.WheaFatal > 0) F.Add(new Finding(Lv.Fail, "Lịch sử lỗi", "Windows đã ghi " + e.WheaFatal + " lỗi phần cứng nặng", "Trong 30 ngày gần đây. Liên quan CPU, RAM, main hoặc card."));
            if (e.WheaFixed > 0) F.Add(new Finding(Lv.Warn, "Lịch sử lỗi", "Có " + e.WheaFixed + " lỗi phần cứng tự sửa được", "Chưa chắc hỏng, nhưng nên chạy tải mức Kỹ."));
            if (e.Gpu >= 3) F.Add(new Finding(Lv.Fail, "Lịch sử lỗi", "Card đồ họa đã treo " + e.Gpu + " đợt", "Trong 30 ngày gần đây. Hay gặp khi VRAM lỗi hoặc nguồn yếu."));
            else if (e.Gpu > 0) F.Add(new Finding(Lv.Warn, "Lịch sử lỗi", "Card đồ họa đã treo " + e.Gpu + " đợt", "Có thể do cập nhật driver. Nên chạy tải mức Kỹ."));
            if (e.Bsod > 0) F.Add(new Finding(Lv.Warn, "Lịch sử lỗi", "Có " + e.Bsod + " lần màn hình xanh", "Trong 30 ngày gần đây. Hỏi rõ người bán."));
            if (e.Power >= 2) F.Add(new Finding(Lv.Warn, "Lịch sử lỗi", "Có " + e.Power + " lần mất nguồn đột ngột", "Có thể do giữ nút nguồn để tắt, hoặc nguồn yếu, quá nhiệt."));
            if (e.Bad == 0 && e.Days >= 3 && e.WheaFatal + e.WheaFixed + e.Gpu + e.Bsod == 0 && e.Power < 2)
                F.Add(new Finding(e.Power == 1 ? Lv.Info : Lv.Pass, "Lịch sử lỗi", e.Power == 1 ? "Có 1 lần mất nguồn, chưa đủ để kết luận là lỗi" : "Nhật ký Windows sạch", "Xem được " + Math.Round(Math.Min(30, e.Days)) + " ngày gần nhất."));
        }

        static void Ownership(Session s, ManagementBaseObject cs)
        {
            bool dom = cs != null && S(cs, "PartOfDomain") == "True"; int code;
            string o = Util.Run("dsregcmd", "/status", 10000, out code);
            s.OwnOk = cs != null && o.Contains("AzureAdJoined");
            if (dom || Regex.IsMatch(o, @"(AzureAdJoined|EnterpriseJoined|DomainJoined)\s*:\s*YES") || Regex.IsMatch(o, @"(?m)^\s*MdmUrl\s*:\s*http"))
                s.ScanFindings.Add(new Finding(Lv.Warn, "Nguồn gốc", "Máy đang thuộc quản lý của một công ty", "Có thể bị khóa từ xa sau khi mua. Yêu cầu người bán gỡ khỏi tổ chức và cài lại Windows trước mặt.") { Own = true });
            else if (!s.OwnOk) s.ScanFindings.Add(new Finding(Lv.Info, "Nguồn gốc", "Không kiểm được máy có thuộc công ty không", "Vào Settings, Accounts, Access work or school: phải trống.") { Limit = true });
            var dirs = new[] { Environment.SystemDirectory, Environment.GetFolderPath(Environment.SpecialFolder.SystemX86) };
            if (dirs.Any(d => File.Exists(Path.Combine(d, "rpcnet.exe")) || File.Exists(Path.Combine(d, "rpcnetp.exe"))))
                s.ScanFindings.Add(new Finding(Lv.Warn, "Nguồn gốc", "Có phần mềm chống trộm Absolute/Computrace", "Chủ cũ có thể khóa máy từ xa. Yêu cầu giấy tờ mua bán rõ ràng.") { Own = true });
        }
    }
}
