# Servo controller (172.16.1.102)

`JET_RANGER_SERVO_CONTROLLER` runs on an Arduino Mega 2560 with a W5500 Ethernet module, on the Jet Ranger Front Panel Servo PCB. It drives four servos (the attitude indicator's pitch and bank, and the turn and slip indicator's turn needle and slip ball), switches the 15 caution and warning lamps and the TOT warning LED, and reads three front-panel switches. The other gauges that were once servo-driven (airspeed, vertical speed, torque, temperatures, pressures, fuel and RPM) now run on the two stepper boards.

![Servo controller blocks](diagrams/servo_blocks.svg)

## Physical connections

The Servo controller drives the attitude indicator and turn and slip indicator servos, the annunciator lamps, the TOT LED and the panel backlights, and reads three front panel switches. Four of the board's servo headers are used: J42 PITCH (D26), J43 ROLL (D27), J44 TURN (D28) and J45 SLIP (D29). J44 and J45 were ELEC LOAD and FUEL LOAD until PCB revision 1.5.

![Servo controller connections](diagrams/servo_connectivity.svg)

## Program flow

1. **Setup:** set the status LED pins; light all 15 lamps and the TOT LED as a lamp test; reset the W5500, start Ethernet and open the sockets (red LED flashes for 3 seconds); sweep pitch and then bank from minimum to maximum and back (about 2 seconds each) and park both at their calibrated zero; centre the turn needle and slip ball (they are not swept); switch all lamps off; send the starting state of the three switches to the HID board; log "Setup Complete" and arm the 30 second watchdog.
2. **Main loop:**
   - toggle the status LEDs every 200 ms and send the `SERVO` heartbeat every 10 seconds;
   - every 5 ms check UDP 13136 and store each value as a new **target** (servo targets, lamp states);
   - every 5 ms nudge each servo one step towards its target, so the attitude indicator moves smoothly; a servo that has not moved for 1 second is detached to stop buzz and re-attached on the next movement;
   - service the three debounced switch inputs.
3. **Watchdog:** after 30 seconds with no packet all four servos are eased back to their calibrated zero (the turn needle and slip ball to centre) and all lamps go out. The remembered lamp states are reset as well, so a stale `1` cannot keep a lamp dark when the simulator next sends `1`.

## Servos and calibration

| Instrument | Mega pin | Token | Range |
|---|---|---|---|
| Attitude pitch | 26 | `PITCH` | -30 to +30 degrees |
| Attitude bank (roll) | 27 | `BANK` | -90 to +90 degrees |
| Turn needle | 28 (J44 TURN) | `TURN` | degrees per second, right turn positive (3 = standard rate) |
| Slip ball | 29 (J45 SLIP) | `SLIP` | percent of full deflection, -100 (left) to +100 (right) |

`PITCH` and `BANK` take attitude in degrees with one decimal place allowed (for example `D,PITCH:4.5,BANK:-12`); `TURN` takes the turn needle in degrees per second and `SLIP` the slip ball in percent of its full movement (for example `D,TURN:3.0,SLIP:-20`). The board converts each to a servo position (0 to 180) with a table, interpolating in a straight line between points and holding the end value beyond them.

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

`PITCHRAW`, `BANKRAW`, `TURNRAW` and `SLIPRAW` take a raw servo position and skip the tables. The sweeps use `aServMinPosition[]` and `aServMaxPosition[]` (bank 5 to 179, pitch 166 to 70, turn 51 to 127, slip 167 to 16) and park at `aServZeroPosition[]` (bank 93, pitch 113, turn 88, slip 90). The turn and slip numbers were measured on the bench on 25 December 2026 with `TURNRAW` and `SLIPRAW` (build 11); the slip and pitch positions fall as the needle or ball moves up or right. The PCB still has 18 servo headers from the earlier design; four are used, on pins 26 to 29. The turn and slip servos were added in firmware build 7 (29 November 2026).

**Calibrating a servo:**

1. Send raw positions (`D,PITCHRAW:113`, `D,TURNRAW:120`) until the instrument shows a known attitude, the turn needle sits on a standard-rate mark or the slip ball is centred or against one end.
2. Note the position for at least both ends and level.
3. Enter them in the table and set `aServZeroPosition[]` to the level or centre position. If a needle moves the wrong way, swap its two end positions.
4. Upload, then check with real values (`D,PITCH:0`, `D,BANK:30`, `D,TURN:3`, `D,SLIP:100`).

Do not drive a servo hard against its mechanical stop: a stalled servo draws high current and gets hot. Never power servos from the Mega's 5 V pin; use a separate 5 to 6 V supply with a common ground.

## Warning lamps

![The 15 lamps and their Mega pins](diagrams/lamp_map.svg)

| Token | Lamp | Pin |
|---|---|---|
| `EOUT` | Engine out | A1 |
| `RLOW` | Rotor RPM low | A2 |
| `TOPW` | Transmission oil pressure | A3 |
| `TOTW` | Transmission oil temperature | A4 |
| `BHOT` | Battery hot | A5 |
| `BTMP` | Battery temperature | A6 |
| `EC` | Engine chip | A7 |
| `TRC` | Tail rotor chip | A8 |
| `TC` | Transmission chip | A9 |
| `BD` | Baggage door | A10 |
| `FFLTR` | Aft fuel filter | A12 |
| `FPMP` | Fuel pump | A11 |
| `GENF` | Generator fail | A13 |
| `LOWF` | Low fuel | A14 |
| `SCF` | SC fail (standby compass) | A15 |

## TOT warning LED

PCB revision 1.6 replaced the unused FUEL LEVEL servo header J28 with a warning LED for the turbine outlet temperature (TOT) gauge. Mega pin D46 drives it through R21 (220 ohm) to J28 `TOT_LED` (a 2-pin Molex KK-254): pin 1 is positive, pin 2 is ground. With a bare red or amber LED the current is about 13 mA.

| Token | Lamp | Pin |
|---|---|---|
| `TOT` | TOT warning LED | D46 |

It behaves like the warning lamps at start-up and on the no-data timeout (firmware build 12): lit for the lamp test and the start-up hold, then as the bridge last sent it. Only the bridge's `TOT` value changes it; the TOT CLEAR switch does not. The FSUIPC bridge sends it from the DodoSim annunciator bit 20. The MSFS bridge can light it only for the CowaSim Jet Ranger. The DCS and X-Plane bridges do not send it, so it stays off with them. The LED is switched on and off only: the Servo library uses the timer that would dim pin D46.

A lamp pin is HIGH when lit (through a driver for lamps above 20 mA). The power-up lamp test lights every lamp, so it cannot show a mis-wired pin: send one lamp at a time (for example `D,RLOW:1`) to check each one.

## Debounced switch inputs

Three front-panel switches are wired between a Mega pin and GND on the Front Panel Servo PCB and read with the internal pull-up (closed = pin LOW). A new reading must stay unchanged for 30 ms (`InputDebounceMs`) before it counts.

| Pin | Switch | PCB net | HID index | Joystick 1 button in Windows |
|---|---|---|---|---|
| D43 | TOT CLEAR (SW1) | `/SW_TOT_CLEAR` | 8 | 9 |
| D47 | WARNING MUTE (SW3) | `/SW_WARNING_MUTE` | 7 | 8 |
| D48 | FUEL VALVE (SW2) | `/SW_FUEL_VALVE` | 9 | 10 |

Every accepted change is logged to the debug stream (for example `Jet Ranger Servo: WARNING MUTE CLOSED -> HID button 7`) and sent to the USB HID board at `172.16.1.11:4210` as `index,state` with 1 = closed. The HID board counts buttons from 0 and Windows from 1. The starting state of each switch is sent at the end of `setup()`; there is no periodic resend, so a HID board that boots later stays out of step until the switch next changes. Nothing is sent to the PC itself.

## On-demand commands

- `C,SWINGPITCH:1`, `C,SWINGBANK:1`, `C,SWINGTURN:1` and `C,SWINGSLIP:1` run one sweep (the value is ignored); the board pauses for about 2 seconds.
- `C,RESET:1` reboots the board through the AVR watchdog (bench-tested: "Ethernet Started" 6.9 seconds later, "Setup Complete" about 12.8 seconds after the command).

## Backlight

Pin 5 (the PCB's `BACKLIGHT_PWM`) drives the panel backlights through the board's IRF540N MOSFET. The level follows `BPWR`, the last `C,B:0-15` brightness command and the 30 second no-data watchdog (see the network chapter): with no command the default PWM 65 is used, and once one has been received the last commanded level returns whenever power returns. After 30 seconds with no packet, including after power-up with no PC feed, the backlight goes off with the lamps and returns with the next packet. `setup()` sets pin 5 as an output and applies the default level; each change is logged (`Brightness 15 -> PWM 255`, `Backlight power off`, `Backlight restored - UDP data resumed`). Compiled at 24,468 bytes of flash (9%) and 30% RAM; flashed to the Servo board on COM16.

**Start-up hold.** From reset the backlight (at 100 percent) and all 15 warning lamps and the TOT LED stay **on** (`lampWrite()` writes HIGH to every lamp pin) until the 13 Stepper controller announces on UDP port 13138 that start-up is complete, or 180 seconds after reset (see the network chapter). Then the commanded level becomes 70 percent, the backlight goes off until `BPWR:1`, and `refreshAfterStartupHold()` puts every lamp back to the state the bridge last sent for it.

## Pin usage

| Pin | Function |
|---|---|
| 14 | Green status LED |
| 15 | Red status LED |
| 26, 27 | Pitch and bank servos (J42 PITCH, J43 ROLL) |
| 28, 29 | Turn needle and slip ball servos (J44 TURN, J45 SLIP) |
| 5 | Backlight PWM (`BACK_LIGHTS`, to the MOSFET gate through 330 ohm) |
| 43, 47, 48 | TOT clear, warning mute and fuel valve switches |
| 53 | W5500 reset |
| 46 | TOT warning LED (J28 `TOT_LED`, through R21) |
| A1 to A15 | Warning lamps |
| 50 to 52 | SPI to the Ethernet module |

## Known issues

- The TOT LED (PCB 1.6 and firmware build 12) has not been tried on the hardware yet. Build 12 compiles and is not yet flashed. The board's silkscreen still reads V 1.5, although the schematic is revision 1.6.
- `powerAvailable` is set from `NAVCOM1` but nothing uses it, so the attitude indicator and lamps stay live when the simulator's power is off (the bridge itself sends all lamps off and `BPWR:0` below 20 V).
- Several lamps log "Transmission Temperature changed" to the debug stream whichever lamp changed.
- The turn and slip calibration (`TURN_DEG_TABLE`, `SLIP_PCT_TABLE`) was measured on the bench on 25 December 2026 and is in build 11, which is flashed. Build 7, the first build of the turn and slip code, did not compile; build 8 was the first that did.
- The PCB labels 10 of the 15 lamp outputs on different Mega pins from the sketch (A1/A2, A5/A6, A7 to A10, A11/A12). Test each lamp on its own and correct whichever side is wrong.
