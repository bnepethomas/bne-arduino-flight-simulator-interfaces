# Network, serial ports and USB

## Network

The cockpit has its own router, a Linksys WRT110, which connects by NAT to the home network. Its inside network is **192.168.2.0/24**; its outside interface takes a DHCP address, usually from the home 192.168.1.0/24 network. It provides the wireless network `737`, mainly for the instructor station on an iPad. The wireless passphrase is `BOEING737`.

| Device | IP address |
|---|---|
| Router | 192.168.2.1 |
| Sim15 - primary ProSim PC | 192.168.2.200 |
| Sim16 - primary Prepar3D PC | 192.168.2.210 |
| MIP PC (Sim5) | 192.168.2.55 |
| CDU PC | 192.168.2.56 |
| Overhead Arduino | 192.168.2.205 |
| Stick shaker Raspberry Pi | 192.168.2.206 (the address the splitter sends to) |

v012 notes that the router has run out of ports and a network switch will be needed to add another computer.

## Network ports

| Port | Protocol | Used by |
|---|---|---|
| 8080 | TCP | ProSim web server (instructor station) |
| 8091 | TCP | ProSim data stream read by the splitter |
| 8092 | TCP | IOCP server (SIOC and ProSim) |
| 8099 | TCP | SIOC IOCP clients (both disabled) |
| 9902 | UDP | PromSim_UDP_Receiver listens |
| 9910 | UDP | Splitter sends from this port |
| 9920 | UDP | Overhead Arduino and stick shaker Pi listen |
| 7784 | UDP | SendReboot and SendShutdown |
| 13135 | UDP | Declared in the Arduino sketches as the local port; not used |

> Check: some files still use the home network's 192.168.1.x range: the earlier display sketch (192.168.1.205), SendReboot and SendShutdown (192.168.1.90), and the SIOC screenshot (192.168.1.200). The overhead sketch also declares a target address of 192.168.2.111, which no listed device has; it never sends.

## Serial ports

| Port | Device | Settings |
|---|---|---|
| COM4 | CP Flight equipment | |
| COM7 | Flight Illusion instruments | 38400, N, 8, 1 |

The saved ProSim configuration also lists generic ports on other COM numbers and a Matrix Orbital display (serial 0); v012 does not record which are in use. The *Required hardware* list in ProSim names the Matrix Orbital screen at COM4, the port also given to CP Flight.

## USB

- Older USB cables have caused errors. Use known-good USB 2.0 or 3.0 cables.
- A single USB cable connects the primary PC to a hub inside the shell. This reduces the chance of drivers being reinstalled or SIOC devices needing to be bound again.
- The Leo Bodnar boards run firmware that lets their names be changed, so they can be told apart.
- The overhead BU0836 board is noted as named `386-A`, to be checked: the drawing shows both an upper and a lower board with an `-A` suffix.
- A new Leo Bodnar BU0836A with a `_5` suffix was added for the ATC pad.
- The CDU PC uses a powered hub in the lower MIP for the two USB to VGA adapters.
- The CAN bus controller often disappears from Windows USB until it is powered and being driven by ProSim.
