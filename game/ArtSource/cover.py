"""itch.io cover (630x500) composed from the game's own placeholder sprites.

Painted at 1 art pixel per pixel on a 158x125 canvas, then scaled 4x with nearest neighbour
(632x500) and trimmed to 630x500, so it matches the in-game pixel look.

    python game/ArtSource/cover.py   ->  game/ArtSource/cover.png   (needs Pillow; run the sprite scripts first)
"""
from pathlib import Path

from PIL import Image

W, H, SCALE = 158, 125, 4
TILE = 16

FLOOR, FLOOR_DOT = (38, 34, 44), (46, 41, 53)      # same colours as RoomSceneBuilder
WALL, WALL_DOT = (96, 88, 110), (72, 65, 84)
YELLOW, OUTLINE = (255, 230, 90), (27, 20, 36)
PLAYER_SHOT, ENEMY_SHOT = (255, 230, 90), (255, 60, 120)

# 5x7 pixel font, only the letters the title needs.
FONT = {
    "S": [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
    "U": ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    "B": ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
    "T": ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
    "E": ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
    "R": ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
    "A": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "N": ["#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#"],
    "P": ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
    "I": [".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."],
}


def text_pixels(text, size):
    """(x, y) of lit pixels for text at integer size, plus the text width."""
    pixels, x0 = [], 0
    for char in text:
        for y, row in enumerate(FONT[char]):
            for x, cell in enumerate(row):
                if cell == "#":
                    pixels += [(x0 + x * size + dx, y * size + dy) for dx in range(size) for dy in range(size)]
        x0 += 6 * size
    return pixels, x0 - size


def draw_title(image, text, y, size):
    pixels, width = text_pixels(text, size)
    x = (W - width) // 2
    lit = {(x + px, y + py) for px, py in pixels}
    for px, py in lit:  # 1px dark outline + a drop shadow, so it reads over the walls
        for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, -1), (-1, 1), (1, 1), (1, 2), (0, 2)]:
            if (px + dx, py + dy) not in lit and 0 <= px + dx < W and 0 <= py + dy < H:
                image.putpixel((px + dx, py + dy), OUTLINE)
    for p in lit:
        image.putpixel(p, YELLOW)


def frame(sheet, row, col):
    return sheet.crop((col * TILE, row * TILE, (col + 1) * TILE, (row + 1) * TILE))


def dot(image, x, y, color, size=2):
    for dx in range(size):
        for dy in range(size):
            image.putpixel((x + dx, y + dy), color)


def render():
    art = Path(__file__).resolve().parents[1] / "Assets" / "Art"
    hero = Image.open(art / "Hero" / "hero.png").convert("RGBA")
    enemies = Image.open(art / "Enemies" / "enemies.png").convert("RGBA")

    image = Image.new("RGB", (W, H))
    wall_rows = 2  # top band of wall behind the title
    for y in range(H):
        for x in range(W):
            lx, ly = x % TILE, y % TILE
            if y < wall_rows * TILE or y >= H - 6:
                image.putpixel((x, y), WALL_DOT if (lx + ly) % 8 == 0 else WALL)
            else:
                image.putpixel((x, y), FLOOR_DOT if (lx + ly) % 8 == 0 else FLOOR)
    for x in range(W):  # shadow line where the wall meets the floor
        image.putpixel((x, wall_rows * TILE), OUTLINE)

    # Open trapdoor: the way down.
    tx, ty = 71, 96
    for y in range(TILE):
        for x in range(TILE):
            edge = x in (0, TILE - 1) or y in (0, TILE - 1)
            image.putpixel((tx + x, ty + y), (40, 24, 14) if edge else (6, 4, 8))

    sprites = [
        (frame(hero, 2, 3), 22, 62),        # side walk frame, faces right
        (frame(enemies, 0, 0), 104, 56),    # chaser
        (frame(enemies, 1, 1), 124, 38),    # shooter
        (frame(enemies, 2, 0), 116, 80),    # charger
    ]
    for sprite, x, y in sprites:
        image.paste(sprite, (x, y), sprite)

    for x in (44, 58, 72, 86):              # a volley flying right
        dot(image, x, 69, PLAYER_SHOT)
    for x, y in ((112, 47), (98, 53), (84, 59)):
        dot(image, x, y, ENEMY_SHOT)
    for x, y in ((100, 58), (98, 66), (102, 72), (95, 61)):  # sparks off the chaser
        dot(image, x, y, (255, 255, 255), 1)

    draw_title(image, "SUBTERRANEAN", 6, 1)
    draw_title(image, "SPIRE", 17, 2)

    big = image.resize((W * SCALE, H * SCALE), Image.NEAREST)
    return big.crop((1, 0, 631, 500))


if __name__ == "__main__":
    out = Path(__file__).with_name("cover.png")
    render().save(out)
    print(f"wrote {out}")
