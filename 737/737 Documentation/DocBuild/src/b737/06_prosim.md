# ProSim configuration

## Configuration files

| File in `Prosim Settings` | Notes |
|---|---|
| `config.xml` | Used as the reference for this document: the most complete |
| `Primary Computer/config.xml` | Same except the Matrix Orbital port of *Electric Panel* (10 instead of 6) and no *Stick shaker* mapping |
| `20160906.config.xml` | Earlier: no Flight Illusion or stick shaker mappings, *Electric Panel* on port 4 |
| `20160828_Dev_config.xml` | Development copy |
| `20160828_Lower_config.xml` | For the lower instance |

`C# Code/ProSimSplitter/config.xml` is another copy kept with the splitter.

> Check which of these matches the file now on the ProSim PC, and copy it back here after changes. The reference file has the simulator setting `MSFS`.

## Hardware in the reference configuration

| ProSim device | Identifier | Used for |
|---|---|---|
| FDS HIO 128/256 | serial `03EA000003AD` | Forward overhead switches and annunciators (Appendices A and B) |
| BU0836X_3 | DirectInput | Overhead selectors, IRS, cabin temperature, altitude encoders |
| BU0836A 3 | DirectInput | IRS keypad and LE devices test |
| 737YOKE-LE by ACE | DirectInput | Display brightness controls |
| IOCP, server 127.0.0.1:8092 | | Brake pressure and flap gauges (SIOC) |
| Generic driver, TCP port 8091 | | Values read by the splitter (starter solenoids, stick shaker) |
| Flight Illusion, COM7 | | Standby speed instrument |
| CP Flight | enabled | MCP and panels |
| Matrix Orbital | serial 0 | Electric panel display |

The individual mappings are in Appendix C.

## Gauge calibration

Both gauges are driven through IOCP.

| Brake pressure (psi), port 501 | Servo value |
|---|---|
| 0 | 903 |
| 1000 | 697 |
| 2000 | 435 |
| 3000 | 214 |
| 4000 | 173 |

| Flap position, port 500 | Servo value |
|---|---|
| 0 | 972 |
| 1 | 835 |
| 2 | 658 |
| 3 | 541 |
| 4 | 384 |
| 5 | 297 |
| 6 | 217 |
| 7 | 179 |
| 8 | 182 |

![ProSim system page of the lower instance](images/prosim-lower-system.jpg)

## Flight controls and FSUIPC

Remove all axis assignments from Prepar3D, then assign the controls in FSUIPC. Use the **Axes** tab with **Direct** calibration, calibrate there, and adjust the response slope to suit the hardware.

| Control | Board | Axis | Read by |
|---|---|---|---|
| Yoke roll | BU0836X_2 | X | FSUIPC |
| Yoke pitch | BU0836X_2 | Y | FSUIPC |
| Rudder pedals | BU0836X_2 | Z | FSUIPC |
| Left toe brake | BU0836X_2 | X rotation | FSUIPC |
| Right toe brake | BU0836X_2 | Y rotation | FSUIPC |
| Steering tiller | BU0836X_2 | Dial | FSUIPC |

The throttle axes are handled by the RevSim software. The rudder, elevator and aileron controls are shared between the two seats; the captain's toe brake signals pass through amplifiers.

### Dimmers

v012 lists these dimmers beside the analogue inputs without recording their board or axis:

| Area | Dimmers |
|---|---|
| Captain | Main panel, outboard DU, inboard DU, upper DU, lower DU, background, AFDS flood |
| First officer | Main panel, inboard DU, outboard DU |
| Overhead | Forward panel, forward circuit breaker, aft panel, control cabin, forward cabin, aft cabin |

The wiper switches are not working.
