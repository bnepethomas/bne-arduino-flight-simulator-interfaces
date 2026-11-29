# Stick shaker

A Raspberry Pi switches the stick shaker motor through a relay when ProSim sets `B_STICKSHAKER`.

| Item | Value |
|---|---|
| Program | `737 Python/ProSim_Pi_UDP_Receiver_Stickshaker/Prosim_Pi_UDP_Receiver_Stickshaker_001.py` (Python 2) |
| Listens on | UDP 9920, all addresses |
| Shaker relay | GPIO 4 (BCM numbering), physical pin 7; the relay is on when the pin is low |
| Spare relay | GPIO 17, physical pin 11 |
| Start-up | `my_server`, an init script that starts the program from `/home/pi/Documents/Flightsim/ProSim_Pi_UDP_Receiver_Stickshaker` |

## Messages

Packets hold `name=value` pairs separated by colons.

| Message | Action |
|---|---|
| `I01=1` | Shaker on |
| `I01=0` (or any other value) | Shaker off |
| `999=Reboot` | Restarts the Pi |
| `999=ShutdownAndHalt` | Shuts the Pi down |

> The reboot and shutdown messages are not authenticated: any device on the network can send them. The program describes this itself as an insecure remote shutdown.

The program was adapted from the Huey caution panel's receiver in August 2017 and listens on 9920 to match the Arduino. A static or wireless address for the Pi is mentioned in its comments; the splitter expects 192.168.2.206.

## Mechanical drawings

`737_Stick_shaker.vsdx`, `.dwg` and `.dxf` are the cutting drawings for the shaker.
