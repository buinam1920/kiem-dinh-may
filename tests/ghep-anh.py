import os
import sys
from PIL import Image

sys.stdout.reconfigure(encoding="utf-8")

if len(sys.argv) < 2:
    raise SystemExit("Dung: ghep-anh.py <thu_muc_xuat> <thu_muc_anh_1> [thu_muc_anh_2 ...]")

if len(sys.argv) == 2:
    out_dir, src_dirs = ".", [sys.argv[1]]
else:
    out_dir, src_dirs = sys.argv[1], sys.argv[2:]

os.makedirs(out_dir, exist_ok=True)


def find_img(name):
    for d in src_dirs:
        p = os.path.join(d, f"{name}.png")
        if os.path.isfile(p):
            return p
    raise FileNotFoundError(f"Khong thay {name}.png trong {src_dirs}")


def make_grid(names, cols, width, gap, bg):
    imgs = [Image.open(find_img(n)).convert("RGB") for n in names]
    imgs = [i.resize((width, i.height * width // i.width), Image.LANCZOS) for i in imgs]
    rows = [imgs[i : i + cols] for i in range(0, len(imgs), cols)]
    hs = [max(i.height for i in r) for r in rows]
    total_w = cols * width + (cols - 1) * gap
    total_h = sum(hs) + (len(rows) - 1) * gap
    canvas = Image.new("RGB", (total_w, total_h), bg)
    y = 0
    for r, h in zip(rows, hs):
        for j, i in enumerate(r):
            canvas.paste(i, (j * (width + gap), y))
        y += h + gap
    return canvas


SHEETS = [
    ("sheet_a.png", "home scanning scan stress running stopped screen keys touch".split(), 3, 760, 0, "white"),
    ("sheet_b.png", "audio cam ports body done rescan lap0 lap1 lap2".split(), 3, 760, 0, "white"),
    ("sheet_c.png", "lapscan pcswell swscan swport batt unsure desk ups two".split(), 3, 760, 0, "white"),
    ("pin_chet.png", "dead deadport lapscan cam".split(), 2, 1000, 12, "#222222"),
    ("sac.png", "p8 p9 p70 pblind".split(), 2, 1000, 12, "#222222"),
]

for fname, names, cols, width, gap, bg in SHEETS:
    out_path = os.path.join(out_dir, fname)
    img = make_grid(names, cols, width, gap, bg)
    img.save(out_path)
    print(fname, img.size)
