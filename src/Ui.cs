// Giao diện: cột bước bên trái, nội dung bên phải, nút đi tiếp ở dưới.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace KiemDinh
{
    public partial class MainWindow : Window
    {
        public static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
        static readonly Brush Ink = B("#17212B"), Mut = B("#52606D"), Blue = B("#0B5CAD"), Line = B("#D5DCE3"), Red = B("#B91C1C"), Amb = B("#A84D08"), Grn = B("#15803D"), Wht = Brushes.White, Bg = B("#F3F5F7");
        static Brush Col(Lv l) { return l == Lv.Fail ? Red : l == Lv.Warn ? Amb : l == Lv.Pass ? Grn : l == Lv.Info ? Blue : Mut; }

        static string Soft(Lv l) { return l == Lv.Fail ? "#FDF1F1" : l == Lv.Warn ? "#FFF6EC" : l == Lv.Pass ? "#EFF9F2" : l == Lv.Info ? "#EEF5FC" : "#FFFFFF"; }
        static Border Tone(Border b, Lv l) { b.Background = B(Soft(l)); b.BorderBrush = Col(l); return b; }      // thẻ quan trọng: nền nhạt, viền cùng màu

        class Step { public string Id, Name; public string[] Keys; public Step(string i, string n, params string[] k) { Id = i; Name = n; Keys = k; } }
        static readonly Step[] Steps = {
            new Step("scan", "Cấu hình", "match", "smart", "battery"), new Step("stress", "Chạy tải", "disk", "ram", "cpu", "vram", "gpu", "combo"),
            new Step("screen", "Màn hình", "screen"), new Step("keys", "Bàn phím", "keys"), new Step("touch", "Chuột, touchpad", "touch"), new Step("audio", "Loa, micro", "audio"),
            new Step("cam", "Webcam", "cam"), new Step("ports", "Cổng, sạc, mạng", "ports"), new Step("body", "Ngoại hình", "body"), new Step("done", "Kết luận") };

        Session S = new Session(); int cur = -1; bool busy; Ctx run; Action leave; Func<bool> tried; Func<string> lack;
        readonly ResourceDictionary rd; readonly StackPanel nav = new StackPanel { Margin = new Thickness(12, 10, 12, 10) }; readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };
        readonly DockPanel foot = new DockPanel { LastChildFill = false }; readonly Border side, footBox;

        public MainWindow(string page)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Style.xaml")) rd = (ResourceDictionary)XamlReader.Load(s); Resources.MergedDictionaries.Add(rd);
            Title = "Kiểm Định Máy"; FontFamily = new FontFamily("Segoe UI"); FontSize = 15; Foreground = Ink; Background = Bg; UseLayoutRounding = true;
            Width = Math.Min(1120, SystemParameters.WorkArea.Width); Height = Math.Min(760, SystemParameters.WorkArea.Height); MinWidth = 800; MinHeight = 520; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.RowDefinitions.Add(new RowDefinition()); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            side = new Border { Width = 232, Background = Wht, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0), Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = nav, Focusable = false } };
            Grid.SetRowSpan(side, 2); g.Children.Add(side); Grid.SetColumn(scroll, 1); g.Children.Add(scroll);
            footBox = new Border { Background = Wht, BorderBrush = Line, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(28, 12, 18, 12), Child = foot };
            Grid.SetColumn(footBox, 1); Grid.SetRow(footBox, 1); g.Children.Add(footBox); Content = g;
            Closing += (s, e) =>
            {
                if (busy && MessageBox.Show("Đang kiểm tra dở. Thoát luôn?", "Kiểm Định Máy", MessageBoxButton.YesNo) != MessageBoxResult.Yes) { e.Cancel = true; return; }
                if (run != null) run.Cancel = true; if (leave != null) leave(); if (S.Scanned) SaveQuiet(); Util.JournalEnd();
            };
            Home();
            if (page != "") Loaded += async (s, e) => { await ScanNow(); Go(Array.FindIndex(Steps, t => t.Id == page)); };
        }

        // ---------- mảnh ghép giao diện ----------
        static TextBlock T(string s, double size = 15, Brush c = null, bool bold = false, double mt = 0, double mb = 0)
        { return new TextBlock { Text = s, FontSize = size, Foreground = c ?? Ink, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, mt, 0, mb) }; }
        Button Bt(string s, Action a, bool primary = false)
        { var b = new Button { Content = s, Style = (Style)rd[primary ? "Primary" : "Btn"] }; b.Click += (o, e) => a(); return b; }
        static StackPanel Hz(params UIElement[] c) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in c) p.Children.Add(x); return p; }
        static WrapPanel Wr(params UIElement[] c) { var p = new WrapPanel(); foreach (var x in c) { var f = x as FrameworkElement; if (f is Button) f.Margin = new Thickness(0, 0, 10, 10); p.Children.Add(x); } return p; }
        static Border Box(UIElement c, double mt = 16)
        {
            var q = c as StackPanel; var last = q == null || q.Children.Count == 0 ? null : q.Children[q.Children.Count - 1] as WrapPanel; if (last != null && last.Children.Count > 0 && last.Children[0] is Button) last.Margin = new Thickness(0, last.Margin.Top, 0, -10);      // hàng nút cuối đã có sẵn khoảng hở dưới từng nút
            return new Border { Background = Wht, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(20, 16, 20, 18), Margin = new Thickness(0, mt, 0, 0), Child = c };
        }
        StackPanel Page(string title, string sub)
        {
            var p = new StackPanel { Margin = new Thickness(28, 24, 28, 24), MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Stretch };
            p.Children.Add(T(title, 28, null, true)); if (sub != "") p.Children.Add(T(sub, 15, Mut, false, 4)); scroll.Content = p; scroll.ScrollToTop(); return p;
        }
        static UIElement Kv(string k, string v, Brush c = null)
        {
            var g = new Grid { Margin = new Thickness(0, 4, 0, 4) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(T(k, 15, Mut)); var t = T(v, 15, c); Grid.SetColumn(t, 1); g.Children.Add(t); return g;
        }
        static UIElement Mark(Lv l)
        {
            string s = l == Lv.Fail ? "✕" : l == Lv.Warn ? "!" : l == Lv.Pass ? "✓" : l == Lv.NA ? "–" : l == Lv.Info ? "i" : "";
            if (l == Lv.None) return new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), VerticalAlignment = VerticalAlignment.Top, Background = B("#E6EBF0"), Child = new Ellipse { Width = 6, Height = 6, Fill = B("#83909C"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            return new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), VerticalAlignment = VerticalAlignment.Top, Background = Col(l), Child = new TextBlock { Text = s, Foreground = Wht, FontSize = 12, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        }
        static UIElement FindingRow(Lv l, string title, string detail)
        {
            var g = new Grid { Margin = new Thickness(0, 7, 0, 7) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(Mark(l)); var s = new StackPanel(); s.Children.Add(T(title, 15, null, true)); if (detail != "") s.Children.Add(T(detail, 14, Mut, false, 1)); Grid.SetColumn(s, 1); g.Children.Add(s); return g;
        }
        void SaveQuiet() { try { Report.Save(S); } catch (Exception e) { Program.Log(e); } }

        // ---------- điều hướng ----------
        static Lv StepLevel(Session s, Step t)
        {
            var l = t.Keys.Select(k => s.C(k)).ToList(); if (l.Count == 0) return Lv.None; var q = t.Id == "scan" ? s.Carry.Concat(s.ScanFindings).ToList() : new List<Finding>(); if (q.Any(f => f.Level == Lv.Fail)) return Lv.Fail;
            if (t.Id == "stress" && s.Swell == 2 || l.Any(c => c.Shown == Lv.Fail)) return Lv.Fail; if (l.Any(c => !c.Done)) return Lv.None;
            if (q.Any(f => f.Level == Lv.Warn) || l.Any(c => c.Status == Lv.Warn || c.Extra.Any(f => f.Level == Lv.Warn))) return Lv.Warn; return l.All(c => c.Status == Lv.NA) ? Lv.NA : Lv.Pass;
        }
        void Nav()
        {
            nav.Children.Clear(); nav.Children.Add(T("Kiểm Định Máy", 18, null, true, 10, 2)); nav.Children.Add(T(S.Title, 13, Mut, false, 0, 14));
            for (int i = 0; i < Steps.Length; i++)
            {
                int k = i; var b = new Button { Style = (Style)rd["Nav"], IsEnabled = !busy }; if (i == cur) b.Background = B("#E3EEF8");
                var lv = StepLevel(S, Steps[i]); var d = new DockPanel(); var m = (Border)Mark(lv); m.Width = m.Height = 24; m.CornerRadius = new CornerRadius(12); m.VerticalAlignment = VerticalAlignment.Center; m.Margin = new Thickness(0, 0, 12, 0);
                if (lv == Lv.None) { m.Background = i == cur ? Blue : B("#E6EBF0"); m.Child = new TextBlock { Text = (i + 1).ToString(), FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = i == cur ? Wht : Mut, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
                d.Children.Add(m); d.Children.Add(new TextBlock { Text = Steps[i].Name, VerticalAlignment = VerticalAlignment.Center, FontWeight = i == cur ? FontWeights.SemiBold : FontWeights.Normal });
                System.Windows.Automation.AutomationProperties.SetName(b, Steps[i].Name); b.Content = d; b.Click += (s, e) => Go(k); nav.Children.Add(b);
            }
        }
        void Foot(bool next)
        {
            foot.Children.Clear();
            if (cur > 0) foot.Children.Add(Bt("Quay lại", () => Go(cur - 1)));
            if (next && cur < Steps.Length - 1) { var b = Bt("Tiếp theo: " + Steps[cur + 1].Name, () => Go(cur + 1), S.Swell != 2 && (cur == 0 || StepLevel(S, Steps[cur]) != Lv.None)); DockPanel.SetDock(b, Dock.Right); foot.Children.Add(b); }
            foreach (UIElement e in foot.Children) e.IsEnabled = !busy;
        }
        void Go(int i)
        {
            if (busy || i < 0) return; if (leave != null) { var l = leave; leave = null; l(); }
            tried = null; lack = null; cur = i; side.Visibility = footBox.Visibility = Visibility.Visible; Nav(); Foot(true);
            switch (Steps[i].Id)
            {
                case "scan": PageScan(); break; case "stress": PageStress(); break; case "screen": PageScreen(); break; case "keys": PageKeys(); break; case "touch": PageTouch(); break;
                case "audio": PageAudio(); break; case "cam": PageCam(); break; case "ports": PagePorts(); break; case "body": PageBody(); break; default: PageDone(); break;
            }
            if (S.Swell == 2 && Steps[i].Id != "stress")
            { var w = new StackPanel(); w.Children.Add(T("Pin phồng: ngừng kiểm tra", 18, Red, true)); w.Children.Add(T("Rút sạc, tắt máy và không mua khi chưa thay pin. Nếu bấm nhầm, sửa lại ở trang Chạy tải.", 15, null, false, 4)); var pg = ((StackPanel)scroll.Content).Children; pg.Insert(pg.Count > 1 && pg[1] is TextBlock ? 2 : 1, Tone(Box(w), Lv.Fail)); }
        }

        // ---------- mở đầu ----------
        void Home()
        {
            cur = -1; side.Visibility = footBox.Visibility = Visibility.Collapsed;
            var p = Page("Kiểm tra máy cũ trước khi mua", "Không cài gì vào máy, không cần mạng, không ghi hay xóa dữ liệu của người bán.");
            p.HorizontalAlignment = HorizontalAlignment.Center; p.Width = 640; p.Margin = new Thickness(20, 50, 20, 30);
            var s = new StackPanel(); s.Children.Add(T("Bước đầu: quét nhanh", 17, null, true)); s.Children.Add(T("Khoảng 30 giây. Xem cấu hình thật, độ chai pin, sức khỏe ổ cứng và lịch sử lỗi. Thấy lỗi nặng thì dừng luôn, đỡ mất thời gian.", 15, Mut, false, 4, 14));
            s.Children.Add(Hz(Bt("Bắt đầu quét", async () => { await ScanNow(); Go(0); }, true))); p.Children.Add(Box(s, 24));
            s = new StackPanel(); s.Children.Add(T("Sau đó: kiểm tra kỹ", 17, null, true)); s.Children.Add(T("Khoảng 20 phút. App tự chạy tải CPU, RAM, ổ cứng, card đồ họa; sau đó hướng dẫn bạn thử màn hình, phím, loa, camera và cổng. Cuối cùng cho biết nên mua, trả giá hay bỏ.", 15, Mut, false, 4)); p.Children.Add(Box(s));
            if (!Util.IsAdmin())
            {
                s = new StackPanel(); s.Children.Add(T("Nên mở bằng quyền Admin", 17, Amb, true)); s.Children.Add(T("Nếu không, app không đọc được SMART và không đọc thử được ổ cứng. Các phần khác vẫn chạy.", 15, Mut, false, 3, 12));
                s.Children.Add(Hz(Bt("Mở lại bằng quyền Admin", Elevate))); p.Children.Add(Tone(Box(s), Lv.Warn));
            }
            Util.ReportsDir(); p.Children.Add(T(Util.ReportsOnUsb ? "Báo cáo được lưu vào thư mục bao-cao cạnh app." : "USB không ghi được, báo cáo sẽ lưu tạm trên máy này: " + Util.ReportsDir(), 14, Util.ReportsOnUsb ? Mut : Amb, false, 16));
        }
        void Elevate()
        {
            if (S.Checks.Any(c => c.Done && (c.Key != "smart" && c.Key != "battery" || c.Choice != "")) && MessageBox.Show("App sẽ mở lại từ đầu, các mục đã làm phải làm lại (báo cáo cũ vẫn lưu). Tiếp tục?", "Kiểm Định Máy", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            try { if (S.Scanned) SaveQuiet(); Program.Unlock(); Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location) { UseShellExecute = true, Verb = "runas", Arguments = Util.Same.Count == 0 ? "" : "\"--same=" + string.Join("|", Util.Same.ToArray()) + "\"" }); S.Scanned = false; Close(); }
            catch { Program.Lock(0); MessageBox.Show("Chưa được cấp quyền Admin. Bạn vẫn có thể kiểm tra, trừ phần ổ cứng.", "Kiểm Định Máy"); }
        }
        async Task ScanNow()
        {
            side.Visibility = footBox.Visibility = Visibility.Collapsed; var p = Page("Đang quét máy", ""); p.Width = 640; p.HorizontalAlignment = HorizontalAlignment.Center; p.Margin = new Thickness(20, 120, 20, 20);
            var bar = new ProgressBar { Height = 8, Maximum = 1, Margin = new Thickness(0, 18, 0, 10), Foreground = Blue }; var t = T("", 15, Mut); p.Children.Add(bar); p.Children.Add(t);
            var x = new Ctx(); var s = new Session(); busy = true; var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; tm.Tick += (o, e) => { bar.Value = x.Progress; t.Text = x.Live; }; tm.Start();
            try { await Task.Run(() => Scanner.Run(s, x)); } catch (Exception e) { Program.Log(e); s.Scanned = true; s.ScanFindings.Add(new Finding(Lv.Warn, "Quét máy", "Quét chưa trọn vẹn", "Windows trên máy này thiếu thành phần: " + e.Message)); }
            tm.Stop(); busy = false; if (S.Scanned) Carry(S, s); S = s; SaveQuiet();
        }

        // Quét lại giữa chừng: giữ mọi bài đã làm, trừ bài mà phần cứng vừa thay đổi
        static void Carry(Session old, Session s)
        {
            Func<Session, string> gpu = z => string.Join("|", z.Gpus.Select(g => g.Name).OrderBy(n => n).ToArray()) + "\n" + z.HiddenGpu, disk = z => string.Join("|", z.Disks.Where(d => !d.External).Select(d => d.Model + d.Size).OrderBy(n => n).ToArray());
            if (old.Dismissed != "") { if (s.HiddenSoft && s.HiddenGpu == old.Dismissed) s.Dismiss(); else s.Dismissed = ""; }
            bool newGpu = gpu(old) != gpu(s), newDisk = disk(old) != disk(s);
            // Quét lại chỉ được thêm, không được xóa hay hạ mức điều đã thấy. Ngoại lệ: máy công ty đã gỡ (lần này hỏi được thật),
            // và card lỗi 43 mà chính nó đã chạy lại (có khi chỉ do driver; các bài test card sẽ quyết định)
            Func<Finding, string> same = z => System.IO.Path.GetFileName(z.Dev).Replace("dang-test-", "").Replace("sap-may-", "");      // cùng một lần sập, trước và sau khi đổi tên file
            foreach (var o in old.Carry.Where(z => !z.Soft || s.Serial == ""))
            { int at = s.Carry.FindIndex(z => same(z) == same(o)); if (at < 0) s.Carry.Add(o); else if (!o.Soft && s.Carry[at].Soft) s.Carry[at] = o; }
            if (s.Serial == "") s.Serial = old.Serial;
            if (!s.KindSure && (old.HasBat || !s.HasBat)) { s.IsLaptop = old.IsLaptop; s.IsDesktop = old.IsDesktop; s.KindSure = old.KindSure; }
            Func<string, string> num = z => System.Text.RegularExpressions.Regex.Replace(z, @"\d+([.,]\d+)?", "#"); Func<Finding, string> key = z => z.Cat == "Lịch sử lỗi" ? num(z.Title) : z.Title;
            const string igpu = "Chưa test được card tích hợp "; Func<Session, string, int> cards = (z, n) => z.Gpus.Count(g => g.Name == n);
            foreach (var n in old.Gpus.Where(g => !g.IsDiscrete && cards(s, g.Name) < cards(old, g.Name)).Select(g => g.Name).Distinct())
                s.ScanFindings.Add(new Finding(Lv.Info, "Card tích hợp", igpu + n, "Lần quét trước có, lần này không thấy.") { Limit = true, Keep = true });
            old.ScanFindings.RemoveAll(z => z.Title.StartsWith(igpu) && cards(s, z.Title.Substring(igpu.Length)) > 0);
            foreach (var o in old.ScanFindings.Where(z => z.Keep || z.Level == Lv.Fail || z.Level == Lv.Warn && (z.Own && !s.OwnOk || z.Cat == "Lịch sử lỗi" || z.Cat == "Ổ cứng")))
            {
                var q = o; if (q.Dev != "" && s.Gpus.Any(g => g.Dev == q.Dev)) q = new Finding(Lv.Warn, q.Cat, q.Title.Replace("Card đồ họa báo", "Card từng báo"), "Lần quét sau chính card này đã hoạt động lại. Nên chạy tải mức Kỹ.") { Keep = true };
                int at = s.ScanFindings.FindIndex(z => key(z) == key(q)); if (at < 0) s.ScanFindings.Add(q); else if (s.ScanFindings[at].Level < q.Level) s.ScanFindings[at] = q;
            }
            if (s.ScanFindings.Any(z => z.Cat == "Lịch sử lỗi" && (z.Level == Lv.Fail || z.Level == Lv.Warn))) s.ScanFindings.RemoveAll(z => z.Cat == "Lịch sử lỗi" && z.Level == Lv.Pass);
            foreach (var g in old.Gpus.Where(q => q.IsDiscrete && s.Gpus.Count(w => w.Name == q.Name) < old.Gpus.Count(w => w.Name == q.Name) && !s.ScanFindings.Any(z => z.Title.EndsWith("biến mất giữa chừng: " + q.Name))))
                s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Card rời biến mất giữa chừng: " + g.Name, "Lần quét trước có, lần này không thấy. Có thể do chế độ tiết kiệm, hoặc card mất kết nối. Hỏi rõ người bán.") { Keep = true });
            if (old.Late != "" && cards(s, old.Late) <= cards(old, old.Late) && !s.ScanFindings.Any(z => z.Title.EndsWith("biến mất giữa chừng: " + old.Late)))
                s.ScanFindings.Add(new Finding(Lv.Warn, "Card đồ họa", "Card rời biến mất giữa chừng: " + old.Late, "Có lúc thấy card này lúc chạy tải, quét lại thì không. Card có thể mất kết nối, và chưa được test. Hỏi rõ người bán.") { Keep = true });
            Func<Session, string> cfg = z => string.Join("|", z.Specs.Where(r => r.K != "Màn hình chính" && r.K != "Pin" && r.K != "Công suất card tối đa").Select(r => r.K + r.V).OrderBy(r => r).ToArray()); bool newCfg = cfg(old) != cfg(s);
            for (int i = 0; i < s.Checks.Count; i++)
            {
                var c = old.Checks[i]; var n = s.Checks[i];
                if (c.Key == "match" && newCfg) { n.Note = c.Note; continue; }      // cấu hình đổi: phải đối chiếu lại với tin rao
                if (c.Key == "smart" || c.Key == "battery")
                {
                    bool good = c.Key == "smart" && c.Choice == "Mọi ổ đều Good" && !newDisk; if (good) n.Extra.RemoveAll(z => z.Title.StartsWith("Không rõ"));      // người dùng đã xem từng ổ
                    // cảnh báo ở lần trước cũng chỉ được thêm; riêng "không rõ" không phải bằng chứng xấu nên bỏ khi lần này đã đọc được
                    var was = c.Extra.Where(z => z.Level == Lv.Warn).ToList(); if (c.Status == Lv.Warn && c.Head != "") was.Add(new Finding(Lv.Warn, c.Name, c.Head, c.Detail));
                    bool part = c.Key == "battery" && c.Choice == "" && (n.Head.StartsWith("Chưa đọc được hết") || !n.Done && s.Best == 0);      // thấy thêm viên pin chưa đọc được, hoặc pin chỉ còn báo toàn số 0: số liệu cũ không còn đủ
                    if (part && c.Status == Lv.Pass) n.Extra.Add(new Finding(Lv.Info, "Pin", "Lần quét trước: " + c.Head, "Lần này Windows không còn báo đủ số liệu nên phải kiểm lại."));
                    bool fresh = c.Key == "battery" && c.Status == Lv.NA ? !s.Desk : part || n.Done && !(good && n.Head.StartsWith("Không rõ")) || !c.Done || c.Key == "smart" && newDisk;
                    // mục chưa kiểm được vẫn còn đó nếu lần này cũng không đọc được
                    if (!n.Done && !(c.Key == "smart" && newDisk)) n.Extra.AddRange(c.Extra.Where(z => z.Limit && !n.Extra.Any(y => num(y.Title) == num(z.Title))));
                    foreach (var z in was) if (!(n.Done && (z.Title.StartsWith("Không rõ") || z.Title.StartsWith("Chưa xác minh"))) && !(!fresh && z.Title == c.Head) && num(z.Title) != num(n.Head) && !n.Extra.Any(y => num(y.Title) == num(z.Title))) n.Extra.Add(z);
                    if (fresh)
                    { if (c.Past != "") n.Past = c.Past; else if (c.Shown == Lv.Fail && n.Status != Lv.Fail) n.Past = c.Head + ". " + c.Detail; continue; }
                    if (c.Status == Lv.NA) n.Extra.Clear();      // đã chọn máy bàn: số liệu này là của bộ lưu điện
                    c.Extra = n.Extra;      // lần này không đọc được: giữ kết quả cũ nhưng thêm cảnh báo mới
                }
                if (newGpu && (c.Key == "vram" || c.Key == "gpu" || c.Key == "combo") || newDisk && c.Key == "disk")
                { if (c.Shown == Lv.Fail && c.Past == "") c.Past = c.Detail; c.Extra = c.Aged().Where(z => !s.ScanFindings.Any(y => z.Title.StartsWith(y.Title))).ToList(); c.Status = Lv.None; c.Detail = c.Hint = ""; }
                s.Checks[i] = c;
            }
            // ổ trong máy mất kết nối giữa chừng (đếm cả số ổ cùng tên). Không đọc được ổ nào thì là Windows không trả lời, không phải mất ổ
            Func<Session, List<string>> inner = z => z.Disks.Where(d => !d.External).Select(d => d.Model).ToList(); var had = old.Inner ?? inner(old); var now = inner(s); s.Inner = now.Count > 0 ? now : had;
            if (now.Count > 0 && now.Count < had.Count) foreach (var m in had.GroupBy(z => z).Where(z => now.Count(y => y == z.Key) < z.Count()).Select(z => "Ổ cứng biến mất giữa chừng: " + z.Key))
                if (!s.ScanFindings.Any(z => z.Title == m)) s.ScanFindings.Add(new Finding(Lv.Warn, "Ổ cứng", m, "Lần quét trước có, lần này không thấy. Ổ, cáp hoặc khe cắm có thể sắp hỏng.") { Keep = true });
            if (!s.Desk && s.Bats > 0 && s.Bats < old.Bats) s.ScanFindings.Add(new Finding(Lv.Warn, "Pin", "Một viên pin biến mất giữa chừng", "Lần quét trước có " + old.Bats + " viên, lần này còn " + s.Bats + ". Pin lỏng, chết hoặc vừa bị tháo.") { Keep = true });
            if (s.Bats == 0) s.Bats = old.Bats; if (s.Best < 0 || old.Best > 0 && old.Best < s.Best) s.Best = old.Best;
            if (s.Desk) s.Specs.RemoveAll(r => r.K == "Pin");      // số liệu của bộ lưu điện
            s.Started = old.Started; s.Price = old.Price; s.Charged = old.Charged; s.ChargeFull = old.ChargeFull; s.NeedCharge = old.NeedCharge; s.Swell = old.Swell;
        }

        // Người dùng tự chấm pin; nếu Windows không biết loại máy thì câu trả lời này cũng cho biết đó là laptop hay máy bàn
        void SetBattery(Lv lv, string h)
        {
            var bt = S.C("battery"); bt.Status = lv; bt.Head = bt.Choice = h; bt.Detail = "Người dùng tự xem."; bt.Hint = ""; if (S.KindSure) return;
            S.IsDesktop = lv == Lv.NA; S.IsLaptop = !S.IsDesktop; if (!S.IsDesktop) return; S.Specs.RemoveAll(r => r.K == "Pin"); bt.Extra.Clear(); S.C("ports").Extra.Clear();
            var bd = S.C("body"); S.Swell = 0; if (bd.Choice.StartsWith("Pin phồng")) { bd.Status = Lv.None; bd.Choice = bd.Head = ""; }      // không có pin thì không thể phồng
        }

        // ---------- 1. Cấu hình ----------
        void PageScan()
        {
            var v = S.Judge(); var p = Page(S.Title, ""); var bad = S.Carry.Concat(S.ScanFindings).ToList(); var sm = S.C("smart");
            var bt = S.C("battery"); foreach (var c in new[] { sm, bt }) { if (c.Past != "") bad.Add(new Finding(Lv.Fail, c.Name, c.Name + ": đã lỗi ở lần quét trước", c.Past)); if (c.Head != "") bad.Add(new Finding(c.Status == Lv.None || c.Title != c.Head ? Lv.Info : c.Status, c.Name, c.Title, S.Say(c))); bad.AddRange(c.Extra); }
            int f = bad.Count(q => q.Level == Lv.Fail), w = bad.Count(q => q.Level == Lv.Warn); var l = new StackPanel();
            bool own = bad.Any(q => q.Own), gap; var less = new[] { "CPU", "RAM", "Card|card đồ họa", "Ổ|ổ cứng" }.Where(k => !S.Specs.Any(r => r.K.StartsWith(k.Split('|')[0]))).Select(k => k.Split('|').Last()).ToArray(); gap = sm.Status == Lv.None || bt.Status == Lv.None || less.Length > 0 || !S.OwnOk; l.Children.Add(T(S.Swell == 2 ? "Pin phồng, không nên mua" : f > 0 ? "Có " + f + " lỗi nặng, không nên mua" : own ? "Chưa được trả tiền: cần xác minh chủ máy" : w > 0 ? "Có " + w + " điểm cần chú ý" : gap ? "Chưa thấy lỗi, nhưng còn mục chưa đọc được" : "Quét nhanh chưa thấy lỗi", 19, S.Swell == 2 || f > 0 || own ? Red : w > 0 ? Amb : gap ? Blue : Grn, true, 0, 4));
            foreach (var q in bad.OrderByDescending(q => q.Level == Lv.Pass || q.Level == Lv.NA ? 0 : q.Level == Lv.Info ? 1 : (int)q.Level + 2)) l.Children.Add(FindingRow(q.Level, q.Title, q.Detail)); p.Children.Add(Box(l));
            foreach (var q in S.Carry.ToArray())      // mỗi lần sập xác nhận riêng, để không bỏ nhầm lần chắc chắn
            {
                var z = q; var k = new StackPanel(); k.Children.Add(T(z.Title, 17, null, true, 0, 10)); Action<bool> no = del => { Util.CrashForget(z, del); S.Carry.Remove(z); SaveQuiet(); Go(0); };
                if (z.Soft) k.Children.Add(Wr(Bt("Đúng là máy này", () => { Util.Same.Add(System.IO.Path.GetFileName(z.Dev)); S.Carry[S.Carry.IndexOf(z)] = Util.JournalCheck(S.Serial).FirstOrDefault(y => y.Dev == z.Dev) ?? z; SaveQuiet(); Go(0); }), Bt("Máy này, nhưng do tôi tự tắt", () => no(true)), Bt("Không phải máy này", () => no(false))));
                else k.Children.Add(Wr(Bt("Lần đó do tôi tự tắt máy, bỏ qua", () => no(true)))); p.Children.Add(Box(k));
            }
            var act = Wr(Bt("Quét lại", async () => { await ScanNow(); Go(0); })); act.Margin = new Thickness(0, 16, 0, -10);
            if (sm.Status == Lv.None && !Util.IsAdmin()) act.Children.Insert(0, Wr(Bt("Mở lại bằng quyền Admin để đọc ổ cứng", Elevate)));
            if (S.HiddenSoft) act.Children.Add(Wr(Bt("Máy này không có card đó, bỏ qua", () => { S.Dismiss(); SaveQuiet(); Go(0); })));
            var pass = S.ScanFindings.FirstOrDefault(q => q.Cat == "BIOS" && q.Level == Lv.Warn);
            if (pass != null) act.Children.Add(Wr(Bt("Đã xem BIOS: Admin Password ghi Not Set", () => { pass.Level = Lv.Info; pass.Title = "Đã xem BIOS, không đặt mật khẩu Admin"; pass.Detail = "Người dùng tự xem."; SaveQuiet(); Go(0); }))); p.Children.Add(act);
            if (!S.KindSure && bt.Done && bt.Choice == "")
            {
                var k = new StackPanel(); k.Children.Add(T("Máy này là laptop hay máy bàn?", 17, null, true)); k.Children.Add(T("Windows khai là máy bàn nhưng lại thấy có pin. Máy bàn cắm bộ lưu điện cũng bị như vậy.", 15, Mut, false, 3, 10));
                k.Children.Add(Wr(Bt("Laptop" + (S.IsLaptop ? " (đã chọn)" : ""), () => { S.IsLaptop = true; S.IsDesktop = false; SaveQuiet(); Go(0); }), Bt("Máy bàn, không có pin", () => { SetBattery(Lv.NA, "Máy bàn, không có pin"); SaveQuiet(); Go(0); }))); p.Children.Add(Box(k));
            }
            if (S.Desk && bt.Status == Lv.NA && bt.Choice != "")
            {
                var k = new StackPanel(); k.Children.Add(T("Đã chọn: máy bàn, không có pin", 17, null, true, 0, 10));
                k.Children.Add(Wr(Bt(S.KindSure ? "Tôi chọn nhầm" : "Tôi chọn nhầm, đây là laptop", () => { bt.Status = Lv.None; bt.Choice = bt.Detail = ""; bt.Head = "Chưa kiểm pin"; if (!S.KindSure) { S.IsDesktop = false; S.IsLaptop = true; } SaveQuiet(); Go(0); }))); p.Children.Add(Box(k));
            }
            else if (S.Swell != 2 && (bt.Status == Lv.None || bt.Choice != ""))      // tự chấm thì vẫn sửa lại được nếu bấm nhầm
            {
                var k = new StackPanel(); k.Children.Add(T("Tự kiểm pin", 17, null, true)); k.Children.Add(T(S.KeepPlug != "" ? S.KeepPlug : (S.IsLaptop ? "Rút" : "Nếu là laptop: rút") + " sạc 5 phút, mở video. Tụt quá 5% là pin yếu.", 15, Mut, false, 3, 10)); Action<Lv, string> set = (lv, h) => { SetBattery(lv, h); Go(0); };
                k.Children.Add(Wr(Bt("Pin ổn", () => set(Lv.Pass, "Pin ổn")), Bt("Tụt nhanh", () => set(Lv.Warn, "Pin yếu, tụt nhanh")), Bt("Laptop mất pin", () => set(Lv.Warn, Session.NoBat)))); if (!S.KindSure || S.Desk) ((WrapPanel)k.Children[2]).Children.Add(Wr(Bt("Máy bàn, không có pin", () => set(Lv.NA, "Máy bàn, không có pin")))); p.Children.Add(Box(k));
            }
            if (bt.Done && bt.Choice == "" && S.HasBat && S.IsLaptop && S.Swell != 2 && !S.WeakBat)      // pin thay hay khai như mới: dùng thử vẫn hơn số liệu
            {
                const string bad5 = "Pin tụt nhanh khi dùng thử"; bool on = bt.Extra.Any(z => z.Title == bad5); var k = new StackPanel(); k.Children.Add(T("Dùng thử pin", 17, null, true)); k.Children.Add(T(S.KeepPlug != "" ? S.KeepPlug : "Rút sạc 5 phút, mở video. Tụt quá 5% là pin yếu, dù số liệu ở trên vẫn đẹp.", 15, Mut, false, 3, 10));
                k.Children.Add(Wr(Bt(on ? "Bỏ ghi nhận pin tụt nhanh" : "Pin tụt nhanh", () => { if (on) bt.Extra.RemoveAll(z => z.Title == bad5); else bt.Extra.Add(new Finding(Lv.Warn, "Pin", bad5, "Người dùng tự xem. Nên tính tiền thay pin khi trả giá.")); SaveQuiet(); Go(0); }))); p.Children.Add(Box(k));
            }
            if (sm.Status == Lv.None && Util.IsAdmin() || sm.Choice != "" || sm.Status == Lv.Warn && sm.Head.StartsWith("Không rõ"))
            {
                var k = new StackPanel(); k.Children.Add(T("Tự kiểm ổ cứng", 17, null, true)); k.Children.Add(T("Mở CrystalDiskInfo nếu có sẵn trên USB rồi xem đủ từng ổ trong máy" + string.Concat(S.Disks.Where(d => !d.External).Select(d => "; " + d.Model).ToArray()) + ". Chữ Good màu xanh là tốt, Caution hoặc Bad là lỗi.", 15, Mut, false, 3, 10));
                k.Children.Add(Wr(Bt("Mọi ổ đều Good", () => { sm.Choice = "Mọi ổ đều Good"; sm.Extra.RemoveAll(z => z.Title.StartsWith("Không rõ")); sm.Status = Lv.Pass; sm.Head = "Ổ cứng khỏe"; sm.Detail = "Người dùng xem bằng CrystalDiskInfo."; Go(0); }), Bt("Caution hoặc Bad", () => { sm.Choice = "Caution hoặc Bad"; sm.Status = Lv.Fail; sm.Head = "Ổ cứng có lỗi"; sm.Detail = "Người dùng xem bằng CrystalDiskInfo."; Go(0); }), Bt("Không xem được", () => { sm.Choice = "Không xem được"; sm.Status = Lv.Warn; sm.Head = "Chưa xác minh được sức khỏe ổ cứng"; sm.Detail = "Tính sẵn tiền thay ổ khi trả giá."; Go(0); }))); p.Children.Add(Box(k)); Extras(p);
            }
            l = new StackPanel(); l.Children.Add(T("Cấu hình thật của máy", 17, null, true, 0, 6)); foreach (var r in S.Specs) l.Children.Add(Kv(r.K, r.V)); if (S.Specs.Count == 0) l.Children.Add(T("Windows trên máy này không cho đọc cấu hình.", 15, Amb)); p.Children.Add(Box(l));
            if (less.Length > 0) { tried = () => false; lack = () => "App chưa đọc được: " + string.Join(", ", less) + ".\n\nBạn đã tự đối chiếu phần này với tin rao bằng cách khác chưa (Task Manager, tem máy)?"; }
            Judge(p, "match", "Cấu hình này có đúng như tin rao không?", "Đúng tin rao|p", "Khác chút ít|w", "Sai cấu hình|f");
        }

        // Khối chấm điểm dùng chung cho các bước thủ công. Mỗi lựa chọn: "chữ trên nút|p (tốt), w (trừ tiền), f (không nên mua), n (không có)"
        void Judge(StackPanel p, string key, string ask, params string[] options)
        {
            var c = S.C(key); var l = new StackPanel(); l.Children.Add(T(ask, 17, null, true, 0, 10)); var note = new TextBox { Text = c.Note, FontSize = 15, Padding = new Thickness(8), MinHeight = 40, TextWrapping = TextWrapping.Wrap };
            System.Windows.Automation.AutomationProperties.SetName(note, "Ghi chú"); var bs = new List<Tuple<Button, Lv>>(); var did = tried; var miss = lack;
            Action paint = () => { foreach (var t in bs) { bool on = c.Choice == (string)t.Item1.Content; t.Item1.Background = on ? Col(t.Item2) : Wht; t.Item1.Foreground = on ? Wht : Ink; t.Item1.BorderBrush = on ? Col(t.Item2) : B("#B9C4CF"); } };
            var w = new WrapPanel();
            foreach (var op in options)
            {
                string s = op.Split('|')[0]; char z = op[op.Length - 1]; Lv lv = z == 'p' ? Lv.Pass : z == 'w' ? Lv.Warn : z == 'f' ? Lv.Fail : Lv.NA;
                var b = Bt(s, () =>
                {
                    if (lv == Lv.Pass && did != null && !did() && MessageBox.Show(miss != null ? miss() : "Bạn chưa thử xong mục này trong app. Vẫn chấm là tốt?", "Kiểm Định Máy", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
                    int was = S.Swell; if (key == "body") { if (s.StartsWith("Pin phồng")) S.Swell = 2; else if (c.Choice.StartsWith("Pin phồng")) S.Swell = 1; }
                    c.Status = lv; c.Choice = s; c.Head = lv == Lv.Pass || lv == Lv.NA ? "" : c.Name + ": " + s.Substring(0, 1).ToLower() + s.Substring(1); paint(); Nav(); Foot(true); SaveQuiet(); if (was != S.Swell && Math.Max(was, S.Swell) == 2) { Go(cur); return; }
                    if (lv == Lv.Warn || lv == Lv.Fail) note.Focus(); else if (key != "match") { int at = cur; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; t.Tick += (o, e) => { t.Stop(); if (cur == at) Go(cur + 1); }; t.Start(); }
                }); b.Margin = new Thickness(0, 0, 10, 10); bs.Add(Tuple.Create(b, lv)); w.Children.Add(b);
            }
            paint(); l.Children.Add(w); l.Children.Add(T("Ghi chú để trả giá (không bắt buộc)", 14, Mut, false, 2, 4)); note.TextChanged += (s, e) => c.Note = note.Text; l.Children.Add(note); p.Children.Add(Box(l));
        }

        // ---------- 2. Chạy tải ----------
        int level = 1;
        void PageStress()
        {
            var p = Page("Chạy tải", "App ép từng linh kiện chạy hết sức rồi đối chiếu kết quả. Chỉ cần sai một lần là báo lỗi. Quạt kêu to là bình thường."); Native.POWER pw; bool bat = Native.GetSystemPowerStatus(out pw) && pw.AC == 0;
            var rows = rowsPanel = new StackPanel(); var live = new Dictionary<string, TextBlock>(); var bars = new Dictionary<string, ProgressBar>(); var marks = new Dictionary<string, Border>();
            foreach (var k in StressPlan.Keys)
            {
                var c = S.C(k); var g = new Grid { Margin = new Thickness(0, 8, 0, 8) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var m = new Border { Child = Mark(c.Shown) }; marks[k] = m; g.Children.Add(m); var t = T(c.Detail == "" ? "Chưa chạy" : S.Say(c), 14, c.Status == Lv.Fail ? Red : Mut, false, 1); live[k] = t;
                var b = new ProgressBar { Height = 6, Maximum = 1, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed, Foreground = Blue }; bars[k] = b; var s = new StackPanel(); s.Children.Add(T(c.Name, 15, null, true)); s.Children.Add(t); if (c.Past != "") s.Children.Add(T("Đã lỗi ở lần chạy trước: " + c.Past, 14, Red, true, 1)); foreach (var e in c.Extra) s.Children.Add(T(e.Title, 14, Col(e.Level), true, 1)); s.Children.Add(b); Grid.SetColumn(s, 1); g.Children.Add(s);
                string kk = k; if (!busy && c.Detail != "") { var r = Bt("Chạy lại", () => RunStress(new[] { kk }, live, bars, marks)); r.MinHeight = 34; r.FontSize = 14; r.Margin = new Thickness(12, 0, 0, 0); r.VerticalAlignment = VerticalAlignment.Top; Grid.SetColumn(r, 2); g.Children.Add(r); } rows.Children.Add(g);
            }
            if (!Util.IsAdmin() && !S.C("disk").Done) { var ab = Hz(Bt("Mở lại bằng quyền Admin để test cả ổ cứng", Elevate)); ab.Margin = new Thickness(0, 14, 0, 0); ab.IsEnabled = !busy; adminBar = ab; p.Children.Add(ab); }
            var left = StressPlan.Keys.Where(k => !S.C(k).Done).ToArray(); top = new StackPanel();
            if (bat) top.Children.Add(T("Máy đang chạy pin. Cắm sạc trước khi chạy, nếu không CPU và card sẽ chạy yếu và kết quả không đúng.", 15, Red, true, 0, 12));
            var opt = new StackPanel { Margin = new Thickness(0, 0, 0, 12) }; string[] n = { "Nhanh", "Tiêu chuẩn", "Kỹ" }, d = { "khi người bán đang vội", "nên chọn", "khi máy đắt tiền hoặc vừa cài lại Windows" };
            for (int i = 0; i < 3; i++) { int z = i; var r = new RadioButton { Content = n[i] + ", khoảng " + Math.Round(StressPlan.Total(i) / 60.0) + " phút (" + d[i] + ")", IsChecked = level == i, FontSize = 15, Margin = new Thickness(0, 4, 0, 4), VerticalContentAlignment = VerticalAlignment.Center, GroupName = "lv" }; r.Checked += (s, e) => level = z; opt.Children.Add(r); }
            top.Children.Add(opt); bool again = left.Length == 0; top.Children.Add(Wr(Bt(again ? "Chạy lại tất cả" : left.Length < StressPlan.Keys.Length ? "Chạy tiếp " + left.Length + " bài còn lại" : "Bắt đầu chạy tải", () => RunStress(again ? StressPlan.Keys : left, live, bars, marks), !again)));
            if (S.Swell == 2 || S.AskSwell)
            {
                // an toàn trước đã: không làm nóng máy có pin phồng
                Button act2 = null; top.Children.Clear(); Action<int> sw = z => { S.Swell = z; var bd = S.C("body"); if (z == 1 && bd.Choice.StartsWith("Pin phồng")) { bd.Status = Lv.None; bd.Choice = bd.Head = ""; } SaveQuiet(); Go(cur); };
                if (S.Swell == 0) { top.Children.Add(T("Trước tiên: pin có bị phồng không?", 17, null, true)); top.Children.Add(T("Đặt máy lên mặt phẳng và nhìn ngang. Đáy bị cong, touchpad hoặc bàn phím bị đội lên, nắp không khép kín là pin phồng.", 15, Mut, false, 4, 12)); var sb = Wr(Bt("Không phồng", () => sw(1), true), Bt("Có phồng", () => sw(2))); if (!S.KindSure) sb.Children.Add(Wr(Bt("Máy bàn, không có pin", () => { SetBattery(Lv.NA, "Máy bàn, không có pin"); SaveQuiet(); Go(cur); }))); top.Children.Add(sb); }
                else { if (!S.KindSure) act2 = Bt("Máy bàn, không có pin", () => { SetBattery(Lv.NA, "Máy bàn, không có pin"); SaveQuiet(); Go(cur); }); top.Children.Add(T("Pin phồng: không chạy tải", 18, Red, true)); top.Children.Add(T("Chạy nóng có thể gây cháy. Rút sạc, tắt máy và không mua khi chưa thay pin.", 15, null, false, 4, 12)); var wr = Wr(Bt("Tôi bấm nhầm, pin không phồng", () => sw(1))); if (act2 != null) wr.Children.Add(Wr(act2)); top.Children.Add(wr); }
                foreach (var g in rows.Children.OfType<Grid>()) foreach (var b in g.Children.OfType<Button>()) b.IsEnabled = false;
            }
            var tb = Box(top); if (S.Swell == 2) Tone(tb, Lv.Fail); p.Children.Add(tb); p.Children.Add(Box(rows)); meanwhile = new StackPanel(); meanwhile.Children.Add(T("Trong lúc chờ, xem ngoại hình máy", 17, null, true, 0, 6)); meanwhile.Children.Add(BodyList()); var mb = Box(meanwhile); mb.Visibility = Visibility.Collapsed; p.Children.Add(mb); Extras(p);
        }
        StackPanel top, rowsPanel, meanwhile, adminBar;
        void Extras(StackPanel p)
        {
            string d = System.IO.Path.Combine(Util.ExeDir, "tools"); if (!Directory.Exists(d)) return; var l = new List<string>();
            try { foreach (var n in new[] { "OCCT*.exe", "HWiNFO64.exe", "DiskInfo64.exe", "GPU-Z*.exe" }) l.AddRange(Directory.GetFiles(d, n, SearchOption.AllDirectories).Take(1)); } catch { }
            if (l.Count == 0) return; var s = new StackPanel(); s.Children.Add(T("Công cụ thêm trên USB", 17, null, true, 0, 8)); s.Children.Add(Wr(l.Select(f => (UIElement)Bt(System.IO.Path.GetFileNameWithoutExtension(f), () => { try { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); } catch { } })).ToArray())); p.Children.Add(Box(s));
        }
        async void RunStress(string[] keys, Dictionary<string, TextBlock> live, Dictionary<string, ProgressBar> bars, Dictionary<string, Border> marks)
        {
            if (busy || S.Swell == 2 || S.AskSwell) return; busy = true; run = new Ctx(); var x = run; Nav(); Foot(true); string now = ""; int idx = 0; int lv = level; double total = keys.Sum(k => StressPlan.Sec(k, lv)), done = 0;
            if (adminBar != null) adminBar.Visibility = Visibility.Collapsed;
            top.Children.Clear(); var hd = T("", 17, null, true); var all = new ProgressBar { Height = 8, Maximum = 1, Margin = new Thickness(0, 10, 0, 12), Foreground = Blue }; top.Children.Add(hd); top.Children.Add(all);
            Button stop = null; stop = Bt("Dừng", () => { x.Cancel = true; stop.IsEnabled = false; stop.Content = "Đang dừng..."; }); top.Children.Add(Hz(stop)); ((Border)meanwhile.Parent).Visibility = Visibility.Visible; scroll.ScrollToTop();
            foreach (var g in rowsPanel.Children.OfType<Grid>()) foreach (var b in g.Children.OfType<Button>()) b.IsEnabled = false;
            var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            tm.Tick += (s, e) => { if (now == "") return; double q = Math.Min(1, x.Progress), sec = StressPlan.Sec(now, lv); live[now].Text = x.Live; bars[now].Value = q; all.Value = (done + q * sec) / total; int rest = (int)(total - done - q * sec); hd.Text = "Bài " + (idx + 1) + "/" + keys.Length + ", còn khoảng " + (rest >= 60 ? (rest + 30) / 60 + " phút" : Math.Max(1, rest) + " giây"); };
            tm.Start(); Native.SetThreadExecutionState(0x80000003); SaveQuiet();
            try
            {
            for (; idx < keys.Length && !x.Cancel; idx++)
            {
                string k = keys[idx]; now = k; x.Progress = 0; x.Live = "Đang chuẩn bị"; live[k].Foreground = Ink; bars[k].Visibility = Visibility.Visible;
                await Task.Run(() => StressPlan.RunOne(S, k, StressPlan.Sec(k, lv), x)); now = ""; done += StressPlan.Sec(k, lv);
                var c = S.C(k); bars[k].Visibility = Visibility.Collapsed; live[k].Text = S.Say(c); live[k].Foreground = c.Status == Lv.Fail ? Red : Mut; marks[k].Child = Mark(c.Shown); SaveQuiet();
            }
            }
            catch (Exception e) { Program.Log(e); }
            finally { tm.Stop(); Native.SetThreadExecutionState(0x80000000); busy = false; run = null; }
            Go(cur); System.Media.SystemSounds.Asterisk.Play();
        }

        // ---------- 10. Kết luận ----------
        void PageDone()
        {
            var v = S.Judge(); var p = Page("Kết luận", ""); var l = new StackPanel(); l.Children.Add(T(v.Title, 30, Col(v.Level), true)); l.Children.Add(T(v.Text, 16, null, false, 4)); var bx = Tone(Box(l), v.Level); bx.BorderThickness = new Thickness(2); p.Children.Add(bx);
            var bad = S.AllFindings().Where(f => f.Level == Lv.Fail || f.Level == Lv.Warn).OrderByDescending(f => f.Level).ToList();
            if (bad.Count > 0) { l = new StackPanel(); l.Children.Add(T(v.Level == Lv.Fail ? "Lý do" : bad.Any(f => f.Cat == "BIOS") ? "Cần chú ý" : "Dùng để trả giá", 17, null, true, 0, 4)); foreach (var f in bad) l.Children.Add(FindingRow(f.Level, f.Title, f.Detail)); p.Children.Add(Box(l)); }
            if (v.Missing.Count > 0)
            {
                l = new StackPanel(); l.Children.Add(T("Chưa kiểm tra", 17, null, true, 0, 8)); var w = new WrapPanel();
                foreach (var c in v.Missing) { var k = c; var b = Bt(c.Name, () => Go(Array.FindIndex(Steps, t => t.Keys.Contains(k.Key)))); b.Margin = new Thickness(0, 0, 10, 10); w.Children.Add(b); }
                l.Children.Add(w); l.Children.Add(T("Bấm vào mục để làm ngay.", 14, Mut)); p.Children.Add(Box(l));
            }
            l = new StackPanel(); l.Children.Add(T("Giá người bán đưa ra (không bắt buộc)", 15, Mut, false, 0, 4)); var tb = new TextBox { Text = S.Price, FontSize = 15, Padding = new Thickness(8), Width = 260, HorizontalAlignment = HorizontalAlignment.Left }; tb.TextChanged += (s, e) => S.Price = tb.Text; l.Children.Add(tb);
            var bt = Wr(Bt("Xem báo cáo", () => OpenReport(false), true), Bt("Mở thư mục báo cáo", () => OpenReport(true)), Bt("Kiểm máy từ đầu", () => { if (MessageBox.Show("Bắt đầu lại? Báo cáo hiện tại vẫn được lưu.", "Kiểm Định Máy", MessageBoxButton.YesNo) == MessageBoxResult.Yes) { SaveQuiet(); S = new Session(); Home(); } })); bt.Margin = new Thickness(0, 14, 0, 0); l.Children.Add(bt); p.Children.Add(Box(l)); SaveQuiet();
        }
        void OpenReport(bool folder)
        {
            string f = ""; try { f = Report.Save(S); Process.Start(folder ? new ProcessStartInfo("explorer.exe", "/select,\"" + f + "\"") : new ProcessStartInfo(f) { UseShellExecute = true }); }
            catch (Exception e) { MessageBox.Show("Không mở được báo cáo. File nằm ở:\n" + (f == "" ? Util.ReportsDir() : f) + "\n\n" + e.Message, "Kiểm Định Máy"); }
        }
    }
}
