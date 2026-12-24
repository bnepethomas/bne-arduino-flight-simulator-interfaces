# IR_PROJECTOR_REMOTE — Program Summary

Replaces a projector's infrared remote: an Arduino sends the remote's codes through two IR LEDs when a push button is pressed,
the projector power switch is moved, or a command arrives on the serial port. Added 27 November 2026. It is driven over USB
serial, buttons and the switch; no network side is needed.

## Hardware

An Arduino Uno with the **IR Projector Remote** board (KiCad project in `Jet Ranger/PCBs/IR Projector Remote`), or the same
wiring by hand:

| Pin | Connection |
|---|---|
| D3 | 1 k to the base of a BC547; emitter to GND; collector to the cathodes of all the IR LEDs (up to three). Each LED anode has its own 100 ohm resistor to 5 V (about 34 mA each, about 100 mA through the transistor with three) |
| A5 | Projector power switch (SPST) to GND |
| D7 | Status LED (3 mm) through 330 ohm to GND |
| D4 | Activity LED (3 mm) through 330 ohm to GND: on for at least 100 ms whenever an IR code is sent |
| D8 | IR receiver output (revision 1.1 board: U1, a TSOP38238 type; used by `IR_CODE_LEARNER`, not by this sketch) |
| A0, A1, A2, A3, D5, D6 | Push buttons to GND: POWER, UP, DOWN, LEFT, OK, RIGHT |

All inputs use the internal pull-ups, so no resistors are needed on the buttons or the switch.

## The board

| Connector | Pins |
|---|---|
| J1, J4, J5, Molex KK 254, 2 way each (IR LEDs 1, 2 and 3; revision 1.1) | 1 = anode (marked A), 2 = cathode (marked K, to the collector) |
| J2, Molex KK 254, 2 way (power switch) | 1 = A5, 2 = GND |
| J3, 2.54 mm header, 10 way (test) | 1 GND, 2 POWER (A0), 3 UP (A1), 4 DOWN (A2), 5 LEFT (A3), 6 OK (D5), 7 RIGHT (D6), 8 switch (A5), 9 D3 (drive to the BC547 base resistor), 10 GND |

D1 is the status LED, D2 the activity LED, U1 the IR receiver (with R5 100 ohm and C1 100 nF on its supply). Revision 1.0 (ordered 28 November 2026) has one 3-way LED connector J1 (1 = LED 1 anode, 2 = both cathodes, 3 = LED 2 anode) and no receiver or activity LED; revision 1.1 (12 December 2026) is drawn and routed but not made. The push buttons connect to J3, between their pin and a GND pin.

## Status LED

| State | D1 |
|---|---|
| STARTUP being sent | Steady on |
| STARTUP finished | 3 flashes a second |
| SHUTDOWN (or OFF) finished | 1 flash a second |
| After a reset | Follows the switch: closed = 3 flashes a second, open = 1 flash a second |

A STARTUP or SHUTDOWN typed on the serial port changes the LED the same way. SHUTDOWN, OFF and CANCEL leave the previous pattern until the sequence finishes.

The board sits **on top of the Uno's headers**, component side up, on male headers soldered to it and pointing down; the Uno
hangs underneath. Seen from above, the USB socket is at the left, the digital pins run along the top and the power and analogue
pins along the bottom. The board's left edge stops 3 mm inboard of the back of the USB socket (taken as 16 mm deep), so it does
not hang over the socket, and its right edge lines up with the back of the Uno's board, with a notch (7.8 x 10.6 mm) around the
Uno's 6 way ICSP header. The four 3.2 mm (M3) mounting holes are outside the Uno's outline, above and below it near each end:
the assembly is mounted by this board, so the standoffs must be taller than the headers and the Uno together (allow 20 mm or
more). The board is 55.9 x 71.3 mm, two layers, with no copper pours: ground is routed as tracks like the other nets, so the layout is easy to change by hand.

The footprint `IR_Remote:Arduino_UNO_Shield` is the project's own: KiCad's `Module:Arduino_UNO_R3` has the two header rows the
other way up (it only fits with the Uno on the component side), so the pads were mirrored. The first version of this board used
the stock rows and was wrong.

Checked in KiCad 9.0.7: electrical rules check and design rules check (with schematic parity) report no violations and no
unconnected pads. Routed with Freerouting 2.1.0. Gerbers and drill files are in the board folder's `Manufacturing` folder, and the board has been made (the order file is `Ordered - IR Projector Remote-v1.0.zip`, saved 28 November 2026).

## Power switch

## Main screen

The main screen has its own remote, which is not the projector's. Its power button was captured on 6 December 2026: NEC, address `0xBF00`, command `0x0D`. The serial command `SCREEN` sends it. It is a toggle, so `STARTUP` and `SHUTDOWN` both send the same press.

`STARTUP` is now: screen power, 1 s, projector power, 35 s, LEFT, 1 s, OK. `SHUTDOWN` is: screen power, 1 s, projector power, 1 s, OK. The 1 s after the screen is `SCREEN_POWER_DELAY_MS`.

## Power switch

Switch **closed** (on) sends `STARTUP`; switch **opened** (off) sends `SHUTDOWN`. A command is sent only when the switch
changes (debounced, 30 ms); its position at power-up sends nothing. A change made while a sequence is running waits for it to
finish, then follows it; if the switch is put back before then, nothing is sent. `CANCEL` also drops a waiting change.

## Push buttons

Debounced without blocking (30 ms). The code is sent once when a button goes down; holding it does not repeat it. A button
already held at start-up sends nothing.

## Status

Compiled for `arduino:avr:uno` (6,478 bytes flash, 746 bytes RAM) with the status LED patterns and the activity LED on D4 (12 December 2026). The build with the activity LED (D4) was flashed to an Uno (COM7) on 25 December 2026. The revision 1.1 board has been built and its IR receiver (U1 on D8) works with `IR_CODE_LEARNER`; the remote sketch was flashed again on 25 December 2026 after learning codes. Not yet tried against the projector and screen, or on the new board.
