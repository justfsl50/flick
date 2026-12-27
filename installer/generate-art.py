"""Generate crisp branded BMP banners (493x58, 493x312) and License.rtf for the Flick Windows Installer."""
from math import cos, radians, sin
from pathlib import Path
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent
ROOT = OUT.parent


def draw_mark(canvas, cx, cy, size):
    """Render Flick's neutral charcoal radial wheel mark centered at (cx, cy)."""
    s = 4
    n = size * s
    accent = (139, 116, 255, 255)
    img = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    pad = int(n * 0.04)
    rad = int(n * 0.22)
    mask = Image.new("L", (n, n), 0)
    ImageDraw.Draw(mask).rounded_rectangle([pad, pad, n - pad - 1, n - pad - 1], radius=rad, fill=255)
    grad = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grad)
    span = max(1, n - pad * 2)
    for y in range(pad, n - pad):
        t = (y - pad) / span
        gd.line([(pad, y), (n - pad - 1, y)], fill=(int(round(36 - 16 * t)), int(round(36 - 16 * t)), int(round(44 - 18 * t)), 255))
    img = Image.composite(grad, img, mask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([pad, pad, n - pad - 1, n - pad - 1], radius=rad, outline=(76, 78, 94, 220), width=max(2, int(n * 0.02)))
    mx = my = n / 2.0
    ring_r = n * 0.305
    d.ellipse([mx - ring_r, my - ring_r, mx + ring_r, my + ring_r], outline=(68, 70, 84, 255), width=max(2, int(n * 0.022)))
    arc = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    ad = ImageDraw.Draw(arc)
    half_t = n * 0.028
    r_out, r_in = ring_r + half_t, ring_r - half_t
    pts = []
    for i in range(65):
        a = radians(-142 + 104 * i / 64)
        pts.append((mx + cos(a) * r_out, my + sin(a) * r_out))
    for i in range(64, -1, -1):
        a = radians(-142 + 104 * i / 64)
        pts.append((mx + cos(a) * r_in, my + sin(a) * r_in))
    ad.polygon(pts, fill=accent)
    for deg in (-142, -38):
        a = radians(deg)
        ex, ey = mx + cos(a) * ring_r, my + sin(a) * ring_r
        ad.ellipse([ex - half_t, ey - half_t, ex + half_t, ey + half_t], fill=accent)
    img = Image.alpha_composite(img, arc)
    d = ImageDraw.Draw(img)
    white = (250, 250, 252, 255)
    sw = max(2, int(n * 0.044))
    hsw = sw / 2.0
    tip_y = my - n * 0.19
    piv_y = my + n * 0.025
    d.line([(mx, piv_y - n * 0.065), (mx, tip_y + hsw)], fill=white, width=sw)
    wdx, wdy = n * 0.088, tip_y + n * 0.088
    d.line([(mx - wdx, wdy), (mx, tip_y + hsw * 0.3)], fill=white, width=sw)
    d.line([(mx + wdx, wdy), (mx, tip_y + hsw * 0.3)], fill=white, width=sw)
    for px, py in ((mx, tip_y + hsw * 0.3), (mx - wdx, wdy), (mx + wdx, wdy)):
        d.ellipse([px - hsw, py - hsw, px + hsw, py + hsw], fill=white)
    pr_out, pr_in = n * 0.078, n * 0.036
    d.ellipse([mx - pr_out, piv_y - pr_out, mx + pr_out, piv_y + pr_out], fill=white)
    d.ellipse([mx - pr_in, piv_y - pr_in, mx + pr_in, piv_y + pr_in], fill=accent)
    mark = img.resize((size, size), Image.Resampling.LANCZOS)
    canvas.alpha_composite(mark, (cx - size // 2, cy - size // 2))


def make_dialog_bmp():
    """493x312 BMP for Welcome and Finish dialogs (left 164px neutral charcoal panel, right crisp white)."""
    w, h = 493, 312
    img = Image.new("RGBA", (w, h), (255, 255, 255, 255))
    draw = ImageDraw.Draw(img)
    panel_w = 164
    for y in range(h):
        t = y / h
        r = int(round(20 - 6 * t))
        g = int(round(20 - 6 * t))
        b = int(round(25 - 7 * t))
        draw.line([(0, y), (panel_w - 1, y)], fill=(r, g, b, 255))
    # Subtle violet glow halo + 4x-supersampled concentric compass rings behind the Flick mark
    s = 4
    rings = Image.new("RGBA", (panel_w * s, h * s), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rings)
    cx, cy = (panel_w // 2) * s, 128 * s
    for rad, alpha in ((82, 10), (64, 16), (48, 24)):
        rd.ellipse([cx - rad * s, cy - rad * s, cx + rad * s, cy + rad * s], fill=(139, 116, 255, alpha))
    for rad, alpha in ((62, 26), (92, 16)):
        rd.ellipse([cx - rad * s, cy - rad * s, cx + rad * s, cy + rad * s], outline=(182, 168, 255, alpha), width=s)
    img.alpha_composite(rings.resize((panel_w, h), Image.Resampling.LANCZOS), (0, 0))
    draw_mark(img, panel_w // 2, 128, 92)
    draw = ImageDraw.Draw(img)
    # Minimal hairline divider accents
    draw.line([(panel_w, 0), (panel_w, h - 1)], fill=(214, 218, 226, 255), width=1)
    draw.rounded_rectangle([panel_w // 2 - 18, 196, panel_w // 2 + 18, 199], radius=1, fill=(139, 116, 255, 255))
    img.convert("RGB").save(OUT / "dialog.bmp", format="BMP")


def make_banner_bmp():
    """493x58 BMP for interior wizard dialogs (clean white header with right-aligned Flick mark)."""
    w, h = 493, 58
    img = Image.new("RGBA", (w, h), (255, 255, 255, 255))
    draw = ImageDraw.Draw(img)
    draw_mark(img, w - 34, h // 2, 38)
    draw.line([(0, h - 1), (w - 1, h - 1)], fill=(218, 222, 230, 255), width=1)
    img.convert("RGB").save(OUT / "banner.bmp", format="BMP")


def make_license_rtf():
    """Convert LICENSE plain text into clean, readable RTF for Windows Installer RichEdit."""
    text = (ROOT / "LICENSE").read_text(encoding="utf-8").replace("\r\n", "\n").strip()
    escaped = text.replace("\\", "\\\\").replace("{", "\\{").replace("}", "\\}")
    paragraphs = escaped.split("\n\n")
    body = "\\par\n\\par\n".join(p.replace("\n", " ") for p in paragraphs)
    rtf = (
        "{\\rtf1\\ansi\\ansicpg1252\\deff0\\nouicompat\n"
        "{\\fonttbl{\\f0\\fnil\\fcharset0 Segoe UI;}}\n"
        "\\viewkind4\\uc1\\pard\\sa120\\sl252\\slmult1\\f0\\fs19 "
        + body
        + "\\par\n}\n"
    )
    (OUT / "License.rtf").write_text(rtf, encoding="ascii")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    make_dialog_bmp()
    make_banner_bmp()
    make_license_rtf()
    print("Generated installer/dialog.bmp, installer/banner.bmp, and installer/License.rtf")
