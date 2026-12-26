# Fault finding

## Overhead errors when ProSim starts

1. Use the step ladder to reach the overhead USB hub.
2. Unplug the hub's USB lead and its power.
3. Reconnect the power first, then the USB lead. The passenger chime should sound.

## No sound, often after about 8 minutes

1. Power down fully.
2. In Windows, open **Control Panel**, **Manage audio devices**, **Speakers (Realtek High Definition Audio)**, **Configure**, and click each speaker to test it.
3. Restart ProSim. Flap control is likely to have been lost too.

## SIOC shows one device or none

1. Leave SIOC running.
2. Unplug and reconnect the USB lead to the gauges on the F/O side. Do not confuse it with the Leo Bodnar input card.
3. When both devices are listed, shut down SIOC.
4. Restart WideClient, then start SIOC again.

## Displays missing from the main panel

Unplug the affected monitors from the display PC and reconnect them.

## Displays on the wrong screens

Check which screen Windows treats as primary on the display PC, then move the windows back. After the F/O monitor replacement on 20 December 2026 the instructor screen became the primary screen.

## Other faults

| Symptom | What to do |
|---|---|
| Overhead displays, lamps or starter switches stop working, often mid-flight | Reset the overhead Arduino |
| Engine sound lost | Start or restart Prepar3D. A pause may trigger it |
| Prepar3D crashes, then crashes again after a relaunch | Do a full reload |
| Engines will not start after an earlier shutdown | They appear to shut down to protect themselves |
| A projector shows the wrong colour | Power the system off and on |
| No marker beacon sounds | Check the option on the audio panel |
