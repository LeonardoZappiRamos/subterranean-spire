"""Enemy sprite sheet generator (same text-grid format as hero_sprites.py).

Sheet layout: rows = chaser, shooter, charger; columns = frame0, frame1 (frame1 is frame0
shifted down one pixel, a cheap bob). Elite variants reuse these and get a tint in Unity.

    python game/ArtSource/enemy_sprites.py   ->  game/Assets/Art/Enemies/enemies.png (+ preview)
"""
from pathlib import Path

from PIL import Image

PALETTE = {
    ".": None,
    "O": (27, 20, 36),     # outline
    "W": (245, 245, 235),  # eye white
    "K": (27, 20, 36),     # pupil
    "G": (96, 220, 72),    # chaser: toxic green slime
    "g": (52, 150, 60),
    "P": (196, 72, 230),   # shooter: magenta floating eye
    "p": (120, 40, 160),
    "R": (255, 70, 90),    # iris
    "A": (255, 150, 40),   # charger: orange beetle
    "a": (190, 90, 30),
    "Y": (255, 232, 120),  # horn
}

CHASER = [
    "................",
    "................",
    "................",
    "......OOOO......",
    "....OOGGGGOO....",
    "...OGGGgGGGGO...",
    "..OGGGGGGGGGGO..",
    "..OGWWGGGGWWGO..",
    ".OGGWKGGGGWKGGO.",
    ".OGGGGGGGGGGGGO.",
    ".OGGGGOOOOGGGGO.",
    ".OgGGGGGGGGGGgO.",
    "..OggGGGGGGggO..",
    "...OOOOOOOOOO...",
    "................",
    "................",
]

SHOOTER = [
    "................",
    ".....OOOOOO.....",
    "...OOPPPPPPOO...",
    "..OPPPPPPPPPPO..",
    "..OPPWWWWWWPPO..",
    ".OPPWWWWWWWWPPO.",
    ".OPPWWWRRWWWPPO.",
    ".OPPWWRKKRWWPPO.",
    ".OPPWWRKKRWWPPO.",
    ".OPPWWWRRWWWPPO.",
    "..OPPWWWWWWPPO..",
    "..OPPPPPPPPPPO..",
    "...OOppppppOO...",
    "....OpO..OpO....",
    ".....O....O.....",
    "................",
]

CHARGER = [
    "................",
    ".......OO.......",
    "......OYYO......",
    "......OYYO......",
    "....OOOYYOOO....",
    "...OAAAOOAAAO...",
    "..OAAAAAAAAAAO..",
    "..OAWAAAAAAWAO..",
    ".OAAKAAAAAAKAAO.",
    ".OAaAAAAAAAAaAO.",
    ".OAaAAAAAAAAaAO.",
    ".OAAaAAAAAAaAAO.",
    "..OAAaaaaaaAAO..",
    ".O.OOOOOOOOOO.O.",
    "................",
    "................",
]


def frames(rows):
    assert len(rows) == 16 and all(len(r) == 16 for r in rows), "frames must be 16x16"
    assert rows[-1] == "." * 16, "last row must be empty so the bob frame doesn't clip"
    return [rows, ["." * 16] + rows[:-1]]


SHEET = [frames(CHASER), frames(SHOOTER), frames(CHARGER)]


def render(sheet):
    image = Image.new("RGBA", (16 * len(sheet[0]), 16 * len(sheet)), (0, 0, 0, 0))
    for row, cells in enumerate(sheet):
        for col, rows in enumerate(cells):
            for y, line in enumerate(rows):
                for x, char in enumerate(line):
                    color = PALETTE[char]
                    if color:
                        image.putpixel((col * 16 + x, row * 16 + y), color + (255,))
    return image


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1]
    out = root / "Assets" / "Art" / "Enemies" / "enemies.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet = render(SHEET)
    sheet.save(out)

    preview = Image.new("RGBA", sheet.size, (40, 36, 48, 255))  # floor color, to judge contrast
    preview.alpha_composite(sheet)
    preview.resize((sheet.width * 8, sheet.height * 8), Image.NEAREST).save(Path(__file__).with_name("enemies_preview.png"))
    print(f"wrote {out}")
