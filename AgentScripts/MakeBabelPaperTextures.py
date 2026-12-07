"""Bake repeatable pigment masks from the project's own paper photograph."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parent.parent
DEST = ROOT / "Assets/BabelArtStyle/Textures"
SIZE = 512
Y, X = np.mgrid[:SIZE, :SIZE] / SIZE
RNG = np.random.default_rng(117)

with Image.open(ROOT / "Assets/NPCS/paper texture.JPG") as original:
    paper = ImageOps.fit(original.convert("L"), (SIZE, SIZE), method=Image.Resampling.LANCZOS)
# Suppress the photograph's notebook rulings while retaining fibers and folds.
photo = np.asarray(paper, dtype=float)
photo -= np.median(photo, axis=1, keepdims=True)
photo = np.clip(photo / 42, -0.8, 0.8)

def periodic_noise(size):
    coarse = Image.fromarray(RNG.integers(0, 255, (size, size), dtype=np.uint8))
    tiled = Image.new("L", (size * 3, size * 3))
    for row in range(3):
        for col in range(3):
            tiled.paste(coarse, (col * size, row * size))
    enlarged = tiled.resize((3 * SIZE, 3 * SIZE), Image.Resampling.BICUBIC)
    return np.asarray(enlarged.crop((SIZE, SIZE, 2 * SIZE, 2 * SIZE)), dtype=float) / 255 - .5

def strokes():
    ink = Image.new("L", (3 * SIZE, 3 * SIZE))
    draw = ImageDraw.Draw(ink)
    for _ in range(51):
        x, y = RNG.uniform(0, SIZE, 2)
        angle = RNG.choice([-.52, -.52, .72]) + RNG.normal(0, .10)
        for i in range(RNG.integers(3, 7)):
            start_x = x + i * 2.6 + RNG.uniform(-6, 6)
            start_y = y + i * 4.5 + RNG.uniform(-2, 2)
            length = RNG.uniform(9, 62)
            k = int(RNG.integers(34, 138))
            for col in range(3):
                for row in range(3):
                    px, py = start_x + col * SIZE, start_y + row * SIZE
                    draw.line((px, py, px + length, py + length * angle), fill=k, width=int(RNG.integers(1, 3)))
    return np.asarray(ink.filter(ImageFilter.GaussianBlur(.52)).crop((SIZE, SIZE, 2 * SIZE, 2 * SIZE)), dtype=float) / 255

broad = periodic_noise(6)
pigment = .76 + .55 * broad + .23 * periodic_noise(23) + .17 * photo
pigment -= strokes() * .82
pigment += RNG.normal(0, .025, pigment.shape)

def save_mask(name, tone, clear):
    channels = np.stack([tone, np.broadcast_to(clear, tone.shape), np.zeros_like(tone)], axis=-1)
    Image.fromarray(np.uint8(np.clip(channels, 0, 1) * 255)).save(DEST / f"{name}.png")

def distance_to_line(value):
    return np.abs((value + .5) % 1 - .5)

save_mask("Painted fibers", pigment, 1)
row = np.floor(Y * 8 + broad * .09)
mortar = np.minimum(distance_to_line(Y * 8 + broad * .09),
                    distance_to_line(X * 4 + row * .5 + broad * .08))
brick_ink = np.clip((mortar - .007) / .028, 0, 1)
brick_tone = pigment + .11 * np.sin(row * 2.6 + np.floor(X * 4 + row * .5) * 3.4)
save_mask("Running bond", brick_tone, .22 + .78 * brick_ink)
wood_lines = distance_to_line(X * 12 + 1.1 * broad + .18 * np.sin(2 * np.pi * Y * 2))
save_mask("Dry brushed timber", pigment - .12 * (wood_lines < .14), .58 + .42 * np.clip(wood_lines / .08, 0, 1))

# Ripple silhouettes and brush texture share one fetch in the animated water shader.
ripples = np.exp(-70 * distance_to_line(Y * 5 + .45 * broad + .14 * np.sin(2 * np.pi * X * 2)) ** 2)
ripples *= np.clip(.50 + broad * 3 + periodic_noise(11), 0, 1)
save_mask("Printed ripples", pigment, ripples)

# Row-major from the bottom left, as in the authoring mesh's UVs.
colors = [
    "704333", "BA8140", "D8A451", "F0CD85",
    "234849", "267A76", "559C8B", "C17250",
    "793D35", "BA563E", "DE875B", "D9BE8C",
    "24364B", "3F6189", "F1D5A2", "9A7048",
]
atlas = np.empty((SIZE, SIZE, 3), dtype=np.uint8)
tile = SIZE // 4
wash = np.asarray(Image.fromarray(np.uint8(np.clip(pigment, 0, 1) * 255)).resize((tile, tile)), dtype=float) / 255
for index, color in enumerate(colors):
    rgb = np.array(tuple(bytes.fromhex(color)))
    row, col = 3 - index // 4, index % 4
    swatch = rgb[None, None, :] * (.76 + .30 * wash[:, :, None])
    atlas[row * tile:(row + 1) * tile, col * tile:(col + 1) * tile] = np.uint8(np.clip(swatch, 0, 255))
Image.fromarray(atlas).save(DEST / "Painted palette.png")
