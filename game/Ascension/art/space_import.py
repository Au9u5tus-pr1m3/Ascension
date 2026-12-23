"""Writes the texture import settings for the space maps: mipmaps, BC7 compression, never re-imported by the editor on its own.
    python3 art/space_import.py     then     tools/gd.sh --import"""
import glob, os, re
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "textures", "space"); C = os.path.join(D, "..", "..", "..", ".godot", "imported")
WANT = {"compress/mode": "2", "compress/high_quality": "true", "mipmaps/generate": "true", "mipmaps/limit": "-1", "detect_3d/compress_to": "0", "roughness/mode": "0", "process/fix_alpha_border": "false"}
for f in sorted(glob.glob(D + "/*.jpg") + glob.glob(D + "/*.png")):
    n = os.path.basename(f); w = dict(WANT)
    if n == "rings.png": w["compress/mode"] = "0"; w["compress/high_quality"] = "false"
    p = f + ".import"; s = open(p).read() if os.path.exists(p) else '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n\n[deps]\n\nsource_file="res://assets/textures/space/%s"\n\n[params]\n\n' % n
    old = s
    for k, v in w.items(): s = re.sub(r"(?m)^%s=.*$" % re.escape(k), f"{k}={v}", s) if re.search(r"(?m)^%s=" % re.escape(k), s) else s.rstrip("\n") + f"\n{k}={v}\n"
    if s != old:
        open(p, "w").write(s)
        for g in glob.glob(f"{C}/{n}-*"): os.remove(g)
        print("set", n)
