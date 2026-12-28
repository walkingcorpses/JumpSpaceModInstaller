"""Puts the window test's pictures side by side: sheet.py <folder> <out.jpg>"""
import glob, sys
from PIL import Image
f = sorted(glob.glob(sys.argv[1] + "/*.png")); o = Image.new("RGB", (1680, 525 * ((len(f) + 1) // 2)))
for i, n in enumerate(f): o.paste(Image.open(n).convert("RGB").resize((840, 525), Image.LANCZOS), (i % 2 * 840, i // 2 * 525))
o.save(sys.argv[2], quality=92)
