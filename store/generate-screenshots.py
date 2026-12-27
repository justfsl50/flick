"""Generate 1920x1080 Microsoft Store listing screenshots from real Windows CI renders."""
import argparse
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = Path(__file__).resolve().parent / "Assets"
W, H = 1920, 1080

BOLD_CANDIDATES = (
    "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
)
REG_CANDIDATES = (
    "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
    "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
)


def load_font(candidates, size):
    for p in candidates:
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def backdrop():
    """Neutral charcoal vertical gradient with subtle top-center violet atmospheric glow."""
    img = Image.new("RGBA", (W, H), (14, 14, 17, 255))
    d = ImageDraw.Draw(img)
    for y in range(H):
        t = y / float(H)
        r = int(round(18 - 4 * t))
        g = int(round(18 - 4 * t))
        b = int(round(21 - 4 * t))
        d.line([(0, y), (W - 1, y)], fill=(r, g, b, 255))
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([W // 2 - 580, 160, W // 2 + 580, 1020], fill=(139, 116, 255, 24))
    gd.ellipse([W // 2 - 340, 280, W // 2 + 340, 860], fill=(158, 138, 255, 18))
    glow = glow.filter(ImageFilter.GaussianBlur(90))
    return Image.alpha_composite(img, glow)


def add_header(canvas, eyebrow, title, subtitle):
    d = ImageDraw.Draw(canvas)
    f_eye = load_font(BOLD_CANDIDATES, 22)
    f_title = load_font(BOLD_CANDIDATES, 58)
    f_sub = load_font(REG_CANDIDATES, 27)
    d.text((W // 2, 76), eyebrow.upper(), font=f_eye, fill=(182, 168, 255, 255), anchor="mm")
    d.text((W // 2, 136), title, font=f_title, fill=(248, 249, 252, 255), anchor="mm")
    d.text((W // 2, 194), subtitle, font=f_sub, fill=(176, 182, 198, 255), anchor="mm")


def place_framed(canvas, src_img, max_w, max_h, cx, cy, radius=20):
    img = src_img.convert("RGBA")
    ratio = min(max_w / img.width, max_h / img.height)
    tw, th = max(1, int(img.width * ratio)), max(1, int(img.height * ratio))
    resized = img.resize((tw, th), Image.Resampling.LANCZOS)

    x, y = cx - tw // 2, cy - th // 2
    # Soft drop shadow
    pad = 50
    shadow = Image.new("RGBA", (tw + pad * 2, th + pad * 2), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shadow)
    sd.rounded_rectangle([pad, pad + 12, pad + tw, pad + th + 12], radius=radius, fill=(0, 0, 0, 170))
    shadow = shadow.filter(ImageFilter.GaussianBlur(24))
    canvas.alpha_composite(shadow, (x - pad, y - pad))

    # Rounded mask + subtle translucent glass border
    mask = Image.new("L", (tw, th), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, tw - 1, th - 1], radius=radius, fill=255)
    canvas.paste(resized, (x, y), mask)
    border_layer = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    ImageDraw.Draw(border_layer).rounded_rectangle([0, 0, tw - 1, th - 1], radius=radius, outline=(255, 255, 255, 52), width=2)
    canvas.alpha_composite(border_layer, (x, y))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--renders", required=True, help="Directory with rendered CI PNGs")
    args = parser.parse_args()
    renders = Path(args.renders)
    OUT.mkdir(parents=True, exist_ok=True)

    # 1. Studio (Dark)
    c = backdrop()
    add_header(c, "Flick for Windows", "Every app, mapped automatically.", "Pre-tuned shortcuts for browsers, IDEs, AI assistants, and File Explorer.")
    place_framed(c, Image.open(renders / "Studio.png"), 1260, 790, W // 2, 636, radius=18)
    c.convert("RGB").save(OUT / "StoreListing-1-Studio.png", optimize=True)

    # 2. Adaptive Compass (Dark + Light)
    c = backdrop()
    add_header(c, "Adaptive Compass", "A razor-sharp compass right at your cursor.", "Adapts cleanly to dark editors and light pages with restrained violet highlights.")
    place_framed(c, Image.open(renders / "Compass.png"), 1660, 620, W // 2, 610, radius=24)
    d = ImageDraw.Draw(c)
    f_cap = load_font(REG_CANDIDATES, 22)
    labels = ("Dark IDE  ·  VS Code", "Light Page  ·  Brave", "Unassigned Slot  ·  Press E")
    for idx, text in enumerate(labels):
        d.text((W // 2 + (idx - 1) * 552, 926), text, font=f_cap, fill=(166, 174, 192, 255), anchor="mm")
    c.convert("RGB").save(OUT / "StoreListing-2-Compass.png", optimize=True)

    # 3. Quick Assign + Practice (Dark)
    c = backdrop()
    add_header(c, "Quick Customization", "Rebind any key without leaving your app.", "Hold right-click and press E on the dial, or use the configurable shortcut.")
    place_framed(c, Image.open(renders / "Page1.png"), 920, 700, 660, 626, radius=18)
    place_framed(c, Image.open(renders / "QuickAssign.png"), 580, 600, 1445, 626, radius=22)
    c.convert("RGB").save(OUT / "StoreListing-3-QuickAssign.png", optimize=True)

    # 4. Preferences (Store Light ceramic theme when available)
    prefs_path = renders / "Store-Preferences-Light.png"
    if not prefs_path.exists():
        prefs_path = renders / "Preferences-Light.png"
    if not prefs_path.exists():
        prefs_path = renders / "Page2.png"
    c = backdrop()
    add_header(c, "Quiet Precision", "Dark, Light, and System themes built in.", "Neutral charcoal and ceramic surfaces, violet accents, and full control over timing.")
    place_framed(c, Image.open(prefs_path), 1260, 790, W // 2, 636, radius=18)
    c.convert("RGB").save(OUT / "StoreListing-4-Preferences.png", optimize=True)

    # 5. About & Utilities (Store build render when available)
    about_path = renders / "Store-About.png"
    if not about_path.exists():
        about_path = renders / "About.png"
    if about_path.exists():
        c = backdrop()
        add_header(c, "Controls & Recovery", "Exclusions, shortcuts, and settings backups.", "Manage excluded apps, customize QuickAssign, reset safely, or open your settings folder.")
        place_framed(c, Image.open(about_path), 1260, 790, W // 2, 636, radius=18)
        c.convert("RGB").save(OUT / "StoreListing-5-About.png", optimize=True)
        print("Generated 5 Microsoft Store 1920x1080 screenshots in", OUT)
    else:
        print("Generated 4 Microsoft Store 1920x1080 screenshots in", OUT)


if __name__ == "__main__":
    main()
