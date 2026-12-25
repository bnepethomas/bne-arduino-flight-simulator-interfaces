# BenchTester — Program Summary

BenchTester was called SwingTester until 7 November 2026. It was renamed (project, folder, executable and window title) because it does more than swing the gauges: it also tests the lamps, OLEDs, brightness levels, panel LEDs and landing gear lamps. The *Swing ALL* sequence and the gauge swing commands keep their names.

WinForms (.NET 10, `net10.0-windows`) bench tool that triggers each gauge's
startup swing on the three Jet Ranger boards over UDP, either one gauge at a
time or all of them in a fixed order. Build output:
`bin\Release\net10.0-windows\BenchTester.exe`
(`dotnet build -c Release` in this folder).

## How it works

Sends a UDP **control** packet `C,<COMMAND>:1` to `<board IP>:13136` — the
`SWING<CODE>` commands each board's sketch handles in `HandleControlString()`
(see the "On-demand swing commands" section of each sketch's
`PROGRAM_SUMMARY.md`). The boards don't report completion over this link, so
after sending a command the app **waits a per-row number of seconds** before
sending the next one in a sequence. Those seconds are estimates (editable per
row in the window, not saved between runs); a swing blocks the board's loop
while it runs, so too short a wait lets the next command queue up in the
board's UDP buffer and the order across *different* boards drifts.

## Window

- Top: the three board IPs (defaults `172.16.1.105` Stepper, `.106` Dual
  Stepper, `.102` Servo).
- **Swing ALL (in order)**, **Stop** (cancels the remaining waits; a swing
  already started on a board still finishes), **OLEDs ON** / **OLEDs OFF**,
  and a checkbox **Light OLEDs during Swing ALL** (on by default).
- One row per gauge with its board, a seconds box and an individual
  **Swing** button. The row being swung is highlighted gold.
- Layout: the 18 gauge rows are on the left and the 15 warning-lamp buttons on
  the right, side by side, so everything is visible at the default window size
  (900 px wide, up to 900 px tall). Nothing in the scrolling panel is docked,
  so if the window is made smaller the panel scrolls (vertical and horizontal)
  and every row and lamp stays reachable. (An earlier layout used docked
  controls inside the scroll panel, which left the lower rows unreachable.)

## Sequence (Swing ALL)

| # | Gauge | Board | Command | Default wait |
|---|---|---|---|---|
| 1 | Engine Oil Pressure | Dual .106 | `SWINGOILP` | 6s |
| 2 | Engine Oil Temp | Dual .106 | `SWINGOILT` | 6s |
| 3 | Transmission Pressure | Dual .106 | `SWINGXMSNP` | 6s |
| 4 | Transmission Temp | Dual .106 | `SWINGXMSNT` | 6s |
| 5 | Fuel Available | Stepper .105 | `SWINGFUEL` | 11s |
| 6 | Electrical Load | Dual .106 | `SWINGELECTRICALLOAD` | 7s |
| 7 | Fuel Load | Dual .106 | `SWINGFUELLOAD` | 7s |
| 8 | Torque | Stepper .105 | `SWINGTQ` | 11s |
| 9 | Turbine Out (EGT/ITT) | Stepper .105 | `SWINGITT` | 11s |
| 10 | Gas Producer | Stepper .105 | `SWINGN1` | 11s |
| 11 | Pitch | Servo .102 | `SWINGPITCH` | 3s |
| 12 | Roll | Servo .102 | `SWINGBANK` | 3s |
| 13 | Turn needle | Servo .102 | `SWINGTURN` | 3s |
| 14 | Slip ball | Servo .102 | `SWINGSLIP` | 3s |
| 15 | Turbine RPM | Dual .106 | `SWINGRPME` | 7s |
| 16 | Rotor RPM | Dual .106 | `SWINGRPMR` | 7s |
| 17 | VSI | Stepper .105 | `SWINGVSI` | 11s |
| 18 | Airspeed | Stepper .105 | `SWINGIAS` | 11s |
| 19 | Radar Alt | Stepper .105 | `SWINGAGL` | 11s |
| 20 | Altimeter | Dual .106 | `SWINGALT` | 6s |

"Pitch Roll" is two rows (Pitch then Roll) so each also has its own button.
The default waits are the swing times measured on the real boards on
2026-10-11 (from each board's "End ..." debug line over UDP) plus about 1s of
margin: Dual Stepper 5.0-5.2s (oil/transmission gauges, Altimeter), 6.4-6.5s
(Electrical Load, Fuel Load, Turbine/Rotor RPM); single-board Stepper 9.5-10.7s
(Fuel Available, Torque, Turbine Out, Gas Producer, VSI, Airspeed, Radar Alt);
Servo about 2.1s for Pitch. Airspeed and Radar Alt were re-timed at 10.0s each (down from
10.7s) after their homing was changed to return to 0 instead of -635 steps
(2026-10-11). A full pass took about 220s.

## OLEDs

**OLEDs ON** sends `C,OLEDTEST:1` to the Dual Stepper: its Baro, Altimeter
and Clock OLEDs are filled solid white. **OLEDs OFF** sends `C,OLEDTEST:0`,
which redraws their default content (2992 / 0 / 00:00) and clears the
last-value gates so live data repaints them. With the checkbox on, Swing ALL
sends ON before the first swing and OFF afterwards (also after Stop or an
error). The command is ignored by the board (debug line
`OLEDTEST ignored - OLEDs not initialised`) if its TCA mux wasn't found at boot.

## Reset boards

The **Reset boards...** button opens a dialog with a tick box per board - Radio
(.101), Servo (.102), Stepper (.105), Dual Stepper (.106), ADF and Upper (.107) and the
USB HID board (.11), all ticked by default (untick any that are not connected) -
and **Reset** sends `C,RESET:1` to each ticked board (port 13136; the HID board
listens on 4210). The Radio, HID and ADF addresses are extra boxes at the
top. Each board reboots about 2 s later through its watchdog and runs its
start-up again (the Dual Stepper takes about a minute; the HID board briefly
drops its USB joysticks and keyboard). The status line lists the boards the
command was sent to. The button is disabled while a run is active.
**Tested 2026-10-13** by driving the real window with UI automation (Reset
dialog, Radio and Upper (.103, since removed) unticked): Servo, Stepper, Dual Stepper and HID all
acknowledged and rebooted cleanly.

## Temperature OLED

The Dual Stepper now has a fourth OLED (mux channel 4) that shows a
temperature string. **OLEDs ON/OFF** and Swing ALL's OLED lighting include it
(the firmware's `OLEDTEST` fills/restores all four displays). The **Temp
OLED** box (default `21C`, max 8 characters) with **Send TEMP** sends
`D,TEMP:<text>` to the Dual Stepper (.106).

## Warning lamps

The Servo board's 15 warning lamps are driven by ordinary data packets
`D,<code>:1` / `D,<code>:0` to `172.16.1.102:13136`. The window has a
toggle button per lamp (highlighted gold when on), **Lamps ON (in order)**
(one lamp at a time, **on gap** default 1000 ms per lamp), **Lamps OFF (in
order)** (**off gap** default 400 ms) and the
checkbox **Light warning lamps during Swing ALL** (on by default).

Turn-off order (also the button order):

| # | Lamp | Code |
|---|---|---|
| 1 | SC Fail | `SCF` |
| 2 | Generator Fail | `GENF` |
| 3 | Aft Fuel Filter | `FFLTR` |
| 4 | Baggage Door | `BD` |
| 5 | Engine Chip | `EC` |
| 6 | Battery Hot | `BHOT` |
| 7 | Transmission Oil Press | `TOPW` |
| 8 | Engine Out | `EOUT` |
| 9 | Low Fuel | `LOWF` |
| 10 | Fuel Pump | `FPMP` |
| 11 | Tail Rotor Chip | `TRC` |
| 12 | Transmission Chip | `TC` |
| 13 | Battery Temp | `BTMP` |
| 14 | Transmission Oil Temp | `TOTW` |
| 15 | Rotor Low RPM | `RLOW` |

**Swing ALL** with the checkbox on first lights the 15 lamps one at a time in
the order above (1s per lamp by default, so about 15s), then runs the
swings, then turns the lamps off one at a time in the order above (always at
the end of Swing ALL, also after Stop or an error, whether or not the
checkbox is on). The Servo board only drives a lamp when the incoming value
differs from the state it last remembered, so the toggles and Swing ALL stay
consistent as long as nothing else (e.g. the sim bridge) is sending lamp data
at the same time.

## Keepalive

Every sketch resets its gauges after 30s with no UDP packet (the Dual Stepper
also blanks its OLEDs, the Servo board also switches its lamps off, and the
single-board Stepper zeroes its gauges). During a full run some boards get no
command for 100s+ (e.g. the Servo board between the lamp-on packets and
Pitch), which would have put the lamps and the lit OLEDs out mid-test. While
any run is active (Swing ALL, an individual Swing, or the Lamps ON sequence)
the app therefore sends `C,KEEPALIVE:1` to all three boards every 10s (and once
at the start). All three sketches ignore the command name but still count the
packet as received data. The keepalive stops when the run ends, so lamps or
OLEDs left on manually will still time out after 30s.

## Brightness

The **Backlight brightness (0-15)** slider at the top (backlights only; the MAX7219 LEDs and the landing gear lamps have their own sliders, see the end of this file) sends `C,B:<level>` to the Radio (.101), Servo (.102), Stepper (.105), Dual Stepper
(.106) and ADF and Upper (.107) - every board except the USB HID board - each time the slider is moved, and **Send to all boards** resends the current level.
The status line lists the boards sent to. The Radio, Servo, Stepper and Dual Stepper set their backlight PWM from it (0 off, 15 full); the
ADF and Upper board (.107) follows it, unless its brightness pot is switched on (build 14), when the pot wins. The Radio would also set its panel LEDs from `C,B` until it has had a `C,LEDB`, so for the Radio the slider first sends `C,LEDB:<the Panel LEDs slider's level>` and then `C,B`: the backlight slider never changes the LEDs. The board IP boxes at the top are used.

**Backlight power ON / OFF** send `D,BPWR:1` / `D,BPWR:0` to the Radio, Servo, Stepper and Dual Stepper, the packet the bridges send from the
main bus voltage (1 at 20 V or more): the backlight goes off at 0 and, on 1, returns to the last brightness commanded. These are for
testing the main bus rule from the bench.

Tested with the IP boxes set to this PC and a scratch UDP listener: Send to all boards delivered `C,B:8` five times, the power
buttons delivered `D,BPWR:0` and `D,BPWR:1` three times each, and moving the slider delivered `C,B:9` to the five boards.

## Panel LEDs (Radio .101)

The **Panel LEDs (Radio .101, MAX7219)** group on the right has one toggle button for each of the 39 LEDs on the Auto Pilot panel (CRS, HDG, IAS,
ALT, APPR, FD, BC, AP ENGAGE), the Audio panel (COM1, BOTH, NAV2, DME, OUTER, INNER, COM2, NAV1, MKR, ADF, MIDDLE) and the Huey Warning Panel (20 LEDs, tokens `LED_H_xxx`: ENG OIL, ENG ICE, ENG ICE DETECT, ENG CHIP, LEFT FUEL BOOST, ENG FUEL PUMP, RIGHT FUEL BOOST, 20 MINUTE FUEL, AUX FUEL LOW, XMSN OIL PRESS, XMSN OIL HOT, HYD PRESS, ENG INLET AIR, INST INVERTER, DC GENERATOR, EXT POWER, FUEL FILTER, GOV EMER, CHIP DETECTOR, IFF), in four groups: *Auto Pilot*, *Audio*, and the Huey LEDs in two columns headed *Huey Warning Panel* and *(continued)*. A button lights or clears
that one LED by sending `D,NAVCOM1:1,LED_<name>:1/0` to the Radio controller (`NAVCOM1:1` keeps the radio's power flag on, because the LEDs follow it;
the radio remembers every LED's state, so only the changed one is sent). The button is gold while its LED is on. Other buttons:

- **All ON / All OFF**: all 39 LEDs in one packet (about 700 bytes, inside the Radio's 1000-byte buffer).
- **Chase**: lights each LED on its own, in table order, for the *on gap* time (default 1 s; a full chase of 39 takes about 39 s), then clears them all. Click again (**Stop chase**) to stop.
- **Board test (C,LEDTEST)**: toggles `C,LEDTEST:1` / `C,LEDTEST:0`, the Radio's own test that lights all 39 LEDs at the MAX7219 regardless of state.

The backlight slider no longer reaches the LEDs (see the MAX7219 and landing gear brightness section); their own slider sets the MAX7219 intensity. The window is wider (default 1480 px, capped to the screen, with narrower 118 px LED buttons) to fit the extra groups and the brightness sliders.
Built clean (Release, 0 errors) and the window checked on screen (31 October 2026); the Radio on COM20 was flashed with the Huey build the same day, but the Huey LEDs have not been tried from the BenchTester on the panel yet.

## Requirements / status

- Boards must be running sketches that include the swing commands (and
  `OLEDTEST` on the Dual Stepper) — the builds from 2026-10-11 onwards.
- Built clean (Release, 0 warnings) and launches. The same packet sequence
  (swings, `OLEDTEST`, lamps) was run against the real boards on 2026-10-11 with
  a script, and every swing completed; the BenchTester window itself was not
  clicked through.

## Auto Pilot display and ADF landing gear lamps (2026-10-25)

- **Auto Pilot display** group (far right, under the panel LEDs): five boxes (HDG, VS, CRS, IAS, ALT; start-up values 090, 0, 110, 80, 3200) and **Send values** / **Start-up values**, which send
  `D,NAVCOM1:1,APHDG:..,APVS:..,APCRS:..,APIAS:..,APALT:..` to the Radio for the Auto Pilot panel's OLED. Each value is 1 to 5 characters without commas or colons.
- **ADF panel landing gear lamps** group (under the warning lamps): **Nose**, **Left**, **Right** toggles (gold when on) and **All ON / All OFF**, sent as `D,LDGN:1,LDGL:0,LDGR:0` to the ADF controller; a new `ADF (.107)` address
  box at the top (172.16.1.107). The window is 1130 px wide and up to 980 px high. Verified on the bench: the three lamps toggled.

## COM ports window and backlight lists (2026-10-25)

- **COM ports...** button (next to *Reset boards...*) opens `PortsForm`: a grid of the PC's COM ports with Windows' description, the board type guessed from the USB VID:PID, the USB serial number (the last segment of the USB device id; a Windows-made id containing `&` means the board has none), whether another program has the port open (`CreateFile` access denied), the status and the USB device id. It reads WMI (`Win32_PnPEntity`, package `System.Management`), finds the USB device behind a composite function with `CM_Get_Parent`, and refreshes on `WM_DEVICECHANGE`. **Refresh**, **Copy list** (tab-separated) and **Restart selected USB device** (`pnputil /restart-device`, run elevated with a UAC prompt; stops and starts the driver, cannot cut the port's power).
- **Boards in the lists:** the brightness slider (`C,B`) now also goes to the ADF (.107); *Backlight power ON / OFF* (`D,BPWR`) goes to the Radio, Servo, Stepper, Dual Stepper and ADF; the swing keep-alive (`C,KEEPALIVE:1`) goes to the Stepper, Dual Stepper, Servo and ADF. (Updated in build 2: the retired Upper board (.103) is gone from every list.)

## MAX7219 and landing gear brightness (7 November 2026)

Two more **Brightness (0-15)** sliders: in the **Panel LEDs (Radio .101, MAX7219)** group (starts at 15, the board's default since Radio build 9) it sends `C,LEDB:<level>` to the Radio, which sets the MAX7219 intensity of the Auto Pilot, Audio and Huey LEDs on its own (0 turns them off); in the **ADF panel landing gear lamps (ADF .107)** group (starts at 15, full) it sends `C,GEARB:<level>` to the ADF controller, which dims the three landing gear lamps with PWM (0 = never lit). Each sends on every slider move and the status line says what was sent. Light some LEDs (All ON, or the board test) or the landing gear lamps to see the effect. They need the Radio on build 7 and the ADF on build 7 or later; an older board ignores the commands. Built clean (Debug, 0 warnings, 0 errors) and the window checked on screen; the packets have not been checked on the boards yet.

Checked 7 November 2026 with the IP boxes set to 127.0.0.1 and a scratch UDP listener on 13136: **Send to all boards** delivered `C,LEDB:8`, then `C,B:8` to the Radio, then `C,B:8` to each of the other five addresses.

## OLED brightness (7 November 2026)

The **OLED brightness (0-15)** slider in the top button row sends `C,OLEDB:<level>` to the Dual Stepper (.106), which sets the contrast of its four SSD1306 OLEDs (barometer, altitude, clock and temperature; 0 = dimmest, 15 = full) separately from the backlight, the MAX7219 LEDs and the landing gear lamps. Use **OLEDs ON** (or live data) to see it. It needs the Dual Stepper on build 6 or later; an older build ignores the command. The window now has four brightness controls: backlight (top, `C,B`), OLEDs (`C,OLEDB`), MAX7219 panel LEDs (`C,LEDB`) and landing gear lamps (`C,GEARB`).

## DME display (8 November 2026)

The **DME display (Radio .101)** group (right column, under the Auto Pilot display) has **Distance (nm)** and **Speed (knots)** boxes (start at 12.3 and 120) and two buttons: **Send DME** sends `D,NAVCOM1:1,DMEDIST:<nm>,DMESPD:<knots>` to the Radio, which shows them on the DME OLED (for example `DME 12.3 NM` and `120 KT 6 MIN`), and **No DME** sends -1 for both (`DME --- NM`). It needs the Radio on build 12 or later. Built clean (Debug and Release); the packets have not been checked on the board yet.

## Station ident, About window and build number (8 November 2026, build 1)

The **DME display** group has a **Station ident** box (up to 4 letters or digits, start `BNE`); **Send DME** sends it as `DMEID` with the distance and speed, and **No DME** sends `DMEID:-`. It needs the Radio on build 14 for the identifier to show. The program now has the same version, build number and build date as the bridges (`<BuildNumber>` in `BenchTester.csproj`, raised by one every time the program is changed; the build date and time are stamped at every build) and an **About...** button after COM ports... that shows them.

## Upper (.103) removed (15 November 2026, build 2)

The retired Upper board (172.16.1.103, merged into the ADF controller on 31 October 2026, and its sketch removed from the project) is gone from the BenchTester: the `Upper` board id, the **Upper (.103)** address box and its entries in the brightness, backlight power, keep-alive and reset lists. The **Reset boards...** dialog now offers the ADF and Upper board (.107) instead (the ADF controller handles `C,RESET:1`), so it lists Radio, Servo, Stepper, Dual Stepper, ADF and HID. Builds clean in Release.

## Live overhead switch view (15 November 2026, build 3)

A new group, **Overhead switches, live (ADF and Upper .107, UDP 27004)**, sits in the middle column under the landing gear lamps (scroll down). It shows the 9 x 8 Upper switch matrix as 72 cells numbered by index (row x 11 + column, the joystick button index the board sends the USB HID board), with the mapped switches named (the master document's mapping table, plus Warn mute and TOT test at 88 and 89 and SAS CB at 38): green = closed to ground, grey = open, white = not heard of yet. A line below shows the last change (`Last change: 38 SAS CB closed at 12:34:56`) and the link. It needs the ADF firmware **build 15 or later**, which sends `UPPER_SW:<index>:<0|1>` for every change and `UPPER_SNAP:` plus 72 `0`/`1` characters every 5 seconds to this PC on UDP 27004 (`SwitchViewGroup.cs`). It reports "No packet for N s" after 12 seconds without one, and an error if port 27004 is already in use (another BenchTester). Tested with the real board: link OK and the matrix states shown. Hover a cell for its index, joystick button and name.

## Bench icon (15 November 2026, build 4)

The program, its main window, the About window and the COM ports window now use a bench icon (`bench.ico`: a wooden workbench with a small circuit board and a lit LED on it, 16 to 256 pixels), set as `<ApplicationIcon>` in the project file and read back with `Icon.ExtractAssociatedIcon` like the bridges do.

## Turn and slip sliders (25 December 2026, build 5)

The **Turn and slip indicator (Servo .102)** group sits in the middle column under the warning lamps, for calibrating the Servo board's turn needle (D28) and slip ball (D29). The sliders send as they move:

| Slider | Packet | Use |
|---|---|---|
| Turn raw position (0-180) | `D,TURNRAW:<n>` | Raw servo position, bypassing the sketch's tables: find where the needle sits on each standard-rate mark and at centre |
| Turn rate, deg/s (-6 to +6, steps of 0.1) | `D,TURN:<x.x>` | Through `TURN_DEG_TABLE`, to check the table (3 = standard rate) |
| Slip raw position (0-180) | `D,SLIPRAW:<n>` | Raw servo position: find where the ball is centred and at each end |
| Slip, % of full (-100 to +100) | `D,SLIP:<n>` | Through `SLIP_PCT_TABLE`, to check it |

**Centre both (raw 90)** sends `TURNRAW:90` and `SLIPRAW:90` and puts the sliders back. The Turn needle and Slip ball rows in the gauge list (`SWINGTURN`, `SWINGSLIP`, 3 s each) are part of **Swing ALL**, which now has 20 rows. Built with `dotnet build -c Release` (0 errors; the two warnings in `SwitchViewGroup.cs` were already there); the window layout was checked on screen, but no slider was moved against the real Servo board.

## Start-up done button (25 December 2026, build 6)

After a reset the Radio, Servo, Dual Stepper and ADF and Upper controllers hold their backlight at 100 percent and ignore brightness and power commands until the Stepper controller sends `STARTUPDONE` to UDP port 13138 (or 3 minutes pass). With no Stepper controller connected on the bench, the backlight sliders and **Backlight power ON / OFF** appear not to work during that time. The **Start-up done (end the 100% hold)** button, next to **Backlight power OFF**, sends `STARTUPDONE` to port 13138 of those four boards (the Stepper itself is not sent it: it is the sender). The hold ends, the backlight goes off, and it comes back at the commanded level (70 percent by default) when **Backlight power ON** or a brightness is sent. Each board is sent separately, so a board that is not connected does not stop the others. Compiled with 0 errors into a separate folder (the running program had the exe locked); not yet tried on the boards from the button.
