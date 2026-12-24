"""Generate crisp Microsoft Store MSIX PNG assets matching Flick's obsidian radial icon."""
from math import cos, radians, sin
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent / "Assets"


def render_mark(size):
    """Render Flick's supersampled Apple-style obsidian squircle icon with transparent corners."""
    s = 4
    n = size * s
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))

    # Rounded squircle mask
    pad = int(n * 0.06)
    rad = int(n * 0.22)
    mask = Image.new("L", (n, n), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([pad, pad, n - pad - 1, n - pad - 1], radius=rad, fill=255)

    # Vertical obsidian gradient fill
    grad = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grad)
    span = max(1, n - pad * 2)
    for y in range(pad, n - pad):
        t = (y - pad) / span
        r = int(34 - 16 * t)
        g = int(34 - 16 * t)
        b = int(38 - 18 * t)
        gd.line([(pad, y), (n - pad - 1, y)], fill=(r, g, b, 255))
    img = Image.composite(grad, img, mask)

    # Outer specular rim border
    d = ImageDraw.Draw(img)
    rim_w = max(2, int(n * 0.018))
    d.rounded_rectangle(
        [pad, pad, n - pad - 1, n - pad - 1],
        radius=rad,
        outline=(78, 78, 86, 220),
        width=rim_w,
    )

    cx = cy = n / 2.0
    ring_r = n * 0.305
    ring_w = max(2, int(n * 0.022))
    d.ellipse(
        [cx - ring_r, cy - ring_r, cx + ring_r, cy + ring_r],
        outline=(68, 68, 76, 255),
        width=ring_w,
    )

    # Smooth filled annulus for upper System Blue (#0A84FF) sweep (-140 to -40 deg)
    arc_layer = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    ad = ImageDraw.Draw(arc_layer)
    half_t = n * 0.026
    r_out = ring_r + half_t
    r_in = ring_r - half_t
    start_deg, end_deg = -142.0, -38.0
    steps = 96
    pts = []
    for i in range(steps + 1):
        a = radians(start_deg + (end_deg - start_deg) * i / steps)
        pts.append((cx + cos(a) * r_out, cy + sin(a) * r_out))
    for i in range(steps, -1, -1):
        a = radians(start_deg + (end_deg - start_deg) * i / steps)
        pts.append((cx + cos(a) * r_in, cy + sin(a) * r_in))
    ad.polygon(pts, fill=(10, 132, 255, 255))
    for deg in (start_deg, end_deg):
        a = radians(deg)
        ex, ey = cx + cos(a) * ring_r, cy + sin(a) * ring_r
        ad.ellipse([ex - half_t, ey - half_t, ex + half_t, ey + half_t], fill=(10, 132, 255, 255))
    img = Image.alpha_composite(img, arc_layer)

    # Center white pivot ring + blue dot + upward rounded arrow
    d = ImageDraw.Draw(img)
    white = (245, 245, 247, 255)
    stroke_w = max(2, int(n * 0.044))
    half_sw = stroke_w / 2.0

    # Shaft from pivot to arrow tip
    tip_y = cy - n * 0.19
    pivot_y = cy + n * 0.025
    d.line([(cx, pivot_y - n * 0.065), (cx, tip_y + half_sw)], fill=white, width=stroke_w)
    # Arrowhead wings
    wing_dx = n * 0.088
    wing_dy = tip_y + n * 0.088
    d.line([(cx - wing_dx, wing_dy), (cx, tip_y + half_sw * 0.3)], fill=white, width=stroke_w)
    d.line([(cx + wing_dx, wing_dy), (cx, tip_y + half_sw * 0.3)], fill=white, width=stroke_w)
    # Rounded caps for arrow tip and wings
    for px, py in ((cx, tip_y + half_sw * 0.3), (cx - wing_dx, wing_dy), (cx + wing_dx, wing_dy)):
        d.ellipse([px - half_sw, py - half_sw, px + half_sw, py + half_sw], fill=white)

    # Pivot outer ring + inner System Blue dot
    pr_out = n * 0.078
    pr_in = n * 0.036
    d.ellipse([cx - pr_out, pivot_y - pr_out, cx + pr_out, pivot_y + pr_out], fill=white)
    d.ellipse([cx - pr_in, pivot_y - pr_in, cx + pr_in, pivot_y + pr_in], fill=(10, 132, 255, 255))

    return img.resize((size, size), Image.Resampling.LANCZOS)


def center_on_canvas(mark, width, height, mark_fraction, bg):
    canvas = Image.new("RGBA", (width, height), bg)
    target = max(1, int(min(width, height) * mark_fraction))
    resized = mark.resize((target, target), Image.Resampling.LANCZOS)
    x = (width - target) // 2
    y = (height - target) // 2
    canvas.alpha_composite(resized, (x, y))
    return canvas


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    master = render_mark(512)
    obsidian = (16, 16, 18, 255)
    transparent = (0, 0, 0, 0)

    # Required base package visual assets
    master.resize((50, 50), Image.Resampling.LANCZOS).save(OUT / "StoreLogo.png")
    center_on_canvas(master, 44, 44, 0.90, transparent).save(OUT / "Square44x44Logo.png")
    center_on_canvas(master, 150, 150, 0.62, transparent).save(OUT / "Square150x150Logo.png")
    center_on_canvas(master, 310, 150, 0.64, obsidian).save(OUT / "Wide310x150Logo.png")
    center_on_canvas(master, 310, 310, 0.56, obsidian).save(OUT / "Square310x310Logo.png")
    center_on_canvas(master, 620, 300, 0.44, obsidian).save(OUT / "SplashScreen.png")

    # Helpful Partner Center listing icon (optional upload in Store listing step)
    master.resize((300, 300), Image.Resampling.LANCZOS).save(OUT / "StoreListing-300x300.png")

    print("Generated Microsoft Store assets in", OUT)


if __name__ == "__main__":
    main()
