# 737 To Do

Noted 26 December 2026.

## Overhead (upper) Arduino

Bring `_737-Overhead-Arduino` up to the Jet Ranger Arduino standard. It drives the flap/slat LED array, the pressurisation
displays, the start switch servos and the backlighting relays.

## Replace the Open Cockpits servo board and the Raspberry Pi with one Ethernet Mega

- Servo board: brake pressure and flap gauges (IOCP ports 501 and 500, calibration in the technical document).
- Raspberry Pi: stick shaker relay.
- Add an emergency cut-off switch for the stick shaker on both the Captain and F/O sides.

## Stick shaker messages

Send the shaker state more often from the ProSim splitter: some on/off messages appear to have been lost.
The splitter (`Program.cs`, case `B_STICKSHAKER`) sends one UDP packet per change and never repeats it, so a lost
packet leaves the shaker in the wrong state until the next change. Plan: resend the current state on a timer, and have
the Mega switch the shaker off if the messages stop.

## Open questions

- Should the cut-off switches break the motor supply directly (works even if the Mega or network has failed), or be read by the Mega?
- SIOC also lists a DC motor card and an analogue card (autothrottle). Do these stay on SIOC?
- Which Mega shield or module will be used (W5500, as on the Jet Ranger)?
