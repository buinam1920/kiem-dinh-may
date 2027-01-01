// Test card đồ họa bằng Direct3D 11 (có sẵn trong Windows). Shader đã biên dịch sẵn và nhúng trong exe.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace KiemDinh
{
    public class GpuAdapter
    {
        public string Name; public ulong Dedicated; public uint Vendor, Device; public uint LuidLo; public int LuidHi;
        public int Uma = -1;     // 1: dùng chung RAM (card tích hợp), 0: card rời, -1: không hỏi được
        public string Slot = "";   // vị trí trên bus PCI; màn hình ảo không có
        public string Dev { get { return "VEN_" + Vendor.ToString("X4") + "&DEV_" + Device.ToString("X4"); } }
        public bool IsDiscrete { get { return Uma == 0 || Uma < 0 && Dedicated >= (900UL << 20); } }
    }

    public class GpuDead : Exception { public GpuDead(string m) : base(m) { } }

    public static class NvSmi
    {
        public static string Path()
        {
            foreach (var p in new[] { System.IO.Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"), Environment.ExpandEnvironmentVariables(@"%ProgramW6432%\NVIDIA Corporation\NVSMI\nvidia-smi.exe") })
                if (File.Exists(p)) return p;
            return null;
        }
    }

    // Nhiệt độ: hỏi thẳng driver (cùng nguồn với Task Manager). Công suất/xung: nvidia-smi nếu có.
    public class GpuSensor : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct OpenLuid { public uint Lo; public int Hi; public uint H; }
        [StructLayout(LayoutKind.Sequential)] struct Query { public uint H; public int Type; public IntPtr Data; public uint Size; }
        [StructLayout(LayoutKind.Sequential)] struct Perf { public uint Phys; public ulong MemF, MaxMemF, MaxMemOC, MemBw, PcieBw; public uint Fan, Power, Temp; public byte State; }
        [DllImport("gdi32.dll")] static extern int D3DKMTOpenAdapterFromLuid(ref OpenLuid o);
        [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref Query q);
        [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint h);

        public static string Slot(GpuAdapter a)
        {
            var o = new OpenLuid { Lo = a.LuidLo, Hi = a.LuidHi }; IntPtr p = Marshal.AllocHGlobal(12);
            try
            {
                if (D3DKMTOpenAdapterFromLuid(ref o) != 0) return "";
                var q = new Query { H = o.H, Type = 6, Data = p, Size = 12 }; bool ok = D3DKMTQueryAdapterInfo(ref q) == 0; D3DKMTCloseAdapter(ref o.H);      // 6: KMTQAITYPE_ADAPTERADDRESS
                return !ok || Marshal.ReadInt32(p) == -1 ? "" : Marshal.ReadInt32(p) + "." + Marshal.ReadInt32(p, 4) + "." + Marshal.ReadInt32(p, 8);
            }
            catch { return ""; }
            finally { Marshal.FreeHGlobal(p); }
        }

        uint h; Process smi; volatile bool end; readonly Thread th; readonly bool isNv;
        public double Temp = -1, Watt = -1, MaxTemp = -1, MaxWatt = -1;
        readonly EventHandler quit;
        public GpuSensor(GpuAdapter a, List<GpuAdapter> all)
        {
            bool onlyNv = all.Count(z => z.Vendor == 0x10DE) == 1; var at = a.Slot.Split('.'); string bus = at.Length < 3 ? "" : int.Parse(at[0]).ToString("X2") + ":" + int.Parse(at[1]).ToString("X2") + "." + at[2];      // hai card trùng tên chỉ khác khe PCI
            try { var o = new OpenLuid { Lo = a.LuidLo, Hi = a.LuidHi }; if (D3DKMTOpenAdapterFromLuid(ref o) == 0) h = o.H; } catch { }
            isNv = a.Vendor == 0x10DE;
            string p = isNv && (bus != "" || all.Count(z => z.Name == a.Name) == 1) ? NvSmi.Path() : null;
            if (p != null)
                try
                {
                    smi = new Process { StartInfo = new ProcessStartInfo(p, "--query-gpu=name,temperature.gpu,power.draw,pci.bus_id --format=csv,noheader,nounits -l 1") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true } };
                    string want = a.Name.Replace("NVIDIA ", "");
                    smi.OutputDataReceived += (s, e) =>
                    {
                        if (e.Data == null) return; var c = e.Data.Split(','); if (c.Length < 4 || !onlyNv && (bus != "" ? !c[3].Trim().ToUpperInvariant().EndsWith(":" + bus) : c[0].Replace("NVIDIA ", "").Trim() != want)) return;
                        double t, w;
                        if (double.TryParse(c[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out t)) { Temp = t; MaxTemp = Math.Max(MaxTemp, t); }
                        if (double.TryParse(c[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out w)) { Watt = w; MaxWatt = Math.Max(MaxWatt, w); }
                    };
                    smi.Start(); smi.BeginOutputReadLine(); var me = smi; quit = (s, e) => { try { me.Kill(); } catch { } }; AppDomain.CurrentDomain.ProcessExit += quit;
                }
                catch { smi = null; }
            th = new Thread(() => { while (!end) { Poll(); Thread.Sleep(1000); } }) { IsBackground = true }; th.Start();
        }
        void Poll()
        {
            if (h == 0) return;
            int n = Marshal.SizeOf(typeof(Perf)); IntPtr m = Marshal.AllocHGlobal(n);
            try
            {
                Marshal.StructureToPtr(new Perf(), m, false);
                var q = new Query { H = h, Type = 62, Data = m, Size = (uint)n };
                if (D3DKMTQueryAdapterInfo(ref q) != 0) return;
                var p = (Perf)Marshal.PtrToStructure(m, typeof(Perf)); double t = p.Temp / 10.0;
                if (t > 5 && t < 130) { if (smi == null || Temp < 0) Temp = t; MaxTemp = Math.Max(MaxTemp, t); }
            }
            catch { }
            finally { Marshal.FreeHGlobal(m); }
        }
        public string Text { get { return (Temp > 0 ? Math.Round(Temp) + "°C" : "") + (Watt > 0 ? (Temp > 0 ? ", " : "") + Math.Round(Watt) + " W" : ""); } }
        public string MaxText { get { return (MaxTemp > 0 ? "nóng nhất " + Math.Round(MaxTemp) + "°C" : "không đọc được nhiệt độ") + (MaxWatt > 0 ? ", cao nhất " + Math.Round(MaxWatt) + " W" : ""); } }
        public void Dispose()
        {
            end = true; th.Join(3000); if (quit != null) AppDomain.CurrentDomain.ProcessExit -= quit;
            if (smi != null) { try { smi.Kill(); } catch { } smi.Dispose(); }
            if (h != 0) { try { D3DKMTCloseAdapter(ref h); } catch { } h = 0; }
        }
    }

    public unsafe class Gpu : IDisposable
    {
        [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(IntPtr a, int type, IntPtr sw, uint flags, uint[] lv, uint n, uint sdk, out IntPtr dev, out uint fl, out IntPtr ctx);
        [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid g, out IntPtr f);

        delegate int DEnum(IntPtr t, uint i, out IntPtr a);
        delegate int DDesc(IntPtr t, byte* d);
        delegate int DMemInfo(IntPtr t, uint node, uint seg, ulong* info);
        delegate int DCreate(IntPtr t, void* desc, void* init, out IntPtr o);           // Buffer, Texture2D
        delegate int DView(IntPtr t, IntPtr res, void* desc, out IntPtr o);              // SRV, UAV, RTV
        delegate int DShader(IntPtr t, byte* code, IntPtr len, IntPtr link, out IntPtr o);
        delegate int DBlend(IntPtr t, void* desc, out IntPtr o);
        delegate int DReason(IntPtr t);
        delegate int DFeature(IntPtr t, int feature, void* data, uint size);
        delegate void DSetShader(IntPtr t, IntPtr s, IntPtr a, uint n);
        delegate void DSetN(IntPtr t, uint slot, uint n, IntPtr* p);
        delegate void DSetUav(IntPtr t, uint slot, uint n, IntPtr* p, uint* cnt);
        delegate void DDispatch(IntPtr t, uint x, uint y, uint z);
        delegate void DCopy(IntPtr t, IntPtr dst, IntPtr src);
        delegate void DUpdate(IntPtr t, IntPtr res, uint sub, IntPtr box, void* data, uint rp, uint dp);
        delegate int DMap(IntPtr t, IntPtr res, uint sub, uint type, uint flags, void* m);
        delegate void DUnmap(IntPtr t, IntPtr res, uint sub);
        delegate void DDrawInst(IntPtr t, uint v, uint i, uint sv, uint si);
        delegate void DTopo(IntPtr t, uint topo);
        delegate void DOM(IntPtr t, uint n, IntPtr* rtv, IntPtr dsv);
        delegate void DOMBlend(IntPtr t, IntPtr b, float* f, uint mask);
        delegate void DViewport(IntPtr t, uint n, float* v);
        delegate void DClear(IntPtr t, IntPtr rtv, float* c);

        static T F<T>(IntPtr o, int i) where T : class { return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T; }
        static void Rel(ref IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); p = IntPtr.Zero; }

        static IntPtr Factory() { var g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f; if (CreateDXGIFactory1(ref g, out f) < 0) return IntPtr.Zero; return f; }

        public static List<GpuAdapter> List()
        {
            var l = new List<GpuAdapter>(); IntPtr f = Factory(); if (f == IntPtr.Zero) return l;
            try
            {
                var en = F<DEnum>(f, 12); IntPtr a; byte* d = stackalloc byte[512];
                for (uint i = 0; en(f, i, out a) >= 0; i++)
                {
                    try
                    {
                        if (F<DDesc>(a, 10)(a, d) < 0) continue;
                        uint* u = (uint*)(d + 256); ulong* m = (ulong*)(d + 272); uint* t = (uint*)(d + 296);
                        if ((t[2] & 2) != 0 || u[0] == 0x1414) continue;       // bỏ bộ vẽ phần mềm của Windows
                        var g = new GpuAdapter { Name = new string((char*)d).Trim(), Vendor = u[0], Device = u[1], Dedicated = m[0], LuidLo = t[0], LuidHi = (int)t[1] };
                        if (!l.Any(z => z.LuidLo == g.LuidLo && z.LuidHi == g.LuidHi)) l.Add(g);
                    }
                    finally { Marshal.Release(a); }
                }
            }
            finally { Marshal.Release(f); }
            // Màn hình ảo (Parsec, phần mềm điều khiển từ xa) làm một card hiện ra hai lần: mỗi khe PCI tính một card. Không hỏi được khe thì theo số card Windows biết
            foreach (var g in l) { g.Uma = AskUma(g); g.Slot = GpuSensor.Slot(g); }
            List<string> real = null; Func<IGrouping<string, GpuAdapter>, IEnumerable<GpuAdapter>> pick = g =>
            {
                var hw = g.Where(z => z.Slot != "").GroupBy(z => z.Slot).Select(z => z.First()).ToList(); if (hw.Count > 0) return hw;
                if (real == null) real = Scanner.Q("SELECT Name FROM Win32_VideoController").Select(o => Scanner.S(o, "Name")).ToList();
                return g.Take(Math.Max(1, real.Count(n => n == g.Key)));
            };
            // card rời mạnh nhất đứng đầu: laptop Ryzen hay cấp 1-4 GB cho card tích hợp nên không thể dựa vào dung lượng
            return l.GroupBy(g => g.Name).SelectMany(pick).OrderByDescending(g => g.IsDiscrete).ThenByDescending(g => g.Dedicated).ToList();
        }
        // Mở đúng card theo mã LUID: số thứ tự có thể đổi khi laptop chuyển card chính giữa hai lần liệt kê
        static IntPtr Open(GpuAdapter g)
        {
            IntPtr f = Factory(), a; if (f == IntPtr.Zero) return f; byte* d = stackalloc byte[512]; uint* t = (uint*)(d + 296);
            try
            {
                var en = F<DEnum>(f, 12);
                for (uint i = 0; en(f, i, out a) >= 0; i++) { if (F<DDesc>(a, 10)(a, d) >= 0 && t[0] == g.LuidLo && (int)t[1] == g.LuidHi) return a; Marshal.Release(a); }
                return IntPtr.Zero;
            }
            finally { Marshal.Release(f); }
        }
        static readonly Dictionary<long, int> uma = new Dictionary<long, int>();
        static int AskUma(GpuAdapter g)
        {
            long key = ((long)g.LuidHi << 32) | g.LuidLo; int r; lock (uma) if (uma.TryGetValue(key, out r)) return r;
            IntPtr a = Open(g), d = IntPtr.Zero, c = IntPtr.Zero; r = -1; uint fl;
            try
            {
                if (a != IntPtr.Zero && D3D11CreateDevice(a, 0, IntPtr.Zero, 0, new uint[] { 0xb000 }, 1, 7, out d, out fl, out c) >= 0)
                { int* o = stackalloc int[8]; if (F<DFeature>(d, 33)(d, 14, o, 32) >= 0) r = o[7] != 0 ? 1 : 0; }
            }
            catch { }
            Rel(ref c); Rel(ref d); Rel(ref a); lock (uma) uma[key] = r; return r;
        }

        IntPtr ad, dev, ctx, cb, res, resUav, stage;
        readonly Dictionary<string, IntPtr> sh = new Dictionary<string, IntPtr>();
        readonly List<IntPtr> own = new List<IntPtr>();
        DDispatch dispatch; DSetShader csSet; DSetUav uavSet; DUpdate update; DCopy copy; DMap map; DUnmap unmap; DSetN cbSet, srvSet;
        readonly GpuAdapter info; public string Inject = "";

        public Gpu(GpuAdapter g)
        {
            info = g; ad = Open(g); if (ad == IntPtr.Zero) throw new Exception("không mở được card");
            uint fl; int hr = D3D11CreateDevice(ad, 0, IntPtr.Zero, 0, new uint[] { 0xb000 }, 1, 7, out dev, out fl, out ctx);
            if (hr < 0) { Dispose(); throw new Exception("card không hỗ trợ DirectX 11 hoặc driver lỗi (0x" + hr.ToString("X8") + ")"); }
            try
            {
                dispatch = F<DDispatch>(ctx, 41); csSet = F<DSetShader>(ctx, 69); uavSet = F<DSetUav>(ctx, 68); update = F<DUpdate>(ctx, 48);
                copy = F<DCopy>(ctx, 47); map = F<DMap>(ctx, 14); unmap = F<DUnmap>(ctx, 15); cbSet = F<DSetN>(ctx, 71); srvSet = F<DSetN>(ctx, 67);
                cb = Buf(16, 4, 0, 0, 0); res = Buf(16, 0x80, 0, 0, 0x20); resUav = Uav(res, 4); stage = Buf(16, 0, 3, 0x20000, 0);
                foreach (var n in new[] { "Fill", "Verify", "Poke", "Burn", "Compare", "CompareTex", "VSMain", "PSMain" })
                {
                    byte[] c; using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".cso")) { c = new byte[s.Length]; s.Read(c, 0, c.Length); }
                    IntPtr o; int h; fixed (byte* p = c) h = F<DShader>(dev, n == "VSMain" ? 12 : n == "PSMain" ? 15 : 18)(dev, p, (IntPtr)c.Length, IntPtr.Zero, out o);
                    Hr(h); sh[n] = o;
                }
                var k = cb; cbSet(ctx, 0, 1, &k);
            }
            catch { Dispose(); throw; }
        }
        void Hr(int hr)
        {
            if (hr >= 0) return;
            int r = dev == IntPtr.Zero ? 0 : F<DReason>(dev, 39)(dev);
            if (r < 0) throw new GpuDead("0x" + r.ToString("X8"));
            throw new Exception("Direct3D lỗi 0x" + hr.ToString("X8"));
        }
        IntPtr Buf(uint size, uint bind, uint usage, uint cpu, uint misc)
        {
            uint* d = stackalloc uint[6]; d[0] = size; d[1] = usage; d[2] = bind; d[3] = cpu; d[4] = misc; d[5] = 0;
            IntPtr o; Hr(F<DCreate>(dev, 3)(dev, d, null, out o)); return o;
        }
        IntPtr Uav(IntPtr r, uint n)
        {
            uint* d = stackalloc uint[5]; d[0] = 39; d[1] = 1; d[2] = 0; d[3] = n; d[4] = 1;
            IntPtr o; Hr(F<DView>(dev, 8)(dev, r, d, out o)); return o;
        }
        void Cb(uint seed, uint mode, uint iter, uint n) { uint* v = stackalloc uint[4]; v[0] = seed; v[1] = mode; v[2] = iter; v[3] = n; update(ctx, cb, 0, IntPtr.Zero, v, 0, 0); }
        void Cs(string name, uint x, uint y, IntPtr a, IntPtr r, IntPtr refb)
        {
            IntPtr* u = stackalloc IntPtr[3]; u[0] = a; u[1] = r; u[2] = refb; uavSet(ctx, 0, 3, u, null);
            csSet(ctx, sh[name], IntPtr.Zero, 0); dispatch(ctx, x, y, 1);
        }
        void Zero() { uint* z = stackalloc uint[4]; z[0] = 0; z[1] = 0xFFFFFFFF; z[2] = 0; z[3] = 0; update(ctx, res, 0, IntPtr.Zero, z, 0, 0); }
        // Đợi card làm xong và lấy số lỗi
        uint Errors(out uint bits)
        {
            copy(ctx, stage, res); byte* m = stackalloc byte[16];
            Hr(map(ctx, stage, 0, 1, 0, m)); uint* p = (uint*)*(IntPtr*)m; uint e = p[0]; bits = p[2]; unmap(ctx, stage, 0);
            int r = F<DReason>(dev, 39)(dev); if (r < 0) throw new GpuDead("0x" + r.ToString("X8"));
            return e;
        }
        // phần bộ nhớ card còn được dùng; MaxValue: Windows không trả lời
        ulong Budget()
        {
            var g = new Guid("645967A4-1392-4310-A798-8053CE3E93FD"); IntPtr a3;
            if (Marshal.QueryInterface(ad, ref g, out a3) < 0) return ulong.MaxValue;
            try { ulong* i = stackalloc ulong[4]; return F<DMemInfo>(a3, 14)(a3, 0, 0, i) < 0 || i[0] == 0 ? ulong.MaxValue : (i[0] > i[1] ? i[0] - i[1] : 0); } finally { Marshal.Release(a3); }
        }

        // ---------------- VRAM: ghi kín rồi đọc lại toàn bộ ----------------
        public Outcome Vram(Ctx x, int sec, GpuSensor sen)
        {
            const uint CH = 128u << 20; ulong target;
            if (info.IsDiscrete)
            {
                target = info.Dedicated * 9 / 10; ulong b = Budget();
                target = Math.Min(target, b > (200UL << 20) ? b - (200UL << 20) : 0);
            }
            else { var ms = new Native.MEMORYSTATUSEX(); Native.GlobalMemoryStatusEx(ms); target = Math.Min(1UL << 30, ms.avail / 4); }
            if (x.Inject != "") target = Math.Min(target, 512UL << 20);
            var bufs = new List<IntPtr>(); var uavs = new List<IntPtr>();
            try
            {
                while ((ulong)(bufs.Count + 1) * CH <= target)
                    try { var b = Buf(CH, 0x80, 0, 0, 0x20); bufs.Add(b); uavs.Add(Uav(b, CH / 4)); } catch (GpuDead) { throw; } catch { break; }
                if (uavs.Count < 2) return new Outcome(Lv.None, info.Name + ": bộ nhớ card đang bận, đóng game/trình duyệt rồi chạy lại.");
                string cover = Math.Round(uavs.Count / 8.0, 1) + " GB" + (info.IsDiscrete ? " / " + Math.Round(info.Dedicated / 1073741824.0) + " GB" : " (dùng chung RAM)");
                if (info.IsDiscrete && (ulong)uavs.Count * CH < info.Dedicated / 2 && x.Inject == "") return new Outcome(Lv.None, info.Name + ": chỉ kiểm được " + cover + " vì card đang bận. Đóng game, trình duyệt rồi chạy lại.");
                int pass = 0; uint err = 0, bits = 0; var sw = Stopwatch.StartNew(); double gbs = 0;
                while ((pass == 0 || sw.Elapsed.TotalSeconds < sec) && !x.Cancel && err == 0)
                {
                    uint mode = (uint)(pass % 5); Zero(); double t0 = sw.Elapsed.TotalSeconds;
                    for (int ph = 0; ph < 2 && !x.Cancel; ph++)
                        for (int i = 0; i < uavs.Count && !x.Cancel; i++)
                        {
                            Cb((uint)(pass * 7919 + i * 104729 + 1), mode, 0, 0);
                            Cs(ph == 0 ? "Fill" : "Verify", CH / 4096, 1, uavs[i], resUav, IntPtr.Zero);
                            if (ph == 0 && i == 1 && x.Inject == "vram") Cs("Poke", 1, 1, uavs[i], resUav, IntPtr.Zero);
                            if (i % 4 == 3 || i == uavs.Count - 1) err = Errors(out bits);
                            x.Set(Math.Min(0.99, sw.Elapsed.TotalSeconds / sec), (ph == 0 ? "Đang ghi " : "Đang đọc lại ") + cover + ", lượt " + (pass + 1) + ", " + err + " lỗi" + Sep(sen));
                        }
                    gbs = Math.Max(gbs, uavs.Count / 4.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds - t0)); pass++;
                }
                if (err > 0) return new Outcome(Lv.Fail, info.Name + ": " + err + " ô nhớ VRAM sai. Card hỏng bộ nhớ hoặc khai khống dung lượng.");
                if (x.Cancel) return null;
                return new Outcome(Lv.Pass, info.Name + ": đã kiểm tra " + cover + ", " + pass + " lượt, 0 lỗi, tốc độ khoảng " + Math.Round(gbs) + " GB/s.");
            }
            finally
            {
                Unbind();
                foreach (var u in uavs) Marshal.Release(u); foreach (var b in bufs) Marshal.Release(b);
                F<Action111>(ctx, 111)(ctx);
            }
        }
        void Unbind() { IntPtr* n = stackalloc IntPtr[3]; n[0] = n[1] = n[2] = IntPtr.Zero; uavSet(ctx, 0, 3, n, null); }
        delegate void Action111(IntPtr t);   // Flush
        static string Sep(GpuSensor s) { var t = s == null ? "" : s.Text; return t == "" ? "" : ", " + t; }

        // ---------------- Tải: tính toán + dựng hình, so từng kết quả với lần đầu ----------------
        IntPtr oA, oAu, oR, oRu, src, srcV, rt, rtV, rtS, rf, rfS, blend; uint itC = 16, itR = 4;
        const uint W = 1920, H = 1080, TH = 1u << 20;

        IntPtr Tex(uint w, uint h, uint bind, byte[] data)
        {
            uint* d = stackalloc uint[11]; d[0] = w; d[1] = h; d[2] = 1; d[3] = 1; d[4] = 28; d[5] = 1; d[6] = 0; d[7] = 0; d[8] = bind; d[9] = 0; d[10] = 0;
            IntPtr o;
            fixed (byte* p = data)
            {
                long* i = stackalloc long[2]; i[0] = (long)p; i[1] = w * 4;
                Hr(F<DCreate>(dev, 5)(dev, d, data == null ? null : i, out o));
            }
            own.Add(o); return o;
        }
        IntPtr View(int slot, IntPtr r) { IntPtr o; Hr(F<DView>(dev, slot)(dev, r, null, out o)); own.Add(o); return o; }

        void Setup()
        {
            oA = Buf(TH * 4, 0x80, 0, 0, 0x20); own.Add(oA); oAu = Uav(oA, TH); own.Add(oAu);
            oR = Buf(TH * 4, 0x80, 0, 0, 0x20); own.Add(oR); oRu = Uav(oR, TH); own.Add(oRu);
            var b = new byte[1024 * 1024 * 4]; new Random(42).NextBytes(b);
            src = Tex(1024, 1024, 8, b); srcV = View(7, src);
            rt = Tex(W, H, 0x28, null); rtV = View(9, rt); rtS = View(7, rt); rf = Tex(W, H, 8, null); rfS = View(7, rf);
            uint* d = stackalloc uint[66]; for (int i = 0; i < 66; i++) d[i] = 0;
            for (int i = 0; i < 8; i++) { uint* q = d + 2 + i * 8; q[0] = 1; q[1] = 5; q[2] = 6; q[3] = 1; q[4] = 2; q[5] = 1; q[6] = 1; q[7] = 15; }
            Hr(F<DBlend>(dev, 20)(dev, d, out blend)); own.Add(blend);
            uint z; double ms;
            // khởi động trước ~1,5 giây để card lên đủ xung, rồi mới dò
            var wu = Stopwatch.StartNew(); while (wu.Elapsed.TotalSeconds < 1.5) { Burn(oAu); Draw(); Errors(out z); }
            // dò mức tải sao cho mỗi lệnh khoảng 20-40 ms: đủ nặng mà không làm Windows tưởng card treo
            for (int k = 0; k < 14; k++) { ms = Best(() => Burn(oAu)); if (ms > 20) break; itC *= 2; }
            for (int k = 0; k < 10; k++) { ms = Best(Draw); if (ms > 20) break; itR *= 2; }
            Burn(oRu); Draw(); copy(ctx, rf, rt); Zero(); Errors(out z);
        }
        double Best(Action a) { double m = 1e9; uint z; for (int i = 0; i < 3; i++) { var t = Stopwatch.StartNew(); a(); Errors(out z); m = Math.Min(m, t.Elapsed.TotalMilliseconds); } return m; }
        void CompareImage()
        {
            IntPtr* s = stackalloc IntPtr[2]; s[0] = rtS; s[1] = rfS; srvSet(ctx, 0, 2, s); Cs("CompareTex", W / 8, H / 8, IntPtr.Zero, resUav, IntPtr.Zero); s[0] = s[1] = IntPtr.Zero; srvSet(ctx, 0, 2, s);
        }
        void Burn(IntPtr u) { Cb(77, 0, itC, 0); Cs("Burn", TH / 256, 1, u, resUav, IntPtr.Zero); }
        void Draw()
        {
            Cb(0, 0, itR, 0); IntPtr* n = stackalloc IntPtr[2]; n[0] = n[1] = IntPtr.Zero; srvSet(ctx, 0, 2, n);
            IntPtr v = rtV, s = srcV, c = cb; float* vp = stackalloc float[6]; vp[0] = vp[1] = vp[4] = 0; vp[2] = W; vp[3] = H; vp[5] = 1; float* col = stackalloc float[4]; col[0] = col[1] = col[2] = 0; col[3] = 1;
            F<DOM>(ctx, 33)(ctx, 1, &v, IntPtr.Zero); F<DClear>(ctx, 50)(ctx, rtV, col); F<DViewport>(ctx, 44)(ctx, 1, vp); F<DTopo>(ctx, 24)(ctx, 4);
            F<DSetShader>(ctx, 11)(ctx, sh["VSMain"], IntPtr.Zero, 0); F<DSetShader>(ctx, 9)(ctx, sh["PSMain"], IntPtr.Zero, 0);
            F<DSetN>(ctx, 8)(ctx, 0, 1, &s); F<DSetN>(ctx, 16)(ctx, 0, 1, &c); F<DOMBlend>(ctx, 35)(ctx, blend, null, 0xFFFFFFFF);
            F<DDrawInst>(ctx, 21)(ctx, 3, 6, 0, 0);
            F<DOM>(ctx, 33)(ctx, 0, null, IntPtr.Zero); F<DSetN>(ctx, 8)(ctx, 0, 1, n);
        }

        public Outcome Load(Ctx x, int sec, GpuSensor sen, Stress.CpuLoad cpu)
        {
            x.Set(0, "Chuẩn bị"); Setup();
            var sw = Stopwatch.StartNew(); uint err = 0, bits; double doneC = 0, doneR = 0, tC = 0, tR = 0; var rC = new Stress.Rate(); var rR = new Stress.Rate(); var rP = new Stress.Rate(); long n = 0;
            while (sw.Elapsed.TotalSeconds < sec && !x.Cancel && err == 0 && (cpu == null || cpu.Errors == 0))
            {
                bool comp = ((int)(sw.Elapsed.TotalSeconds / 10)) % 2 == 0; double a = sw.Elapsed.TotalSeconds;
                for (int i = 0; i < 4; i++)
                {
                    if (comp) { Burn(oAu); Cs("Compare", TH / 256, 1, oAu, resUav, oRu); }
                    else { Draw(); CompareImage(); }
                    n++;
                    if (x.Inject == "gpu" && n == 40) { Cs("Poke", 1, 1, oAu, resUav, IntPtr.Zero); Cs("Compare", TH / 256, 1, oAu, resUav, oRu); }
                }
                if (cpu != null) rP.Add(sw.Elapsed.TotalSeconds, cpu.Work);
                err = Errors(out bits); double dt = sw.Elapsed.TotalSeconds - a;
                if (comp) { doneC += 4; tC += dt; rC.Add(tC, doneC); } else { doneR += 4; tR += dt; rR.Add(tR, doneR); }
                x.Set(sw.Elapsed.TotalSeconds / sec, (comp ? "Đang tính toán" : "Đang dựng hình") + (cpu != null ? " cùng CPU" : "") + ", " + err + " lỗi" + Sep(sen));
            }
            if (err > 0) return new Outcome(Lv.Fail, info.Name + ": dựng hình/tính toán sai " + err + " điểm. Card không ổn định, chơi game sẽ sọc hoặc văng.");
            if (x.Cancel) return null;
            int drop = Math.Max(rC.DropPct(), rR.DropPct());
            var o = new Outcome(Lv.Pass, info.Name + ": " + Stress.Span(sec) + ", 0 lỗi, " + (sen == null ? "" : sen.MaxText) + Stress.SpeedText(drop));
            if (info.IsDiscrete && rP.DropPct() >= 50) o.Extra.Add(new Finding(Lv.Warn, "Nhiệt độ", "CPU tụt " + rP.DropPct() + "% tốc độ khi chạy cùng card", "Tản nhiệt hoặc nguồn không gánh nổi cả hai."));
            if (drop >= (info.IsDiscrete ? 25 : 50))      // card tích hợp chia chung công suất với CPU: tụt vừa phải là bình thường
                 o.Extra.Add(new Finding(Lv.Warn, "Nhiệt độ", "Card tụt " + drop + "% tốc độ khi nóng", "Tản nhiệt kém hoặc nguồn không đủ. Cần vệ sinh, thay keo."));
            return o;
        }

        public void Dispose()
        {
            own.Reverse(); foreach (var p in own) Marshal.Release(p); own.Clear();
            foreach (var p in sh.Values) if (p != IntPtr.Zero) Marshal.Release(p); sh.Clear();
            Rel(ref resUav); Rel(ref res); Rel(ref stage); Rel(ref cb); Rel(ref ctx); Rel(ref dev); Rel(ref ad);
        }

        // Chạy một kiểu test trên tất cả card trong máy rồi gộp kết quả
        public static Outcome RunAll(Ctx x, int sec, string kind, Session s)
        {
            const string again = ", lúc quét chưa có. Bấm Quét lại ở trang Cấu hình rồi chạy lại.";
            if (s.Late != "") return new Outcome(Lv.None, "Vừa thấy thêm " + s.Late + again);
            string hidden = s.HiddenGpu;
            if (hidden != "") return new Outcome(Lv.None, "Chưa test được " + hidden + " vì card đang tắt hoặc thiếu driver. Bật lên, quét lại rồi chạy bài này.");
            var l = List(); var gone = s.Gpus.FirstOrDefault(g => g.IsDiscrete && l.Count(z => z.Name == g.Name) < s.Gpus.Count(z => z.Name == g.Name));
            if (gone != null) { var q = new Outcome(Lv.None, "Không còn thấy " + gone.Name + " như lúc quét. Bấm Quét lại ở trang Cấu hình."); q.Extra.Add(new Finding(Lv.Warn, "Card đồ họa", "Card rời biến mất giữa chừng: " + gone.Name, "Có thể do chế độ tiết kiệm, hoặc card mất kết nối. Hỏi rõ người bán.")); return q; } if (l.Count == 0) return new Outcome(Lv.None, "Không thấy card đồ họa có driver. Cài driver rồi chạy lại.");
            var disc = l.Where(g => g.IsDiscrete).ToList(); var use = kind == "combo" ? (disc.Count > 0 ? disc : l).Take(1).ToList() : l;
            // card rời vừa bật lên: các bài đã chạy trước đó chưa kiểm nó, nên phải quét lại để làm lại từ đầu
            var extra = l.FirstOrDefault(g => g.IsDiscrete && l.Count(z => z.Name == g.Name) > s.Gpus.Count(z => z.Name == g.Name));
            if (extra != null) { s.Late = extra.Name; return new Outcome(Lv.None, "Vừa thấy thêm " + s.Late + again); }
            var txt = new List<string>(); var all = new Outcome(Lv.Pass, ""); double off = 0;
            if (kind != "combo") foreach (var n in s.Gpus.Where(g => !g.IsDiscrete).GroupBy(g => g.Name).Where(g => l.Count(z => z.Name == g.Key) < g.Count()).Select(g => g.Key))
                all.Extra.Add(new Finding(Lv.Info, "Card tích hợp", "Chưa test được card tích hợp " + n, "Lúc quét có, lúc chạy bài này không còn thấy.") { Limit = true });
            // card rời là thứ đáng tiền: nhận 80% thời gian
            foreach (var g in use)
            {
                double share = use.Count == 1 ? 1 : disc.Count > 0 && disc.Count < use.Count ? (g.IsDiscrete ? 0.8 / disc.Count : 0.2 / (use.Count - disc.Count)) : 1.0 / use.Count;
                double hot = -1; var sub = new Ctx { Inject = x.Inject }; Outcome o = null; Stress.CpuLoad cpu = null; Stress.CpuClock clk = null;
                using (var tick = new Timer(_ => { sub.Cancel = x.Cancel; x.Set(off + share * sub.Progress, (use.Count > 1 ? g.Name + ": " : "") + sub.Live); }, null, 0, 200))
                using (var sen = new GpuSensor(g, l))
                {
                    try
                    {
                        using (var d = new Gpu(g))
                        {
                            if (kind == "combo") { cpu = new Stress.CpuLoad(); cpu.Start(""); clk = new Stress.CpuClock(); }
                            o = kind == "vram" ? d.Vram(sub, (int)(sec * share), sen) : d.Load(sub, (int)(sec * share), sen, cpu);
                        }
                    }
                    catch (GpuDead e) { o = new Outcome(Lv.Fail, g.Name + ": card bị treo giữa chừng (" + e.Message + ")."); }
                    catch (Exception e) { o = new Outcome(Lv.None, g.Name + ": không test được, " + e.Message + "."); }
                    finally { hot = sen.MaxTemp; if (cpu != null) { cpu.Stop(); if (clk != null) clk.Dispose(); if (clk != null && o != null && o.Status == Lv.Pass) clk.AddTo(o, g.IsDiscrete); } }
                }
                if (cpu != null && cpu.Errors > 0) o = new Outcome(Lv.Fail, "CPU tính sai khi chạy cùng card. Nguồn hoặc main không ổn định.");
                // card tích hợp nằm chung chip với CPU, chạy 90-95°C khi tải nặng vẫn là bình thường
                else if (cpu != null && !cpu.Full && o != null && o.Status == Lv.Pass) { o.Status = Lv.None; o.Detail = Stress.CpuLoad.Busy; o.Extra.RemoveAll(f => f.Cat == "Nhiệt độ"); }
                if (hot >= (g.IsDiscrete ? 87 : 97)) all.Extra.Add(new Finding(Lv.Warn, "Nhiệt độ", "Card nóng tới " + Math.Round(hot) + "°C", g.Name + ". Nên vệ sinh và thay keo tản nhiệt."));
                if (o == null)      // bấm Dừng không được xóa lỗi đã thấy
                {
                    if (all.Status != Lv.Fail) { all.Status = Lv.None; txt.Insert(0, "Đã dừng giữa chừng."); }
                    break;
                }
                txt.Add(o.Detail); all.Extra.AddRange(o.Extra);
                if (o.Status == Lv.Fail) all.Status = Lv.Fail;
                else if (o.Status == Lv.None && all.Status != Lv.Fail && (g.IsDiscrete || disc.Count == 0)) all.Status = Lv.None;
                else if (o.Status == Lv.None) all.Extra.Add(new Finding(Lv.Info, "Card tích hợp", "Chưa test được card tích hợp " + g.Name, o.Detail) { Limit = true });
                off += share;
            }
            all.Detail = string.Join(" ", txt.ToArray()); return all;
        }
    }
}
