"""Make transparent, game-scale icons for the Blockbench grenade pistol."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SCALE = 3


def weapon_icon():
    size = 256
    image = Image.new("RGBA", (size * SCALE, size * SCALE))
    draw = ImageDraw.Draw(image)

    def poly(points, fill, outline=(12, 18, 22, 255), width=2):
        coords = [(int(x * SCALE), int(y * SCALE)) for x, y in points]
        draw.polygon(coords, fill=fill)
        if outline:
            draw.line(coords + [coords[0]], fill=outline, width=width * SCALE, joint="curve")

    # Low, direct top-down receiver with a short bell-shaped muzzle.
    poly([(32, 91), (68, 76), (172, 80), (214, 93), (222, 114),
          (212, 139), (172, 148), (68, 150), (32, 133)], (49, 59, 64, 255))
    poly([(51, 94), (78, 85), (168, 88), (196, 99), (198, 111),
          (169, 119), (78, 119), (51, 111)], (94, 105, 107, 255), outline=(25, 33, 37, 255), width=1)
    poly([(76, 90), (151, 92), (168, 104), (154, 112), (79, 110)], (57, 69, 73, 255), width=1)
    poly([(183, 94), (214, 103), (214, 120), (184, 132), (171, 117), (173, 102)],
         (183, 119, 61, 255), width=2)
    poly([(193, 104), (215, 109), (215, 114), (194, 122), (184, 116), (184, 110)],
         (29, 35, 39, 255), width=1)
    draw.ellipse((200 * SCALE, 108 * SCALE, 211 * SCALE, 119 * SCALE),
                 fill=(9, 15, 19, 255), outline=(213, 159, 79, 255), width=2 * SCALE)

    # Separate underbarrel capsule cylinder, trigger loop and grip.
    poly([(83, 129), (96, 138), (93, 169), (82, 187), (54, 183), (61, 164), (64, 138)],
         (63, 71, 73, 255), width=2)
    poly([(60, 166), (88, 170), (81, 200), (67, 209), (45, 201)],
         (40, 48, 53, 255), width=2)
    poly([(53, 199), (69, 204), (66, 218), (47, 215)], (156, 112, 55, 255), width=1)
    poly([(90, 137), (97, 146), (95, 168), (91, 171)], (183, 140, 70, 255), outline=None)
    poly([(122, 145), (140, 146), (146, 158), (137, 168), (117, 165)],
         (35, 43, 47, 255), width=1)

    # Top sight, service ports, rail and small amber charge light.
    poly([(92, 81), (101, 70), (142, 70), (152, 82), (145, 89), (100, 87)],
         (70, 82, 85, 255), width=1)
    draw.ellipse((105 * SCALE, 72 * SCALE, 130 * SCALE, 83 * SCALE),
                 fill=(231, 151, 48, 255), outline=(22, 29, 32, 255), width=2 * SCALE)
    draw.ellipse((108 * SCALE, 74 * SCALE, 127 * SCALE, 81 * SCALE), fill=(255, 196, 78, 255))
    for x in (101, 158):
        draw.ellipse((x * SCALE, 122 * SCALE, (x + 12) * SCALE, 134 * SCALE),
                     fill=(35, 42, 46, 255), outline=(138, 149, 150, 255), width=2 * SCALE)
        draw.ellipse(((x + 4) * SCALE, 126 * SCALE, (x + 8) * SCALE, 130 * SCALE), fill=(183, 134, 67, 255))
    for x in range(88, 169, 13):
        draw.line((x * SCALE, 83 * SCALE, (x + 5) * SCALE, 83 * SCALE), fill=(151, 163, 162, 255), width=2 * SCALE)

    image = image.resize((size, size), Image.Resampling.LANCZOS)
    # Keep the prop cleanly isolated while adding a soft, low-alpha contact shadow.
    alpha = image.getchannel("A")
    shadow = Image.new("RGBA", image.size)
    shadow_alpha = alpha.filter(ImageFilter.GaussianBlur(7)).point(lambda value: int(value * .28))
    shadow.putalpha(shadow_alpha)
    shadow = Image.new("RGBA", image.size)
    shadow.putalpha(shadow_alpha)
    canvas = Image.new("RGBA", image.size)
    canvas.alpha_composite(shadow, (4, 6))
    canvas.alpha_composite(image)
    path = ROOT / "Content" / "Sprites" / "Marine" / "GrenadePistol.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(path)
    print(path)


def grenade_projectile():
    size = 128
    image = Image.new("RGBA", (size * SCALE, size * SCALE))
    draw = ImageDraw.Draw(image)
    cx = cy = size * SCALE / 2
    radius = 37 * SCALE
    for step in range(int(radius), 0, -1):
        t = step / radius
        color = (int(103 - 40 * (1 - t)), int(117 - 45 * (1 - t)), int(119 - 44 * (1 - t)), 255)
        draw.ellipse((cx - step, cy - step, cx + step, cy + step), fill=color)
    draw.ellipse((cx - 39 * SCALE, cy - 39 * SCALE, cx + 39 * SCALE, cy + 39 * SCALE),
                 outline=(34, 43, 47, 255), width=4 * SCALE)
    draw.ellipse((cx - 29 * SCALE, cy - 29 * SCALE, cx + 29 * SCALE, cy + 29 * SCALE),
                 outline=(191, 148, 78, 255), width=3 * SCALE)
    # Eight short hazard segments around a recessed central fuze cap.
    for index in range(8):
        angle = index * math.tau / 8
        x = cx + math.cos(angle) * 34 * SCALE
        y = cy + math.sin(angle) * 34 * SCALE
        draw.ellipse((x - 3 * SCALE, y - 3 * SCALE, x + 3 * SCALE, y + 3 * SCALE),
                     fill=(230, 171, 67, 255))
    draw.ellipse((cx - 15 * SCALE, cy - 15 * SCALE, cx + 15 * SCALE, cy + 15 * SCALE),
                 fill=(52, 62, 65, 255), outline=(208, 159, 83, 255), width=3 * SCALE)
    draw.ellipse((cx - 6 * SCALE, cy - 6 * SCALE, cx + 6 * SCALE, cy + 6 * SCALE), fill=(237, 171, 70, 255))
    draw.ellipse((cx - 22 * SCALE, cy - 24 * SCALE, cx - 2 * SCALE, cy - 10 * SCALE), fill=(173, 189, 183, 140))
    image = image.resize((size, size), Image.Resampling.LANCZOS)
    path = ROOT / "Content" / "Sprites" / "Projectiles" / "Grenade-01.png"
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)
    print(path)


if __name__ == "__main__":
    import math
    weapon_icon()
    grenade_projectile()
