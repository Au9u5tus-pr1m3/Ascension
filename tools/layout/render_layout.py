"""Draws data/ark_layout.json as a floor plan PNG, one band per deck.

Usage: python3 tools/layout/render_layout.py data/ark_layout.json out.png
"""
import json
import sys

from PIL import Image, ImageDraw, ImageFont

S = 4            # pixels per unit
MARGIN_X = 70
BAND_PAD = 70    # space above each deck for its title
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
FONT_B = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"

BG = (5, 8, 13)
HULL = (22, 30, 42)
HULL_EDGE = (70, 86, 104)
SPINE = (34, 44, 58)
TEXT = (214, 221, 230)
DIM = (127, 140, 155)
WINDOW = (143, 200, 255)
LOCKED = (224, 96, 80)
CORE = (127, 224, 200)
LIFT = (192, 138, 74)
TRAM = (95, 196, 184)


def hexc(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def mix(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(3))


def font(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, size)


def wrap(draw, text, f, width):
    words, lines, cur = text.split(), [], ""
    for w in words:
        trial = (cur + " " + w).strip()
        if draw.textlength(trial, font=f) <= width:
            cur = trial
        else:
            if cur:
                lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)
    return lines


def main(src, out):
    L = json.load(open(src))
    decks = L["decks"]
    max_x = max(d["hull"]["x1"] for d in decks)
    min_x = min(d["hull"]["x0"] for d in decks)
    hw_max = max(d["hull"]["half_width"] for d in decks)
    band_h = BAND_PAD + (2 * hw_max + 8) * S
    width = MARGIN_X * 2 + (max_x - min_x + 10) * S
    legend_h = 230
    height = 90 + band_h * len(decks) + legend_h
    img = Image.new("RGB", (width, height), BG)
    dr = ImageDraw.Draw(img)

    dr.text((MARGIN_X, 24), "THE ARK: walkable decks (top-down, bow to the right)", font=font(30, True), fill=TEXT)
    dr.text((width - MARGIN_X - 520, 34), "Floor plan for approval. Placeholder drawing.", font=font(18), fill=DIM)

    lifts = L["lifts"]
    ls = L["lift_size"]
    sw = L["spine"]["half_width"]
    core = L["mind_core"]

    for i, d in enumerate(decks):
        top = 90 + i * band_h
        cy = top + BAND_PAD + (hw_max + 4) * S
        accent = hexc(d["accent"])

        def X(x):
            return MARGIN_X + (x - min_x) * S

        def Y(y):
            return cy + y * S

        dr.text((MARGIN_X, top + 14), f"DECK {d['number']}: {d['name'].upper()}", font=font(26, True), fill=accent)

        h = d["hull"]
        hw = h["half_width"]
        # hull with a pointed bow
        bow = [(X(h["x1"] - 14), Y(-hw)), (X(h["x1"] + 6), Y(-hw * 0.35)), (X(h["x1"] + 6), Y(hw * 0.35)), (X(h["x1"] - 14), Y(hw))]
        poly = [(X(h["x0"]), Y(-hw))] + bow + [(X(h["x0"]), Y(hw))]
        dr.polygon(poly, fill=HULL, outline=HULL_EDGE)
        dr.line(poly + [poly[0]], fill=HULL_EDGE, width=5)

        # spine corridor
        dr.rectangle([X(h["x0"] + 2), Y(-sw), X(h["x1"]), Y(sw)], fill=SPINE)

        # tram lane
        tram = d.get("tram")
        if tram:
            ln = tram["lane"]
            dr.rectangle([X(tram["x0"]), Y(ln["y0"]), X(tram["x1"]), Y(ln["y1"])], fill=mix(SPINE, TRAM, 0.25))
            dr.line([X(tram["x0"]), Y((ln["y0"] + ln["y1"]) / 2), X(tram["x1"]), Y((ln["y0"] + ln["y1"]) / 2)], fill=TRAM, width=3)

        # rooms
        for r in d["rooms"]:
            x0, y0, x1, y1 = X(r["x"]), Y(r["y"]), X(r["x"] + r["w"]), Y(r["y"] + r["h"])
            kind = r["kind"]
            if kind == "filler":
                fill, edge = mix(HULL, BG, 0.3), mix(HULL_EDGE, BG, 0.3)
            elif kind == "locked":
                fill, edge = mix(HULL, LOCKED, 0.12), LOCKED
            elif kind == "sub":
                fill, edge = mix(HULL, accent, 0.08), mix(accent, BG, 0.3)
            elif kind == "panel":
                fill, edge = mix(HULL, accent, 0.22), accent
            else:
                fill, edge = mix(HULL, accent, 0.12), mix(accent, HULL_EDGE, 0.5)
            if r["id"] in ("grove",):
                fill = mix(HULL, (127, 224, 200), 0.18)
            dr.rectangle([x0, y0, x1, y1], fill=fill, outline=edge, width=3)
            # door to the spine or tram lane
            near_top = abs(r["y"] + r["h"] - (-sw)) < 0.01 or (tram and abs(r["y"] + r["h"] - tram["lane"]["y0"]) < 0.01)
            near_bot = abs(r["y"] - sw) < 0.01
            dw = min(10, r["w"] * 0.35) * S / 2
            mx = (x0 + x1) / 2
            if near_top:
                dr.rectangle([mx - dw, y1 - 3, mx + dw, y1 + 3], fill=SPINE)
            if near_bot:
                dr.rectangle([mx - dw, y0 - 3, mx + dw, y0 + 3], fill=SPINE)
            if r.get("hull_window"):
                if r["y"] <= -hw + 2:
                    dr.line([x0 + 8, Y(-hw) + 2, x1 - 8, Y(-hw) + 2], fill=WINDOW, width=4)
                if r["y"] + r["h"] >= hw - 2:
                    dr.line([x0 + 8, Y(hw) - 2, x1 - 8, Y(hw) - 2], fill=WINDOW, width=4)
                if r["x"] + r["w"] >= h["x1"] - 2:
                    dr.line([x1 - 2, y0 + 10, x1 - 2, y1 - 10], fill=WINDOW, width=4)
            # label
            size = 15 if r["w"] * S >= 120 else 12
            f = font(size, kind in ("panel",))
            lines = wrap(dr, r["name"], f, (x1 - x0) - 10)
            colour = DIM if kind == "filler" else TEXT
            ty = (y0 + y1) / 2 - len(lines) * (size + 3) / 2
            for ln_ in lines:
                tw = dr.textlength(ln_, font=f)
                dr.text(((x0 + x1) / 2 - tw / 2, ty), ln_, font=f, fill=colour)
                ty += size + 3
            if kind == "locked":
                tag = "LOCKED" + (f": until {r['locked_until']}" if r.get("locked_until") else "")
                f2 = font(11)
                for ln_ in wrap(dr, tag, f2, (x1 - x0) - 10):
                    tw = dr.textlength(ln_, font=f2)
                    dr.text(((x0 + x1) / 2 - tw / 2, ty + 2), ln_, font=f2, fill=LOCKED)
                    ty += 13

        # mind core
        cx_, cy_, rr = X(core["x"]), Y(core["y"]), core["radius"] * S
        dr.ellipse([cx_ - rr - 8, cy_ - rr - 8, cx_ + rr + 8, cy_ + rr + 8], outline=mix(CORE, BG, 0.5), width=3)
        dr.ellipse([cx_ - rr, cy_ - rr, cx_ + rr, cy_ + rr], fill=mix(BG, CORE, 0.35), outline=CORE, width=3)
        f = font(11, True)
        for k, ln_ in enumerate(["MIND", "CORE"]):
            tw = dr.textlength(ln_, font=f)
            dr.text((cx_ - tw / 2, cy_ - 13 + k * 13), ln_, font=f, fill=CORE)

        # lifts
        for lf in lifts:
            if not (h["x0"] < lf["x"] < h["x1"]):
                continue
            x0, x1 = X(lf["x"] - ls / 2), X(lf["x"] + ls / 2)
            dr.rectangle([x0, Y(-ls / 2), x1, Y(ls / 2)], fill=mix(BG, LIFT, 0.35), outline=LIFT, width=3)
            f = font(10, True)
            tw = dr.textlength("LIFT", font=f)
            dr.text(((x0 + x1) / 2 - tw / 2, Y(0) - 6), "LIFT", font=f, fill=LIFT)

        # tram stations
        if tram:
            ln = tram["lane"]
            for st in tram["stations"]:
                x = X(st["x"])
                dr.rectangle([x - 14, Y(ln["y0"]) - 2, x + 14, Y(ln["y1"]) + 2], fill=TRAM)
                f = font(11, True)
                label = "TRAM: " + st["name"]
                tw = dr.textlength(label, font=f)
                lx = x - 22 - tw if st["x"] > h["x1"] - 30 else x + 22
                dr.text((lx, Y(0) - 7), label, font=f, fill=TRAM)

        # crawlway hatches
        for sub in L["sub_levels"]:
            if sub["id"] == "crawlways":
                for hx in sub["hatches_x"]:
                    x = X(hx)
                    dr.rectangle([x - 7, Y(-2), x + 7, Y(2)], outline=DIM, width=2)
                    dr.line([x - 7, Y(-2), x + 7, Y(2)], fill=DIM, width=1)

    # legend
    ly = 90 + band_h * len(decks) + 10
    f = font(16)
    items = [
        ((mix(HULL, (192, 138, 74), 0.22), (192, 138, 74)), "Room with a panel (gameplay)"),
        ((mix(HULL, (192, 138, 74), 0.12), mix((192, 138, 74), HULL_EDGE, 0.5)), "Room to visit (crew, lore)"),
        ((mix(HULL, BG, 0.3), mix(HULL_EDGE, BG, 0.3)), "Filler room"),
        ((mix(HULL, LOCKED, 0.12), LOCKED), "Locked until unlocked"),
    ]
    x = MARGIN_X
    for (fill, edge), label in items:
        dr.rectangle([x, ly, x + 34, ly + 22], fill=fill, outline=edge, width=3)
        dr.text((x + 44, ly + 1), label, font=f, fill=TEXT)
        x += 60 + dr.textlength(label, font=f) + 30
    ly += 40
    x = MARGIN_X
    dr.rectangle([x, ly, x + 34, ly + 22], fill=mix(BG, LIFT, 0.35), outline=LIFT, width=3)
    dr.text((x + 44, ly + 1), "Lift (stern, middle, bow): all four decks", font=f, fill=TEXT)
    x += 470
    dr.ellipse([x, ly - 2, x + 26, ly + 24], fill=mix(BG, CORE, 0.35), outline=CORE, width=3)
    dr.text((x + 40, ly + 1), "Mind core: the thinkers' servers, through every deck", font=f, fill=TEXT)
    x += 560
    dr.line([x, ly + 11, x + 34, ly + 11], fill=TRAM, width=4)
    dr.rectangle([x + 10, ly + 3, x + 24, ly + 19], fill=TRAM)
    dr.text((x + 44, ly + 1), "Tram and stations (Deck 3)", font=f, fill=TEXT)
    ly += 40
    x = MARGIN_X
    dr.line([x, ly + 11, x + 34, ly + 11], fill=WINDOW, width=4)
    dr.text((x + 44, ly + 1), "Hull window", font=f, fill=TEXT)
    x += 220
    dr.rectangle([x, ly + 4, x + 14, ly + 18], outline=DIM, width=2)
    dr.text((x + 24, ly + 1), "Crawlway hatch (shortcut between decks)", font=f, fill=TEXT)
    ly += 44
    subs = "; ".join(f"{s['name']}" + (f" ({', '.join(s['rooms'])})" if s.get("rooms") else "") for s in L["sub_levels"])
    for ln_ in wrap(dr, "Sub-levels: Observation crown above the bridge (stair from the bridge). Grove canopy walk on Deck 2 over the two-deck Great Grove. Maintenance crawlways between decks. Keel level below Deck 4: reactor core access, emergency evacuation ship bay, ballast and structural spine.", font(16), width - 2 * MARGIN_X):
        dr.text((MARGIN_X, ly), ln_, font=font(16), fill=DIM)
        ly += 22

    img.save(out)
    print("saved", out, img.size)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
