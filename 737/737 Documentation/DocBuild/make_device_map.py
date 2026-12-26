"""Writes "../737 ProSim Device Map.xlsx": every device ProSim is mapped to and what is on each port.

    python make_device_map.py          (needs openpyxl: pip install openpyxl)

Sources are the same as make_tables.py (Prosim Settings/config.xml and the overhead wiring chart).
"""
import os

from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill

import make_tables as mt

OUT = os.path.join(mt.HERE, "..", "737 ProSim Device Map.xlsx")

# tag or USB serial -> (device name, what it is)
DEVICES = {
    "FDS": ("FDS HIO 128/256", "Flight Deck Solutions I/O board: forward overhead switches and annunciators"),
    "c68c2810-5bae-11e6-8001-444553540000": ("BU0836X_3", "Leo Bodnar USB board"),
    "ad2f95f0-5825-11e6-8001-444553540000": ("BU0836A 3", "Leo Bodnar USB board"),
    "d971ab40-6d2d-11e6-8002-444553540000": ("737YOKE-LE by ACE", "USB board"),
    "iocp": ("IOCP (SIOC)", "Open Cockpits cards through SIOC, 127.0.0.1:8092"),
    "flightIllusion": ("Flight Illusion", "Instruments on COM7"),
    "matrixorbital": ("Matrix Orbital", "Character LCD (serial 0)"),
    "genericCOMport": ("Generic driver (TCP 8091)", "Values read by the ProSim splitter; they have no port number"),
}


def key_of(c):
    return c.get("serial") if c.tag == "directinput" else c.tag


def rows():
    _, maps = mt.load_config()
    switches, leds = mt.chart_tables()
    out, fds_index = [], 0
    for name, kids in maps:
        for c in kids:
            dev = DEVICES.get(key_of(c), (key_of(c), ""))[0]
            port = int(c.get("port"))
            pin, label, colour = "", "", ""
            if c.tag == "FDS":
                sw = mt.is_switch(fds_index)
                kind = "Switch (input)" if sw else "Lamp (output)"
                pin = port + 1
                if sw:
                    label = " / ".join(switches.get(pin, []))
                else:
                    label = " / ".join(x[0] for x in leds.get(pin, []))
                    colour = " / ".join(sorted({x[1] for x in leds.get(pin, []) if x[1]}))
            elif c.tag == "directinput":
                kind = "Analogue axis" if port >= 256 else "Button (input)"
            elif c.tag == "genericCOMport":
                kind, port = "Data value", ""
            elif c.tag == "matrixorbital":
                kind = "Display"
            else:
                kind = "Gauge"
            out.append([dev, kind, port, pin, name, label, colour, ""])
        fds_index += any(c.tag == "FDS" for c in kids)
    if fds_index != 234:
        raise SystemExit("the ProSim FDS mappings have changed (%d, expected 234): check is_switch()" % fds_index)
    # flag ports that carry more than one function
    seen = {}
    for r in out:
        if r[2] != "":
            seen.setdefault((r[0], r[1], r[2]), []).append(r)
    for same in seen.values():
        if len(same) > 1:
            for r in same:
                r[7] = "Shared with: " + ", ".join(o[4] for o in same if o is not r)
    order = [d[0] for d in DEVICES.values()]
    out.sort(key=lambda r: (order.index(r[0]) if r[0] in order else 99, r[1], r[2] if r[2] != "" else 0, r[4]))
    return out


def sheet(ws, head, data, widths):
    ws.append(head)
    for r in data:
        ws.append(r)
    for cell in ws[1]:
        cell.font = Font(bold=True)
        cell.fill = PatternFill("solid", fgColor="E4EAF3")
    for i, w in enumerate(widths):
        ws.column_dimensions["ABCDEFGH"[i]].width = w
    for row in ws.iter_rows():
        for cell in row:
            cell.alignment = Alignment(vertical="top", wrap_text=True)
    ws.freeze_panes = "A2"
    ws.auto_filter.ref = ws.dimensions
    ws.page_setup.orientation = "landscape"
    ws.page_setup.fitToWidth, ws.page_setup.fitToHeight = 1, 0
    ws.sheet_properties.pageSetUpPr.fitToPage = True
    ws.print_title_rows = "1:1"


def main():
    data = rows()
    wb = Workbook()
    summary = []
    for name, what in DEVICES.values():
        mine = [r for r in data if r[0] == name]
        kinds = sorted({r[1] for r in mine})
        summary.append([name, what, len(mine), ", ".join("%d %s" % (sum(r[1] == k for r in mine), k) for k in kinds)])
    wb.active.title = "Devices"
    sheet(wb.active, ["Device", "What it is", "Mappings", "Breakdown"], summary, [28, 75, 11, 45])
    head = ["Device", "Type", "ProSim port", "Chart pin", "ProSim function", "Wiring chart label", "Colour", "Note"]
    sheet(wb.create_sheet("All mappings"), head, data, [24, 15, 12, 10, 42, 42, 12, 45])
    wb.save(OUT)
    for s in summary:
        print(s[0], s[2], s[3])
    print("total", len(data))


if __name__ == "__main__":
    main()
