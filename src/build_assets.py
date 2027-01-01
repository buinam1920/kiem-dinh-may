"""Biên dịch shader (d3dcompiler của Windows) và vẽ icon. Gọi từ build.ps1."""
import ctypes as c, os, sys
here = os.path.dirname(os.path.abspath(__file__)); out = os.path.join(here, "obj"); os.makedirs(out, exist_ok=True)
dll = c.WinDLL("d3dcompiler_47.dll"); src = open(os.path.join(here, "shaders.hlsl"), "rb").read()
def blob(p):
    vt = c.cast(c.cast(p, c.POINTER(c.c_void_p))[0], c.POINTER(c.c_void_p))
    ptr = c.WINFUNCTYPE(c.c_void_p, c.c_void_p)(vt[3])(p); n = c.WINFUNCTYPE(c.c_size_t, c.c_void_p)(vt[4])(p)
    return c.string_at(ptr, n)
for name in "Fill Verify Poke Burn Compare CompareTex VSMain PSMain".split():
    code, err = c.c_void_p(), c.c_void_p()
    prof = {"VSMain": b"vs_5_0", "PSMain": b"ps_5_0"}.get(name, b"cs_5_0")
    hr = dll.D3DCompile(src, c.c_size_t(len(src)), None, None, None, name.encode(), prof, 1 << 15, 0, c.byref(code), c.byref(err))
    if hr < 0: sys.exit(name + ": " + blob(err).decode(errors="replace"))
    open(os.path.join(out, name + ".cso"), "wb").write(blob(code))
from PIL import Image, ImageDraw
im = Image.new("RGBA", (256, 256)); d = ImageDraw.Draw(im)
d.rounded_rectangle((8, 8, 248, 248), 52, fill="#0B5CAD"); d.line((68, 134, 112, 178, 190, 84), fill="white", width=28, joint="curve")
im.save(os.path.join(out, "app.ico"), sizes=[(16, 16), (32, 32), (48, 48), (256, 256)])
print("assets ok")
