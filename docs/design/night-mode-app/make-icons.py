"""Draws favicon.ico and the PNG icons from wwwroot/favicon.svg. Needs Google Chrome, which draws the SVG, and Pillow.

    python3 docs/design/night-mode-app/make-icons.py
"""

import subprocess
import tempfile
from pathlib import Path

from PIL import Image

WWWROOT = Path(__file__).resolve().parents[3] / "src/DinnerPicker.Web/wwwroot"
NIGHT = "#0b0c0e"  # --bg in dark mode
SIZE = 1024


def draw(mode: str) -> Image.Image:
    """The mark in light or dark mode, large and on a transparent background."""
    with tempfile.TemporaryDirectory() as folder:
        page, picture = Path(folder, "page.html"), Path(folder, "picture.png")
        page.write_text(
            f'<!doctype html><html style="color-scheme: {mode}"><body style="margin: 0">'
            f'<img src="{(WWWROOT / "favicon.svg").as_uri()}" width="{SIZE}" height="{SIZE}" style="display: block">'
        )
        subprocess.run(
            ["google-chrome", "--headless", f"--user-data-dir={folder}/profile", "--hide-scrollbars",
             "--force-device-scale-factor=1", f"--window-size={SIZE},{SIZE}", "--default-background-color=00000000",
             f"--screenshot={picture}", page.as_uri()],
            check=True, capture_output=True,
        )
        return Image.open(picture).convert("RGBA")


def tile(mark: Image.Image, size: int) -> Image.Image:
    """The mark on an opaque square. At 72% it stays inside the circle that phones may cut the icon to."""
    square = Image.new("RGBA", (size, size), NIGHT)
    plate = mark.resize((round(size * 0.72),) * 2, Image.Resampling.LANCZOS)
    square.alpha_composite(plate, ((size - plate.width) // 2,) * 2)
    return square.convert("RGB")


light, dark = draw("light"), draw("dark")
small, large = (light.resize((size, size), Image.Resampling.LANCZOS) for size in (16, 32))
large.save(WWWROOT / "favicon.ico", sizes=[(16, 16), (32, 32)], append_images=[small])
for name, size in (("apple-touch-icon", 180), ("icon-192", 192), ("icon-512", 512)):
    tile(dark, size).save(WWWROOT / f"{name}.png", optimize=True)
