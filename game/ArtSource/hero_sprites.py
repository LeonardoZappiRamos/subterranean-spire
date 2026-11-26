"""Hero (kid with slingshot) sprite sheet generator.

Each frame is a 16x16 text grid, one char per pixel (see PALETTE).
Sheet layout: rows = down, up, side (faces right; flip for left),
columns = idle0, idle1, walk0, walk1, walk2, walk3.

    python game/ArtSource/hero_sprites.py   ->  game/Assets/Art/Hero/hero.png (+ preview)

Placeholder-quality art until it's redrawn in Aseprite; keep the same layout so the
Unity slicing/animations still line up.
"""
from pathlib import Path

from PIL import Image

PALETTE = {
    ".": None,
    "O": (27, 20, 36),     # outline / eyes
    "E": (27, 20, 36),
    "H": (122, 68, 38),    # hair
    "h": (166, 98, 52),    # hair highlight
    "S": (246, 200, 160),  # skin
    "s": (214, 150, 112),  # skin shade
    "T": (232, 72, 60),    # red shirt (vivid on the dark floor)
    "t": (170, 40, 46),
    "P": (64, 98, 204),    # blue shorts
    "B": (110, 70, 50),    # shoes
    "W": (150, 100, 50),   # slingshot wood
}

DOWN_UPPER = [
    "................",
    ".....OOOOOO.....",
    "....OHHHHhHO....",
    "...OHHHHHHHhO...",
    "...OHHHHHHHHO...",
    "...OHSSSSSSHO...",
    "...OSSESSESSO...",
    "...OsSSSSSSsO...",
    "....OsSSSSsO....",
    "....OTTTTTTO....",
    "...OTTTTTTTTO...",
    "...OStTTTTtSO...",
]

UP_UPPER = [
    "................",
    ".....OOOOOO.....",
    "....OHHHHHHO....",
    "...OHHhHHHHHO...",
    "...OHHHHHHHHO...",
    "...OHHHHHHHHO...",
    "...OHHHHHHHHO...",
    "...OsHHHHHHsO...",
    "....OsSSSSsO....",
    "....OTTWTWTO....",  # slingshot on the back
    "...OTTTTWTTTO...",
    "...OStTTWTtSO...",
]

FRONT_LEGS = {
    "stand": [
        "....OPPPPPPO....",
        "....OPPOOPPO....",
        "....OBBOOBBO....",
        ".....OO..OO.....",
    ],
    "left": [
        "....OPPPPPPO....",
        "....OPPOOBBO....",
        "....OBBO.OO.....",
        ".....OO.........",
    ],
    "right": [
        "....OPPPPPPO....",
        "....OBBOOPPO....",
        ".....OO.OBBO....",
        ".........OO.....",
    ],
}

SIDE_UPPER = [
    "................",
    "....OOOOOO......",
    "...OHHHHHhO.....",
    "..OHHHHHHHHO....",
    "..OHHHHHHHHO....",
    "..OHHHHSSSSO....",
    "..OHHHSSSESO....",
    "..OHHsSSSSSO....",
    "...OHsSSSsO.....",
    "....OTTTTO.W....",  # slingshot held forward
    "....OTTTTSWW....",
    "....OtTTTO.W....",
]

SIDE_LEGS = {
    "stand": [
        "....OPPPPO......",
        ".....OPPO.......",
        ".....OBBBO......",
        "......OOO.......",
    ],
    "stride": [
        "....OPPPPO......",
        "...OPPOOPPO.....",
        "..OBBO..OBBO....",
        "...OO....OO.....",
    ],
}

HEAD_ROWS = 9  # rows 0-8 are the head; idle1 sinks it 1px (breathing)


def frame(upper, legs, breathe=False):
    rows = upper + legs
    if breathe:
        rows = [rows[0]] + rows[:HEAD_ROWS] + rows[HEAD_ROWS + 1:]
    assert len(rows) == 16 and all(len(r) == 16 for r in rows), "frames must be 16x16"
    return rows


def direction_frames(upper, legs, walk):
    return [frame(upper, legs["stand"]), frame(upper, legs["stand"], breathe=True)] + [
        frame(upper, legs[name]) for name in walk
    ]


SHEET = [
    direction_frames(DOWN_UPPER, FRONT_LEGS, ["stand", "left", "stand", "right"]),
    direction_frames(UP_UPPER, FRONT_LEGS, ["stand", "left", "stand", "right"]),
    direction_frames(SIDE_UPPER, SIDE_LEGS, ["stand", "stride", "stand", "stride"]),
]


def render(sheet):
    image = Image.new("RGBA", (16 * len(sheet[0]), 16 * len(sheet)), (0, 0, 0, 0))
    for row, frames in enumerate(sheet):
        for col, rows in enumerate(frames):
            for y, line in enumerate(rows):
                for x, char in enumerate(line):
                    color = PALETTE[char]
                    if color:
                        image.putpixel((col * 16 + x, row * 16 + y), color + (255,))
    return image


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1]
    out = root / "Assets" / "Art" / "Hero" / "hero.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet = render(SHEET)
    sheet.save(out)

    preview = Image.new("RGBA", sheet.size, (40, 36, 48, 255))  # floor color, to judge contrast
    preview.alpha_composite(sheet)
    preview.resize((sheet.width * 8, sheet.height * 8), Image.NEAREST).save(Path(__file__).with_name("hero_preview.png"))
    print(f"wrote {out}")
