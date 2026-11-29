"""App icon: the hero on a framed floor tile, 20x20 art pixels scaled 48x to 960x960.

    python game/ArtSource/icon.py   ->  game/Assets/Art/Icon/icon.png   (needs Pillow; run hero_sprites.py first)

Set it in Unity: Project Settings > Player > Icon > Default Icon.
"""
from pathlib import Path

from PIL import Image

SIZE, SCALE = 20, 48
FLOOR, FLOOR_DOT = (38, 34, 44), (46, 41, 53)   # same colours as RoomSceneBuilder
RIM, OUTLINE = (96, 88, 110), (27, 20, 36)


def render():
    art = Path(__file__).resolve().parents[1] / "Assets" / "Art"
    hero = Image.open(art / "Hero" / "hero.png").convert("RGBA").crop((0, 0, 16, 16))  # facing down, idle
    hero = hero.crop(hero.getbbox())

    icon = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    for y in range(SIZE):
        for x in range(SIZE):
            edge = min(x, y, SIZE - 1 - x, SIZE - 1 - y)
            corner = min(x, SIZE - 1 - x) + min(y, SIZE - 1 - y) < 2  # clipped corners read as rounded
            if corner:
                continue
            color = OUTLINE if edge == 0 else RIM if edge == 1 else FLOOR_DOT if (x + y) % 8 == 0 else FLOOR
            icon.putpixel((x, y), color + (255,))

    x = (SIZE - hero.width) // 2
    y = SIZE - 2 - hero.height  # standing on the bottom rim
    icon.alpha_composite(hero, (x, max(2, y)))
    return icon.resize((SIZE * SCALE, SIZE * SCALE), Image.NEAREST)


if __name__ == "__main__":
    out = Path(__file__).resolve().parents[1] / "Assets" / "Art" / "Icon" / "icon.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    render().save(out)
    print(f"wrote {out}")
