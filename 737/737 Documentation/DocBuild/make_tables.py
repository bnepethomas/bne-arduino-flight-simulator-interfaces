"""Writes the generated appendices (src/b737/9x_*.md) from the files in the 737 folder, so the tables
always match their sources. Re-run after changing the ProSim configuration, wiring chart or splitter.

Sources
  Prosim Settings/config.xml                       ProSim mappings and calibrations
  737-Overhead-wiring-011.docx                     overhead switch and LED wiring chart
  C# Code/ProSimSplitter/ProSimSplitter/Program.cs ProSim variable -> Arduino message
  737 Configurations/737 Displays/...              ProSim display and audio settings
"""
import os
import re
import zipfile
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))      # the 737 folder
OUT = os.path.join(HERE, "src", "b737")
CONFIG = os.path.join(ROOT, "Prosim Settings", "config.xml")
CHART = os.path.join(ROOT, "737-Overhead-wiring-011.docx")
SPLITTER = os.path.join(ROOT, "C# Code", "ProSimSplitter", "ProSimSplitter", "Program.cs")
SKETCH = os.path.join(ROOT, "737 Arduino Sketches", "_737-Overhead-Arduino", "_737-Overhead-Arduino.ino")
DISPLAYS = os.path.join(ROOT, "737 Configurations", "737 Displays")

BU_NAMES = {
    "c68c2810-5bae-11e6-8001-444553540000": "BU0836X_3",
    "ad2f95f0-5825-11e6-8001-444553540000": "BU0836A 3",
    "d971ab40-6d2d-11e6-8002-444553540000": "737YOKE-LE by ACE",
}


def esc(s):
    return (s or "").replace("|", "\\|").strip()


def table(head, rows):
    out = ["| " + " | ".join(head) + " |", "|" + "---|" * len(head)]
    out += ["| " + " | ".join(esc(str(c)) for c in r) + " |" for r in rows]
    return "\n".join(out) + "\n"


def write(name, text):
    with open(os.path.join(OUT, name), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print("wrote", name)


# ---------------------------------------------------------------- sources
def load_config():
    root = ET.parse(CONFIG).getroot()
    maps = []
    for m in root.find("mappings"):
        kids = list(m)
        if kids:
            maps.append((m.get("connection"), kids))
    return root, maps


def chart_tables():
    """-> (switch rows, led rows) from the wiring chart document."""
    ns = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
    body = ET.fromstring(zipfile.ZipFile(CHART).read("word/document.xml")).find(ns + "body")
    tables = []
    for tbl in body.findall(ns + "tbl"):
        rows = []
        for tr in tbl.findall(ns + "tr"):
            cells = []
            for tc in tr.findall(ns + "tc"):
                cells.append(" ".join("".join(t.text or "" for t in p.iter(ns + "t")) for p in tc.iter(ns + "p")).strip())
            rows.append(cells)
        tables.append(rows)
    switches, leds = {}, {}
    for r in tables[0]:
        if len(r) > 1 and r[0].isdigit() and r[1]:
            switches.setdefault(int(r[0]), []).append(" ".join(r[1].split()))
    for r in tables[1]:
        if len(r) > 3 and r[0].isdigit() and r[1]:
            bright = len(r) > 4 and r[4].strip()
            leds.setdefault(int(r[0]), []).append((" ".join(r[1].split()), r[3], "bright" if bright else ""))
    return switches, leds


def is_switch(index):
    """The FDS mappings are stored as blocks; these index ranges (order of appearance) are the switches."""
    return index <= 22 or 26 <= index <= 33 or 140 <= index <= 229 or index >= 232


# ---------------------------------------------------------------- appendices
def fds_appendices(maps):
    switches, leds = chart_tables()
    fds = [(n, [int(c.get("port")) for c in k if c.tag == "FDS"]) for n, k in maps]
    fds = [(n, p) for n, p in fds if p]
    if len(fds) != 234:
        raise SystemExit("the ProSim FDS mappings have changed (%d, expected 234): check is_switch()" % len(fds))
    inputs, outputs = {}, {}
    for i, (name, ports) in enumerate(fds):
        d = inputs if is_switch(i) else outputs
        for p in ports:
            d.setdefault(p, []).append(name)

    def dup_note(d):
        return ", ".join("%d (%s)" % (p, " / ".join(n)) for p, n in sorted(d.items()) if len(n) > 1) or "none"

    rows = []
    for port in sorted(set(inputs) | {p - 1 for p in switches}):
        rows.append((port, port + 1, " / ".join(inputs.get(port, [])), " / ".join(switches.get(port + 1, []))))
    text = ["# Appendix A - Overhead switch inputs {-}", "",
            "Generated from `Prosim Settings/config.xml` (ProSim function and port) and `737-Overhead-wiring-011.docx` "
            "(chart pin and label). On the FDS board the wiring chart numbers pins from 1 and ProSim numbers ports from 0, "
            "so **chart pin = ProSim port + 1**. A blank cell means that source has nothing for that port. "
            "Where the two names do not describe the same switch, check the wiring before relying on either.", "",
            "> Inputs that the ProSim configuration maps to more than one function: %s." % dup_note(inputs), "",
            table(("ProSim port", "Chart pin", "ProSim function", "Wiring chart label"), rows)]
    write("90_appendix_a_switches.md", "\n".join(text))

    rows = []
    for port in sorted(set(outputs) | {p - 1 for p in leds}):
        ch = leds.get(port + 1, [])
        rows.append((port, port + 1, " / ".join(outputs.get(port, [])), " / ".join(c[0] for c in ch),
                     " / ".join(sorted({c[1] for c in ch if c[1]})), "yes" if any(c[2] for c in ch) else ""))
    text = ["# Appendix B - Overhead annunciator outputs {-}", "",
            "Generated from the same two sources as Appendix A; **chart pin = ProSim port + 1**. The chart marks some "
            "outputs as the bright level of a two-level indicator.", "",
            "> Outputs that the ProSim configuration maps to more than one function: %s." % dup_note(outputs), "",
            table(("ProSim port", "Chart pin", "ProSim function", "Wiring chart label", "Colour", "Bright"), rows)]
    write("91_appendix_b_leds.md", "\n".join(text))


def other_mappings(maps):
    rows = []
    for name, kids in maps:
        for c in kids:
            if c.tag == "FDS":
                continue
            dev = BU_NAMES.get(c.get("serial"), {"genericCOMport": "Generic driver (TCP)", "iocp": "IOCP",
                                                 "flightIllusion": "Flight Illusion",
                                                 "matrixorbital": "Matrix Orbital"}.get(c.tag, c.tag))
            rows.append((dev, c.get("port"), name))
    order = ["BU0836X_3", "BU0836A 3", "737YOKE-LE by ACE", "IOCP", "Flight Illusion", "Matrix Orbital", "Generic driver (TCP)"]
    rows.sort(key=lambda r: (order.index(r[0]) if r[0] in order else 99, int(r[1])))
    text = ["# Appendix C - Other ProSim mappings {-}", "",
            "Every mapping in `Prosim Settings/config.xml` that is not on the FDS board. Port numbers are ProSim's. "
            "For the USB joystick boards, ports 256 and above are analogue axes."]
    for dev in order:
        sub = [(r[1], r[2]) for r in rows if r[0] == dev]
        if sub:
            text += ["", "## " + dev, "", table(("Port", "ProSim function"), sub)]
    write("92_appendix_c_other.md", "\n".join(text))


def splitter_appendix():
    cs = open(SPLITTER, encoding="utf-8-sig", errors="replace").read()
    ino = open(SKETCH, encoding="utf-8-sig", errors="replace").read()
    names = {}
    for m in re.finditer(r'ledPos == (\d+)\)\s*Serial\.println\(\s*"([^"]+)"', ino):
        names[int(m.group(1))] = m.group(2)
    rows = []
    current = None
    for line in cs.splitlines():
        s = line.strip()
        if s.startswith("//"):
            continue
        m = re.match(r'case "([A-Z0-9_]+)"\s*:', s)
        if m:
            current = m.group(1)
        m = re.search(r'SendToArduinoAVPair\("I(\d\d)"', s)
        if m and current:
            n = int(m.group(1))
            rows.append((n, "I%02d" % n, n // 8, n % 8, current, names.get(n, "")))
    rows.sort()
    text = ["# Appendix D - Overhead Arduino LED matrix {-}", "",
            "Generated from the splitter (`Program.cs`) and the sketch. The message `Inn=1` lights LED *nn* of the "
            "single MAX7219 on the second LedControl chain: row = nn / 8 (whole part), column = remainder. "
            "The last column is the name the sketch's LED test prints for that position; where it differs from the "
            "splitter's name, test the LED on the panel.", "",
            table(("LED", "Message", "Row", "Column", "ProSim variable (splitter)", "Name in the sketch's test"),
                  [r for r in rows])]
    write("93_appendix_d_matrix.md", "\n".join(text))
    return len(rows)


def display_tables():
    rows, audio = [], []
    base = os.path.join(DISPLAYS, "ProSimDisplay")
    for d in sorted(os.listdir(base)):
        r = ET.parse(os.path.join(base, d, "config.xml")).getroot()
        sc = r.find("screen")
        geo = {c.tag: c.text for c in sc}
        on = [c.get("name") for c in r.find("containers") if (c.findtext("enabled") or "").lower() == "true"]
        rows.append((d.split(" - ")[-1], r.find("server").get("name"), r.find("fullscreen").get("value"),
                     "%s, %s" % (geo.get("x"), geo.get("y")), "%s x %s" % (geo.get("width"), geo.get("height")),
                     ", ".join(on)))
    base = os.path.join(DISPLAYS, "ProSimAudio")
    for d in sorted(os.listdir(base)):
        r = ET.parse(os.path.join(base, d, "config.xml")).getroot()
        sounds = r.findall("audio")
        audio.append((d, r.find("soundCard").get("name"), r.find("server").get("name"), len(sounds),
                      sum(1 for a in sounds if a.get("volume") != "0")))
    text = ["# Appendix E - Saved display and audio settings {-}", "",
            "Generated from the `config.xml` files under `737 Configurations/737 Displays`.", "",
            "## ProSim Display", "",
            table(("Instance", "Server", "Full screen", "Window x, y", "Window size", "Enabled display areas"), rows),
            "", "## ProSim Audio", "",
            table(("Instance", "Sound card", "Server", "Sounds listed", "With volume above 0"), audio)]
    write("94_appendix_e_displays.md", "\n".join(text))


if __name__ == "__main__":
    _, mappings = load_config()
    fds_appendices(mappings)
    other_mappings(mappings)
    print("matrix rows:", splitter_appendix())
    display_tables()
