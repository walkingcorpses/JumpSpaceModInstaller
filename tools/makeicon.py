"""Draws src/app.ico: the Catamaran from above over a hologram ring, on dark glass."""
import os
from PIL import Image, ImageDraw, ImageFilter
S = 1024
def layer(): i = Image.new("RGBA", (S, S)); return i, ImageDraw.Draw(i)
tile, d = layer(); d.rounded_rectangle((0, 0, S - 1, S - 1), 190, fill=(9, 24, 33, 255), outline=(98, 200, 232, 255), width=26)
ring, d = layer(); d.ellipse((170, 560, 854, 880), outline=(98, 200, 232, 255), width=34)
half = [(0, 21.8), (4, 21.8), (8, 23.7), (8, 35.7), (13.2, 35.7), (18, -3), (18, -10), (20, -12), (29, -19), (29, -23), (26, -27), (18, -29), (14, -34), (4, -35.6), (3, -32), (0, -32)] # metres, right half
ship = [(int(512 + s * x * 13), int(470 - z * 11)) for s, h in ((1, half), (-1, half[::-1])) for x, z in h]
glow, d = layer(); d.polygon(ship, fill=(63, 196, 245, 255)); glow = glow.filter(ImageFilter.GaussianBlur(46))
body, d = layer(); d.polygon(ship, fill=(63, 172, 214, 255)); d.line(ship + ship[:2], fill=(233, 250, 255, 255), width=30, joint="curve"); d.ellipse((400, 590, 624, 800), fill=(233, 250, 255, 255)); d.polygon([(460, 700), (460, 430), (490, 360), (534, 360), (564, 430), (564, 700)], fill=(233, 250, 255, 255))
for l in (ring, glow, body): tile = Image.alpha_composite(tile, l)
tile.resize((256, 256), Image.LANCZOS).save(os.path.join(os.path.dirname(__file__), "..", "src", "app.ico"), sizes=[(n, n) for n in (16, 24, 32, 48, 64, 128, 256)])
