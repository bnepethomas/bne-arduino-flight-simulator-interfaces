# Operating the simulator

## Before you start

- Check the seats are positioned toward the rear of the cockpit and raise the side arms.
- Check the fuel cutoff switches have not been left turned off.
- Ensure a high-resolution monitor is connected to the primary PC.
- Leave the overhead spot lights off unless needed (see Cautions).

## Start-up

This is the order on the start-up sheet (`737 Startup.odt`), for the arrangement with Sim16 running the simulator and Sim15 running ProSim.

![Start-up order](diagrams/startup_flow.svg)

1. Power on the instructor monitor by the window.
2. Power on the cabin and check the breaker.
3. Turn on the power switch for the display PC.
4. Turn on the front and rear power supplies. The MIP and overhead supply switches are on the upper rear of the shell, behind the captain.
5. Turn on the dome light.
6. Power on the projectors with their remote, from the front of the shell. Walk carefully to protect the screen. Make sure all of them start.
7. Power on the CDU PC. Its start-up is fully scripted.
8. Power on the primary PC, Sim16. The Windows start-up sound should play.
9. Check that an iPhone can play through the speakers.
10. Start TruView and enable desktop warping.
11. Start Prepar3D. If there is no sound once it has started, resolve that first. Wait until it is fully loaded, then move the mouse to the centre of the Sim16 view.
12. On the CDU PC, bring the CDU displays to the front with the mouse if needed.
13. Start the Sim5 displays and Sim15.
14. Switch the monitor from Sim16 to Sim15 with the input selector on the monitor.
15. On Sim15 check that WideClient shows connected.
16. Start SIOC. Two device entries must be present; if not, stop and resolve it (see Fault finding).
17. Start ProSim. An error for the upper (overhead) devices is common: use the step ladder, unplug the USB and power of the overhead USB hub, reconnect power and then USB. The passenger chime should sound.
18. Start ProSim MCP. The MCP should update.
19. Start the ProSim splitter. The landing gear lights should be green and the flap gauge at 0.
20. Check that the throttle quadrant is connected, and that moving the controls shows on the MCP system and the flaps respond.

### Checks once running

- Backlighting and flood lights as wanted; fully dim the overhead spots.
- Both CDU displays and all MIP displays should show INOP until the aircraft has power.
- The instructor station can connect to ProSim at `http://192.168.2.200:8080`.
- The overhead gauges only light once the aircraft bus is powered.

### Single-PC variant

v012 also describes the primary PC running TruView, ProSim (base and MCP) and Prepar3D itself, with the other two computers powered up afterwards, and SIOC plus the RevSim software for the autothrottle. A move to one new computer was being tested when v012 was written (see Outstanding work). Check which arrangement is in use.

## Guest briefing

- Point out the hold bar in front of the seats.
- Feet stay below the centre pedestal.
- For experienced pilots: the fuel transfer switch only turns 90 degrees.

## Cautions

### Overhead spot lights

The overhead spot lights are incandescent 12 V bulbs and run very hot. Only turn them on when needed.

### Primary PC

- Avoid changing monitors. TruView is very sensitive to layout changes and to the primary monitor settings.
- The Open Cockpits SIOC scripts are sensitive to USB port changes. Plug the USB cable from the main USB hub only into the port below the network port closest to the audio outputs.

### MIP PC

- Avoid changing monitors.
- The ProSim display layouts depend on which display Windows treats as primary (see Displays).

### CDU PC

Avoid changing monitors. Recovering the screen layout means overriding the CDU power settings so the screens stay on while being arranged; the CDU displays only power up when ProSim or the test utility tells them to.

### Doors

Doors open automatically when the aircraft stops if some lights are not on.

### FSUIPC menu

The FSUIPC menu item is too far to the right to be seen when the screen is warped. Shut down TruView and start Prepar3D unwarped to change the FSUIPC configuration.

## Shutdown

All ProSim-driven machines can be shut down from the instructor station: Maintenance, second tab, Shutdown.
