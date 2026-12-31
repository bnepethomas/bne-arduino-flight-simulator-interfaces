# COM ports and flashing

Each Arduino is programmed over its own USB cable from the primary PC. The cockpit itself runs over Ethernet, so USB is only needed to upload a sketch.

## COM port to Arduino mapping

![Which board is on which COM port](diagrams/com_ports.svg)

| Board | Address | Hardware | COM port | Sketch |
|---|---|---|---|---|
| Radio controller | 172.16.1.101 | Arduino Mega 2560 (replacement board) | **COM23** | `JET_RANGER_RADIO_CONTROLLER` |
| Servo controller | 172.16.1.102 | Mega 2560 clone | **COM26** | `JET_RANGER_SERVO_CONTROLLER` |
| Stepper controller | 172.16.1.105 | Mega 2560 | **COM18** | `JET_RANGER_STEPPER_CONTROLLER` |
| Dual stepper controller | 172.16.1.106 | Mega 2560 | **COM16** | `JET_RANGER_OLED_DUAL_STEPPER_CONTROLLER` |
| ADF and Upper controller (combined) | 172.16.1.107 | Mega 2560 | **COM20** | `JET_RANGER_ADF_CONTROLLER` (the old `JET_RANGER_UPPER_CONTROLLER` is retired) |
| USB HID board | 172.16.1.11 | Arduino Leonardo | **COM21** | `UDP_TO_HID` |
| IR remote (not on the network) | none | Arduino Uno | COM7 on the bench PC (not recorded for SIM-21) | `IR_PROJECTOR_REMOTE` |

These are the ports on the primary flight simulator computer (SIM-21), read on 28 November 2026. A COM number belongs to a USB socket and a board together, so it **can change**:

- The Servo controller is a clone Mega that reports no USB serial number, so Windows ties its COM number to the USB socket it is plugged into. Plug it into a different socket and it appears as a new port.
- Replacing a Mega (the Radio controller was replaced once) gives a new port number.
- The Lowrance GPS cable is separate: the GPS interface asks for its serial port the first time it runs and remembers it (on SIM-21 it is saved as **COM25**, a CH340 USB serial adapter). SIM-21 also has a Silicon Labs CP210x adapter on COM19, which is not one of the cockpit boards in this table.

Always check the port before an upload: open Device Manager, Ports (COM and LPT), or run `arduino-cli board list`. If you are not sure which board is which, unplug one USB cable and see which port disappears. Add the confirmed port to the table above (and to the sketch header comment) once you have uploaded to a board.

## USB state of the simulator computer

This is how the USB devices were connected on SIM-21 on 28 November 2026, read with **USB Device Tree Viewer** 4.6.3.0 (see Install the utilities). Compare against it when a board or a COM port goes missing.

![USB Device Tree Viewer on SIM-21: the cockpit devices are on the hub at Port9 of the first controller](screenshots/usb_tree.png)

The port column is the port chain: controller, port, then the port on a hub. All are on the first host controller. Empty ports are not listed.

| Port | Device | COM | VID:PID | Serial number | Cockpit use |
|---|---|---|---|---|---|
| 1-8 | Genesys Logic USB 2.0 hub | | 05E3:0608 | (none) | |
| 1-9 | USB 2.0 hub | | 2001:F103 | (none) | Cockpit USB hub |
| 1-9-1 | Arduino Mega 2560 | COM16 | 2341:0042 | 24238313635351910130 | Dual stepper controller |
| 1-9-2 | Arduino Mega 2560 | COM18 | 2341:0042 | 1344847493935150D6E6 | Stepper controller |
| 1-9-3 | Arduino Mega 2560 | COM20 | 2341:0042 | 14532303732351E0B251 | ADF and Upper controller |
| 1-9-4 | CH340 USB serial adapter | COM25 | 1A86:7523 | (none) | GPS serial adapter |
| 1-9-5 | Arduino Leonardo | COM21 | 2341:8036 | HIDPCHIDEH | USB HID board |
| 1-9-6 | Arduino Mega 2560 | COM26 | 2341:0042 | (none) | Servo controller |
| 1-9-7 | Arduino Mega 2560 | COM23 | 2341:0042 | 95437313534351915181 | Radio controller |
| 1-10 | Logitech USB receiver (keyboard and mouse) | | 046D:C534 | (none) | |
| 1-13 | ITE Gigabyte USB device | | 048D:5711 | (none) | |
| 1-14 | Intel wireless Bluetooth | | 8087:0032 | (none) | |
| 1-15 | Leo Bodnar BU0836 joystick interface | | 16C0:05B5 | A11367 | |
| 1-16 | Silicon Labs CP210x USB to UART bridge | COM19 | 10C4:EA60 | 0001 | |
| 1-18 | Creative USB Sound Blaster HD | | 041E:30D7 | 0000026x | Sound card |

## Flashing a board

![Flashing a board](diagrams/flash_workflow.svg)

1. Close the Arduino IDE **serial monitor**. It holds the port, and an upload then fails with *Access is denied*.
2. Check the COM port (above).
3. Compile the sketch.
4. Upload to that port.
5. Watch the debug listener (UDP 27000) and the Health Monitor: the board prints *Ethernet Started*, its firmware version and build (check they are the ones you just compiled) and *Setup Complete*, and its light goes green within about 10 seconds.

```
arduino-cli compile --fqbn arduino:avr:mega "Jet Ranger Arduino Sketches\JET_RANGER_STEPPER_CONTROLLER"
arduino-cli upload -p COM18 --fqbn arduino:avr:mega "Jet Ranger Arduino Sketches\JET_RANGER_STEPPER_CONTROLLER"
```

For the Leonardo (USB HID board) use `--fqbn arduino:avr:leonardo` and its port, COM21. Flash only the board you are working on. If a board ever reboot-loops after a reset packet, power-cycle it and flash it again.

## Checking the firmware version

Every controller reports its firmware version, build number and compile date and time on the debug stream (UDP 27000) as it starts, straight after *Ethernet Started*, for example:

```
Radio Controller firmware 1.0 build 15 compiled Nov  8 2026 09:50:00
```

Use it to check that a board has the code you think it has: after flashing, the line should show the new build number and the time you compiled. To ask a board without resetting it, send it `C,VERSION:1` on UDP 13136 (the USB HID board takes it on port 4210). If the debug listener was not running when the board started you will not see the start-up line; ask for it again. The version is also in every heartbeat, so the Health Monitor's **Show Voltages** table has a **Firmware** column with the version and build of every controller: after flashing, check that it shows the build you expect.

| Controller | Sketch | Version and build now (all but the USB HID board flashed 7 and 8 November 2026) |
|---|---|---|
| Radio controller | `JET_RANGER_RADIO_CONTROLLER` | 1.0 build 15 |
| Servo controller | `JET_RANGER_SERVO_CONTROLLER` | 1.0 build 12 (adds the TOT LED; compiled, not yet flashed. The board has build 11, flashed 25 December 2026) |
| Stepper controller | `JET_RANGER_STEPPER_CONTROLLER` | 1.0 build 5 |
| Dual Stepper controller | `JET_RANGER_OLED_DUAL_STEPPER_CONTROLLER` | 1.0 build 7 |
| ADF and Upper controller | `JET_RANGER_ADF_CONTROLLER` | 1.0 build 16 |
| USB HID board | `UDP_TO_HID` | 1.0 build 2 |

Whoever changes a sketch raises its `FIRMWARE_BUILD` by one, so the build number tells you which version of the sketch a board has.

# PCBs and wiring

The Mega sits on a carrier PCB that breaks its pins out to servo headers, lamp outputs, gauge sockets and the Ethernet module. KiCad projects for every board are in `Jet Ranger/PCBs` in the repository, with Gerbers in each `MANUFACTURING` folder. The list below was brought up to date on 18 October 2026.

![Active PCBs, their revision and their sketches](diagrams/pcb_map.svg)

| PCB | Revision | Used by | Main parts |
|---|---|---|---|
| Jet Ranger Front Panel Servo | 1.5 | Servo board | Mega shield, ULN2803A lamp drivers, servo headers (pitch, roll, turn, slip), lamp outputs, three switch inputs, backlight MOSFET |
| Jet Ranger 13 Stepper | 1.6 | Stepper board | Mega shield, USR-ES1 Ethernet, 14 six-pin gauge sockets, 12 V lamp supply with polyfuses, backlight MOSFET |
| Jet Ranger OLED Dual Stepper | 1.5 | Dual stepper board | Mega shield, USR-ES1, six-pin gauge sockets, TCA9548A sockets for the OLEDs, backlight MOSFET |
| Jet Ranger X27 Small Stepper | not set | Each stepper gauge | One X27 or VID29 stepper, backlight LED, six-pin connector to the controller |
| Jet Ranger Radio Auto Pilot | 1.4 | Radio controller | Radio and autopilot controller with the backlight MOSFET |
| Jet Ranger COM and NAV | not set | Radio panel | 8 rotary encoders, push buttons, four frequency-swap switches |
| Jet Ranger Upper ADF Controller | 1.0 | ADF and Upper controller (replaces the Upper Controller 1.4 and ADF Controller 1.6 boards) | ADF knobs, ADF keypad, overhead switch matrix and Upper keypad, panel brightness pot, 12 V monitor (A8), gear lamps, anti-ice, hyd boost and caution dim switch inputs, I2C OLED, backlight MOSFET |
| Jet Ranger Audio Panel, Auto Pilot Panel, ADF Panel | 1.1 | Switch panels | Diode-matrix switch boards with LEDs and rotary encoders |

The X27 steppers run straight from the Mega's pins, so the stepper boards need no driver chips; the 12 V input feeds lamps and backlights. The schematic and board layout of every PCB are in the *PCB schematics and layouts* chapter at the end of this guide.

## Backlight MOSFET (revisions of 18 October 2026)

![The backlight driver](diagrams/backlight_circuit.svg)

Every controller board switches its panel backlights with one **IRF540N** MOSFET: Mega pin D5 (`BACKLIGHT_PWM`) goes through 330 ohm to the gate, a 10 k resistor holds the gate to ground, the drain is the shared backlight net and the source is ground. The earlier revisions used a generic MOSFET symbol with **source and drain swapped**, so the 1.4 Servo, 1.3 Radio Auto Pilot, 1.4 Upper, 1.3 ADF Controller and 1.5 Stepper and Dual Stepper boards were revised (the combined Upper ADF Controller started from the corrected ADF design) to use the IRF540N with the correct pin-out. If you have a board from an earlier revision, check the transistor before relying on the backlight.

### Backlight resistor values

The backlight circuit uses two groups of resistors.

| Where | Resistor | Value |
|---|---|---|
| Controller board, Mega pin D5 to the MOSFET gate | Gate resistor | 330 ohm |
| Controller board, MOSFET gate to ground | Gate pull-down | 10 kohm |
| Backlight LEDs wired in a chain on the 12 V backlight supply, 3 LEDs in the chain | Series resistor | 150 ohm |
| Backlight LEDs wired in a chain on the 12 V backlight supply, 2 LEDs in the chain | Series resistor | 330 ohm |
| Backlight LEDs wired in a chain on the 12 V backlight supply, 1 LED in the chain | Series resistor | 560 ohm |

The more LEDs there are in a chain, the lower the series resistor, because the LEDs use up more of the supply voltage. The Jet Ranger X27 Small Stepper board has two backlight LEDs in one chain; its schematic currently shows a **470 ohm** resistor, which is not the 330 ohm in this table, so check the value fitted.

**Version 1.4 of the OLED Dual Stepper PCB (12 October 2026)** separated Mega pins 2 and 32. Earlier versions joined them in copper because of a copy-and-paste net name, so the fuel quantity and fuel load gauges shared coil A. On a board older than 1.4 fit only one of those two gauges or cut the trace between the pins.

**Lamp pins on the Servo PCB.** Ten of the 15 lamp outputs are on different Mega pins from the sketch (see Known issues); test each lamp on its own.

**Radio Auto Pilot knobs.** The PCB also carries the autopilot knobs, volume pots, display drivers and a fifth matrix column that the radio sketch does not read yet, and four of its encoders have A and B swapped relative to the sketch.

## Connections on the servo carrier board

| Connector | Count | Pins | Wiring |
|---|---|---|---|
| Servo headers | 16 on the PCB, 2 used | 26 (pitch), 27 (bank) | Signal, +V, GND; +V from the servo rail |
| Lamp outputs | 15 | A1 to A15 | Pin HIGH = lamp on; through a driver for lamps above 20 mA |
| Spare outputs | 3 | not assigned | Reserved for future lights |
| Ethernet module | 1 | SPI 50 to 52, chip select, reset 53 | Reset is pulsed by the firmware at start-up |
| Status LEDs | 2 | 14 green, 15 red | With series resistors to GND |
| Servo power input | 1 | | 5 to 6 V; ground joined to Mega GND |
| Front-panel switch inputs | 3 | D43, D47, D48 | Each to GND through a switch (SW1 TOT clear, SW3 warning mute, SW2 fuel valve); internal pull-up, debounced in firmware |

The rule that matters most: **never power servos from the Mega's 5 V pin.** Servos draw current spikes when they move, which can reset the Mega and drop the Ethernet link.

## Wiring checklist

- Servo rail fed from its own 5 to 6 V supply, not the Mega.
- Supply ground joined to Mega GND (signals need a shared reference).
- Each servo plugged in signal-side matching the header silkscreen.
- Lamps checked during the power-up lamp test.
- Ethernet cable to the same switch as the primary PC.
- Board serial number noted in the sketch header.

# Calibration

The servo board turns attitude degrees, turn rate and slip into a servo position (0 to 180) with small tables in the sketch. The stepper boards do the same for steps. Between table points the boards interpolate in a straight line; beyond the ends they hold the end value.

| Instrument | Attitude | Servo position |
|---|---|---|
| Pitch (`PITCH_DEG_TABLE`) | -30 degrees | 179 |
| Pitch | 0 (level) | 113 |
| Pitch | +30 degrees | 70 |
| Bank (`BANK_DEG_TABLE`) | -90 degrees | 5 |
| Bank | 0 (level) | 93 |
| Bank | +90 degrees | 179 |
| Turn (`TURN_DEG_TABLE`, measured 25 December 2026) | -6 degrees per second (full scale left) | 51 |
| Turn | -3 (standard rate left, the L mark) | 69 |
| Turn | 0 (no turn) | 88 |
| Turn | +3 (standard rate right, the R mark) | 107 |
| Turn | +6 degrees per second (full scale right) | 127 |
| Slip (`SLIP_PCT_TABLE`, measured 25 December 2026) | -100 percent (full left) | 167 |
| Slip | 0 (centred) | 90 |
| Slip | +100 percent (full right) | 16 |

The self-test sweep uses `aServMinPosition[]` and `aServMaxPosition[]` (bank 5 to 179, pitch 166 to 70, turn 51 to 127, slip 167 to 16) and parks at `aServZeroPosition[]` (bank 93, pitch 113, turn 88, slip 90). The turn and slip positions were measured on the bench on 25 December 2026 (see the table above); use the BenchTester's turn and slip raw sliders to measure them again.

![The calibration loop](diagrams/calibration_flow.svg)

## Calibrating a servo

1. Send raw positions with `BANKRAW`, `PITCHRAW`, `TURNRAW` or `SLIPRAW` (for example `D,PITCHRAW:113`) until the instrument shows a known attitude, the turn needle sits on a standard-rate mark, or the slip ball is centred or against one end.
2. Note the position for each attitude you check: at least both ends and level.
3. Enter them in `PITCH_DEG_TABLE`, `BANK_DEG_TABLE`, `TURN_DEG_TABLE` (3 degrees per second at the standard-rate marks) or `SLIP_PCT_TABLE` (plus and minus 100 percent at the ends), and set `aServZeroPosition[]` to the level or centre position so the self-test and the no-data reset park there. If a needle moves the wrong way, swap its two end positions.
4. Upload, then check with real values, for example `D,PITCH:0`, `D,BANK:30`, `D,TURN:3` and `D,SLIP:100`. `C,SWINGTURN:1` and `C,SWINGSLIP:1` sweep the turn and slip servos end to end.

## Calibrating a stepper gauge

1. Send raw steps with the `RAW` token (for example `D,TQRAW:300`) and read the dial.
2. Repeat at zero, mid scale and full scale (more points where the scale is not linear).
3. Edit the gauge's table in the sketch (`TQ_PCT_TABLE`, `IAS_KT_TABLE` and so on) and its `...ZeroOffset` trim if the zero is off.
4. Upload and check with real values (`D,TQ:60`).

The StepperVSITester sends every token and raw token without a simulator. Do not drive a gauge hard against its mechanical stop: a stalled servo or stepper draws high current and gets hot.
