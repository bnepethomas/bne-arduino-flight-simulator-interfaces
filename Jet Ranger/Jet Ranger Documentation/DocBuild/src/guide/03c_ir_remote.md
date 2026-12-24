# IR remote for the projector and screen

A small Arduino Uno with two infrared LEDs does what the projector's and the main screen's remote controls do. A power switch starts or shuts down both together; six buttons and a USB serial command line send the projector's menu buttons. The Uno is **not** on the cockpit network: it has its own USB cable.

> **Status (6 December 2026):** the board is made and the sketch is flashed to an Uno, but nothing has yet been tried against the real projector and screen, or on the new board. Test it before relying on it.

## Using it

1. Point the IR LEDs (up to three, one per connector) at the projector's and the screen's receivers.
2. Close the power switch to **start up**: the screen's power code is sent, one second later the projector's, 35 seconds later LEFT, then OK (to pick the projector's start-up menu choice). The status LED stays **on** while this happens, then flashes **3 times a second** when the start-up is finished.
3. Open the switch to **shut down**: the screen code, the projector's POWER, then OK to confirm. The status LED flashes **once a second** when the shut-down is finished.
4. If the screen was already in the wrong state, send `SCREEN` from the serial monitor once to put it right (its remote button is a toggle).

The switch is only read when it changes, so switching the Uno on with the switch closed does nothing. If you flip the switch during a sequence, the Uno finishes the sequence first. Type `CANCEL` to stop one.

## Buttons and commands

| Button on the board | Sends |
|---|---|
| POWER, UP, DOWN, LEFT, OK, RIGHT | The projector's button of the same name |

Open the Arduino IDE serial monitor on the Uno's COM port at **115200 baud** (line ending newline) and type:

| Command | Does |
|---|---|
| `STARTUP`, `SHUTDOWN` | The two sequences |
| `OFF` | Projector POWER twice, one second apart |
| `SCREEN` | The screen's power code |
| `POWER`, `UP`, `DOWN`, `LEFT`, `RIGHT`, `OK` | One projector button |
| `CMD 14` | Any projector code by hexadecimal number |
| `CANCEL` | Stop the sequence |

The Uno answers `SENT <command>`, or `UNKNOWN <text>` if it did not understand.

## Wiring

| Connector | Goes to |
|---|---|
| J1, J4, J5 (2-way each) | One IR LED each, for the projector and the screens that face different ways: pin 1 = anode (marked **A** on the board), pin 2 = cathode (marked **K**) |
| J2 (2-way) | The power switch (pin 1 to A5, pin 2 to ground; closed = start up) |
| J3 (10-way header) | Test header with the six buttons: GND, POWER, UP, DOWN, LEFT, OK, RIGHT, switch, D3, GND. Each button connects its pin to ground |

The board sits on the Uno's headers and is held by four M3 screws and standoffs at least 20 mm tall.

### Wiring the IR LED leads

The three LEDs share one 6-way cable, split into three pairs, one pair per 2-way connector. Each connector's **A** pin goes through its own 100 R resistor to 5 V; each **K** pin goes to the BC547, so every LED needs its own pair. The LEDs sit in the printed three-LED clip on the steel angle: two point along the rail (one each way) and one points forward, all angled down.

| Connector on the board | LED in the clip | A (anode, long leg) | K (cathode, short leg, flat side) |
|---|---|---|---|
| J1 (LED 1) | Along the rail, one way | Red | Black |
| J4 (LED 2) | Along the rail, the other way | Yellow | Blue |
| J5 (LED 3) | Forward | White | Green |

The rule is: the bright colour is the anode, the dark colour the cathode. If the cable is a flat ribbon with the colours in the order yellow, red, blue, black, white, green, keep neighbouring wires together instead: LED 1 red (A) and yellow (K), LED 2 blue (A) and black (K), LED 3 white (A) and green (K).

1. Push the cable into the large hole in the back of the clip, pull about 40 mm through and split it into the three pairs.
2. Take the front pair through the wide passage to the front pocket, and each side pair through its own channel. Bring the wires out of the pockets.
3. Slide heat-shrink onto each wire and solder it to its LED leg, with the two joints staggered so they cannot touch. Shrink the tubing and pull the cable back gently until each LED sits on its ledge.
4. Crimp each pair into a Molex KK 2-pin housing with the anode wire in the pin beside the **A** on the board.
5. Mark each pair "1", "2" and "3" at both ends.
6. Run a STARTUP or type `POWER` and look at each LED through a phone camera: a lit IR LED shows as a faint purple glow. A dark one is most likely the wrong way round.

The three LEDs are wired the same way on the board, so swapping two pairs does no harm, but the labels make faults easier to trace.

## Flashing and learning a code

- **Remote firmware:** open `IR_PROJECTOR_REMOTE.ino`, choose **Arduino Uno**, close every serial monitor and upload (the bench Uno was on COM7 in December 2026; check the port in the Arduino IDE). The IRremote library (version 4.7.1) must be installed.
- **Learn a new code:** upload `IR_CODE_LEARNER.ino` to the same Uno. Board revision 1.1 has an IR receiver (U1) on D8; on revision 1.0 connect a receiver module (OUT to D8, GND, 5 V). Open the serial monitor at 115200, type a name for the button, then press the button on the original remote. Add the address and command it prints to the `buttons` table in `IR_PROJECTOR_REMOTE.ino` and upload that sketch again.

## If it does not work

| Symptom | Check |
|---|---|
| Nothing happens when the switch closes | Was it closed at power-up? Open and close it. Check J2 and the status LED |
| `SENT` appears but the device does not respond | The LEDs are not pointing at it, or are not lit (view them through a phone camera); check J1, J4, J5, Q1 and the 100 R resistors. The small LED D2 (on D4) lights whenever a code is sent, so if it does not light the Uno is not sending |
| The screen switches the wrong way | Its code is a toggle: send `SCREEN` once, or change which state the switch means |
| Projector starts but the menu choice misses | The 35 second warm-up in the sketch (`STARTUP_WARMUP_MS`) is too short or long for this projector |
| Upload fails with "unable to open port" | A serial monitor or another program holds the COM port: close it |
