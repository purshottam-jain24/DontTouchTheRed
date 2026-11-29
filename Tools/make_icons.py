"""
Draws the app icon and store graphics from the App icon mockup (Game-Graphics-png/App icon.png).

    python3 -m venv .venv && .venv/bin/pip install pillow numpy
    .venv/bin/python Tools/make_icons.py

Writes:
  Assets/Icons/        launcher layers Unity uses (adaptive background and foreground)
                       and the monochrome layer for Android 13+ themed icons
  AndroidIcons/        monochrome layer per density, added to the launcher by AndroidIconPostprocess.cs
  ../StoreListing/     512x512 Play Store icon and the 1024x500 feature graphic
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(HERE)
ICONS = os.path.join(PROJECT, "Assets", "Icons")
STORE = os.path.join(os.path.dirname(PROJECT), "StoreListing")
FONT = os.path.join(PROJECT, "Assets", "Fonts", "SpaceGrotesk-Bold.ttf")
FONT_BODY = os.path.join(PROJECT, "Assets", "Fonts", "Inter-Medium.ttf")

BG = (0x0E, 0x11, 0x16)
GREEN = (0x3D, 0xDC, 0x84)
BLUE = (0x4C, 0x8D, 0xFF)
RED = (0xFF, 0x4D, 0x4F)
TEXT = (0xE8, 0xEA, 0xED)
TEXT2 = (0x9A, 0xA3, 0xAF)

# Shapes in mockup coordinates (a 1024 x 1024 icon).
GREEN_C, GREEN_R = (256, 272), 104
BLUE_C, BLUE_R = (776, 280), 72
RED_C, RED_R = (524, 624), 232
HALO_R = 272
X_HALF, X_WIDTH = 50, 22


class Canvas:
    """Premultiplied RGBA float canvas with simple antialiased SDF drawing."""

    def __init__(self, w, h, ss=2):
        self.ss = ss
        self.w, self.h = w * ss, h * ss
        self.rgb = np.zeros((self.h, self.w, 3), np.float32)
        self.a = np.zeros((self.h, self.w), np.float32)
        ys, xs = np.mgrid[0:self.h, 0:self.w].astype(np.float32)
        self.x = (xs + 0.5) / ss
        self.y = (ys + 0.5) / ss

    def over(self, color, alpha):
        c = np.array(color, np.float32) / 255.0
        alpha = np.clip(alpha, 0, 1)
        self.rgb = self.rgb * (1 - alpha[..., None]) + c * alpha[..., None]
        self.a = self.a * (1 - alpha) + alpha

    def erase(self, alpha):
        alpha = np.clip(alpha, 0, 1)
        self.rgb *= (1 - alpha)[..., None]
        self.a *= 1 - alpha

    def coverage(self, sdf):
        return np.clip(0.5 - sdf * self.ss, 0, 1)

    def circle_sdf(self, cx, cy, r):
        return np.hypot(self.x - cx, self.y - cy) - r

    def capsule_sdf(self, ax, ay, bx, by, r):
        px, py = self.x - ax, self.y - ay
        dx, dy = bx - ax, by - ay
        h = np.clip((px * dx + py * dy) / (dx * dx + dy * dy), 0, 1)
        return np.hypot(px - dx * h, py - dy * h) - r

    def rounded_rect_sdf(self, x0, y0, x1, y1, r):
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        hx, hy = (x1 - x0) / 2 - r, (y1 - y0) / 2 - r
        qx = np.abs(self.x - cx) - hx
        qy = np.abs(self.y - cy) - hy
        return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - r

    def glow(self, cx, cy, r, color, strength, spread):
        d = np.maximum(self.circle_sdf(cx, cy, r), 0)
        self.over(color, strength * np.exp(-(d / spread) ** 2))

    def image(self):
        a = self.a
        rgb = np.where(a[..., None] > 1e-6, self.rgb / np.maximum(a, 1e-6)[..., None], 0)
        arr = np.dstack([rgb, a[..., None]])
        img = Image.fromarray((np.clip(arr, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA")
        return img.resize((self.w // self.ss, self.h // self.ss), Image.LANCZOS)


def draw_circles(cv, s, ox, oy, glows=True):
    """The three circles from the mockup, scaled by s and offset by (ox, oy)."""
    def P(p):
        return ox + p[0] * s, oy + p[1] * s

    gx, gy = P(GREEN_C)
    bx, by = P(BLUE_C)
    rx, ry = P(RED_C)

    if glows:
        cv.glow(rx, ry, RED_R * s, RED, 0.30, 120 * s)
        cv.glow(gx, gy, GREEN_R * s, GREEN, 0.22, 46 * s)
        cv.glow(bx, by, BLUE_R * s, BLUE, 0.22, 40 * s)
        cv.over(RED, 0.16 * cv.coverage(cv.circle_sdf(rx, ry, HALO_R * s)))

    cv.over(GREEN, cv.coverage(cv.circle_sdf(gx, gy, GREEN_R * s)))
    cv.over(BLUE, cv.coverage(cv.circle_sdf(bx, by, BLUE_R * s)))
    cv.over(RED, cv.coverage(cv.circle_sdf(rx, ry, RED_R * s)))

    h, w = X_HALF * s, X_WIDTH * s / 2
    x_sdf = np.minimum(cv.capsule_sdf(rx - h, ry - h, rx + h, ry + h, w),
                       cv.capsule_sdf(rx - h, ry + h, rx + h, ry - h, w))
    cv.over(BG, cv.coverage(x_sdf))
    return x_sdf


def legacy_icon(size, round_mask=False):
    """Full icon on its own dark shape (rounded square, or circle for the round icon)."""
    cv = Canvas(size, size)
    if round_mask:
        shape = cv.circle_sdf(size / 2, size / 2, size / 2 - 1)
        s = size / 1024 * 0.86
        o = size * 0.07
    else:
        shape = cv.rounded_rect_sdf(0, 0, size, size, size * 0.22)
        s, o = size / 1024, 0
    cv.over(BG, cv.coverage(shape))
    draw_circles(cv, s, o, o)
    # Keep glows inside the shape.
    cv.rgb *= cv.coverage(shape)[..., None]
    cv.a *= cv.coverage(shape)
    return cv.image()


def adaptive_background(size):
    return Image.new("RGBA", (size, size), BG + (255,))


def adaptive_foreground(size):
    # Adaptive icons are 108 dp with the visible area in the middle 72 dp:
    # the mockup's 1024 square maps onto that 72 dp area.
    cv = Canvas(size, size)
    s = size * (72 / 108) / 1024
    o = size * (18 / 108)
    draw_circles(cv, s, o, o)
    return cv.image()


def monochrome(size):
    """Single-colour silhouette; Android tints it to match the wallpaper (themed icons)."""
    cv = Canvas(size, size)
    s = size * (72 / 108) / 1024
    o = size * (18 / 108)
    white = (255, 255, 255)

    def P(p):
        return o + p[0] * s, o + p[1] * s

    for c, r in ((GREEN_C, GREEN_R), (BLUE_C, BLUE_R), (RED_C, RED_R)):
        x, y = P(c)
        cv.over(white, cv.coverage(cv.circle_sdf(x, y, r * s)))
    rx, ry = P(RED_C)
    h, w = X_HALF * s, X_WIDTH * s / 2
    x_sdf = np.minimum(cv.capsule_sdf(rx - h, ry - h, rx + h, ry + h, w),
                       cv.capsule_sdf(rx - h, ry + h, rx + h, ry - h, w))
    cv.erase(cv.coverage(x_sdf))
    return cv.image()


def store_icon():
    """Play Store icon: 512 x 512, full square (Google Play rounds the corners itself)."""
    cv = Canvas(512, 512)
    cv.over(BG, np.ones_like(cv.a))
    draw_circles(cv, 512 / 1024, 0, 0)
    return cv.image().convert("RGB")


def feature_graphic():
    """Play Store feature graphic: 1024 x 500."""
    W, H = 1024, 500
    cv = Canvas(W, H)
    cv.over(BG, np.ones_like(cv.a))
    draw_circles(cv, 0.5, 530, -16)
    img = cv.image().convert("RGB")
    d = ImageDraw.Draw(img)
    title = ImageFont.truetype(FONT, 66)
    body = ImageFont.truetype(FONT_BODY, 28)
    d.text((64, 150), "Don't Touch", font=title, fill=TEXT)
    d.text((64, 222), "the ", font=title, fill=TEXT)
    w = d.textlength("the ", font=title)
    d.text((64 + w, 222), "Red", font=title, fill=RED)
    d.text((66, 322), "Tap green and blue. Never red.", font=body, fill=TEXT2)
    return img


def main():
    os.makedirs(ICONS, exist_ok=True)
    os.makedirs(STORE, exist_ok=True)
    adaptive_background(432).save(os.path.join(ICONS, "AdaptiveBackground.png"))
    adaptive_foreground(432).save(os.path.join(ICONS, "AdaptiveForeground.png"))
    monochrome(432).save(os.path.join(ICONS, "Monochrome.png"))
    store_icon().save(os.path.join(STORE, "icon-512.png"))
    feature_graphic().save(os.path.join(STORE, "feature-graphic-1024x500.png"))
    # Monochrome layer per density (108 dp), copied into the Gradle project by AndroidIconPostprocess.cs.
    for name, px in (("mdpi", 108), ("hdpi", 162), ("xhdpi", 216), ("xxhdpi", 324), ("xxxhdpi", 432)):
        folder = os.path.join(PROJECT, "AndroidIcons", "mipmap-" + name)
        os.makedirs(folder, exist_ok=True)
        monochrome(px).save(os.path.join(folder, "app_icon_monochrome.png"))
    print("Icons written to", ICONS, "and", STORE)


if __name__ == "__main__":
    main()
