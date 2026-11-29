# Displays and sound

## Projectors and TruView

Three projectors show the outside view, fed by DisplayPort from the simulator PC and warped onto the screen by TruView with desktop warping enabled. They are switched on with their remote from the front of the shell.

## MIP PC displays

The MIP PC uses an AMD Eyefinity card with four of its six ports in use. In June 2026 an HDMI lead was added from its other video card to the video switching unit at the instructor station.

![Display arrangement in Windows](images/display-layout.png#h60)

![Display details reported by MultiMonitorTool](images/display-multimonitor.png)

| Windows display | Resolution | Position (left, top) | Adapter | Monitor |
|---|---|---|---|---|
| DISPLAY15 | 1024 x 768 | -1024, -759 | Radeon HD 7700 | generic |
| DISPLAY13 | 1366 x 768 | -2390, -759 | Radeon HD 7700 | E190HQV |
| DISPLAY14 | 1366 x 768 | 0, -768 | Radeon HD 7700 | E190HQV |
| DISPLAY1 | 1920 x 1080 | 0, 0 | Radeon R7 370 | BenQ RL2455 |
| DISPLAY16 | 768 x 1024 (rotated) | -1024, 9 | Radeon HD 7700 | generic |

The display layout was saved with Nirsoft MultiMonitorTool (`737 Configurations/737 Displays/MultiMonitorTool.cfg`; its recent-file list names `737Display.cfg` in the tool's own folder).

- v012 records display 3 as the primary display, because the ProSim display layouts refer to it. The screenshot above marks display 1.
- The First Officer's monitor has failed. The E190HQV is an 18.5 inch monitor with an analogue input and a resolution of 1366 x 768.

## ProSim Display

One instance runs for each of the captain, first officer, upper and lower screens. All connect to the ProSim server at 192.168.2.200. Their window positions and enabled areas are in Appendix E.

> Check: the saved window positions do not all fit the monitor arrangement above (the F/O window, for example, starts at x = 2382), so they may be from an earlier layout.

![USB devices on the display PC](images/display-pc-usb.png#h150)

## CDU displays

The two CDU displays are driven from the CDU PC through two USB to VGA adapters on a powered hub in the lower part of the MIP.

To line the text up with the CDU hardware:

1. Right-click in the CDU window and choose **Line Setup mode**.
2. Select a line: LSK1L to LSK6L for a normal text line, LSK1R for the menu line, LSK6R for the scratchpad. A yellow box shows the line.
3. Adjust it: `U` / `D` up and down, `L` / `R` left and right, `S` / `W` shorten and widen.

Changes are saved automatically and can be reset in the configuration screen.

## Sound

Two instances of ProSim Audio run: one on the Realtek sound card for the main cockpit sounds, and a rear one on a Sound Blaster Play! 2. Both connect to 192.168.2.200 (Appendix E).

### Adding a sound, such as the V speed calls

1. In ProSim737 open Config, Audio Addons, and choose **Add New**.
2. Name it (for example `V1`) and browse to the WAV file in `Prosim\Audio Files`.
3. Set the audio style. For V speed calls choose **Play Once**. The new sound appears in the table.
4. In Config, Configuration, Audio, set the add-on (for example *Audio Addon 80 Kts*) to `[internal audio]` and its input (*Audio Addon 80 Kts Input Active*) to `[Gate] / 80kts`.
5. Repeat for the other speeds.

### The ProSim cockpit sound set

To use the "Cockpit" sound set instead of the default stereo one, open the `aircraft.cfg` of the ProSim737 aircraft (under the flight simulator's `SimObjects\Airplanes`) and either remove the `sound=` entry and the `//` before `sound=cockpit`, or set the existing entry to `sound=cockpit`.

## Instructor station and ATC window

The instructor station is ProSim's web page at `http://192.168.2.200:8080`, usually used on an iPad over the cockpit's wireless network.

To place the simulator's ATC window in the top left corner, edit `missionpanels.cfg`:

```
[Window00]
window_size             = 0.1, 0.25
window_pos              = 0, 0 ; TOP LEFT Corner
background_color        = 0, 0, 0
alpha_blend             = 0.00
ident                   = ATC_WINDOW
scaleform_file          = MenuWindow
scaleform_instance_name = ATC
```

## Nosewheel steering angle

In `aircraft.cfg`, section `[contact points]`, entry `point.0=1`, the seventh number is the maximum steering angle. The default is 55.92 degrees; the real 737 is 78.
