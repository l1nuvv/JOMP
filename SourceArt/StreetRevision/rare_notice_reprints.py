"""Compose the PavilionHub reprints from the shipped bilingual notice plates."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps


NOTICES = Path(__file__).resolve().parents[2] / "Assets/JustOneMorePeel/Art/Notices"
FONTS = Path("C:/Windows/Fonts")


def reprint(folder, name, shadows, paper, copy, position, face, size):
    source = Image.open(folder / f"{name}.png").convert("RGBA")
    print_ = ImageOps.colorize(ImageOps.grayscale(source), shadows, paper)
    draw = ImageDraw.Draw(print_)
    draw.text(position, copy, font=ImageFont.truetype(str(FONTS / face), size), fill=shadows)
    print_.putalpha(source.getchannel("A"))
    print_.save(folder / f"{name}_Rare.png")


if __name__ == "__main__":
    for folder, keys_copy, piano_copy in (
        (NOTICES, "ПЕРЕНЕСЛИ В ПРИЁМНУЮ", "Новая группа по средам · 19:00"),
        (NOTICES / "English", "MOVED TO RECEPTION", "New Wednesday class · 7 pm"),
    ):
        reprint(folder, "14_FoundKeys", "#6e3525", "#f4deaf", keys_copy, (32, 460), "arialbd.ttf", 23)
        reprint(folder, "25_PianoLessons", "#223956", "#c8dce9", piano_copy, (35, 468), "georgiai.ttf", 23)
