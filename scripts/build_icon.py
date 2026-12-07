"""Draws package/thunderstore/icon.png (256x256, the size Thunderstore asks for)."""
from pathlib import Path

from PIL import Image, ImageDraw

S, K = 256, 4  # drawn at 4x and scaled down, for smooth edges
INK = (10, 12, 16, 255)
img = Image.new("RGBA", (S * K, S * K), (38, 44, 52, 255))
d = ImageDraw.Draw(img)


def xy(pts):
    return [(x * K, y * K) for x, y in pts]


def shape(pts, color):
    d.polygon(xy(pts), fill=color, outline=INK, width=5 * K)


def ring(cx, cy, rx, color, w, ry=None, start=0, end=360):
    """Ring of width w centred on the radius, over a dark border."""
    ry = rx if ry is None else ry
    for c, width in ((INK, w + 10), (color, w)):
        ax, ay = rx + width / 2, ry + width / 2
        d.arc(xy([(cx - ax, cy - ay), (cx + ax, cy + ay)]), start, end, fill=c, width=round(width * K))


# map grid
for i in range(0, S, 32):
    d.line(xy([(i, 0), (i, S)]), fill=(52, 60, 70, 255), width=2 * K)
    d.line(xy([(0, i), (S, i)]), fill=(52, 60, 70, 255), width=2 * K)

WHITE = (236, 239, 244, 255)
DIM = (54, 62, 74, 255)
GEM = (226, 84, 150, 255)
GEM_LIGHT = (246, 150, 196, 255)
cx, cy, R = 128, 128, 96

# countdown ring: lit segments are the kills still to go
n, left, gap = 10, 6, 9
for i in range(n):
    start = -90 + i * 360 / n + gap / 2
    ring(cx, cy, R, WHITE if i < left else DIM, 18, start=start, end=start + 360 / n - gap)

# the rare drop: a cut gem
top, mid, bot = 72, 108, 186
shape([(cx - 46, mid), (cx - 24, top), (cx + 24, top), (cx + 46, mid), (cx, bot)], GEM)
shape([(cx - 24, top), (cx + 24, top), (cx + 12, mid), (cx - 12, mid)], GEM_LIGHT)
d.line(xy([(cx - 12, mid), (cx, bot - 6)]), fill=INK, width=4 * K)
d.line(xy([(cx + 12, mid), (cx, bot - 6)]), fill=INK, width=4 * K)
d.line(xy([(cx - 44, mid), (cx + 44, mid)]), fill=INK, width=4 * K)

out = Path(__file__).resolve().parent.parent / "package" / "thunderstore" / "icon.png"
out.parent.mkdir(parents=True, exist_ok=True)
img.resize((S, S), Image.LANCZOS).save(out)
print(out)
