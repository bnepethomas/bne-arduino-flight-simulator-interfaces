# Starting each simulator

This chapter is the start-up procedure for each simulator: **MSFS**, **Prepar3D / FSX**, **DCS World** and **X-Plane**. Every procedure includes the **Lowrance GPS interface**. You can follow it by hand, or let the start-up script do the PC side for you.

![Start-up order](diagrams/setup_flow.svg)

## The start-up script

`Start Jet Ranger.ps1` (in the `Jet Ranger` folder, with a `Start Jet Ranger.bat` that can be double-clicked) starts the PC programs for the simulator you choose, in the right order, and checks them. It never starts a program that is already running, so it can be run again safely.

| Step | What the script does |
|---|---|
| 1 | Checks that your **UDP debug reflector** is listening on port 27000. It does not start a second listener; if you set `Reflector` in `Start Jet Ranger.json` it starts that command when nothing is listening |
| 2 | Stops any **other bridge** that is running (only the four Jet Ranger bridge programs), because only one bridge may run at a time |
| 3 | Starts the **Health Monitor** |
| 4 | Starts the **Lowrance GPS interface** |
| 5 | Starts the **simulator** only when you give `-StartSimulator` **and** have set a program for it in `Start Jet Ranger.json` (a program path, or an address such as `steam://...` for a Steam game); otherwise it just reminds you to start it. It does not guess where a simulator is installed |
| 6 | Starts the **bridge** for the simulator (the DCS bridge gets the time zone) |
| 7 | Waits five seconds and checks that the bridge, the Health Monitor and the GPS interface are running, and that the GPS interface owns UDP port 27002 |

Windows may refuse to run `.ps1` scripts directly (*running scripts is disabled on this system*; this PC does). The `.bat` gets round that by starting PowerShell with the policy bypassed for that one run, so **use the `.bat`**: double-click it (it asks which simulator) or run it from a command window with the same options. Calling the script yourself needs `powershell -ExecutionPolicy Bypass -File "Start Jet Ranger.ps1" ...`.

```
"Start Jet Ranger.bat"
"Start Jet Ranger.bat" -Simulator MSFS
"Start Jet Ranger.bat" -Simulator P3D
"Start Jet Ranger.bat" -Simulator DCS -DcsTimeZone 4
"Start Jet Ranger.bat" -Simulator XPlane -XPlaneHost 192.168.1.20
"Start Jet Ranger.bat" -Simulator MSFS -StartSimulator
"Start Jet Ranger.bat" -Simulator DCS -DryRun
"Start Jet Ranger.bat" -Stop
```

| Option | Meaning |
|---|---|
| `-Simulator` | `MSFS`, `P3D`, `FSX`, `DCS` or `XPlane`. Left out, the script shows a menu |
| `-DcsTimeZone` | DCS only: the mission's time zone in hours from UTC (4 for the Caucasus and the Persian Gulf, 3 for Syria, -8 for Nevada), so the GPS shows the right UTC time |
| `-XPlaneHost` | X-Plane only: the PC X-Plane runs on, when it is not this one |
| `-StartSimulator` | Also starts the simulator, from the path (or `steam://` address) set in `Start Jet Ranger.json`; nothing is started for a simulator with no path set |
| `-NoGps`, `-NoHealthMonitor`, `-NoReflector` | Leave that part out |
| `-Emulators` | Also open the panel emulators and send the bridge's output to them as well as the boards |
| `-EmulatorsOnly` | Open the panel emulators and send to them only, for trying a simulator with no cockpit connected |
| `-DryRun` | Shows what would be done without starting or stopping anything |
| `-Stop` | Stops the bridges, the GPS interface and the Health Monitor (the reflector and the simulator are left running) |

The optional settings file `Start Jet Ranger.json` (copy `Start Jet Ranger.sample.json` and fill in what you need) holds the `Reflector` command, the `Simulators` program paths, a default `DcsTimeZone` and a default `XPlaneHost`. A program that has not been built yet is reported by name: build it with `dotnet build -c Release` in its folder under `C# Code`. The script uses the newest build (Release or Debug) of each program.

The first time the GPS interface runs, and whenever its saved serial port is not on the PC, it shows a **Select GPS serial port** window and waits: pick the port the GPS cable is on (or press Cancel to run without a GPS). It does not listen for the simulator's data until you answer, so the script's check says it is waiting.

## What is the same for every simulator

1. Power the cockpit (main and avionics). The boards start and swing their gauges.
2. Make sure the **debug reflector** is running (UDP 27000).
3. Start the **Health Monitor**. Its lights turn green as the boards report in (within about 10 seconds).
4. Start the **GPS interface** (`LowranceAirMapGps.exe`) with the GPS cable on the saved serial port. Until a bridge is sending it reports the Brisbane Airport default and the PC clock.
5. Start the **simulator** and load an aircraft.
6. Start **one** bridge, and only one.
7. Check three things: the bridge says it is connected and receiving; the Health Monitor lights are green and the gauges follow the simulator; and the **GPS window says the time source is the simulator** (*simulator time*) and shows the aircraft's position, not Brisbane Airport.

If you change simulator, close the bridge first (or let the script stop it) and start the other one: the two simulators' bridges send to the same boards.

## MSFS 2020 and 2024

1. Reflector, Health Monitor and GPS interface as above.
2. Start MSFS and load a Jet Ranger.
3. Run `MSFSWinformsAutoCS.exe`. The status bar turns from red *Disconnected* to green *Connected to MSFS* with the aircraft name. Orange means the simulator is paused or loading.
4. The window lists the values being sent and the lamps. With the FlyInside B206 or the CowaSim Jet Ranger the bridge uses its estimated dials (see Aircraft with estimated dials).
5. The panel's switches reach MSFS as joystick buttons: bind them in the MSFS controls menu (the DS206 events are not available in MSFS).
6. The GPS interface takes the position, altitude, airspeed and heading from SimConnect and the simulator's zulu date and time.

Script: `"Start Jet Ranger.bat" -Simulator MSFS`.

## Prepar3D and FSX

1. Reflector, Health Monitor and GPS interface as above.
2. Start Prepar3D (or FSX) with FSUIPC installed and the DodoSim 206 loaded. FSUIPC must be running.
3. Run `FSUIPCWinformsAutoCS.exe`. The status bar shows when it is connected. The window lists the values being sent and the 21 annunciator bits.
4. The panel's joystick buttons must be bound to the DS206 events in FSUIPC (see Installing the DodoSim event file); without that nothing happens in the simulator when you press a switch.
5. The GPS interface takes the position, altitude, airspeed and heading from FSUIPC offsets and the simulator's UTC time from FSUIPC.
6. To see the DodoSim's SAS on the Auto Pilot panel it must be enabled in the DodoSim's systems first (the DodoSim 206 V2 Settings window; see the Auto Pilot and Audio panel LEDs in the Radio controller chapter).
7. With the FSUIPC bridge running: the `*` key on the Upper keypad **toggles the ATC menu**, the **ADF keypad sets the squawk code** (four digits 0 to 7, then `#`), and the **ADF knobs set the ADF frequency** in the simulator, which the ADF display follows. The radio's NAV displays follow the simulator's active NAV frequencies and the DME display shows the DME station, distance, speed and time. The bridge window shows what it last received from the keypad and the ADF knobs.

Script: `"Start Jet Ranger.bat" -Simulator P3D` (or `FSX`).

## Prepar3D v5 camera views

These are the four active views of the scenario Prepar3D v5 is set to load on SIM-21 (`DodoSim 206 Low Skid ZK-HQT View Layout - 2026-11-29 -08-20`), as saved at 8:21 am on 29 November 2026. All four use the **Cockpit** camera with the angles below; the custom camera names are the ones the view launcher applies.

| View | Window title | Custom camera | Screen | Pitch | Heading | Bank | Zoom |
|---|---|---|---|---|---|---|---|
| Forward (main view) | Cockpit - View 00 | `FORWARD` | 2 | 11 | 0 | 0 | 0.30 |
| Chin (lower monitor) | Chin View | `CHIN` | 1 | 47 | 13 | 0 | 0.30 |
| Right | Right View | `RIGHT` | 3 | 0 | 85 | 0 | 0.30 |
| Left | Left View | `LEFT` | 4 | 4 | -85 | 1 | 0.30 |

> The custom camera `RIGHT` (saved at 8:15 am the same day) has a pitch of **4**, but the scenario saved the Right View with a pitch of **0**. Loading the scenario gives 0; running the view launcher applies the custom camera, giving 4. The other three views match their custom cameras.

- Angles are in degrees. A **positive pitch looks down**; a **positive heading looks right** and a negative one left.
- No view has a position offset (translation 0, 0, 0) or its own field of view setting (0, 0: the zoom sets it). The sensor mode is 0 (normal) and the HDR and FXAA effects are on.
- **Screen** is the number the view launcher uses (`P3DViewLauncher.exe --screens` lists them, `--identify` shows them). The numbers change if Windows renumbers the monitors.

The angles and zoom are kept in two places:

| File | Order of the angles |
|---|---|
| `%AppData%\Lockheed Martin\Prepar3D v5\CustomCameras.xml` (`OffsetPBH`, `Zoom`) | pitch, **bank**, heading |
| The scenario `.fxml` file in `Documents\Prepar3D v5 Files` (`Rotation`, `Zoom`) | pitch, **heading**, bank |

To open the views and place them on their monitors, load a flight and run `P3DViewLauncher.exe` (in `C# Code\P3DViewLauncher`); its `views.txt` shows `RIGHT`, `LEFT` and `CHIN` full screen and sets `FORWARD` on the main view. This scenario also saves the three extra view windows, so Prepar3D may open them itself when it loads; the launcher then moves the windows that are already open.

## MSFS 2024 camera views

These are the settings read from SIM-21 on 29 November 2026 (as MSFS 2024 saved them at 8:54 am). The main view is the helicopter's **pilot camera**; the other three are MSFS extra windows, whose angles are **added to** the pilot view.

| View | MSFS setting | Screen | Pitch | Heading | Bank | Zoom |
|---|---|---|---|---|---|---|
| Forward (main view) | Pilot camera (`InitialPbh`) | 2 | -11 | 0 | 0 | 0.39 CowanSim, 0.647 FlyInside |
| Chin (lower monitor) | `WindowCustom2` | 1 | -36 | 13 | 0 | not set per window |
| Right | `WindowCustom0` | 3 | 0 | 85 | -11 | not set per window |
| Left | `WindowCustom1` | 4 | -4 | -85 | 11 | not set per window |

- Angles are in degrees. In MSFS a **negative pitch looks down** (the opposite of Prepar3D); a positive heading looks right.
- Chin: the window's -36 added to the pilot view's -11 gives the 47 degrees down used in Prepar3D.
- The side windows' bank of -11 and 11 keeps the earlier tilt correction for a pilot view that is pitched down. Adjust by eye if the horizon is not level.
- **Screen** uses the view launcher's screen numbers (see Prepar3D v5 camera views).

Windows as MSFS saved them:

| MSFS window | Monitor in the file | Position (x, y) | Saved size | `Windowed` | `FullscreenBorderless` |
|---|---|---|---|---|---|
| Main | 1 | -986, -1057 | 1920 x 1057 | 1 | 0 |
| `WindowCustom0` (right) | 2 | 934, -1057 | 1920 x 1057 | 1 | 1 |
| `WindowCustom1` (left) | 3 | -2683, -900 | 1445 x 746 | 0 | 1 |
| `WindowCustom2` (chin) | 0 | 0, 23 | 1280 x 777 | 1 | 0 |

The pilot camera of each helicopter (`[CAMERADEFINITION.0]` in its `cameras.cfg`), moved forward so that the cockpit interior is behind the view:

| Aircraft | `InitialXyz` (right, up, forward, metres) | Was | `InitialPbh` | Was |
|---|---|---|---|---|
| CowanSim 206B3 | 0, 0, 3.0 | 0, 0, 0 | -11, 0, 0 | -10, 0, 0 |
| FlyInside B206 | 0.6, 0.0, 4.1 | 0.6, 0.0, 1.1 | -11, 0, 0 | -15, 0, 0 |

### How the views were laid out

The three extra windows already existed in MSFS (forum reports place the command under General Options, Experimental). The angles were then set in the files, with MSFS **closed**:

1. Took the Prepar3D angles above as the target.
2. Backed up `UserCfg.opt`, and each helicopter's `cameras.cfg` and `layout.json`, to `Documents\MSFS view backups\2026-11-29 original`. The files in the aircraft folders are encrypted, so they were copied by reading and rewriting their contents (an ordinary file copy fails).
3. In `UserCfg.opt`, changed the three `CameraDegRotationAdd` lines (pitch, heading, bank). Before: right 0, 90.6, -11.1; left 0, -90.6, 11.6; chin -33.5, 24.6, 0.
4. In each helicopter's `cameras.cfg`, moved the pilot camera 3 metres forward (`InitialXyz`) and set `InitialPbh` to -11, 0, 0.
5. In each `layout.json`, updated the recorded size of `cameras.cfg` to match the edited file.
6. Started MSFS. The window positions were not edited; the table above shows where MSFS saved them afterwards.

| File | Folder |
|---|---|
| `UserCfg.opt` | `%LocalAppData%\Packages\Microsoft.Limitless_8wekyb3d8bbwe\LocalCache` |
| CowanSim `cameras.cfg` | the same folder, then `Packages\Community\CowanSim_206B3_v2_1\SimObjects\Airplanes\Helicopter_206B3` |
| FlyInside `cameras.cfg` | the same folder, then `Packages\Community\flyinside-b206\SimObjects\Airplanes\b206` |

> An aircraft update can undo the camera change. The FlyInside floats version, the VR camera and the other cameras were not changed. To go back, restore the backed up files with MSFS closed. How the views look in the simulator, including whether the interior is fully hidden, has not yet been recorded.

## DCS World

1. Reflector, Health Monitor and GPS interface as above.
2. DCS-BIOS must be installed once (see Installing DCS-BIOS): `Saved Games\DCS\Scripts\DCS-BIOS` and the `Export.lua` line. It is already installed on the cockpit PC.
3. Start DCS and **load a mission and sit in the cockpit** of the aircraft (the UH-1H Huey has a profile; any aircraft drives the airspeed, altitude, heading and GPS). DCS-BIOS only sends data while a mission is running.
4. Run `DCSBiosBridge.exe`. The stream line turns green (*receiving*) and shows the aircraft name and the profile it chose.
5. Set **Mission time zone (hours from UTC)** to the theatre's offset (or give `-DcsTimeZone` to the script), so the GPS time is right. The date is the PC's.
6. Fly the Huey and calibrate the needle gauges if they are marked *uncalibrated* (see Running the DCS bridge).
7. The panel's switches reach DCS as joystick buttons: bind them in the DCS controls.
8. The GPS interface follows the aircraft's position, altitude, airspeed and heading, and the mission clock.

Script: `"Start Jet Ranger.bat" -Simulator DCS -DcsTimeZone 4`.

## DCS World camera views

DCS draws all four screens in **one window** and splits it into viewports with a *monitor setup* file. The setup **JetRanger P3D views** gives the Huey views based on the Prepar3D camera angles. These are the settings read from SIM-21 on 29 November 2026.

| View | Viewport | Screen | Window x, y | Size | `viewDx` | `viewDy` | Looks |
|---|---|---|---|---|---|---|---|
| Forward | `CENTER` | 2 | 1920, 0 | 1920 x 1080 | 0 | -0.192 | Ahead, 11 down |
| Chin | `CHIN` | 1 | 2906, 1080 | 1920 x 1080 | 0.2269 | -0.8203 | 13 left, 47 down |
| Left | `LEFT` | 4 | 0, 0 | 1920 x 1080 | 1.4835 | 0 | 85 left, level |
| Right | `RIGHT` | 3 | 3840, 0 | 1920 x 1080 | -1.4835 | -0.0698 | 85 right, 4 down |

- `viewDx` and `viewDy` are angles in **radians** because each viewport has `useAbsoluteAnglesShift = true`. A negative `viewDy` looks down. A **positive `viewDx` looks left**: the side views came out swapped until their values were exchanged.
- The chin viewport also has `useAbsoluteFOV = true` and `FOV = 1.56` (radians). The other three use the simulator's zoom.
- **Screen** uses the view launcher's screen numbers (see Prepar3D v5 camera views).

> Two angles differ from Prepar3D. The chin looks 13 degrees **left**, where Prepar3D looks 13 degrees right (set `viewDx = -0.2269` to match). The side pitches moved with the swap: in Prepar3D the left view is 4 down and the right view level (exchange the two `viewDy` values to match). The views were accepted as they are.

DCS options used with this setup:

| Option (Options, System) | Value |
|---|---|
| Monitors | JetRanger P3D views |
| Resolution | 5760 x 2160 |
| Full screen | Off |

The setup expects all four monitors at **1920 x 1080**: three side by side, with the lower one below them, its left edge about 2906 pixels from the left edge of the left monitor. If Windows rearranges or resizes the monitors, the chin viewport has to be moved to match.

| File | Where | Purpose |
|---|---|---|
| `JetRanger_P3Dviews.lua` | `Saved Games\DCS\Config\MonitorSetup`, copy in `Jet Ranger\Configurations\DCS` | This setup |
| `JetRanger_20251123a.lua` | `Config\MonitorSetup` in the DCS install folder | The earlier layout, unchanged, to fall back to |

### Using the views

1. In **Options, System** choose **JetRanger P3D views** under **Monitors**, with the resolution above.
2. Restart DCS (a monitor setup is read when DCS starts) and load a Huey mission.
3. Press **Left Alt + F1** (*F1 HUD only view switch*) to remove the cockpit. Press it again to bring the cockpit back.
4. Leave the head view level: the setup already pitches each view down.

### What was done

1. Read the earlier setup, `JetRanger 20251123a`. It spelled the angle option `useAsoluteAnglesShift`; the DCS program file contains `useAbsoluteAnglesShift`.
2. Made a new setup from it in `Saved Games` (changing the installed one needs administrator rights), with the Prepar3D angles converted to radians and the option spelled in full.
3. Exchanged the left and right angles so that each side view appeared on the correct side.
4. Removed the cockpit with Left Alt + F1.
5. The chin view had a black bar on its right. The lower monitor, a 1920 x 1080 panel, was running at 1280 x 800: it was set to 1920 x 1080 in Windows and the chin viewport was sized to match.
6. After a restart of the PC, the views were checked in DCS and accepted.

## X-Plane

1. Reflector, Health Monitor and GPS interface as above.
2. In X-Plane open **Settings, Network** and allow incoming UDP connections (the receive port is 49000 by default).
3. Start X-Plane and load an aircraft.
4. Run `XPlaneBridge.exe`. It finds X-Plane from its beacon (or tries `127.0.0.1:49000`; use `-XPlaneHost` or `--xplane-host` if X-Plane is on another PC). The status line turns green and shows how many datarefs are arriving.
5. In the **Profile** box choose the aircraft's profile (*Robinson R22*, *Sikorsky S-76*) or *Generic (common values, any aircraft)*. X-Plane does not tell the bridge which aircraft is loaded.
6. If a gauge stays at zero, use **Search datarefs...** to find the right dataref and add it to the profile.
7. The panel's switches reach X-Plane as joystick buttons: bind them in the X-Plane joystick settings.
8. The GPS interface follows the aircraft's position, altitude, airspeed and heading, and X-Plane's zulu clock and date (the PC's year).

Script: `"Start Jet Ranger.bat" -Simulator XPlane`.

## Trying a simulator with no cockpit (the panel emulators)

Start the script with `-EmulatorsOnly` (for example `"Start Jet Ranger.bat" -Simulator DCS -DcsTimeZone 4 -EmulatorsOnly`). It opens the five emulator windows and starts the bridge with `--emulators-only`, so nothing goes to a real board and the gauges, lamps, LEDs and displays are shown on the PC. Use `-Emulators` to feed the emulators and the real boards together. The emulators are described in the Program windows chapter.

## If something does not come up

| Symptom | What to check |
|---|---|
| The script says a program is not built | Build it with `dotnet build -c Release` in its folder under `C# Code` |
| The script says nothing is listening on UDP 27002 | The GPS interface is waiting at its *Select GPS serial port* window: choose the port |
| The GPS still shows Brisbane Airport | No bridge is sending (check the bridge status), or the simulator is paused (no data for 3 seconds stops the bridge sending) |
| The GPS time is hours out with DCS | Set the bridge's Mission time zone |
| The bridge never connects | MSFS: aircraft loaded and not paused. Prepar3D / FSX: FSUIPC running. DCS: in the cockpit with DCS-BIOS installed. X-Plane: incoming UDP allowed |
| Gauges move but nothing is on the GPS | Another program owns UDP 27002 (close it), or two bridges are running |
