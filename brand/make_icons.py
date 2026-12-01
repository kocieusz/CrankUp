"""Builds the CrankUp mark, app icons and banners from one geometry.

    uv run --with pillow python brand/make_icons.py

Needs rsvg-convert (brew install librsvg) and, for the macOS .icns, iconutil.
Writes brand/*.svg and *.png, macos/Resources/AppIcon.icns and windows/src/CrankUp.ico.
"""
import io
import pathlib
import shutil
import subprocess
import tempfile

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
BRAND = ROOT / "brand"
INK, PAPER, ACCENT, ACCENT_DARK = "#1C1B19", "#ECE8E0", "#0C7F79", "#3DBDB3"

# The mark: a guitar cable that draws a C and ends in a jack plug with a sea-green tip.
# Drawn in a 245 x 169 box. The plug is a grip, a collar, the sleeve, an insulating ring and the tip.
CABLE = "M117.9,30.5 A62,62 0 1 0 78,140 L110,140"
REGULAR = dict(width=30, shaft=21.6, ring=True)    # app logo, banner and icons from 48 px up
HEAVY = dict(width=38, shaft=28, ring=False)       # icons at 16 to 32 px: thicker cable, one solid tip
VIEW = (245, 169)


def bounds(weight):
    """Visual bounds of the mark (left, top, right, bottom): the arc's outer edge, the plug's grip and tip."""
    edge = 16 - weight["width"] / 2
    return edge, edge, 244, max(167.6, 140 + weight["width"] / 2)


def mark(ink, accent, weight=REGULAR):
    top, bottom = 140 - weight["shaft"] / 2, 140 + weight["shaft"] / 2
    parts = [f'<path d="{CABLE}" fill="none" stroke="{ink}" stroke-width="{weight["width"]}" stroke-linecap="round" stroke-linejoin="round"/>',
             f'<rect x="106" y="112.4" width="55.2" height="55.2" rx="8.4" fill="{ink}"/>',
             f'<rect x="158.8" y="120.8" width="12" height="38.4" rx="2.4" fill="{ink}"/>']
    if weight["ring"]:
        parts += [f'<rect x="169.6" y="{top:g}" width="43.2" height="{weight["shaft"]:g}" fill="{accent}"/>',
                  f'<rect x="211.6" y="{top:g}" width="7.2" height="{weight["shaft"]:g}" fill="{ink}"/>',
                  f'<path d="M217.6,{top:g} L228.4,{top:g} Q240.4,{top:g} 244,140 Q240.4,{bottom:g} 228.4,{bottom:g} L217.6,{bottom:g} Z" fill="{accent}"/>']
    else:
        parts += [f'<path d="M169.6,{top:g} L228.4,{top:g} Q240.4,{top:g} 244,140 Q240.4,{bottom:g} 228.4,{bottom:g} L169.6,{bottom:g} Z" fill="{accent}"/>']
    return "".join(parts)


def tile_icon(inset=8, radius=54, fill=0.70, weight=REGULAR):
    """A white rounded tile in a 256 box with the mark filling `fill` of its width."""
    size = 256 - 2 * inset
    left, top, right, bottom = bounds(weight)
    s = fill * size / (right - left)
    tx, ty = 128 - (left + right) / 2 * s, 128 - (top + bottom) / 2 * s
    return (f'<defs><linearGradient id="paper" x1="0" y1="0" x2="0" y2="1">'
            f'<stop offset="0" stop-color="#FFFFFF"/><stop offset="1" stop-color="#F2F0EB"/></linearGradient></defs>'
            f'<rect x="{inset}" y="{inset}" width="{size}" height="{size}" rx="{radius}" fill="url(#paper)"/>'
            f'<rect x="{inset + .375}" y="{inset + .375}" width="{size - .75}" height="{size - .75}" rx="{radius - .375}" '
            f'fill="none" stroke="#000" stroke-opacity=".12" stroke-width=".75"/>'
            f'<g transform="translate({tx:.3f},{ty:.3f}) scale({s:.5f})">{mark(INK, ACCENT, weight)}</g>')


def svg(view, body, size=None):
    dims = f' width="{size[0]}" height="{size[1]}"' if size else ""
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{view}"{dims}>{body}</svg>\n'


def render(svg_text, width, height=None):
    with tempfile.NamedTemporaryFile("w", suffix=".svg", delete=False) as f:
        f.write(svg_text)
    out = subprocess.run(["rsvg-convert", "-w", str(width), "-h", str(height or width), f.name], check=True, capture_output=True).stdout
    pathlib.Path(f.name).unlink()
    return Image.open(io.BytesIO(out)).convert("RGBA")


def banner(dark):
    bg = ("#232322", "#191918") if dark else ("#F3F0EA", "#E8E3DA")
    edge, ink, sub, dot = ("#34332F", "#ECE8E0", "#A39E94", ACCENT_DARK) if dark else ("#D6D0C4", INK, "#5F5B53", ACCENT)
    return svg("0 0 1280 320", f'''
 <defs>
  <linearGradient id="bg" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="{bg[0]}"/><stop offset="1" stop-color="{bg[1]}"/></linearGradient>
  <linearGradient id="str" gradientUnits="userSpaceOnUse" x1="0" y1="0" x2="1280" y2="0"><stop offset=".8" stop-color="{ink}" stop-opacity="0"/><stop offset=".95" stop-color="{ink}" stop-opacity=".5"/><stop offset="1" stop-color="{ink}" stop-opacity=".3"/></linearGradient>
 </defs>
 <rect width="1280" height="320" rx="28" fill="url(#bg)"/>
 <rect x=".75" y=".75" width="1278.5" height="318.5" rx="27.25" fill="none" stroke="{edge}" stroke-width="1.5"/>
 <g stroke="url(#str)"><line x1="0" y1="92" x2="1280" y2="92" stroke-width="1.2"/><line x1="0" y1="120" x2="1280" y2="120" stroke-width="1.4"/><line x1="0" y1="148" x2="1280" y2="148" stroke-width="1.8"/><line x1="0" y1="176" x2="1280" y2="176" stroke-width="2"/><line x1="0" y1="204" x2="1280" y2="204" stroke-width="2.4"/><line x1="0" y1="232" x2="1280" y2="232" stroke-width="2.8"/></g>
 <g transform="translate(95.2,114.2) scale(0.78)">{mark(ink, dot)}</g>
 <text x="318" y="190" font-family="Avenir Next" font-weight="600" font-size="96" fill="{ink}" letter-spacing="-1">CrankUp</text>
 <text x="322" y="238" font-family="Avenir Next" font-weight="500" font-size="30" fill="{sub}" letter-spacing="1">Guitar effects for Windows and macOS</text>
''', (1280, 320))


def main():
    icon = svg("0 0 256 256", tile_icon())
    small = svg("0 0 256 256", tile_icon(inset=4, radius=52, fill=0.74, weight=HEAVY))
    # macOS: the 256 design on Apple's 824-point tile in a 1024 canvas. The system draws the shadow.
    macos = svg("0 0 1024 1024", f'<g transform="translate(72.533,72.533) scale(3.43333)">{tile_icon()}</g>')
    files = {
        "crankup-mark.svg": svg(f"0 0 {VIEW[0]} {VIEW[1]}", mark(INK, ACCENT)),
        "crankup-icon.svg": icon,
        "crankup-icon-small.svg": small,
        "crankup-icon-macos.svg": macos,
        "crankup-banner.svg": banner(False),
        "crankup-banner-dark.svg": banner(True),
    }
    for name, text in files.items():
        (BRAND / name).write_text(text)
    render(icon, 512).save(BRAND / "crankup-icon-512.png", optimize=True)
    render(files["crankup-banner.svg"], 2560, 640).save(BRAND / "crankup-banner.png", optimize=True)
    render(files["crankup-banner-dark.svg"], 2560, 640).save(BRAND / "crankup-banner-dark.png", optimize=True)

    # macOS: every size rendered from vector, up to 32 px from the heavier drawing.
    work = pathlib.Path(tempfile.mkdtemp())
    iconset = work / "AppIcon.iconset"
    iconset.mkdir()
    for points in (16, 32, 128, 256, 512):
        for scale in (1, 2):
            px = points * scale
            source = svg("0 0 1024 1024", f'<g transform="translate(72.533,72.533) scale(3.43333)">{tile_icon(weight=HEAVY) if px <= 32 else tile_icon()}</g>')
            render(source, px).save(iconset / f"icon_{points}x{points}{'@2x' if scale == 2 else ''}.png")
    subprocess.run(["iconutil", "-c", "icns", str(iconset), "-o", str(ROOT / "macos/Resources/AppIcon.icns")], check=True)
    shutil.rmtree(work)

    # Windows: one image per size so the taskbar and Explorer never scale a bitmap.
    sizes = (16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
    images = [render(small if px <= 32 else icon, px) for px in sizes]
    images[-1].save(ROOT / "windows/src/CrankUp.ico", format="ICO", sizes=[(px, px) for px in sizes], append_images=images[:-1])
    print("Wrote", ", ".join(files), "+ PNGs, AppIcon.icns and CrankUp.ico")


if __name__ == "__main__":
    main()
