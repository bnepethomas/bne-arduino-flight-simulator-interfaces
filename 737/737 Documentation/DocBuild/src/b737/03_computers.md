# Computers

## Machine roles

As recorded on 28 December 2016, and as used by the start-up sheet:

| Computer | Role | IP address |
|---|---|---|
| Sim16 | Prepar3D with WideFS (the primary P3D PC); TruView and the projectors | 192.168.2.210 |
| Sim15 | WideClient, ProSim and SIOC (the primary ProSim PC) | 192.168.2.200 |
| Sim5, the MIP PC | ProSim Display and ProSim Audio | 192.168.2.55 |
| CDU PC (Lenovo) | The two CDU displays | 192.168.2.56 |

> Check: v012 also lists ProSim, SIOC, the RevSim throttle software and the splitter under "Primary PC", and records an engine-sound problem "when using Sim15" as if Sim15 had also run Prepar3D.

## Software

| Software | Version recorded | Notes |
|---|---|---|
| ProSim737 | 1.45 (build dated 26 September 2015 in the screenshot) | v012 queries the version |
| SIOC (Open Cockpits) | 4.5B1 in the screenshots; v012 says 5.0B5 | Script `throttlePROSIM_V17.ssi` |
| RevSim throttle software | not recorded | |
| ProSim splitter | not versioned | Home-written, see Software |
| WideFS and WideClient | not recorded | Licensed FSUIPC add-on |
| TruView | not recorded | Needs its USB security key |

## Starting programs automatically

Press Win+R, enter `shell:startup`, and put shortcuts in the folder that opens.

| Computer | Shortcuts |
|---|---|
| CDU PC | Captain CDU, F/O CDU |
| MIP PC | ProSim Display for Captain, F/O, upper and lower; ProSim Audio (two: front and rear) |

![Startup folder on the display PC](images/display-startup-folder.png)

Each ProSim Display and ProSim Audio instance runs from its own folder, which holds its `config.xml`.

## Windows settings

### Sign in automatically

1. Sign in, open Start and run `netplwiz`.
2. Select the account and clear "Users must enter a user name and password to use this computer".
3. Enter the account password when asked, and confirm.

### Turn off notifications

Disable the Windows 10 action centre on the simulator PCs. Instructions: `http://www.howtogeek.com/244539/how-to-disable-the-action-center-in-windows-10/`

### USB power saving

For the throttle quadrant cards, set "USB selective suspend" to Disabled in the advanced power settings, and clear "allow the computer to turn off this device to save power" (`USB_Troubles.pdf`).

## Rear panel connections

### Sim15 when running ProSim and Prepar3D

The keyboard and mouse Bluetooth adapter is on a front port.

| Connector | Goes to |
|---|---|
| Top USB 2.0 | Main USB hub for the cockpit |
| USB 3.0 | Sound Blaster USB sound card |
| USB 3.0 | TruView security key |
| VGA, DVI | listed without a destination |
| DisplayPort (three) | Left, centre and right projectors |
| HDMI | Primary BenQ screen |
| Network port 1 | Not used |
| Network port 2 | Router |
| Orange sound socket | Logitech speakers, front |
| Green sound socket | Logitech speakers, subwoofer |

### Sim16

The keyboard and mouse Bluetooth adapter is on a front port.

| Connector | Goes to |
|---|---|
| USB 3.0 | Main USB hub for the cockpit |
| USB 3.0 | Sound Blaster USB sound card |
| USB 3.0 | TruView security key |
| DisplayPort (three) | Left, centre and right projectors |
| HDMI | Primary BenQ screen |
| Network port 1 | Router |
| Network port 2 | Not used |
| Blue sound socket | Logitech speakers, front |
| Green sound socket | Logitech speakers, subwoofer |
