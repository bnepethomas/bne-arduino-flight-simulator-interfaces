# IR projector remote (IR_PROJECTOR_REMOTE)

A small Arduino Uno that stands in for the infrared remote controls of the **projector** and the **main screen**, so that the cockpit can switch them on and off with one switch instead of two handsets. It is separate from the Mega controller boards: it has no Ethernet, takes no UDP packets and is not on the 172.16.1.x network. It is on its own USB cable (COM7 on the bench PC, December 2026) and is also controlled by typed commands over that cable. The sketches are in `Jet Ranger Arduino Sketches/IR_PROJECTOR_REMOTE` and `IR_CODE_LEARNER`; the board is the KiCad project `Jet Ranger/PCBs/IR Projector Remote`.

> **Status (25 December 2026):** the sketch compiles (6,478 bytes of flash, 746 bytes of RAM) and that build (status LED, screen power and the D4 activity LED) is on the bench Uno (COM7). **Board revision 1.0** has been made (Gerbers in the project's `Manufacturing` folder, order file `Ordered - IR Projector Remote-v1.0.zip`, saved 28 November 2026): it has one 3-way connector for two IR LEDs and no receiver. **Revision 1.1** (this chapter's drawings, 12 December 2026) has three two-pin LED connectors, an on-board IR receiver and an activity LED. It has been built and its IR receiver works with `IR_CODE_LEARNER` (25 December 2026); the Gerbers in `Manufacturing` are still revision 1.0. The three LED connectors and the activity LED have not been recorded as tested, and nothing has been tried against the projector and the screen. The screen's delay (see below) is a first guess.

## What it does

| Input | Action |
|---|---|
| Power switch closed (or at power-up closed) | **STARTUP** sequence |
| Power switch opened | **SHUTDOWN** sequence |
| Buttons POWER, UP, DOWN, LEFT, OK, RIGHT | Send that projector code once per press (debounced) |
| Serial command | Same codes, the sequences, or any projector code by number |

The power-switch position at power-up sends nothing (the switch is only acted on when it changes), and a change during a sequence waits until the sequence has finished. The status LED shows the state:

| State | Status LED (D1) |
|---|---|
| STARTUP being sent | Steady on |
| STARTUP finished | 3 flashes a second |
| SHUTDOWN (or OFF) finished | 1 flash a second |
| After a reset | Follows the switch: closed = 3 flashes a second, open = 1 flash a second |

SHUTDOWN, OFF and CANCEL leave the previous pattern until the sequence has finished.

### Sequences

| Sequence | Steps |
|---|---|
| STARTUP | screen power, 1 s, projector POWER, 35 s warm-up, LEFT, 1 s, OK |
| SHUTDOWN | screen power, 1 s, projector POWER, 1 s, OK |
| OFF | POWER, 1 s, POWER (projector only, for a projector that wants two presses) |

The screen step is sent first in STARTUP and SHUTDOWN, then the projector steps follow as before. `SCREEN_POWER_DELAY_MS` (1000) is the wait after the screen code; it was chosen without testing. The screen's code is a **toggle** (assumed from the remote; to be confirmed), so STARTUP and SHUTDOWN each send it once and the screen follows the switch only if it started in the opposite state.

### Codes

All codes are NEC, sent with IRremote 4.7.1 from pin D3.

| Button | Address | Command |
|---|---|---|
| Projector POWER | 0x00 | 0x14 |
| Projector UP | 0x00 | 0x03 |
| Projector DOWN | 0x00 | 0x02 |
| Projector LEFT | 0x00 | 0x0E |
| Projector RIGHT | 0x00 | 0x1A |
| Projector OK | 0x00 | 0x07 |
| Main screen POWER (`SCREEN`) | 0xBF00 | 0x0D |

The screen code was captured on 6 December 2026 with the learner sketch (five identical presses). Each button in the sketch carries its own address, so the two devices' codes live side by side.

### Serial commands

115200 baud, one command per line, case-insensitive. The reply is `SENT <command>` or `UNKNOWN <text>`.

| Command | Meaning |
|---|---|
| `POWER`, `LEFT`, `RIGHT`, `UP`, `DOWN`, `OK` | Send that projector button |
| `SCREEN` | Send the main screen's power code |
| `STARTUP`, `SHUTDOWN`, `OFF` | Run that sequence |
| `CANCEL` | Stop a sequence in progress |
| `CMD <hex>` | Send any projector command at address 0x00, for example `CMD 14` |

## Learning a code (IR_CODE_LEARNER)

`IR_CODE_LEARNER` is a second sketch for the same Uno and an IR receiver on D8 (revision 1.1 of the board has one on board, U1; on revision 1.0 use a receiver module with OUT to D8, GND and 5 V). Open a serial monitor at 115200, type the name of a button, then press that button on the original remote pointing at the receiver; the sketch prints the protocol, address and command. Put the numbers in the `buttons` table of `IR_PROJECTOR_REMOTE`, compile and flash it again. The learner is not on the Uno once the remote firmware has been loaded.

## The board

A 55.9 x 71.3 mm two-layer board that sits on the Uno's headers (the Uno hangs underneath, the board on male headers pointing down) and is held by four M3 holes outside the Uno's outline on standoffs of at least 20 mm. There are no copper pours. Revision 1.1 was edited and routed in KiCad 10 (Freerouting for the new connections) and passes ERC and DRC. The USB end of the board stops 3 mm inboard of the Uno's USB socket and there is a notch around the ICSP header.

| Ref | Part | Connection |
|---|---|---|
| Q1 | BC547 | Drives the IR LEDs from D3 through R1 (1 k to the base) |
| R2, R3, R7 | 100 R | One in series with each IR LED to 5 V |
| D1, R4 | LED, 330 R | Status LED on D7 |
| D2, R6 | LED, 330 R | Activity LED on D4: on for at least 100 ms whenever a code is sent |
| U1, R5, C1 | TSOP38238 type, 100 R, 100 nF | IR receiver, output to D8, supplied from 5 V through R5 with C1 across it |
| J1, J4, J5 | 2-way Molex KK254, one per IR LED | 1 = anode (marked A), 2 = cathode (marked K, all three cathodes are the BC547 collector); J1 = LED 1, J4 = LED 2, J5 = LED 3 |
| J2 | 2-way KK254 | Power switch: 1 = A5, 2 = GND (closed = STARTUP) |
| J3 | 10-way 2.54 mm header | 1 GND, 2 POWER (A0), 3 UP (A1), 4 DOWN (A2), 5 LEFT (A3), 6 OK (D5), 7 RIGHT (D6), 8 switch (A5), 9 D3 drive, 10 GND |

The buttons connect between their pin and ground (internal pull-ups). The three IR LEDs are on leads, one per connector, so that they can be pointed at the projector and the screens, which face different ways. The three LEDs together draw about 100 mA through the BC547 while sending (each about 34 mA); the code is sent in short bursts.

### IR LED leads

The LEDs are on a 6-way cable split into three pairs, one per connector, and sit in the printed three-LED clip on the steel angle (two pointing along the rail, one each way, and one forward, all angled down). Colours (bright = anode, dark = cathode):

| Connector | LED in the clip | Pin 1, A (anode) | Pin 2, K (cathode) |
|---|---|---|---|
| J1 (LED 1) | Along the rail, one way | Red | Black |
| J4 (LED 2) | Along the rail, the other way | Yellow | Blue |
| J5 (LED 3) | Forward | White | Green |

For a flat ribbon in the order yellow, red, blue, black, white, green, neighbouring pairs are used instead: J1 red/yellow, J4 blue/black, J5 white/green (first colour on A). The anode is the LED's long leg; the cathode is the short leg on the flat side of the flange. Joints are staggered and sleeved in heat-shrink, each pair is marked 1, 2, 3 at both ends, and each LED is checked through a phone camera while a code is sent.

## Where this has not been checked

- The projector and the screen have not yet been tried with the sketch, and neither have the three LED connectors or the activity LED on the rev 1.1 board.
- The screen code is assumed to toggle; the 1 s delay after it is untested.
- The Uno and its cable are not in the cockpit wiring drawings yet.
- The LED lead colours above are a recommendation; check them against the leads as actually made.
