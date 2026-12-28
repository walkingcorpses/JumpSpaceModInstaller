"""Draws src/app.ico: a ship from above over a hologram ring, on dark glass."""
import os
from PIL import Image, ImageDraw, ImageFilter
S = 1024
def layer(): i = Image.new("RGBA", (S, S)); return i, ImageDraw.Draw(i)
tile, d = layer(); d.rounded_rectangle((0, 0, S - 1, S - 1), 190, fill=(9, 24, 33, 255), outline=(98, 200, 232, 255), width=26)
ring, d = layer(); d.ellipse((170, 560, 854, 880), outline=(98, 200, 232, 255), width=34)
ship = [(512, 110), (580, 330), (620, 470), (880, 640), (880, 730), (640, 690), (610, 780), (414, 780), (384, 690), (144, 730), (144, 640), (404, 470), (444, 330)]
glow, d = layer(); d.polygon(ship, fill=(63, 196, 245, 255)); glow = glow.filter(ImageFilter.GaussianBlur(46))
body, d = layer(); d.polygon(ship, fill=(63, 172, 214, 255)); d.line(ship + ship[:2], fill=(233, 250, 255, 255), width=30, joint="curve"); d.polygon([(512, 330), (556, 480), (512, 560), (468, 480)], fill=(233, 250, 255, 255))
for l in (ring, glow, body): tile = Image.alpha_composite(tile, l)
tile.resize((256, 256), Image.LANCZOS).save(os.path.join(os.path.dirname(__file__), "..", "src", "app.ico"), sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])
