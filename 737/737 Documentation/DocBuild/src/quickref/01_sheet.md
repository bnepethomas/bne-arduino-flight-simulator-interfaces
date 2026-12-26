## Pete's 737 Quick Reference {-}

### Computers {-}

| Computer | Runs | IP address |
|---|---|---|
| Primary PC (Sim16) | Prepar3D, TruView, projectors | 192.168.2.210 |
| ProSim PC (Sim15) | ProSim, MCP, SIOC, splitter, most USB | 192.168.2.200 |
| Display PC (Sim5) | Four displays, ProSim sounds | 192.168.2.55 |
| CDU PC | Both CDUs | 192.168.2.56 |
| Overhead Arduino | Altitude displays, LE devices lamps, starter servos, backlight relay | 192.168.2.205 |
| Stick shaker Pi | Shaker relay | 192.168.2.206 |
| Router | Wireless `737` | 192.168.2.1 |

Instructor station: `http://192.168.2.200:8080`

### Start-up {-}

1. Instructor monitor, cabin power (check breaker), display PC switch.
2. Front and rear power supplies, dome light, projectors (remote).
3. CDU PC, then primary PC (wait for the Windows sound).
4. TruView (enable warping), then Prepar3D. Fix any sound problem now.
5. Display PC programs and ProSim PC. Switch the monitor input. Check WideClient is connected.
6. SIOC (**two** devices), ProSim (chime), ProSim MCP, splitter.
7. Check: gear lights green, flap gauge 0, throttle quadrant connected, controls respond.

### Shutdown {-}

Instructor station: **Maintenance**, second tab, **Shutdown**. Then projectors, lights and power supplies.

### Quick fixes {-}

| Problem | Fix |
|---|---|
| Overhead errors in ProSim | Overhead hub: unplug USB and power; power back first, then USB |
| SIOC shows fewer than two devices | Re-plug the F/O gauge USB lead, close SIOC, restart WideClient, start SIOC |
| No sound | Full power down, test Realtek speakers in Windows, restart ProSim |
| Overhead stops responding | Reset the overhead Arduino |
| Display missing | Re-plug that monitor at the display PC |
| Prepar3D keeps crashing | Full reload |
