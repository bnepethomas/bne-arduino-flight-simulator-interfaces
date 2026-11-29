# Maintenance and fault finding

## Fault finding

| Symptom | What to do |
|---|---|
| No sound, often after about 8 minutes | Power down fully. In Windows, Control Panel, Manage audio devices, Speakers (Realtek High Definition Audio), Configure, and click each speaker to test it. Restarting ProSim is likely to be needed, as flap control is likely to be lost |
| SIOC shows one device or none | Leave SIOC running. Unplug and replug the USB lead to the gauges on the first officer's side (do not confuse it with the Leo Bodnar input card). When both devices have appeared, shut down SIOC, restart WideClient, then restart SIOC |
| ProSim reports errors for the overhead devices | Unplug the overhead hub's USB and power, reconnect power then USB; the passenger chime should sound |
| Displays missing from the MIP | Unplug the individual monitors from the display PC and reconnect them |
| Overhead Arduino stops responding, typically mid-flight | Reset the Arduino. Not yet fixed |
| Engine sound lost (seen when using Sim15) | Possibly caused by a pause; starting Prepar3D resolved it |
| Engine noise lost after a flight | Noted as needing proper speakers instead of the projector speakers |
| Prepar3D crashes to the desktop, and again soon after a relaunch | Do a full reload |
| Engines do not start after an earlier shutdown; oil pressure does not rise | They appear to shut down to protect themselves |
| Left projector green in its lower part (27 December 2016) | Resolved by powering the system off and on |
| No marker beacon sounds | Check the option on the audio panel |
| Sound muted | Speakers are under the dash; consider moving them |
| Wrong scenery drawn over the ground, first seen over Queenstown on a flight through Milford, Dunedin, Christchurch and Wellington | Open |

## Disassembling the cockpit

1. Remove the seats.
2. Remove the rear white wooden sides.
3. Remove the grey ramped covers, taking out the M3 bolts first (written "3M" in v012).
4. Remove the forward white wooden sides, keeping the extra white block that levels the MIP:
   - unplug the dimmer potentiometers;
   - unplug the tiller, keeping the female-to-female joiners with the side panels.
5. Unplug the speaker cables and remove the speakers.
6. Find the MIP power supply connector.
7. Disconnect the MIP lighting at its terminal block.
8. Pull the overhead's USB cable.
9. Remove the extension lead that powers the overhead.

## Seat removal

The seats lift off the rails when fully forward. Remove the pin to reach the fully forward position.

## Outstanding work

Carried over from v012.

| Area | Item |
|---|---|
| New computer | Test running everything on the new computer with FSUIPC. BU0836X_2 moves to it; other devices stay with ProSim. A network switch is needed, and the new PC takes a new fixed address because the other ProSim nodes connect to a known one |
| Controls | Test the autopilot disconnect, trim and radio buttons |
| Sound | Document the sound and video arrangement as it is now |
| Sound | Test 5.1 audio with Sim16 for surround and engine noise; try four speakers (the front pair appears to carry wind noise) |
| Sound | Add the Rotate and V1 calls and the other V speeds |
| Sound | The new computer has fewer audio sockets: try the Logitech Bluetooth adapter on line-in, possibly on the sound computer |
| Sound | Replace the Altech amplifier (a channel has failed) |
| ATC | New Bluetooth number keypad for ATC until a better solution is built; relocate the ATC window |
| Displays | Align the CDU text; replace the failed first officer monitor |
| Seats | Move the seats about 3 inches further back |
| Scenery | Investigate the scenery overlay fault |
| Autothrottle | Does it retard automatically at 50 feet? How to get the speed brakes to extend automatically |
| TruView | Work out how to apply warping automatically |
