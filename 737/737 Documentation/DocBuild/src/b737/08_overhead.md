# Overhead panel

The overhead is split between two interfaces:

- The **FDS high capacity interface board** (128 switch inputs, 256 LED outputs) reads the switches and lights most annunciators directly from ProSim.
- The **overhead Arduino** drives what the FDS board and ProSim do not: the pressurisation altitude displays, the leading edge devices and IRS area LEDs, the IRS display, the starter switch solenoids (servos) and the backlighting.

Leo Bodnar boards read the rotary selectors, the IRS keypad and the encoders.

## Wiring

Appendices A and B list every FDS switch input and annunciator output, combining ProSim's configuration with the wiring chart. The chart `737-Overhead-wiring.docx` also records which pins of each FDS ribbon socket go to which switch.

The FDS board manual (issue 5, May 2010) is `FDS/FDS-SYS-MAN-V5.pdf`.

## Backlighting and spot lights

The backlighting and spot lights are switched by relays on **normally closed** contacts, so they are on even when the Arduino is not running; the Arduino energises a relay to turn the lighting off. The MIP backlighting is normally powered from the overhead, but can be powered locally with the backlighting toggle switch on the MIP.

The overhead gauges do not light until the aircraft bus has power.

## Starter switches

On a real 737 the engine start switch springs back from GRD to OFF at starter cut-out. Here a servo pushes each switch back when ProSim operates the starter solenoid.

## Drawings

`737_Drawings_045.vsdx` (and `.dwg`) holds the construction drawings, one per page. The named pages are:

| Area | Pages |
|---|---|
| Flight controls | Elevator, Aileron, Yoke Spacer |
| Instruments and consoles | Flight Illusion, Clock, Yaw Damper, Centre Console A and B, Lower Screen Frame |
| Power | PSU Support, MIP Power Dist, Overhead Power, Side Power, Master Power |
| Lighting | Backlight Support 1 and 2, Lower Backlight Support, Overhead Light, Oh Spotlights, Dome, Bright, Dimmer Mount, OH Dimmer |
| Overhead | Overhead, Overhead Frame, Overhead Legends, Blue Legends, Led Filter, Buffers, Components, Landing and Flight Alt, Matrix Orbital Support, INS, INS Display, INS Control, Engine Control, LE Devices, LE Workspace |
| Other | FO Chart, Capt Chart, Speaker Supports |

`737_overhd_B.jpg` and `737_overhd_colours.jpg` are reference pictures of the overhead layout and colours.
