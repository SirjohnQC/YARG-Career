"""Procedural Garage Days textures for the career menus.

Usage: python make_garage_textures.py <out_dir> [name ...]
With no names, writes every texture. Each texture group has its own seeded RNG, so
regenerating one group never changes another. Output: Assets/Resources/Career/GarageDays.
"""
import sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
rng = np.random.default_rng(1977)


def tile_noise(size, scale, octaves=4, gen=None):
    """Tileable value noise in [0,1] via FFT-free wrap: sum of upsampled random grids with wrap."""
    acc = np.zeros((size, size))
    amp, total = 1.0, 0.0
    for o in range(octaves):
        cells = max(2, int(scale * (2 ** o)))
        grid = (gen or rng).random((cells, cells))
        img = Image.fromarray((grid * 255).astype(np.uint8))
        # wrap-pad then resize so edges match
        pad = np.pad(grid, 1, mode="wrap")
        img = Image.fromarray((pad * 255).astype(np.uint8)).resize(
            ((cells + 2) * size // cells, (cells + 2) * size // cells), Image.BICUBIC)
        off = size // cells
        arr = np.asarray(img, dtype=float)[off:off + size, off:off + size] / 255.0
        acc += arr * amp
        total += amp
        amp *= 0.5
    return acc / total


def paper():
    s = 512
    base = np.array([0xDC, 0xD3, 0xB8], dtype=float)
    n = tile_noise(s, 4, 5)
    fine = rng.normal(0, 1, (s, s))
    fine = np.asarray(Image.fromarray(((fine * 20) + 128).clip(0, 255).astype(np.uint8)).filter(
        ImageFilter.GaussianBlur(0.6)), dtype=float) - 128
    # fibres: short faint strokes, wrapped
    fib = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(fib)
    for _ in range(260):
        x, y = rng.random() * s, rng.random() * s
        a = rng.random() * math.pi
        l = 6 + rng.random() * 18
        for dx in (-s, 0, s):
            for dy in (-s, 0, s):
                d.line([(x + dx, y + dy), (x + dx + math.cos(a) * l, y + dy + math.sin(a) * l)],
                       fill=int(30 + rng.random() * 40), width=1)
    fib = np.asarray(fib.filter(ImageFilter.GaussianBlur(0.5)), dtype=float)
    shade = (n - 0.5) * 22 + fine * 0.35 - fib * 0.25
    rgb = (base[None, None, :] + shade[..., None] * np.array([1.0, 0.95, 0.85])).clip(0, 255)
    Image.fromarray(rgb.astype(np.uint8)).save(f"{OUT}/paper.png", optimize=True)


def torn_edge():
    w, h = 1024, 64
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    # jagged line: random walk + high-frequency jitter
    ys, y = [], 30.0
    for x in range(w + 1):
        y += rng.normal(0, 1.2)
        y = min(max(y, 14), 46)
        ys.append(y + rng.normal(0, 1.5))
    paper_c = (0xDC, 0xD3, 0xB8, 255)
    fibre_c = (0xEE, 0xE8, 0xD6, 255)
    d = ImageDraw.Draw(img)
    # paper body below the tear (strip is placed on a sheet's top edge, paper side down)
    d.polygon([(0, h)] + [(x, ys[x]) for x in range(w + 1)] + [(w, h)], fill=paper_c)
    # lighter torn fibre rim just above the edge
    rim = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dr = ImageDraw.Draw(rim)
    dr.polygon([(0, h)] + [(x, ys[x] - 3 - abs(rng.normal(0, 1.5))) for x in range(w + 1)] + [(w, h)], fill=fibre_c)
    rim = rim.filter(ImageFilter.GaussianBlur(0.7))
    out = Image.alpha_composite(rim, img)
    out.save(f"{OUT}/paper_torn_edge.png", optimize=True)


def tape():
    w, h = 256, 96
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    left = [(12 + abs(rng.normal(0, 4)), y) for y in range(8, h - 8, 4)]
    right = [(w - 12 - abs(rng.normal(0, 4)), y) for y in range(h - 8, 8, -4)]
    d.polygon(left + right, fill=(0xEA, 0xD8, 0xA4, 215))
    arr = np.asarray(img, dtype=float)
    n = tile_noise(256, 6, 3)[:h, :w]
    streak = np.tile(rng.normal(0, 1, (1, w)), (h, 1))
    streak = np.asarray(Image.fromarray(((streak * 30) + 128).clip(0, 255).astype(np.uint8)).filter(
        ImageFilter.GaussianBlur(2)), dtype=float) - 128
    arr[..., :3] += ((n - 0.5) * 18 + streak * 0.15)[..., None]
    arr[..., 3] *= (0.85 + (n - 0.5) * 0.2)
    Image.fromarray(arr.clip(0, 255).astype(np.uint8)).save(f"{OUT}/tape.png", optimize=True)


def halftone():
    s, cell = 256, 8
    big = 4
    img = Image.new("L", (s * big, s * big), 0)
    d = ImageDraw.Draw(img)
    n = tile_noise(s, 2, 2)
    for cy in range(0, s, cell):
        for cx in range(0, s, cell):
            for off in (0, cell // 2):  # 45° grid
                x, y = (cx + off) % s, (cy + off) % s
                r = (0.06 + 0.22 * n[int(y) % s, int(x) % s]) * cell
                for dx in (-s, 0, s):
                    for dy in (-s, 0, s):
                        X, Y = (x + dx) * big, (y + dy) * big
                        d.ellipse([X - r * big, Y - r * big, X + r * big, Y + r * big], fill=255)
    alpha = img.resize((s, s), Image.LANCZOS)
    out = Image.merge("RGBA", (Image.new("L", (s, s), 255),) * 3 + (alpha,))
    out.save(f"{OUT}/halftone.png", optimize=True)


def grain():
    s = 256
    a = rng.random((s, s))
    speck = (a > 0.985) * (120 + rng.random((s, s)) * 135)
    fine = (rng.random((s, s)) ** 6) * 70
    alpha = Image.fromarray(np.maximum(speck, fine).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.4))
    out = Image.merge("RGBA", (Image.new("L", (s, s), 255),) * 3 + (alpha,))
    out.save(f"{OUT}/grain.png", optimize=True)


def marker_path(points, width, jitter):
    """Return list of (x,y,w) samples along a polyline with wobble and varying width."""
    out = []
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        steps = int(max(abs(x1 - x0), abs(y1 - y0)) / 2) + 1
        for i in range(steps):
            t = i / steps
            out.append((x0 + (x1 - x0) * t + rng.normal(0, jitter),
                        y0 + (y1 - y0) * t + rng.normal(0, jitter),
                        width * (0.8 + 0.3 * rng.random())))
    return out


def stamp(d, samples, fill):
    for x, y, w in samples:
        d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=fill)


def scribble_outline():
    w, h, big = 256, 128, 4
    img = Image.new("L", (w * big, h * big), 0)
    d = ImageDraw.Draw(img)
    m = 14
    pts = [(m + 2, m + 4), (w - m, m), (w - m + 3, h - m - 2), (m - 1, h - m + 2), (m + 1, m - 3), (m + 30, m + 1)]
    pts = [(x * big, y * big) for x, y in pts]
    stamp(d, marker_path(pts, 7 * big, 0.8 * big / 2), 255)
    img = img.filter(ImageFilter.GaussianBlur(big * 0.6)).resize((w, h), Image.LANCZOS)
    out = Image.merge("RGBA", (Image.new("L", (w, h), 255),) * 3 + (img,))
    out.save(f"{OUT}/scribble_outline.png", optimize=True)


def underline():
    w, h, big = 512, 48, 4
    img = Image.new("L", (w * big, h * big), 0)
    d = ImageDraw.Draw(img)
    pts = []
    for i in range(0, 33):
        x = 10 + i * (w - 20) / 32
        y = 26 + math.sin(i * 0.5) * 3 - i * 0.15
        pts.append((x * big, y * big))
    stamp(d, marker_path(pts, 9 * big, 0.5 * big / 2), 255)
    img = img.filter(ImageFilter.GaussianBlur(big * 0.5)).resize((w, h), Image.LANCZOS)
    out = Image.merge("RGBA", (Image.new("L", (w, h), 255),) * 3 + (img,))
    out.save(f"{OUT}/underline.png", optimize=True)



# ---- Road map, setlist and story art (own RNG so the set above never shifts) ----
rng2 = np.random.default_rng(2002)


def map_paper():
    """Tileable paper with a faint printed road-map look: grid, a couple of roads, contour lines."""
    s = 512
    base = np.array([0xDC, 0xD3, 0xB8], dtype=float)
    n = tile_noise(s, 4, 5, rng2)
    fine = rng2.normal(0, 1, (s, s))
    fine = np.asarray(Image.fromarray(((fine * 18) + 128).clip(0, 255).astype(np.uint8)).filter(
        ImageFilter.GaussianBlur(0.6)), dtype=float) - 128
    lines = Image.new("L", (s, s), 0)
    d = ImageDraw.Draw(lines)
    for i in range(0, s, 64):  # printed grid
        d.line([(i, 0), (i, s)], fill=60, width=1)
        d.line([(0, i), (s, i)], fill=60, width=1)
    for k in range(4):  # wrapping minor roads: mixed harmonics, two horizontal-ish, two vertical-ish
        ph = rng2.random(3) * 6.28
        amp = 18 + rng2.random(3) * np.array([40, 18, 8])
        o0 = rng2.random() * s
        def off(v):
            return o0 + sum(amp[h] * math.sin(v / s * 6.28318 * (h + 1) + ph[h]) for h in range(3))
        pts = [(v, off(v) % s) for v in range(0, s + 1, 4)]
        if k % 2:
            pts = [(y, x) for x, y in pts]
        for (x0, y0_), (x1, y1_) in zip(pts, pts[1:]):
            if abs(y1_ - y0_) < s / 2 and abs(x1 - x0) < s / 2:
                d.line([(x0, y0_), (x1, y1_)], fill=110, width=3 if k < 2 else 2)
    for c in range(5):  # contour rings (wrapped)
        cx, cy, r = rng2.random() * s, rng2.random() * s, 30 + rng2.random() * 90
        for ring in range(3):
            rr = r + ring * 14
            for dx in (-s, 0, s):
                for dy in (-s, 0, s):
                    d.ellipse([cx + dx - rr, cy + dy - rr * 0.7, cx + dx + rr, cy + dy + rr * 0.7], outline=45, width=1)
    lines = np.asarray(lines.filter(ImageFilter.GaussianBlur(0.5)), dtype=float)
    shade = (n - 0.5) * 20 + fine * 0.35 - lines * 0.22
    tint = np.array([1.0, 0.92, 0.80])
    rgb = (base[None, None, :] + shade[..., None] * tint).clip(0, 255)
    Image.fromarray(rgb.astype(np.uint8)).save(f"{OUT}/map_paper.png", optimize=True)


def marker_stroke():
    """A horizontal felt-marker stroke, white on alpha, ragged top/bottom edges, no end caps (tiles in x)."""
    w, h, big = 256, 32, 4
    img = Image.new("L", (w * big, h * big), 0)
    d = ImageDraw.Draw(img)
    top, bot = [], []
    for x in range(0, w * big + 1, big):
        t = x / (w * big) * 6.28318
        top.append((x, (9 + math.sin(t * 2) * 1.2 + rng2.normal(0, 0.6)) * big))
        bot.append((x, (23 + math.sin(t * 3 + 1) * 1.2 + rng2.normal(0, 0.6)) * big))
    d.polygon(top + bot[::-1], fill=235)
    arr = np.asarray(img, dtype=float)
    streak = np.tile(rng2.normal(0, 1, (h * big, 1)), (1, w * big))  # dry-marker streaks along x
    arr = arr * (0.85 + 0.15 * np.clip(streak, -1, 1))
    img = Image.fromarray(arr.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(big * 0.5))
    img = img.resize((w, h), Image.LANCZOS)
    Image.merge("RGBA", (Image.new("L", (w, h), 255),) * 3 + (img,)).save(f"{OUT}/marker_stroke.png", optimize=True)


def dash_stroke():
    """One pencil dash and one gap (tiles in x), white on alpha."""
    w, h, big = 128, 16, 4
    img = Image.new("L", (w * big, h * big), 0)
    d = ImageDraw.Draw(img)
    stamp_pts = marker_path([(8 * big, 8 * big), (60 * big, 8.5 * big)], 3.2 * big, 0.25 * big)
    for x, y, wd in stamp_pts:
        d.ellipse([x - wd / 2, y - wd / 2, x + wd / 2, y + wd / 2], fill=int(150 + rng2.random() * 90))
    img = img.filter(ImageFilter.GaussianBlur(big * 0.4)).resize((w, h), Image.LANCZOS)
    Image.merge("RGBA", (Image.new("L", (w, h), 255),) * 3 + (img,)).save(f"{OUT}/dash_stroke.png", optimize=True)


def star():
    """A hand-inked five-point star, white on alpha."""
    s, big = 64, 8
    img = Image.new("L", (s * big, s * big), 0)
    d = ImageDraw.Draw(img)
    c = s * big / 2
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5 + rng2.normal(0, 0.03)
        r = (s * big * 0.46 if i % 2 == 0 else s * big * 0.20) * (1 + rng2.normal(0, 0.04))
        pts.append((c + math.cos(a) * r, c + 2 * big + math.sin(a) * r))
    d.polygon(pts, fill=255)
    img = img.filter(ImageFilter.GaussianBlur(big * 0.5)).resize((s, s), Image.LANCZOS)
    Image.merge("RGBA", (Image.new("L", (s, s), 255),) * 3 + (img,)).save(f"{OUT}/star.png", optimize=True)


def pin():
    """A red push-pin seen from above, with highlight and a soft shadow (coloured, RGBA)."""
    s, big = 64, 8
    S = s * big
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sh = Image.new("L", (S, S), 0)
    ImageDraw.Draw(sh).ellipse([S * 0.30, S * 0.34, S * 0.86, S * 0.90], fill=150)
    sh = sh.filter(ImageFilter.GaussianBlur(big * 3))
    img = Image.alpha_composite(img, Image.merge("RGBA", (Image.new("L", (S, S), 0),) * 3 + (sh,)))
    d = ImageDraw.Draw(img)
    d.ellipse([S * 0.18, S * 0.16, S * 0.74, S * 0.72], fill=(0xA1, 0x3B, 0x30, 255))
    d.ellipse([S * 0.24, S * 0.22, S * 0.66, S * 0.64], fill=(0xB8, 0x4A, 0x3D, 255))
    d.ellipse([S * 0.30, S * 0.26, S * 0.44, S * 0.40], fill=(0xF2, 0xC9, 0xB8, 200))
    img.resize((s, s), Image.LANCZOS).save(f"{OUT}/pin.png", optimize=True)


def sticky_note():
    """A yellowed sticky note with a slight curl shadow at the bottom-right (coloured, RGBA)."""
    s = 512
    base = np.array([0xE3, 0xD3, 0x92], dtype=float)
    n = np.asarray(Image.fromarray((rng2.random((8, 8)) * 255).astype(np.uint8)).resize((s, s), Image.BICUBIC)
                   .filter(ImageFilter.GaussianBlur(24)), dtype=float) / 255.0
    rgb = base[None, None, :] + ((n - 0.5) * 14)[..., None] + rng2.normal(0, 2.5, (s, s))[..., None]
    yy, xx = np.mgrid[0:s, 0:s] / s
    curl = np.clip((xx + yy - 1.55) * 3.0, 0, 1)  # darker toward the bottom-right corner
    top = np.clip(1 - yy * 8, 0, 1) * 10  # sticky strip slightly darker at the top
    rgb = rgb - curl[..., None] * 38 - top[..., None]
    alpha = np.full((s, s), 255.0)
    m = 6
    alpha[:m, :] = alpha[-m:, :] = 0
    alpha[:, :m] = alpha[:, -m:] = 0
    cut = (xx + yy) > 1.93  # dog-eared corner
    alpha[cut] = 0
    img = Image.fromarray(np.dstack([rgb.clip(0, 255), alpha]).astype(np.uint8), "RGBA")
    img.save(f"{OUT}/sticky_note.png", optimize=True)


def stain():
    """A coffee-cup ring, white on alpha (tint brown in code)."""
    s, big = 256, 2
    S = s * big
    img = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(img)
    c, r = S / 2, S * 0.36
    pts = [(c + math.cos(a) * r * (1 + rng2.normal(0, 0.01)), c + math.sin(a) * r * (1 + rng2.normal(0, 0.01)))
           for a in np.linspace(0, 6.28318, 240)]
    for i, (x, y) in enumerate(pts):
        w = (5 + 4 * math.sin(i / 240 * 6.28 * 3)) * big
        d.ellipse([x - w, y - w, x + w, y + w], fill=int(110 + rng2.random() * 60))
    inner = Image.new("L", (S, S), 0)
    ImageDraw.Draw(inner).ellipse([c - r, c - r, c + r, c + r], fill=10)
    img = Image.fromarray(np.maximum(np.asarray(img), np.asarray(inner)))
    img = img.filter(ImageFilter.GaussianBlur(big * 1.5)).resize((s, s), Image.LANCZOS)
    Image.merge("RGBA", (Image.new("L", (s, s), 255),) * 3 + (img,)).save(f"{OUT}/stain.png", optimize=True)


# ---- Later additions (own RNG again) ----
rng3 = np.random.default_rng(3003)


def scribble_ring():
    """A marker circle drawn in one go, overshooting where it closes: the map's selection ring."""
    s, big = 256, 4
    img = Image.new("L", (s * big, s * big), 0)
    d = ImageDraw.Draw(img)
    c, r = s / 2, s / 2 - 16
    pts = []
    turns = 1.18
    for i in range(0, 90):
        t = i / 89
        a = -2.2 + t * turns * 2 * math.pi
        rr = r * (1 + 0.035 * math.sin(a * 3 + 0.7) + rng3.normal(0, 0.004)) - t * 7
        pts.append(((c + math.cos(a) * rr * 0.98) * big, (c + math.sin(a) * rr) * big))
    stamp(d, marker_path(pts, 8 * big, 0.6 * big / 2), 255)
    img = img.filter(ImageFilter.GaussianBlur(big * 0.6)).resize((s, s), Image.LANCZOS)
    out = Image.merge("RGBA", (Image.new("L", (s, s), 255),) * 3 + (img,))
    out.save(f"{OUT}/scribble_ring.png", optimize=True)


FIRST_SET = (paper, torn_edge, tape, halftone, grain, scribble_outline, underline)
SECOND_SET = (map_paper, marker_stroke, dash_stroke, star, pin, sticky_note, stain)
THIRD_SET = (scribble_ring,)

if __name__ == "__main__":
    wanted = set(sys.argv[2:])
    for f in FIRST_SET + SECOND_SET + THIRD_SET:
        if not wanted or f.__name__ in wanted:
            f()
            print("ok", f.__name__)

