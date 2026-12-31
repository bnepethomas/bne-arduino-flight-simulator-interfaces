# Health Monitor (JetRangerHealthMonitor)

A small Windows Forms dashboard (namespace `MegaHealthMonitor`, heartbeat icon `health.ico` since 15 November 2026) that watches for the 10 second heartbeat strings sent by the networked Arduino boards and shows one traffic light per board: Comm/Nav, Servo, Joystick, Stepper, Dual Stepper and ADF (the Upper Input light was removed on 15 November 2026). A **Show Voltages** button adds a table of the last voltage reading from each board.

![Heartbeats in, one light per board out](diagrams/health_monitor.svg)

## Program flow

1. `Form1_Load` starts a background task that binds a `UdpClient` to port **13137** and loops on `ReceiveAsync()`.
2. Each packet is matched by **prefix** (not by sender address): `COMM_NAV`, `SERVO`, `JOYSTICK`, `STEPPER`, `DUAL_STEPPER` or `ADF_PANEL`. A match updates that board's last-received time and turns its label green; each match can also be logged (sender and timestamp) to a list box.
3. A timer calls `CheckHealth()` about once a second: 30 seconds or more since the last packet turns the indicator **red** (connection lost), 15 seconds or more **orange** (connection warning), otherwise it stays green.
4. *Toggle logs* shows or hides the log list box and resizes the form.
5. **Voltages and firmware.** Every board appends its 5 V rail and its firmware version to its heartbeat after its name (`SERVO V5:5.02 FW:1.0.2`) and the ADF and Upper controller also its 12 V rail (`ADF_PANEL V5:5.03 V12:12.41 FW:1.0.3`). `RecordVoltages()` keeps the last reading and its time for each board, and the *Show Voltages* button shows a table with one row per board: the last 5 V reading, the 12 V reading (only the ADF measures it; the other rows say "not measured") the time of the last reading with "N s ago", and the **Firmware** column (`1.0 build 2`, from `FW:`; *not reported* for a board whose firmware does not send it, grey when the reading is stale). The window is 105 pixels wider with the fifth column. A reading outside its limits (5 V: 4.75 to 5.25, 12 V: 10.8 to 15.0) is orange, and a reading older than 35 seconds, or none yet, is grey. A board that has not been reflashed since the voltage was added shows "no reading". `ApplyLayout()` sizes the window for whichever of the log list and the voltage table are showing.

The monitor is a passive listener: it never sends anything and does not care which bridge is running. The Dual Stepper's prefix is deliberately distinct from `STEPPER` (the monitor uses `StartsWith`, so overlapping prefixes would light the wrong indicator). The monitor finds the voltages with a pattern (`V5:` and `V12:` followed by a number), so a heartbeat without them still lights the board's indicator.

# Radio and Upper controller emulators

Two small Windows Forms panels stand in for the physical boards when they are not connected. Each shows only the controls that actually do something in the firmware.

![The emulators and where they send](diagrams/emulators.svg)

## JetRangerRadioControllerEmulator

Shows the two character-OLED displays (COM and NAV), a clickable knob for each of the eight encoders (click the right half to turn one detent clockwise, the left half for counter-clockwise), the COM1 and COM2 *XFER* swap keys and the *MASTER ON* and *MASTER OFF* keys. It sends the same payloads the board would send to the bridge on UDP 27001 (default host `172.16.1.10`):

- each knob sends the new standby frequency as a bare ASCII number such as `121.010`;
- the XFER keys swap the local active and standby values and send `COM1_RADIO_SWAP`, or `COM2_RADIO_SWAP` followed by `AVIONICS_MASTER_SET`;
- the MASTER keys send `MASTER_BATTERY_ON` with `ALTERNATOR_ON`, or the two `_OFF` commands.

Limits: the emulator still sends a bare frequency for every radio, so only COM1 tunes correctly from it (the real board sends `COM2_STANDBY:`, `NAV1_STANDBY:` and `NAV2_STANDBY:`). It has no NAV swap keys and sends no debug (27000) or heartbeat (13137) traffic. Its knob model is 5 kHz per minor detent, not the 25 kHz and 50 kHz channel spacing the real board now uses.

## JetRangerUpperControllerEmulator

Shows one toggle button per switch the Upper panel acts on (22 switches in groups: Cabin Heat, Air, Circuit Breakers, Instruments, Electrical, Lights; green means on) and sends `index,state` packets to the USB HID board (default `172.16.1.11:4210`) exactly as the real board would (the Upper matrix now runs on the combined ADF and Upper board, with the same indexes). Indexes 7 to 10, 18 to 21, 29 to 38 and 40 to 95 are wired in the matrix (or, for 7 to 9, on the Servo board) but drive nothing and are not shown; the combined board's matrix has no positions above 95.

# StepperVSITester

A Windows Forms bench tool that sends real-unit values or raw step counts straight to the boards' UDP handlers without a simulator. It started as a vertical speed tester (hence the name) and now covers the whole Stepper and Dual Stepper boards plus the servo pitch and bank.

## What it sends

| Target | Controls |
|---|---|
| Stepper .105 | `VSI`, `AGL`, `ITT`, `IAS`, `TQ`, `N1`, `FUEL` (real values, with sliders for VSI, AGL, ITT, IAS); `OILT`, `OILP`, `XMSNT`, `XMSNP` (also broadcast to .106) |
| Dual Stepper .106 | `ALT`, `RPME`, `RPMR` (broadcast to both stepper boards), `FUELLOAD`, `ELECTRICALLOAD`, `ZULU` (hour and minute boxes), `TEMP` (text) |
| Servo .102 | `PITCH`, `BANK` (degrees, one decimal), `PITCHRAW`, `BANKRAW`, and in the **Turn and slip indicator** group four sliders: `TURNRAW` and `SLIPRAW` (raw servo position, 0 to 180), `TURN` (-6 to +6 degrees per second) and `SLIP` (-100 to +100 percent), with **Centre both** |
| Raw step panel | A drop-down of raw codes (`IASRAW`, `VSIRAW`, `ALTRAW`, `OILTRAW`, `OILPRAW`, `XMSNTRAW`, `XMSNPRAW`, `ITTRAW`, `RPMERAW`, `RPMRRAW`, `N1RAW`, `FUELRAW`, `TQRAW`, `FUELLOADRAW`, `ELECTRICALLOADRAW`) sent to both stepper boards, with -1 step and +1 step buttons |

Each row has a slider or text box, *Send* (or Enter) and *Zero*. Values are sent as typed, with no conversion; `RPME` and `RPMR` carry one decimal. Raw codes that a board does not have are silent no-ops there (for example `FUELLOADRAW` on the Stepper board).

Notes: the raw panel still lists `FLAPS`, `AOA`, `GFORCE`, `SPDMAX` and `N1RAW`; the first four no longer exist on any board, and `N1RAW` does nothing on the Dual Stepper. `RPME` and `RPMR` are no longer handled by the Stepper board, so only the Dual Stepper acts on them. Run it **instead of** a bridge, since both would otherwise fight over what drives the gauges.

# BenchTester

A Windows Forms (.NET 10) bench tool (bench icon, `bench.ico`, since build 4) that triggers each gauge's start-up swing over UDP, one gauge at a time or all of them in a fixed order. It also lights the warning lamps and, in a **Panel LEDs** group, each of the 39 Auto Pilot, Audio and Huey Warning Panel LEDs on its own (a toggle per LED sending `D,NAVCOM1:1,LED_xxx:1/0` to the Radio controller; the Huey LEDs are in two columns, *Huey Warning Panel* and *(continued)*, and use `LED_H_xxx` tokens), all on or off, in a chase (one at a time, with the on gap), or with the Radio's own `C,LEDTEST` board test. The **Auto Pilot display** group sends the five values (HDG, VS, CRS, IAS, ALT) to the Radio for the Auto Pilot panel's OLED (`D,NAVCOM1:1,APHDG:090,APVS:0,APCRS:110,APIAS:80,APALT:3200`), with a *Start-up values* button, and the **ADF panel landing gear lamps** group (nose, left, right, All ON and All OFF) lights the lamps on the ADF controller (`D,LDGN:1,LDGL:0,LDGR:0`); an `ADF (.107)` box holds the ADF controller's address. Build with `dotnet build -c Release` in its folder; the executable is `bin\Release\net10.0-windows\BenchTester.exe`. The program was called SwingTester until 7 November 2026; it was renamed because it does more than swing the gauges. It has four separate brightness controls: backlight (`C,B`), the Dual Stepper's SSD1306 OLEDs (`C,OLEDB`), the Radio's MAX7219 panel LEDs (`C,LEDB`) and the landing gear lamps (`C,GEARB`).

## How it works

It sends a control packet `C,<COMMAND>:1` to `<board IP>:13136`. The boards do not report completion, so after each command the app waits a per-row number of seconds (editable in the window, not saved between runs) before sending the next. A swing blocks the board's loop; too short a wait lets the next command queue in the board's UDP buffer and the order across different boards drifts.

![Swing ALL sequence](diagrams/swing_sequence.svg)

The default waits are the swing times measured on the real boards plus about one second of margin: Dual Stepper 5.0 to 5.2 s (oil and transmission gauges, altimeter) and 6.4 to 6.5 s (load and RPM gauges); Stepper 9.5 to 10.7 s; Servo about 2.1 s. A full pass takes about 220 seconds.

## Window

- The three board IPs at the top (defaults `172.16.1.105`, `.106`, `.102`).
- **Swing ALL (in order)**, **Stop** (cancels the remaining waits; a swing already started still finishes), **OLEDs ON** and **OLEDs OFF**, and the check box *Light OLEDs during Swing ALL* (on by default).
- One row per gauge (20 rows on the left, including the turn needle and slip ball) with its board, a seconds box and a **Swing** button; the running row is highlighted gold. The 15 warning-lamp buttons are on the right.
- **OLEDs ON** sends `C,OLEDTEST:1` to the Dual Stepper and **OLEDs OFF** sends `C,OLEDTEST:0`. The **Temp OLED** box (default `21C`) with **Send TEMP** sends `D,TEMP:<text>`.
- **Reset boards...** opens a dialog with a tick box per board (Radio .101, Servo .102, Stepper .105, Dual Stepper .106, ADF and Upper .107, USB HID .11; all ticked by default; the retired Upper .103 entry was removed in build 2) and sends `C,RESET:1` to each ticked board (the HID board on port 4210). The Dual Stepper takes about a minute to restart and the HID board briefly drops its USB devices. The button is disabled while a run is active.
- **DME display group** (right column, under the Auto Pilot display): **Distance (nm)**, **Speed (knots)** and **Station ident** boxes (start at 12.3, 120 and BNE) and **Send DME** / **No DME**, which send `DMEDIST`, `DMESPD` and `DMEID` to the Radio so the DME display can be tried without a simulator.
- **Overhead switches, live** group (middle column, under the ADF panel landing gear lamps): a 9 by 8 grid of the Upper switch matrix's 72 positions, each cell numbered with its index (row x 11 + column) and named where the master table names it. Green = closed to ground, grey = open, white = not reported yet. A line shows the last change and the link state. `SwitchViewGroup.cs` listens on UDP port 27004 (all addresses) for the ADF and Upper board's `UPPER_SW:<index>:<0|1>` change reports and its 5 second `UPPER_SNAP:` snapshot of all 72 switches (firmware build 15 or later). It shows *No packet for N s* after 12 seconds of silence and an error if the port is already in use (a second BenchTester). It shows the real switches; the Upper controller emulator is the tool that sends clicks.
- **Turn and slip indicator (Servo .102)** group (middle column, under the warning lamps): sliders that send as they move. **Turn raw** and **Slip raw** (0 to 180) send `D,TURNRAW:<n>` and `D,SLIPRAW:<n>`, a servo position that skips the sketch's tables, for finding where the needle sits on the standard-rate marks and where the ball is centred and at each end; **Turn rate** (-6 to +6 degrees per second, 0.1 steps) and **Slip** (-100 to +100 percent) send `D,TURN` and `D,SLIP` through the tables to check them; **Centre both (raw 90)** puts both servos at 90. Added in build 5 (25 December 2026).
- **Start-up done (end the 100% hold)** (next to **Backlight power OFF**): after a reset the Radio, Servo, Dual Stepper and ADF and Upper controllers hold their backlight at 100 percent and ignore brightness and power commands until the Stepper controller sends `STARTUPDONE` on UDP port 13138 (or 3 minutes pass). With no Stepper controller on the bench this button sends it to those four boards. Added in build 6 (25 December 2026).
- **About...** (after COM ports...): the program's version, build number and build date and time. The BenchTester has its own build number (`<BuildNumber>` in its project file, raised with every change) like the bridges.

## COM ports window

The **COM ports...** button (next to *Reset boards...*) opens a window that lists the PC's serial ports (`PortsForm`): the port number, Windows' description, the board type guessed from the USB vendor and product ids (Arduino Mega 2560, Leonardo, Uno, Due, CH340 clone, FTDI, CP210x), the **USB serial number** (genuine Arduino boards have one; a clone usually has none, and the window then says so instead of showing Windows' made-up id), whether **another program has the port open** (for example the Arduino IDE serial monitor, which blocks flashing), the device status and the USB device id. The list comes from WMI (`Win32_PnPEntity`) and the device tree (`CM_Get_Parent` finds the USB device behind a composite function) and refreshes by itself when a device is plugged in or removed. **Refresh** rereads it and **Copy list** puts it on the clipboard as tab-separated text.

**Restart selected USB device** runs `pnputil /restart-device` on the selected board's USB device after a confirmation. Windows asks for administrator rights. This stops and starts the device's driver (the same as disabling and enabling it in Device Manager) so the COM port reappears; it cannot cut the power to the port. A board that appears as several devices (the Leonardo) is restarted as a whole. If the administrator prompt is declined or `pnputil` fails the window says so. The window needs the port closed in other programs first.

## Brightness

The **Backlight brightness (0-15)** slider sends `C,B:<level>` to the Radio (.101), Servo (.102), Stepper (.105), Dual Stepper (.106) and ADF (.107, the combined ADF and Upper board, which follows its own pot instead while the pot is on), every board except the USB HID board, each time it is moved; **Send to all boards** resends the current level, and the status line lists the boards sent to. The Radio, Servo, Stepper, Dual Stepper and ADF and Upper controller set their backlight from it (the Radio also sets its panel LEDs' intensity). **Backlight power ON** and **OFF** send `D,BPWR:1` and `D,BPWR:0` to the Radio, Servo, Stepper, Dual Stepper, ADF and Upper controller, the packet the bridges send from the main bus voltage, to test the main bus rule from the bench: OFF switches the backlight off and ON returns it to the last brightness commanded. It changes the backlights only (for the Radio it first sends `C,LEDB` with the Panel LEDs slider's level, so the MAX7219 LEDs are not dimmed with it). Three more sliders have their own levels: **OLED brightness (0-15)** in the top button row sends `C,OLEDB` to the Dual Stepper (the four SSD1306 OLEDs); **Brightness (0-15)** in the **Panel LEDs** group sends `C,LEDB` to the Radio (the MAX7219 LEDs, starting at 15); and **Brightness (0-15)** in the **ADF panel landing gear lamps** group sends `C,GEARB` to the ADF and Upper board (the lamps, starting at 15). Each sends when it is moved.

## Warning lamps

The Servo board's lamps are driven by ordinary `D,<code>:1` and `D,<code>:0` packets to `172.16.1.102:13136`. There is a toggle per lamp (gold when on), **Lamps ON (in order)** (one lamp at a time, *on gap* default 1000 ms), **Lamps OFF (in order)** (*off gap* default 400 ms) and the check box *Light warning lamps during Swing ALL* (on by default). Turn-off order, also the button order: `SCF`, `GENF`, `FFLTR`, `BD`, `EC`, `BHOT`, `TOPW`, `EOUT`, `LOWF`, `FPMP`, `TRC`, `TC`, `BTMP`, `TOTW`, `RLOW`.

The TOT LED has no button in the BenchTester. Send `D,TOT:1` and `D,TOT:0` to the Servo board to test it.

Swing ALL with the check box on first lights the 15 lamps one at a time (about 15 seconds), then runs the swings, then turns the lamps off one at a time (always at the end, also after Stop or an error). The Servo board only drives a lamp when the incoming value differs from the state it last remembered, so keep the bridge off while testing.

## Keep-alive

Every sketch resets its gauges after 30 seconds with no packet. During a full run some boards get no command for 100 seconds or more, so while any run is active (Swing ALL, an individual swing or the lamp sequence) the app sends `C,KEEPALIVE:1` to all three boards every 10 seconds (and once at the start). The boards ignore the command name but count the packet as received data. The keep-alive stops when the run ends, so lamps or OLEDs left on manually still time out after 30 seconds.

# Debug listener (UDP reflector)

Every board sends debug text to `172.16.1.10:27000`. A small Python reflector on the primary PC prints each line and can forward a copy to a second listener, so an analysis script can read the same stream. Only one program can own the port, so use the reflector's forwarding rather than starting a second listener. Keep the reflector running while boards are being flashed and restarted: the start-up lines (Ethernet Started, I2C scan, Setup Complete) are the quickest check that a flash worked.

Other helpers in `Jet Ranger Python Code/`: `Export_From_SimConnect.py` (a SimConnect exporter), `Test_Receiver.py` (a generic UDP JSON receiver) and `send_wol.py` (wake-on-LAN).
