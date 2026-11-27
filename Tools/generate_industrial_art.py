"""Original geometric facility artwork. Run with Python + Pillow; no source images.

All image dimensions are authored at 64 pixels/world unit. Unity tiles structural
textures at this density; freestanding equipment is uniformly scaled by World.
"""
from pathlib import Path
import hashlib
import json
import uuid
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/Art/Industrial"
ACCENTS = [(207, 178, 63), (101, 177, 184), (202, 136, 65)]
LABELS = ["01  /  MAINTENANCE", "02  /  POWER SYSTEMS", "03  /  CARGO CONTROL"]
FILES = {}


def font(size):
    # Pillow's bundled original font keeps generation independent of local fonts.
    return ImageFont.load_default(size=size)


def text(draw, xy, value, size=14, color=(159, 167, 173)):
    draw.text(xy, value, font=font(size), fill=color)


def bolts(draw, rect, color=(104, 112, 117)):
    x0, y0, x1, y1 = rect
    for x in (x0 + 7, x1 - 7):
        for y in (y0 + 7, y1 - 7):
            draw.rectangle((x - 1, y - 1, x + 1, y + 1), fill=color)


def panel(draw, rect, fill=(40, 46, 51), outline=(73, 82, 88)):
    draw.rectangle(rect, fill=fill, outline=outline, width=2)
    bolts(draw, rect)


def stripes(image, rect, accent, step=24):
    draw = ImageDraw.Draw(image)
    x0, y0, x1, y1 = rect
    draw.rectangle(rect, fill=(21, 26, 30))
    # Short quadrilaterals clipped in their own layer keep repeat edges seamless.
    layer = Image.new("RGBA", (x1 - x0 + 1, y1 - y0 + 1))
    ld = ImageDraw.Draw(layer)
    h = layer.height
    for x in range(-h, layer.width + h, step):
        ld.polygon([(x, 0), (x + step // 2, 0),
                    (x + step // 2 - h, h), (x - h, h)], fill=accent)
    image.paste(layer, (x0, y0), layer)


def save(name, image, kind):
    path = OUT / (name + ".png")
    image.save(path, optimize=True)
    FILES[path.name] = {"size": list(image.size), "kind": kind,
                        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
    template = (ROOT / "Assets/Resources/Art/V4/stone_0.png.meta").read_text()
    import re
    template = re.sub(r"guid: [0-9a-f]+", "guid: " + uuid.uuid5(
        uuid.NAMESPACE_URL, "rhodes-industrial-v7/" + name).hex, template, count=1)
    path.with_suffix(".png.meta").write_text(template, encoding="utf-8")


def structures(style):
    accent = ACCENTS[style]
    far = Image.new("RGB", (1536, 768), (16, 20, 24))
    d = ImageDraw.Draw(far)
    # Large empty wall plates and distant black structural beams.
    for x in range(0, 1536, 384):
        d.rectangle((x + 12, 14, x + 370, 752), fill=(23, 28, 33))
        d.line((x + 16, 18, x + 366, 18), fill=(38, 44, 50), width=2)
        d.rectangle((x, 0, x + 11, 767), fill=(9, 13, 17))
        d.line((x + 12, 0, x + 12, 767), fill=(43, 49, 55))
        d.rectangle((x + 30, 116, x + 336, 120), fill=(12, 17, 21))
        d.rectangle((x + 30, 580, x + 336, 583), fill=(12, 17, 21))
    # Distant structure remains deliberately lower contrast than playable ledges.
    text(d, (48, 166), "MOBILE FACILITY", 25, (52, 59, 65))
    text(d, (48, 207), LABELS[style], 19, (63, 70, 75))
    text(d, (1240, 672), "ACCESS / AUTHORIZED", 13, (55, 62, 68))
    save(f"background_{style}", far, "opaque far layer / seamless 24 x 12 units")

    mid = Image.new("RGBA", (1536, 768))
    d = ImageDraw.Draw(mid)
    # Cable trays cross the tile boundary with equal end pixels.
    for y in (42, 54, 66):
        d.rectangle((0, y, 1535, y + 5), fill=(35, 42, 48))
        d.line((0, y, 1535, y), fill=(53, 62, 68))
    for x in range(64, 1536, 192):
        d.rectangle((x, 34, x + 7, 82), fill=(20, 26, 32))
    if style == 0:
        for x in (128, 1096):
            panel(d, (x, 330, x + 210, 565), (34, 41, 47), (55, 64, 71))
            d.rectangle((x + 18, 346, x + 192, 374), fill=(20, 27, 33))
            text(d, (x + 26, 351), "SERVICE / 04", 15, (100, 108, 112))
            for y in range(409, 513, 13):
                d.line((x + 22, y, x + 184, y), fill=(23, 30, 36), width=4)
            d.rectangle((x + 189, 437, x + 194, 475), fill=accent)
        text(d, (550, 390), "01", 112, (59, 67, 73))
        text(d, (560, 515), "MAINTENANCE", 20, (89, 98, 103))
    elif style == 1:
        for x in (130, 182, 234, 1150, 1202):
            d.rectangle((x, 130, x + 27, 675), fill=(30, 39, 46), outline=(58, 69, 76), width=2)
            d.rectangle((x + 5, 130, x + 10, 675), fill=(48, 59, 66))
            for y in (210, 440, 610):
                d.rectangle((x - 4, y, x + 31, y + 12), fill=(24, 31, 38))
        for x in (460, 665):
            panel(d, (x, 340, x + 164, 650), (31, 39, 46), (63, 74, 81))
            for y in range(382, 580, 12):
                d.line((x + 18, y, x + 145, y), fill=(15, 24, 30), width=5)
            d.rectangle((x + 18, 359, x + 96, 363), fill=accent)
            text(d, (x + 18, 610), "PWR / ONLINE", 13, (108, 126, 131))
        text(d, (890, 270), "02", 95, (60, 72, 79))
    else:
        for x in (130, 1090):
            d.rectangle((x, 130, x + 32, 690), fill=(25, 31, 37), outline=(58, 67, 73), width=2)
            d.polygon([(x + 32, 215), (x + 300, 458), (x + 300, 478), (x + 32, 235)], fill=(37, 45, 52))
        for x, y in ((410, 520), (605, 520), (508, 390)):
            panel(d, (x, y, x + 175, y + 125), (39, 45, 50), (68, 76, 82))
            d.rectangle((x + 12, y + 12, x + 20, y + 112), fill=(23, 29, 34))
            d.rectangle((x + 154, y + 12, x + 163, y + 112), fill=(23, 29, 34))
            text(d, (x + 38, y + 24), "FRT / 07", 13, (103, 108, 109))
        text(d, (860, 280), "03", 95, (63, 71, 77))
        text(d, (860, 390), "CARGO / CONTROL", 16, (109, 114, 117))
        d.rectangle((860, 420, 1030, 424), fill=accent)
    save(f"equipment_{style}", mid, "transparent equipment layer / seamless 24 x 12 units")

    metal = Image.new("RGB", (256, 128), (41, 48, 54))
    d = ImageDraw.Draw(metal)
    panel(d, (1, 1, 254, 126), (46, 54, 61), (67, 77, 85))
    d.rectangle((18, 18, 237, 109), fill=(43, 50, 56))
    d.line((20, 107, 235, 107), fill=(28, 35, 42), width=2)
    d.rectangle((22, 24, 72, 28), fill=accent)
    text(d, (177, 82), f"S{style + 1} / 04", 11, (100, 111, 119))
    save(f"panel_{style}", metal, "structural wall tile / 4 x 2 units")

    cap = Image.new("RGBA", (256, 32), (28, 35, 41))
    d = ImageDraw.Draw(cap)
    d.rectangle((0, 0, 255, 3), fill=(153, 164, 169))
    d.rectangle((0, 4, 255, 6), fill=(73, 86, 94))
    d.rectangle((0, 26, 255, 31), fill=(14, 20, 26))
    for x in range(12, 256, 32):
        d.rectangle((x, 12, x + 9, 16), fill=(113, 123, 129))
    save(f"cap_{style}", cap, "solid grab edge / 4 x 0.5 units")

    walk = Image.new("RGBA", (256, 32), (26, 33, 39))
    d = ImageDraw.Draw(walk)
    d.rectangle((0, 0, 255, 3), fill=(168, 178, 182))
    for x in range(0, 256, 8):
        d.line((x, 6, x - 7, 19), fill=(74, 85, 92), width=2)
    stripes(walk, (0, 22, 255, 29), accent, 32)
    save(f"walkway_{style}", walk, "one-way grated catwalk / striped drop edge")

    sign = Image.new("RGBA", (384, 96), (22, 28, 34))
    d = ImageDraw.Draw(sign)
    d.rectangle((0, 0, 7, 95), fill=accent)
    text(d, (24, 18), LABELS[style], 23, (205, 212, 215))
    text(d, (24, 57), "AUTHORIZED ACCESS   >", 14, (120, 134, 142))
    save(f"sign_{style}", sign, "functional zone signage / 4:1 aspect")


def props():
    for name, size in {"crate": (160, 180), "canister": (112, 200),
                       "lamp": (192, 80), "medical": (128, 256),
                       "pipes": (96, 256), "cable-tray": (256, 64),
                       "cabinet": (144, 256), "bracket": (128, 128),
                       "transport-exit": (256, 384)}.items():
        im = Image.new("RGBA", size)
        d = ImageDraw.Draw(im)
        w, h = size
        if name == "crate":
            panel(d, (4, 8, w - 5, h - 2), (72, 82, 89), (129, 140, 146))
            panel(d, (20, 26, w - 21, h - 26), (47, 58, 67), (86, 99, 108))
            for x in (10, w - 21):
                d.rectangle((x, 4, x + 10, h - 1), fill=(32, 43, 52))
            text(d, (36, 57), "SUPPLY", 17, (196, 205, 209))
            text(d, (40, 88), "04 / R", 13, (157, 175, 183))
            d.rectangle((45, 131, 115, 138), fill=ACCENTS[0])
        elif name == "canister":
            panel(d, (13, 18, w - 14, h - 4), (68, 77, 83), (126, 139, 145))
            for y in (22, 154, 179):
                d.rectangle((8, y, w - 9, y + 12), fill=(28, 38, 46), outline=(91, 103, 111))
            d.rectangle((37, 6, 76, 17), fill=(109, 121, 128))
            stripes(im, (16, 94, w - 17, 118), ACCENTS[2])
            text(d, (30, 48), "CELL", 15, (195, 202, 206))
            text(d, (34, 70), "P-07", 12, (160, 171, 177))
        elif name == "lamp":
            panel(d, (8, 23, w - 9, 61), (67, 78, 86), (118, 133, 141))
            d.rectangle((24, 30, w - 25, 44), fill=(186, 219, 221))
            d.rectangle((29, 45, w - 30, 48), fill=(83, 130, 138))
            for x in (15, w - 25):
                d.rectangle((x, 8, x + 10, 72), fill=(38, 50, 59))
        elif name == "medical":
            panel(d, (17, 24, 110, 240), (72, 86, 95), (150, 166, 172))
            d.rectangle((10, 239, 117, 254), fill=(38, 50, 60))
            panel(d, (7, 50, 120, 145), (23, 41, 51), (113, 140, 149))
            d.rectangle((19, 63, 108, 128), fill=(32, 71, 81))
            d.rectangle((57, 73, 70, 116), fill=(185, 224, 221))
            d.rectangle((42, 88, 85, 101), fill=(185, 224, 221))
            d.rectangle((30, 173, 97, 180), fill=ACCENTS[1])
            text(d, (33, 195), "MED / 01", 12, (205, 215, 220))
            d.rectangle((27, 225, 100, 232), fill=(26, 43, 55))
        elif name == "pipes":
            for x in (8, 34, 60):
                d.rectangle((x, 0, x + 17, h - 1), fill=(57, 74, 84), outline=(99, 120, 129), width=2)
                d.line((x + 5, 0, x + 5, h - 1), fill=(130, 147, 152), width=2)
            for y in (23, 119, 221):
                d.rectangle((3, y, w - 5, y + 12), fill=(31, 46, 58), outline=(86, 106, 117))
        elif name == "cable-tray":
            panel(d, (0, 12, w - 1, 52), (35, 47, 56), (89, 108, 120))
            for y in (22, 30, 38):
                d.line((0, y, w - 1, y), fill=(99, 114, 125), width=3)
            for x in (20, 116, 220):
                d.rectangle((x, 5, x + 12, 59), fill=(47, 62, 73))
        elif name == "cabinet":
            panel(d, (5, 6, w - 6, h - 2), (61, 76, 86), (123, 140, 150))
            panel(d, (17, 20, w - 18, 100), (25, 44, 56), (82, 105, 118))
            text(d, (29, 42), "CONTROL", 14, (167, 190, 199))
            d.rectangle((29, 70, 111, 74), fill=ACCENTS[1])
            for y in range(125, 220, 11):
                d.rectangle((24, y, 119, y + 4), fill=(23, 41, 54))
            d.rectangle((122, 116, 127, 151), fill=ACCENTS[2])
        elif name == "bracket":
            d.polygon([(1, 1), (124, 1), (124, 27), (28, 123), (1, 123)], fill=(51, 66, 78), outline=(104, 125, 139))
            d.polygon([(31, 29), (91, 29), (31, 90)], fill=(17, 31, 44))
            bolts(d, (0, 0, 125, 125), (132, 148, 156))
        else:
            panel(d, (8, 4, w - 9, h - 2), (58, 74, 86), (118, 140, 153))
            d.rectangle((32, 47, 223, h - 3), fill=(12, 27, 40))
            for y in range(55, h, 27):
                d.rectangle((38, y, 217, y + 20), fill=(32, 50, 65))
                d.line((38, y, 217, y), fill=(65, 85, 99), width=2)
            text(d, (42, 16), "TRANSIT / EXIT", 20, (197, 212, 220))
            d.rectangle((16, 66, 23, 330), fill=ACCENTS[2])
            d.rectangle((233, 66, 240, 330), fill=ACCENTS[2])
            stripes(im, (32, 354, 223, 374), ACCENTS[2])
        save(name, im, "original industrial equipment / uniform scale")

    shutter = Image.new("RGBA", (64, 64), (42, 52, 61))
    d = ImageDraw.Draw(shutter)
    for y in (0, 32):
        d.rectangle((2, y + 2, 61, y + 25), fill=(69, 81, 91))
        d.line((3, y + 3, 60, y + 3), fill=(123, 138, 147), width=2)
        d.rectangle((0, y + 28, 63, y + 31), fill=(18, 32, 43))
    save("shutter", shutter, "industrial locked gate / 1 x 1 unit tiled")
    shade = Image.new("RGBA", (8, 128))
    for y in range(128):
        for x in range(8):
            shade.putpixel((x, y), (4, 11, 18, int(110 * y / 127)))
    save("depth-shade", shade, "procedural structural depth overlay")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for style in range(3):
        structures(style)
    props()
    (OUT.parent / "Industrial.meta").write_text(
        "fileFormatVersion: 2\nguid: " + uuid.uuid5(uuid.NAMESPACE_URL, "rhodes-industrial-v7").hex
        + "\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n", encoding="utf-8")
    (OUT / "provenance.json").write_text(json.dumps({
        "title": "Original mobile industrial facility / v0.7",
        "generator": "Tools/generate_industrial_art.py",
        "source_type": "original code-generated geometric bitmap artwork",
        "source_images": [],
        "notes": "No official Arknights environment images or third-party artwork copied. "
                 "Pillow bundled font; original composition and geometry. "
                 "V4 combat effect atlases and original PRTS operator assets remain separate.",
        "pixels_per_unit": 64, "files": FILES,
    }, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f"Generated {len(FILES)} original industrial assets and deterministic Unity metadata in {OUT}")


if __name__ == "__main__":
    main()
