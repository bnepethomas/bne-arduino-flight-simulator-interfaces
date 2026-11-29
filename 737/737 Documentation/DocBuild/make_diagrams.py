"""Generates the diagrams of the 737 technical document as SVG into ./diagrams.

Run:  python make_diagrams.py
Drawn from the information in the document; update both together. Canvas width is 880 px.
"""
import os

from svgdraw import Svg, INK2

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "diagrams")
DIAGRAMS = []


def diagram(fn):
    DIAGRAMS.append(fn)
    return fn


def chain(s, x, y, w, h, steps, gap=16, theme="blue"):
    """Vertical chain of numbered steps; returns the y below the last one."""
    for i, (title, lines) in enumerate(steps):
        s.card(x, y, w, h, title, lines, theme=theme, title_size=13.5, line_size=11.5)
        if i < len(steps) - 1:
            s.arrow([(x + w / 2, y + h), (x + w / 2, y + h + gap)])
        y += h + gap
    return y - gap


@diagram
def system_overview():
    s = Svg(880, 550, "System overview", "What connects to what, from v012 and the saved configuration files")
    s.frame(20, 72, 250, 250, "Sim16 - flight simulator PC", "192.168.2.210", theme="blue")
    s.card(34, 128, 222, 58, "Prepar3D", ["with WideFS (FSUIPC)"], theme="white")
    s.card(34, 194, 222, 58, "TruView", ["warps the three projectors"], theme="white")
    s.card(34, 260, 222, 50, "Projectors x 3 and sound", theme="white", title_size=13)

    s.frame(315, 72, 250, 250, "Sim15 - ProSim PC", "192.168.2.200", theme="green")
    s.card(329, 128, 222, 58, "ProSim737", ["base, MCP and IOS (port 8080)"], theme="white")
    s.card(329, 194, 222, 58, "SIOC", ["gauges and throttle (IOCP 8092)"], theme="white")
    s.card(329, 260, 222, 50, "WideClient, splitter", theme="white", title_size=13)

    s.frame(610, 72, 250, 250, "Display PCs", theme="purple")
    s.card(624, 128, 222, 72, "MIP PC (Sim5)", ["192.168.2.55", "ProSim Display and Audio"], theme="white")
    s.card(624, 208, 222, 72, "CDU PC", ["192.168.2.56", "two CDU displays"], theme="white")

    s.arrow([(270, 215), (315, 215)], both=True)
    s.arrow([(565, 215), (610, 215)], both=True)

    s.card(20, 360, 840, 54, "Router 192.168.2.1 (Linksys WRT110) - network 192.168.2.0/24, wireless name 737",
           ["All the PCs, the overhead Arduino and the instructor's tablet; connects on to the home network"], theme="gray")
    for x in (145, 440, 735):
        s.arrow([(x, 322), (x, 360)], both=True)

    y = 450
    items = [("Overhead Arduino", ["192.168.2.205", "displays, LEDs, starter switches"]),
             ("Stick shaker Pi", ["192.168.2.206", "relay for the shaker motor"]),
             ("Instructor station", ["web browser to", "192.168.2.200:8080"])]
    for i, (t, l) in enumerate(items):
        x = 20 + i * 285
        s.card(x, y, 270, 80, t, l, theme="amber", title_size=13.5, line_size=11.5)
        s.arrow([(x + 135, 414), (x + 135, y)], both=True)
    return s


@diagram
def cockpit_io():
    s = Svg(880, 520, "Cockpit hardware and the software that reads it")
    rows = [
        ("FDS high capacity I/O board", "forward overhead: switches in, annunciators out", "ProSim (USB)", "green"),
        ("Leo Bodnar BU0836 boards", "overhead selectors, IRS keypad, dimmer pots", "ProSim (DirectInput)", "green"),
        ("Leo Bodnar BU0836X_2", "yoke, rudder pedals, toe brakes, tiller", "FSUIPC (axes)", "blue"),
        ("CP Flight MCP737 and modules", "MCP, EFIS, MIP board, pedestal panels", "ProSim MCP (COM4)", "green"),
        ("Open Cockpits USB cards", "brake pressure and flap gauges, throttle motors", "SIOC (IOCP 8092)", "amber"),
        ("RevSim throttle quadrant", "motorised throttle, its own USB cards", "RevSim software, SIOC", "amber"),
        ("Flight Illusion instruments", "serial gauges (clock, standby speed)", "ProSim (COM7)", "green"),
        ("Overhead Arduino", "pressurisation displays, LEDs, starter servos", "ProSim splitter (UDP)", "purple"),
    ]
    y = 60
    for hw, what, sw, th in rows:
        s.card(20, y, 440, 48, hw, [what], theme="gray", title_size=13.5, line_size=11.5)
        s.card(560, y, 300, 48, sw, theme=th, title_size=13.5)
        s.arrow([(460, y + 24), (560, y + 24)], both=True)
        y += 56
    return s


@diagram
def startup_flow():
    s = Svg(880, 640, "Start-up order", "The checklist in chapter 2 in outline")
    left = [("1. Cockpit power", ["instructor monitor, cabin power, breaker", "front and rear PSUs, dome light"]),
            ("2. Projectors", ["start all three with the remote", "walk carefully to protect the screen"]),
            ("3. CDU PC", ["scripted; CDUs show INOP"]),
            ("4. Primary PC (Sim16)", ["wait for the Windows start-up sound"]),
            ("5. TruView", ["enable desktop warping"]),
            ("6. Prepar3D", ["wait until fully loaded", "leave the mouse in the centre of the view"])]
    right = [("7. Sim5 displays and Sim15", ["switch the monitor input to Sim15"]),
             ("8. WideClient", ["check it shows connected"]),
             ("9. SIOC", ["two devices must be listed"]),
             ("10. ProSim", ["passenger chime = USB hub is working"]),
             ("11. ProSim MCP", ["the MCP updates"]),
             ("12. Splitter and throttle", ["gear lights green, flap gauge 0", "controls move MCP and flaps"])]
    chain(s, 20, 72, 400, 74, left, gap=18)
    chain(s, 460, 72, 400, 74, right, gap=18, theme="green")
    s.arrow([(420, 569), (440, 569), (440, 109), (460, 109)])
    return s


@diagram
def overhead_data_flow():
    s = Svg(880, 400, "Overhead data flow", "ProSim values to the Arduino and the stick shaker")
    s.card(20, 150, 180, 90, "ProSim737", ["TCP 8091", "name = value lines"], theme="green")
    s.card(300, 140, 220, 110, "ProSimSplitter", ["C# console program", "on the ProSim PC", "sends from UDP 9910"], theme="blue")
    s.arrow([(200, 195), (300, 195)], "TCP")
    s.card(640, 70, 220, 120, "Overhead Arduino", ["192.168.2.205:9920", "I00-I63, PD1, PD2,", "S01, S02, R06,", "OL1, OL2 (ignored)"], theme="amber")
    s.card(640, 230, 220, 90, "Stick shaker Pi", ["192.168.2.206:9920", "I01 = shaker on or off"], theme="amber")
    s.arrow([(520, 170), (580, 170), (580, 130), (640, 130)], "UDP", label_at=0.5)
    s.arrow([(520, 220), (580, 220), (580, 275), (640, 275)], "UDP", label_at=0.5)
    s.card(20, 300, 500, 70, "PromSim_UDP_Receiver (not used by the current sketch)",
           ["UDP 9902 in, passed to ProSim on TCP 8091; the sketch sends nothing"], theme="gray", title_size=13.5, line_size=11.5)
    return s


@diagram
def cpflight_chain():
    s = Svg(880, 270, "CP Flight daisy chain", "One USB connection at the MCP; the other modules are chained with DIN leads")
    s.card(20, 110, 130, 60, "ProSim PC", ["COM4"], theme="green", center=True)
    names = [("MCP737", "plug pack"), ("Captain and", "F/O EFIS"), ("Main MIP", "board"), ("Centre", "pedestal")]
    x = 220
    s.arrow([(150, 140), (x, 140)], "USB", both=True)
    for i, (a, b) in enumerate(names):
        s.card(x, 105, 130, 70, a, [b], theme="blue", center=True, title_size=13.5)
        if i < 3:
            s.arrow([(x + 130, 140), (x + 170, 140)], "DIN")
        x += 170
    s.card(220, 200, 640, 52, "Power: plug packs at the MCP and at one centre pedestal panel",
           ["The connector polarity of the two is REVERSED - never swap them"], theme="red", title_size=13.5, line_size=11.5)
    return s


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for fn in DIAGRAMS:
        fn().save(os.path.join(OUT, fn.__name__ + ".svg"))
    print("wrote", len(DIAGRAMS), "diagrams")
