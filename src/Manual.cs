// Các bước người dùng tự thử: màn hình, phím, touchpad, loa/mic, camera, cổng, ngoại hình.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace KiemDinh
{
    public partial class MainWindow
    {
        static UIElement Bullets(params string[] s) { var p = new StackPanel(); foreach (var t in s) { var g = new Grid { Margin = new Thickness(0, 3, 0, 3) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.Children.Add(T("•", 15, Mut)); var x = T(t); Grid.SetColumn(x, 1); g.Children.Add(x); p.Children.Add(g); } return p; }

        // ---------- Màn hình ----------
        void PageScreen()
        {
            var p = Page("Màn hình", "Tăng độ sáng tối đa, lau sạch màn rồi bấm nút bên dưới. Màn hình sẽ lần lượt hiện từng màu."); var l = new StackPanel();
            l.Children.Add(Bullets("Nền đen: tìm chấm sáng, vệt sáng ở viền (hở sáng).", "Nền trắng: tìm chấm đen, đốm ố, vùng ngả vàng.", "Đỏ, xanh lá, xanh dương: tìm điểm khác màu.", "Dải xám: các bậc phải đều, không sọc, không nháy."));
            var b = Hz(Bt("Bắt đầu thử màn hình", ScreenTest, true)); b.Margin = new Thickness(0, 12, 0, 0); l.Children.Add(b); p.Children.Add(Box(l)); bool ran = false; screenDone = () => ran = true; tried = () => ran; Judge(p, "screen", "Màn hình thế nào?", "Tốt|p", "Hở sáng nhẹ, 1-2 điểm chết|w", "Sọc, ố, nhiều điểm chết|f");
        }
        Action screenDone;
        void ScreenTest()
        {
            var w = new Window { Owner = this, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Background = Brushes.Black, Cursor = Cursors.None, WindowStartupLocation = WindowStartupLocation.Manual, Left = Left + 50, Top = Top + 50, Title = "Thử màn hình" };
            var tip = new TextBlock { Foreground = Brushes.White, Background = B("#CC000000"), FontSize = 20, Padding = new Thickness(18, 10, 18, 10), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 60) }; var g = new Grid(); g.Children.Add(tip); w.Content = g;
            var grad = new DrawingBrush(); var dg = new DrawingGroup(); for (int i = 0; i < 32; i++) dg.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb((byte)(i * 255 / 31), (byte)(i * 255 / 31), (byte)(i * 255 / 31))), null, new RectangleGeometry(new Rect(i, 0, 1.02, 1)))); grad.Drawing = dg; grad.Stretch = Stretch.Fill;
            var c = new Brush[] { Brushes.Black, Brushes.White, Brushes.Red, Brushes.Lime, Brushes.Blue, Brushes.Gray, grad }; string[] n = { "Đen", "Trắng", "Đỏ", "Xanh lá", "Xanh dương", "Xám", "Dải xám" }; int k = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) }; t.Tick += (s, e) => { t.Stop(); tip.Visibility = Visibility.Hidden; };
            Action<int> go = d => { k += d; if (k < 0) k = 0; if (k >= c.Length) { screenDone(); w.Close(); return; } w.Background = c[k]; tip.Text = n[k] + " (" + (k + 1) + "/" + c.Length + ").  Bấm chuột hoặc phím cách: màu tiếp.  Esc: thoát"; tip.Visibility = Visibility.Visible; t.Stop(); t.Start(); };
            w.MouseLeftButtonDown += (s, e) => go(1); w.MouseRightButtonDown += (s, e) => go(-1); w.KeyDown += (s, e) => { if (e.Key == Key.Escape) w.Close(); else go(e.Key == Key.Left ? -1 : 1); }; w.Loaded += (s, e) => { w.WindowState = WindowState.Maximized; w.Activate(); }; go(0); w.ShowDialog(); t.Stop();
        }

        // ---------- Bàn phím ----------
        class KeyCap { public Border Box; public bool Hit, Down; public DateTime Up; public string Name; }
        void PageKeys()
        {
            var p = Page("Bàn phím", "Bấm lần lượt từng phím. Phím nhận được sẽ chuyển xanh. Phím máy không có thì bỏ qua."); var l = new StackPanel(); var can = new StackPanel(); var caps = new Dictionary<int, KeyCap>();
            // mỗi hàng: tên|scancode|độ rộng ; mã +256 là phím mở rộng
            string[] rows = {
                "Esc|1|1;F1|59|1;F2|60|1;F3|61|1;F4|62|1;F5|63|1;F6|64|1;F7|65|1;F8|66|1;F9|67|1;F10|68|1;F11|87|1;F12|88|1;PrtSc|311|1.2;Ins|338|1;Del|339|1;Home|327|1;End|335|1;PgUp|329|1",
                "`|41|1;1|2|1;2|3|1;3|4|1;4|5|1;5|6|1;6|7|1;7|8|1;8|9|1;9|10|1;0|11|1;-|12|1;=|13|1;Backspace|14|2.2;Num|325|1;/|309|1;*|55|1;-|74|1",
                "Tab|15|1.5;Q|16|1;W|17|1;E|18|1;R|19|1;T|20|1;Y|21|1;U|22|1;I|23|1;O|24|1;P|25|1;[|26|1;]|27|1;\\|43|1.7;7|71|1;8|72|1;9|73|1;+|78|1",
                "Caps|58|1.8;A|30|1;S|31|1;D|32|1;F|33|1;G|34|1;H|35|1;J|36|1;K|37|1;L|38|1;;|39|1;'|40|1;Enter|28|2.4;4|75|1;5|76|1;6|77|1;PgDn|337|1",
                "Shift|42|2.3;Z|44|1;X|45|1;C|46|1;V|47|1;B|48|1;N|49|1;M|50|1;,|51|1;.|52|1;/|53|1;Shift|54|1.9;↑|328|1;1|79|1;2|80|1;3|81|1;Enter|284|1",
                "Ctrl|29|1.5;Win|347|1.2;Alt|56|1.2;Cách|57|5.6;Alt|312|1.2;Menu|349|1.2;Ctrl|285|1.4;←|331|1;↓|336|1;→|333|1;0|82|1;.|83|1" };
            double u = 36;
            foreach (var r in rows)
            {
                var h = new StackPanel { Orientation = Orientation.Horizontal };
                foreach (var raw in r.Replace(";;|", ";SEMI|").Split(';'))
                {
                    var f = raw.Split('|'); string nm = f[0] == "SEMI" ? ";" : f[0]; double wd = double.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture);
                    var b = new Border { Width = u * wd, Height = 38, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(5), Background = Bg, BorderBrush = B("#B9C4CF"), BorderThickness = new Thickness(1), Child = new TextBlock { Text = nm, FontSize = nm.Length > 3 ? 11 : 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                    caps[int.Parse(f[1])] = new KeyCap { Box = b, Name = nm }; h.Children.Add(b);
                }
                can.Children.Add(h);
            }
            l.Children.Add(new Viewbox { Child = can, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left }); var st = T("Đã nhận 0 phím", 15, null, true, 8); var warn = T("", 15, Amb, true, 2); l.Children.Add(st); l.Children.Add(warn);
            l.Children.Add(T("Trong lúc ở trang này, phím chỉ dùng để thử, kể cả phím Windows và Alt+Tab. Dùng chuột để chuyển trang. F1 đến F12 không sáng thì giữ Fn rồi bấm lại. Riêng phím Fn không hiện; thử bằng cách bấm Fn + tăng giảm độ sáng.", 14, Mut, false, 6)); p.Children.Add(Box(l));
            var dbl = new HashSet<string>(); IntPtr hook = IntPtr.Zero; Native.HookProc proc = null;
            proc = (code, w, lp) =>
            {
                if (code >= 0 && IsActive && !(Keyboard.FocusedElement is TextBox))
                {
                    int vk = Marshal.ReadInt32(lp), sc = Marshal.ReadInt32(lp, 4), fl = Marshal.ReadInt32(lp, 8); int id = (sc & 255) | ((fl & 1) != 0 ? 256 : 0); bool up = (fl & 128) != 0;
                    if (id == 69 || vk == 0x90) id = 325; if (id == 310) id = 54; if (id == 84) id = 311; KeyCap k;
                    if (caps.TryGetValue(id, out k))
                    {
                        var now = DateTime.UtcNow; if (!up && !k.Down && k.Hit && (now - k.Up).TotalMilliseconds < 45) dbl.Add(k.Name);
                        if (up) k.Up = now; k.Down = !up; k.Hit = true; k.Box.Background = up ? Grn : B("#F2B33D"); ((TextBlock)k.Box.Child).Foreground = up ? Wht : Ink;
                    }
                    st.Text = "Đã nhận " + caps.Values.Count(z => z.Hit) + " phím"; if (dbl.Count > 0) warn.Text = "Nghi phím bị nhảy đúp: " + string.Join(", ", dbl.ToArray()) + ". Gõ lại chậm vài lần để chắc.";
                    return (IntPtr)1;
                }
                return Native.CallNextHookEx(hook, code, w, lp);
            };
            hook = Native.SetWindowsHookEx(13, proc, Native.GetModuleHandle(null), 0); if (hook == IntPtr.Zero) { st.Text = "App không bắt được phím trên máy này. Đừng kết luận phím liệt: mở Notepad gõ thử từng phím."; st.Foreground = Amb; }
            l.Background = Brushes.Transparent; l.MouseLeftButtonDown += (s, e) => { Keyboard.ClearFocus(); scroll.Focus(); }; 
            // phím số bên phải và vài phím phụ không phải máy nào cũng có: chỉ đòi cụm phím số khi đã thấy máy có
            var pad = new HashSet<int> { 325, 309, 55, 74, 78, 71, 72, 73, 75, 76, 77, 79, 80, 81, 82, 83, 284 }; var opt = new HashSet<int> { 311, 338, 327, 335, 329, 337, 349, 285 };
            Func<string[]> no = () => { bool has = pad.Any(z => caps[z].Hit); return caps.Where(z => !z.Value.Hit && !opt.Contains(z.Key) && (has || !pad.Contains(z.Key))).Select(z => z.Value.Name).ToArray(); };
            tried = () => no().Length == 0; lack = () => { var q = no(); return q.Length > 30 ? "Bạn chưa thử hết bàn phím. Vẫn chấm là tốt?" : "Chưa nhận được phím: " + string.Join("  ", q) + "\n\nNếu máy có các phím này, hãy bấm thử lại (F1 đến F12 thì giữ thêm phím Fn). Vẫn không nhận là phím bị liệt. Vẫn chấm là tốt?"; }; leave = () => { Native.UnhookWindowsHookEx(hook); GC.KeepAlive(proc); };
            Judge(p, "keys", "Bàn phím thế nào?", "Tốt|p", "Vài phím khó bấm, mờ chữ|w", "Liệt hoặc kẹt phím, cần thay|w", "Máy không kèm phím|n");
        }

        // ---------- Chuột / touchpad ----------
        void PageTouch()
        {
            var p = Page("Chuột và touchpad", "Với laptop, hãy thử touchpad chứ không dùng chuột rời."); var l = new StackPanel(); l.Children.Add(T("Rê con trỏ cho kín khung này", 17, null, true, 0, 8)); int cols = 12, rw = 5, hit = 0; var ug = new System.Windows.Controls.Primitives.UniformGrid { Columns = cols, Rows = rw, Height = 210, Background = Wht }; var st = new Dictionary<string, TextBlock>();
            for (int i = 0; i < cols * rw; i++) { var b = new Border { Background = B("#E6EBF0"), CornerRadius = new CornerRadius(4), Margin = new Thickness(1.5) }; bool on = false; b.MouseEnter += (s, e) => { if (on) return; on = true; hit++; b.Background = B("#9CC7E8"); if (hit == cols * rw) Ok(st["move"]); }; ug.Children.Add(b); }
            l.Children.Add(ug); l.Children.Add(T("Rồi làm ngay trong khung: bấm trái, bấm phải, bấm đúp, cuộn lên và xuống", 15, null, true, 12, 6)); var w = new WrapPanel();
            foreach (var k in new[] { "move|Rê kín khung", "left|Bấm trái", "right|Bấm phải", "dbl|Bấm đúp", "up|Cuộn lên", "down|Cuộn xuống" }) { var f = k.Split('|'); var t = new TextBlock { Text = "○ " + f[1], Foreground = Mut, Margin = new Thickness(0, 2, 20, 2), FontSize = 15 }; st[f[0]] = t; w.Children.Add(t); }
            l.Children.Add(w); ug.MouseLeftButtonDown += (s, e) => { Ok(st["left"]); if (e.ClickCount == 2) Ok(st["dbl"]); }; ug.MouseRightButtonDown += (s, e) => { Ok(st["right"]); e.Handled = true; }; ug.PreviewMouseWheel += (s, e) => { Ok(st[e.Delta > 0 ? "up" : "down"]); e.Handled = true; };
            p.Children.Add(Box(l)); tried = () => st.Values.All(t => t.Text.StartsWith("✓")); Judge(p, "touch", "Chuột, touchpad thế nào?", "Tốt|p", "Hơi kém nhạy|w", "Liệt, nhảy loạn, cần thay|w", "Máy không kèm chuột|n");
        }
        static void Ok(TextBlock t) { if (t.Text.StartsWith("○")) { t.Text = "✓" + t.Text.Substring(1); t.Foreground = Grn; t.FontWeight = FontWeights.SemiBold; } }

        // ---------- Loa, micro ----------
        static byte[] Wav(double sec, Func<double, double> left, Func<double, double> right)
        {
            int sr = 44100, n = (int)(sec * sr); var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 4); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(sr); w.Write(sr * 4); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 4);
            for (int i = 0; i < n; i++) { double t = i / (double)sr, f = Math.Min(1, Math.Min(t, sec - t) * 20) * 0.5 * 32767; w.Write((short)(left(t) * f)); w.Write((short)(right(t) * f)); } return ms.ToArray();
        }
        void PageAudio()
        {
            var p = Page("Loa và micro", "Chỉnh âm lượng khoảng 50% trước khi bấm."); var l = new StackPanel(); var msg = T("", 15, Mut, false, 2); System.Media.SoundPlayer sp = null; bool left = false, okL = false, okR = false, recorded = false; Action<byte[], int> play = (b, side) => { try { if (sp != null) sp.Stop(); sp = new System.Media.SoundPlayer(new MemoryStream(b)); sp.Play(); if (side == 1) okL = true; if (side == 2) okR = true; msg.Text = "Đang phát. Không nghe gì thì kiểm tra âm lượng và loa đang chọn."; } catch (Exception e) { msg.Text = "Không phát được: " + e.Message; } };
            Func<double, double> beep = t => Math.Sin(2 * Math.PI * 520 * t) * (t % 0.5 < 0.35 ? 1 : 0), none = t => 0; Func<double, double> sweep = t => Math.Sin(2 * Math.PI * 80 * 5 / Math.Log(100) * (Math.Exp(t / 5 * Math.Log(100)) - 1)); l.Children.Add(T("Loa", 17, null, true, 0, 8));
            l.Children.Add(Wr(Bt("Loa trái", () => play(Wav(2, beep, none), 1)), Bt("Loa phải", () => play(Wav(2, none, beep), 2)), Bt("Từ trầm tới bổng (nghe rè)", () => play(Wav(5, sweep, sweep), 0)))); l.Children.Add(msg); p.Children.Add(Box(l));
            l = new StackPanel(); l.Children.Add(T("Micro", 17, null, true, 0, 8)); var mm = T("Bấm rồi nói vài câu trong 4 giây, app sẽ phát lại.", 15, Mut, false, 0, 8); l.Children.Add(mm); Button rec = null;
            rec = Bt("Thu âm 4 giây", async () =>
            {
                string f = System.IO.Path.Combine(Util.ReportsDir(), "kdm" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".wav"); rec.IsEnabled = false; if (sp != null) sp.Stop();
                try
                {
                    Func<string, int> mci = c => Native.mciSendString(c, null, 0, IntPtr.Zero); mci("close kdmic"); int r = mci("open new type waveaudio alias kdmic"); if (r == 0) { mci("set kdmic format tag pcm bitspersample 16 channels 1 samplespersec 44100 bytespersec 88200 alignment 2"); r = mci("record kdmic"); }
                    if (r != 0) { mci("close kdmic"); mm.Text = "Không thu được. Máy không có micro, hoặc Windows đang chặn micro (Settings, Privacy, Microphone)."; return; }
                    for (int i = 4; i > 0; i--) { mm.Text = "Đang thu, hãy nói... " + i; await Task.Delay(1000); if (left) return; }
                    mci("stop kdmic"); mci("save kdmic \"" + f + "\""); if (!File.Exists(f)) { f = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetFileName(f)); mci("save kdmic \"" + f + "\""); }      // thư mục USB có đường dẫn quá dài thì Windows không lưu được; file bị xóa ngay sau khi đọc
                    mci("close kdmic"); var b = File.ReadAllBytes(f); int peak = 0; bool b8 = BitConverter.ToInt16(b, 34) == 8;
                    if (b8) for (int i = 60; i < b.Length; i++) peak = Math.Max(peak, Math.Abs(b[i] - 128) * 256); else for (int i = 60; i + 1 < b.Length; i += 2) peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(b, i)));
                    if (peak < (b8 ? 600 : 250)) mm.Text = "Hầu như không có tiếng. Micro hỏng, bị tắt hoặc bị Windows chặn."; else { recorded = true; mm.Text = "Thu được tiếng, mức " + Math.Min(100, peak * 100 / 20000) + "%. Đang phát lại."; sp = new System.Media.SoundPlayer(new MemoryStream(b)); sp.Play(); }
                }
                catch (Exception e) { mm.Text = "Không thu được: " + e.Message; } finally { rec.IsEnabled = true; try { File.Delete(f); } catch { } }
            }); l.Children.Add(Hz(rec)); p.Children.Add(Box(l)); tried = () => okL && okR && recorded; leave = () => { left = true; if (sp != null) sp.Stop(); Native.mciSendString("close kdmic", null, 0, IntPtr.Zero); };
            Judge(p, "audio", "Loa và micro thế nào?", "Tốt|p", "Loa hơi rè, mic nhỏ|w", "Mất loa hoặc mic, cần sửa|w", "Máy không có loa, mic|n");
        }

        // ---------- Webcam ----------
        void PageCam()
        {
            var p = Page("Webcam", "Nhớ mở nắp che camera nếu có."); bool opened = false; var l = new StackPanel(); var t = T("Đang tìm webcam...", 15, null, true, 0, 10); l.Children.Add(t);
            l.Children.Add(Wr(Bt("Mở camera", () => { try { if (Registry.ClassesRoot.OpenSubKey("microsoft.windows.camera") == null) throw new Exception(); Process.Start(new ProcessStartInfo("microsoft.windows.camera:") { UseShellExecute = true }); opened = true; } catch { opened |= CamWeb(); } }, true), Bt("Mở bằng trình duyệt", () => { opened |= CamWeb(); }))); l.Children.Add(T("Nhìn xem hình có rõ, có sọc hay ám màu không. Đèn báo cạnh camera phải sáng.", 15, Mut, false, 4)); p.Children.Add(Box(l));
            Task.Run(() => Scanner.Q("SELECT Name FROM Win32_PnPEntity WHERE PNPClass='Camera' OR PNPClass='Image'").Select(o => Scanner.S(o, "Name")).ToArray()).ContinueWith(r => Dispatcher.BeginInvoke((Action)(() => t.Text = r.IsFaulted || r.Result.Length == 0 ? "Chưa thấy webcam. Bấm Mở camera để thử cho chắc." : "Windows nhận: " + string.Join(", ", r.Result))));
            tried = () => opened; Judge(p, "cam", "Webcam thế nào?", "Tốt|p", "Mờ, nhiễu|w", "Không lên hình, cần sửa|w", "Máy không có webcam|n");
        }
        bool CamWeb()
        {
            try
            {
                string f = System.IO.Path.Combine(Util.ReportsDir(), "thu-camera.html"); File.WriteAllText(f, "<!doctype html><meta charset=utf-8><title>Thử camera</title><body style='font:18px Segoe UI;text-align:center'><p id=m>Bấm Cho phép khi trình duyệt hỏi.</p><video id=v autoplay playsinline muted style='max-width:95%'></video><script>navigator.mediaDevices.getUserMedia({video:true}).then(s=>{v.srcObject=s;m.textContent='Đóng trang này khi xem xong.'}).catch(e=>m.textContent='Không mở được camera: '+e.name)</script>", Encoding.UTF8);
                Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); return true;
            }
            catch (Exception e) { MessageBox.Show("Không mở được trình duyệt: " + e.Message, "Kiểm Định Máy"); return false; }
        }

        // ---------- Cổng, sạc, mạng ----------
        static Dictionary<string, string> UsbNow()
        {
            var d = new Dictionary<string, string>(); var all = Scanner.Q("SELECT DeviceID, Name FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB%'");
            if (all.Count == 0) return null;      // ít nhất phải có bộ điều khiển USB: rỗng là Windows không trả lời, không phải đã rút hết
            foreach (var o in all)
            {
                string id = Scanner.S(o, "DeviceID"); if (!id.StartsWith(@"USB\VID", StringComparison.OrdinalIgnoreCase) || id.Contains("&MI_")) continue;
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + id)) d[id] = (k == null ? id : (k.GetValue("LocationInformation") ?? id).ToString()) + "|" + Scanner.S(o, "Name");
            } return d;
        }
        void PagePorts()
        {
            var p = Page("Cổng, sạc và mạng", "Cắm chuột hoặc một USB khác vào từng cổng, app tự đếm. Đừng rút USB đang chứa app này."); var l = new StackPanel(); var usb = T("Đang xem các cổng USB...", 15, null, true); var list = T("", 14, Mut, false, 2); l.Children.Add(T("USB", 17, null, true, 0, 4)); l.Children.Add(usb); l.Children.Add(list); p.Children.Add(Box(l)); TextBlock pow = null, hint = null;
            Native.POWER pw; string plug = S.KeepPlug; bool ok = Native.GetSystemPowerStatus(out pw) && pw.Flag != 255, bat = S.Swell != 2 && ok && (pw.Flag & 128) == 0, unk = !ok && S.Swell != 2, blind = unk && S.IsLaptop, hasBat = bat && S.IsLaptop, need = (bat || unk) && !S.Desk; S.NeedCharge = !ok || (pw.Flag & 128) == 0; if (blind) p.Children.Add(Box(T("Sạc: " + plug + " Tự xem đèn sạc và biểu tượng pin ở góc màn hình.", 15))); if (!blind && !bat && plug != "" && S.Swell != 2 && S.IsLaptop) p.Children.Add(Box(T("Sạc: " + plug, 15))); if ((bat || unk) && !S.IsLaptop && !S.Desk) p.Children.Add(Box(T("Để thử sạc, hãy trả lời máy này là laptop hay máy bàn ở trang Cấu hình.", 15))); if (hasBat) { l = new StackPanel(); l.Children.Add(T("Sạc", 17, null, true, 0, 4)); pow = T("", 15, null, true); l.Children.Add(pow); hint = T("", 14, Mut, false, 2); l.Children.Add(hint); p.Children.Add(Box(l)); }
            l = new StackPanel(); l.Children.Add(T("Mạng", 17, null, true, 0, 4)); var net = T("Đang xem Wi-Fi, Bluetooth...", 15); l.Children.Add(net); p.Children.Add(Box(l)); l = new StackPanel(); l.Children.Add(T("Tự thử thêm", 17, null, true, 0, 4)); l.Children.Add(Bullets("HDMI/DisplayPort: cắm màn rời hoặc tivi nếu có.", "Jack tai nghe, khe thẻ nhớ, cổng mạng LAN.", "Wi-Fi: kết nối thử bằng 4G phát từ điện thoại.")); p.Children.Add(Box(l));
            var cw = new ChargeWatch(); bool stop = false, loading = false; var seen = new Dictionary<string, string>(); HashSet<string> first = null; var tm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            EventHandler tick = async (s, e) =>
            {
                if (pow != null)
                {
                    Native.POWER q; if (!Native.GetSystemPowerStatus(out q)) q.AC = q.Flag = q.Pct = 255; string n = S.PlugNote(q.Flag, q.Pct); cw.Keep = n != ""; pow.Text = cw.Feed(q.AC, q.Flag, q.Pct);
                    hint.Text = cw.Wait ? "Cứ để sạc cắm yên." : n == "" ? "Rút sạc ra rồi cắm lại. Lay nhẹ đầu sạc xem có chập chờn không." : n + (q.Pct >= 95 || q.Flag == 255 || cw.Ok ? "" : " Cứ cắm sạc vài phút, % pin phải tăng.");
                    if (cw.Pass) { S.Charged = true; S.ChargeFull = !cw.Ok; } else if (cw.Lost) S.Charged = false; pow.Foreground = cw.Bad ? Red : cw.Good ? Grn : Ink;
                    var bad = S.C("ports").Extra;      // lỗi sạc đã thấy thì phải vào kết luận, chỉ gỡ khi thấy pin nạp lại
                    if (cw.Sure && bad.Count == 0) { bad.Add(new Finding(Lv.Warn, "Sạc", "Cắm sạc mà pin không nạp hoặc vẫn tụt", "App đã thấy lúc kiểm. Thử sạc khác, tính tiền thay sạc hoặc pin.")); Nav(); } else if (cw.Ok && bad.Count > 0) { bad.Clear(); Nav(); }
                }
                if (loading) return; loading = true; var d = await Task.Run(() => UsbNow()); loading = false; if (stop) return; if (d == null) { if (first == null) usb.Text = "Không tự đếm được cổng trên máy này. Hãy cắm chuột vào từng cổng và xem nó có chạy không."; return; } if (first == null) first = new HashSet<string>(d.Values.Select(v => v.Split('|')[0]));
                foreach (var v in d.Values) { var f = v.Split('|'); if (!first.Contains(f[0])) seen[f[0]] = f[1]; } foreach (var g in first.ToList()) if (!d.Values.Any(v => v.Split('|')[0] == g)) first.Remove(g);
                usb.Text = seen.Count == 0 ? "Chưa thấy thiết bị nào mới cắm" : "Đã nhận ở " + seen.Count + " cổng khác nhau"; usb.Foreground = seen.Count == 0 ? Ink : Grn; list.Text = string.Join("\n", seen.Select(z => z.Value + " (" + z.Key + ")").ToArray());
            }; tm.Tick += tick; tm.Start(); tick(null, null); leave = () => { stop = true; tm.Stop(); };
            Task.Run(() =>
            {
                var w = NetworkInterface.GetAllNetworkInterfaces().Where(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 && !n.Description.Contains("Virtual")).ToList(); bool bt = Scanner.Q("SELECT Name FROM Win32_PnPEntity WHERE PNPClass='Bluetooth'").Count > 0;
                return "Wi-Fi: " + (w.Count == 0 ? "không thấy" : w[0].Description + (w[0].OperationalStatus == OperationalStatus.Up ? ", đang kết nối" : ", chưa kết nối")) + "\nBluetooth: " + (bt ? "có" : "không thấy hoặc đang tắt");
            }).ContinueWith(r => Dispatcher.BeginInvoke((Action)(() => net.Text = r.IsFaulted ? "Không đọc được, hãy tự thử kết nối." : r.Result))); 
            tried = () => seen.Count > 0 && (!need || S.Charged);
            if (need) lack = () => S.Charged ? "Bạn chưa cắm thử cổng USB nào. Vẫn chấm là tốt?" : "App chưa thấy % pin tăng, hoặc chưa thử rút sạc ra cắm lại. Khi cắm sạc, % pin có tăng không? Vẫn chấm là tốt?";
            Judge(p, "ports", "Cổng, sạc, mạng thế nào?", "Tốt|p", "Một cổng lỏng hoặc lỗi|w", "Wi-Fi lỗi, cần sửa|w", "Không nhận sạc|f");
        }

        // ---------- Ngoại hình ----------
        void PageBody()
        {
            var p = Page("Ngoại hình", "Nhìn kỹ ở chỗ sáng."); p.Children.Add(Box(BodyList()));
            Judge(p, "body", "Ngoại hình thế nào?", S.Desk ? new[] { "Tốt|p", "Trầy, cấn nhẹ|w", "Vào nước, cháy, sửa chắp vá|f" } : new[] { "Tốt|p", "Trầy, cấn nhẹ|w", "Pin phồng|f", "Vào nước, cháy, sửa chắp vá|f" });
        }
        UIElement BodyList()
        {
            if (!S.Desk) return Bullets((S.IsLaptop ? "" : "Nếu là laptop, xem các điểm dưới đây; máy bàn thì mở nắp thùng xem tụ phồng, vết cháy. ") + "Bản lề: mở đóng chậm, không kêu, không hở mép màn.", "Vỏ: không phồng dưới touchpad hay bàn phím (pin phồng rất nguy hiểm).", "Ốc dưới đáy: đủ ốc, không toét đầu (dấu hiệu từng sửa).", "Quạt: không kêu lạch cạch khi chạy tải.", "Cạnh và cổng: không có vết vào nước, rỉ sét.", "Tem và số serial dưới đáy khớp với: " + (S.Serial == "" ? "(không đọc được)" : S.Serial));
            return Bullets("Mở nắp thùng: không có tụ phồng, vết cháy, bụi dày.", "Card: ốc không toét, tem còn, quạt quay đều, không võng.", "Nguồn: xem tem ghi rõ hãng và số W, không dùng nguồn vô danh.", "Quạt không kêu lạch cạch khi chạy tải.", "Chân cắm HDMI/DisplayPort không rỉ sét (dấu hiệu card đào để nơi ẩm).");
        }
    }
}
