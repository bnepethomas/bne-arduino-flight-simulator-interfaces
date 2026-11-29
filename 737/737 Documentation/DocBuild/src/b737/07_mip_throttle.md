# MIP, CP Flight and throttle quadrant

## CP Flight equipment

The CP Flight equipment connects by USB at the MCP. DIN leads daisy-chain from there to the captain and first officer EFIS panels, the main MIP board and the centre pedestal. **ProSim MCP must be running** for the MCP and EFIS to work.

![CP Flight daisy chain](diagrams/cpflight_chain.svg)

> Do not mix power adapters. The polarity of the 6 V connector differs between the MCP and the other CP Flight modules: on the MCP737 the outer ring is positive (centre negative); on the other devices the centre is positive. Adapters that look identical can differ by product and production batch.

The flood light potentiometer on the CP panel is electrically separate from the other CP Flight equipment. It is extended to a dimmer on the forward overhead that drives the flood light; the cable runs up the rear wall on the captain's side.

CP Flight's manuals for the MCP737EL, EFIS, MCPEX1 expansion board, MIP737 board and radios are in the `MIP` folder. Which functions each simulator package supports is shown in Appendix F.

## Master caution and fire warning switches

The two outer pins of the four-pin terminal on each switch are the contacts: one wire of both switches goes to the common pin, and the other wire of each goes to its own pin. The two-pin terminal is the lamp; observe the polarity shown on the sticker on its side.

| Connection | Captain | First officer |
|---|---|---|
| Switch common | 6 | 59 |
| Fire warning switch | 5 | 58 |
| Master caution switch | 4 | 57 |
| Lamp common cathode | 1 and 2 | 51 and 52 |
| Master caution lamp anode | 9 | 59 |
| Fire warning lamp anode | 10 | 60 |

Reference: `http://www.flyengravity.com/forum/viewtopic.php?t=783`

## Six pack and AFDS (Fly Engravity)

![Six pack annunciator wiring colours](images/sixpack-colours.png#h120)

![AFDS module wiring](images/sixpack-afds-wiring.png#h160)

- The LEDs on the AFDS board run from a separate 12 V supply; a 1 A adapter is enough.
- The CP Flight board outputs only switch the small relays on the AFDS board, so any interface giving 2 to 12 V can drive it without resistors.
- The 12 V input powers the board logic. The 12 V backlight input powers the backlight LEDs behind the "1", "2" and "test" legends, so the backlight can be switched or dimmed separately.

## Throttle quadrant

The Revolution Simproducts motorised throttle quadrant has its own USB cards and a 12 V supply (for the parking brake light and backlighting). It is run by the RevSim software and by SIOC, using the script `throttlePROSIM_V17.ssi`.

| Item in `737 Configurations/Throttle Quadrant` | Contents |
|---|---|
| `B737 NG MOTORIZED THROTTLE SETUP MANUAL_V33.pdf` | Setup manual, version 3.3 |
| `SimRevolutionTQ/Revsim Card Manual v1.2.pdf` | Controller card software and axis calibration |
| `SimRevolutionTQ/*.ssi` | SIOC scripts: ProSim, Project Magenta and Sim-Avionics versions |
| `SimRevolutionTQ/USB_Troubles.pdf` | USB power saving fix |
| `setup_1.8.0.0.exe`, `Sioc_37B1.zip` | Installers |
| `TQCalibration.mov` | Calibration video |

The card manual says the quadrant is calibrated at the factory; recalibrate only if needed, with the RevSim calibration utility and the 12 V supply connected.

> Check: the copy of `throttlePROSIM_V17.ssi` in `Prosim Settings` differs from the one in the throttle quadrant folder.

## SIOC

SIOC drives the Open Cockpits cards: the brake pressure and flap gauges and the autothrottle.

![SIOC main window](images/sioc-main.jpg#h130)

![SIOC device configuration](images/sioc-devices.jpg#h120)

Settings from `Prosim Settings/sioc.ini`:

| Setting | Value |
|---|---|
| IOCP server port | 8092 |
| Script | `.\throttlePROSIM_V17.ssi` |
| `USBServos` | index 2, device 9 |
| `USBDCmotor` | index 1, device 22 |
| `USBAnalogic` | index 1, device 22 |

The file also keeps earlier device numbers written by SIOC's automatic configuration; the last entries are the ones in the table.

Device numbers are tied to the USB port. If SIOC shows one device or none, follow Fault finding.

## Hardware still to be tested

The only input board moved to the new computer was BU0836X_2, now mapped to FSUIPC axes. The autopilot disconnect, trim up, trim down and radio buttons still need testing from Prepar3D; at worst a new switch input card is needed, which means removing the captain's back panel and moving the cockpit to the middle of the room.
