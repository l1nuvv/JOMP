"""Working documents from the basement rounds and the house archive."""
from pathlib import Path
from random import Random
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent
OUT = ROOT.parents[1] / "Assets/JustOneMorePeel/Art/Notices"
FONTS = Path("C:/Windows/Fonts")
INK, BLUE, RED = "#343d39", "#394e68", "#914e3e"


def stock(size, colour):
    rng = Random(17)
    grain = Image.frombytes("L", size, rng.randbytes(size[0] * size[1]))
    return Image.blend(Image.new("RGB", size, colour), grain.convert("RGB"), .055)


def line(draw, xy, words, font, size, colour=INK, limit=0):
    face = ImageFont.truetype(str(font), size)
    assert not limit or draw.textlength(words, font=face) <= limit, words
    draw.text(xy, words, font=face, fill=colour, anchor="lt")


def rounds(ru):
    sheet = stock((640, 896), "#e0ddc7")
    d = ImageDraw.Draw(sheet)
    labels = ("ПОДВАЛ   /   УЗЕЛ 02", "Лист обхода", "ДАТА", "ОТМЕТКА ДЕЖУРНОГО",
              "Сухо у ввода", "Кран закрыт", "Ключ в щитовой", "Смена Б") if ru else (
              "BASEMENT   /   UNIT 02", "Rounds log", "DATE", "DUTY NOTES",
              "Inlet dry", "Valve shut", "Key in switch room", "Shift B")
    d.rectangle((0, 0, 640, 78), fill="#475e54")
    line(d,(38,24),labels[0],FONTS/"arialbd.ttf",29,"#f0ebd5")
    line(d,(36,114),labels[1],FONTS/"timesbd.ttf",83,limit=565)
    line(d,(42,237),labels[2],FONTS/"arial.ttf",20)
    line(d,(199,237),labels[3],FONTS/"arial.ttf",20)
    for y in range(279, 765, 80):
        d.line((36,y,603,y),fill="#868f82",width=2)
    d.line((178,228,178,760),fill="#899184",width=2)
    for i, date in enumerate(("12.X","13.X","14.X")):
        y = 306 + i*80
        line(d,(48,y),date,ROOT/"Fonts/Caveat.ttf",42,BLUE)
        line(d,(198,y-3),labels[4+i],ROOT/"Fonts/Caveat.ttf",42,BLUE,399)
    line(d,(43,808),labels[7],FONTS/"timesi.ttf",28)
    return sheet


def archive(ru):
    sheet = stock((896, 544), "#dac7a2")
    d = ImageDraw.Draw(sheet)
    labels = ("ДОМОВОЙ АРХИВ", "Лист выдачи", "ФОНД", "ДЕЛО", "Папка заявок", "Вернуть на полку Б") if ru else (
        "HOUSE ARCHIVE", "Loan slip", "FONDS", "FILE", "Maintenance requests", "Return to shelf B")
    d.rectangle((0,0,22,544),fill=RED)
    line(d,(60,39),labels[0],FONTS/"courbd.ttf",30)
    line(d,(61,112),labels[1],FONTS/"times.ttf",83,limit=570)
    d.rectangle((695,34,850,177),outline=RED,width=4)
    line(d,(715,49),labels[2],FONTS/"cour.ttf",22,RED)
    line(d,(724,86),"04",FONTS/"timesbd.ttf",67,RED)
    d.line((60,225,850,225),fill=INK,width=3)
    line(d,(63,258),labels[3]+"  17 / Б" if ru else labels[3]+"  17 / B",FONTS/"courbd.ttf",31)
    line(d,(62,321),labels[4],FONTS/"timesi.ttf",45)
    d.line((63,411,848,411),fill="#96896f",width=2)
    line(d,(211,439),labels[5],ROOT/"Fonts/Caveat.ttf",49,BLUE)
    return sheet


def return_cover(ru):
    sheet = stock((900, 600), "#ded8bc")
    d = ImageDraw.Draw(sheet)
    header, title, instruction, footer = (
        ("ДОМОВОЙ АРХИВ  /  ХРАНЕНИЕ", "Возврат дел",
         "Талоны сверять с журналом.", "ПОЛКА Б")
        if ru else
        ("HOUSE ARCHIVE  /  STORAGE", "File returns",
         "Check slips against the ledger.", "SHELF B")
    )
    d.rectangle((0, 0, 900, 98), fill="#475e54")
    line(d, (47, 31), header, FONTS/"courbd.ttf", 32, "#f0ebd5", 806)
    line(d, (45, 164), title, FONTS/"timesbd.ttf", 104, limit=810)
    d.line((45, 304, 852, 304), fill="#838879", width=3)
    line(d, (50, 352), instruction, FONTS/"times.ttf", 56, limit=800)
    d.rectangle((49, 490, 339, 555), outline=RED, width=3)
    line(d, (70, 507), footer, FONTS/"courbd.ttf", 33, RED, 244)
    return sheet


def return_ledger(ru):
    sheet = stock((640, 896), "#d9dbcd")
    d = ImageDraw.Draw(sheet)
    title, fund, file, entry, date, status = (
        ("Журнал возврата", "ФОНД 04", "ДЕЛО", "17 / Б", "ПРИНЯТО  14.X", "Папка на месте")
        if ru else
        ("Returns ledger", "FONDS 04", "FILE", "17 / B", "RECEIVED  14.X", "File on shelf")
    )
    d.rectangle((0, 0, 19, 896), fill=RED)
    line(d, (51, 71), title, FONTS/"timesbd.ttf", 66, limit=543)
    d.line((48, 174, 592, 174), fill=INK, width=3)
    d.rectangle((47, 238, 592, 638), outline="#788377", width=3)
    line(d, (77, 269), fund, FONTS/"courbd.ttf", 37, RED)
    line(d, (76, 350), file, FONTS/"courbd.ttf", 29)
    line(d, (72, 391), entry, FONTS/"timesbd.ttf", 108, limit=490)
    d.line((77, 536, 559, 536), fill="#788377", width=2)
    line(d, (76, 566), date, FONTS/"courbd.ttf", 35, BLUE)
    line(d, (76, 698), status, ROOT/"Fonts/Caveat.ttf", 59, BLUE, 480)
    return sheet


def audit_cover(ru):
    sheet = stock((900, 600), "#dddbc2")
    d = ImageDraw.Draw(sheet)
    header, title, rule, footer = (
        ("ДОМОВОЙ АРХИВ   /   СВЕРКА", "На проверку",
         "Снять листы в порядке подшивки.", "ЗАПАДНЫЙ РЯД")
        if ru else
        ("HOUSE ARCHIVE   /   FILE CHECK", "For review",
         "Remove sheets in filing order.", "WEST ROW")
    )
    d.rectangle((0, 0, 900, 103), fill="#505c4b")
    line(d, (54, 32), header, FONTS/"courbd.ttf", 34, "#f0ebd5", 792)
    line(d, (51, 161), title, FONTS/"timesbd.ttf", 106, limit=798)
    d.line((55, 309, 848, 309), fill="#828575", width=3)
    line(d, (54, 349), rule, FONTS/"times.ttf", 51, limit=790)
    d.rectangle((54, 485, 423, 552), outline=RED, width=3)
    line(d, (76, 501), footer, FONTS/"courbd.ttf", 34, RED, 322)
    return sheet


def audit_report(ru):
    sheet = stock((640, 896), "#e7dbc2")
    d = ImageDraw.Draw(sheet)
    title, register, flag, observed, copy, note = (
        ("Акт сверки", "ФОНД 04  /  ДЕЛО 17 / Б", "14.X   ·   НОЧНАЯ СМЕНА",
         "Афиша на стекле изнутри.", "Дубликат не выдавался.", "К журналу на полке Б.")
        if ru else
        ("File check", "FONDS 04  /  FILE 17 / B", "14 OCT   ·   NIGHT SHIFT",
         "Poster inside the glass.", "No duplicate issued.", "Check the ledger at Shelf B.")
    )
    d.rectangle((0, 0, 18, 896), fill=RED)
    line(d, (52, 56), register, FONTS/"courbd.ttf", 32, RED, 538)
    line(d, (49, 136), title, FONTS/"timesbd.ttf", 83, limit=547)
    d.line((52, 259, 590, 259), fill=INK, width=3)
    line(d, (52, 307), flag, FONTS/"courbd.ttf", 31, limit=538)
    d.rectangle((52, 394, 588, 641), outline="#8f8871", width=3)
    line(d, (72, 442), observed, FONTS/"times.ttf", 42, limit=495)
    line(d, (72, 532), copy, FONTS/"times.ttf", 42, limit=495)
    line(d, (56, 718), note, ROOT/"Fonts/Caveat.ttf", 50, BLUE, 525)
    return sheet


def yard_key_receipt(ru):
    sheet = stock((720, 820), "#e7d9bb")
    d = ImageDraw.Draw(sheet)
    header, title, date, entry, note, archive_label = (
        ("ДВОР 17  /  ПОСТ ДЕЖУРНОГО", "Ключ сдан", "13.X   /   21:10",
         "Служебная дверь заперта.", "За дверью опять стучит.", "В ДЕЛО №17")
        if ru else
        ("YARD 17  /  CARETAKER'S DESK", "Key returned", "13 OCT   /   21:10",
         "Service door locked.", "Knocking behind it again.", "FILE AS JOB 17")
    )
    d.rectangle((28, 25, 691, 132), outline="#827763", width=2)
    line(d, (54, 63), header, FONTS/"courbd.ttf", 31, limit=606)
    line(d, (48, 188), title, FONTS/"timesbd.ttf", 88, limit=624)
    d.line((49, 309, 669, 309), fill="#94846c", width=3)
    line(d, (51, 350), date, FONTS/"courbd.ttf", 36, BLUE, 608)
    line(d, (51, 435), entry, FONTS/"times.ttf", 45, limit=612)
    d.line((51, 577, 670, 577), fill="#a49479", width=2)
    line(d, (57, 520), note, ROOT/"Fonts/Caveat.ttf", 51, BLUE, 606)
    d.rectangle((344, 666, 669, 746), outline=RED, width=3)
    line(d, (367, 691), archive_label, FONTS/"courbd.ttf", 29, RED, 270)
    return sheet


def remnants():
    sheet = stock((512,256), "#bbaa90").convert("RGBA")
    mask = Image.new("L",sheet.size)
    d = ImageDraw.Draw(mask)
    rng = Random(23)
    # Three islands left along the gummed edge of a twice-torn sheet.
    for left,right,top,bottom in ((8,183,26,67),(201,274,27,44),(398,486,176,228)):
        lower = [(x,round(bottom-(bottom-top)*((x-left)/(right-left))**1.5)+rng.randrange(-5,6))
                 for x in range(left,right,3)]
        d.polygon([(left,top),(right,top+2),*reversed(lower)],fill=255)
    sheet.putalpha(mask)
    return sheet


if __name__ == "__main__":
    for russian in (True,False):
        directory = OUT if russian else OUT/"English"
        rounds(russian).save(directory/"31_RoundsLog.png")
        archive(russian).save(directory/"32_ArchiveLoan.png")
        return_cover(russian).save(directory/"NW-ArchiveReturnCover.png")
        return_ledger(russian).save(directory/"NW-ArchiveReturnLedger.png")
        audit_cover(russian).save(directory/"NW-ArchiveAuditCover.png")
        audit_report(russian).save(directory/"NW-ArchiveAuditReport.png")
        yard_key_receipt(russian).save(directory/"NW-YardKeyReceipt.png")
    remnants().save(OUT/"GummedEdge.png")
