# Home-written software

Off-the-shelf software and native drivers are used wherever possible. The overhead Arduino and the stick shaker are the exceptions: a small Windows program reads ProSim's data stream and sends them what they need by UDP. UDP keeps the load on the Arduino low, and neither side has to keep a connection or stay synchronised.

![Overhead data flow](diagrams/overhead_data_flow.svg)

## ProSim splitter

`C# Code/ProSimSplitter` - a C# console program (.NET Framework 4.0, Client Profile).

- Connects to ProSim on `127.0.0.1:8091`, so it runs on the ProSim PC. It tries again after a second if the connection fails.
- Reads one line at a time in the form `NAME = value`; lines that are not three words are ignored.
- Sends `message=value` by UDP from port 9910 to the Arduino (192.168.2.205:9920), and the stick shaker value to 192.168.2.206:9920.
- The addresses are fixed in the source.

| ProSim variable | Message | Meaning |
|---|---|---|
| `I_OH_...` annunciators | `I00` to `I63` | One LED on or off (Appendix D) |
| `N_OH_FLIGHT_ALT` | `PD1` | Flight altitude, padded to 8 characters |
| `N_OH_LAND_ALT` | `PD2` | Landing altitude, padded to 8 characters |
| `B_PRESSURISATION_DISPLAY_POWER` | `PD1`, `PD2` | 0 blanks both displays |
| `B_PRESSURISATION_DASHED` | `PD1`, `PD2` | 1 shows dashes |
| `B_STARTER_PB_SOLENOID_1`, `_2` | `S01`, `S02` | Push the starter switch back |
| `B_OVERHEAD_BACKLIGHT_MASTER` | `R06` | Backlight relay |
| `N_IRS_DISP_LEFT`, `_RIGHT` | `OL1` | IRS latitude and longitude text |
| `I_OH_IRS_ENT_KEY`, `I_OH_IRS_CLR_KEY` | `OL2` | IRS ENT and CLR legends |
| `B_STICKSHAKER` | `I01` to the Pi | Stick shaker on or off |

`Values_Used_in_Splitter.txt` is the working list of variables and LED numbers; `Values_Returned_From_Prosim.txt` is a capture of ProSim's data stream (August 2016), useful for finding variable names.

## Overhead Arduino

`737 Arduino Sketches/_737-Overhead-Arduino` - version `20161231a`.

| Setting | Value |
|---|---|
| IP address | 192.168.2.205 |
| MAC address | A9:E7:3E:CA:34:1F |
| Listens on | UDP 9920 |
| Serial monitor | 115200 baud |
| Libraries | LedControl, Ethernet, TM1637Display, Servo, Wire |

| Pins | Connection |
|---|---|
| 4 (data), 6 (clock), 5 (load) | MAX7219 chain for the flight altitude (device 0) and landing altitude (device 1) displays |
| 8 (data), 10 (clock), 9 (load) | MAX7219 for the individual LEDs and LE devices |
| 2 (CLK), 3 (DIO) | TM1637 display |
| 13, 12 | Starter 1 and starter 2 servos |
| 7 | Backlight relay |
| 11 | Spare relay |
| I2C, address 0x3C | IRS OLED character display |

> Check: the sketch does not say which board it is for; using pins 12 and 13 beside an Ethernet shield suggests a Mega 2560. Pin 10, used here as the LED clock, is also the usual chip select of an Ethernet shield.

### Behaviour

- At start-up each servo moves from rest (60) to push (200) and back, the two relays are pulsed, and the OLED shows `ENT  CLR` and `N0000  W0000`.
- `Inn=0` or `Inn=1` switches LED *nn*.
- `PD1=text` and `PD2=text` write the two altitude displays.
- `S01=1` or `S02=1` moves that servo to push; it returns to rest after 5 seconds.
- `R06=1` drives pin 7 high, any other value low.
- Any other message is ignored. That includes the IRS display messages `OL1` and `OL2`: the 20161231a version stopped processing OLED updates to track down a freeze.

### Loading

The Arduino has needed to be connected through a USB hub to load new code.

### Known problem

The Arduino has stopped responding, typically in mid-flight. Resetting it recovers it.

## Earlier display and servo sketch

`737 Arduino Sketches/737 7Seg and Stepper/bne-udp-7Seg-Servo_Rx_20160707a` is an earlier test arrangement, not matched to the present splitter: address 192.168.1.205, UDP 9920, a TM1637 display (pins 8 and 9), starter servos on pins 13 and 12, an APU relay on pin 7, and long message names such as `LAND_ALT=`, `STARTER_1_SOLENOID=`, `AC_POWER=` and `DC_POWER=`.

## PromSim_UDP_Receiver

`C# Code/PromSim_UDP_Receiver` listens on UDP 9902 and passes each packet to ProSim on `127.0.0.1:8091`. It was written for encoder movements sent by the Arduino; the present sketch sends none.

## Reboot and shutdown senders

Each of these console programs sends one UDP packet.

| Program (folder in `C# Code`) | Sends | To |
|---|---|---|
| `SendReboot` | `999=Reboot` | 192.168.1.90:7784 |
| `SendShutdown` | `999=ShutdownAndHalt` | 192.168.1.90:7784 |
| `SendRebootShaker` | `999=Reboot` | 192.168.2.206:9920 |
| `SendShutdownShaker` | `999=ShutdownAndHalt` | 192.168.2.206:9920 |

> Check: no device at 192.168.1.90 is described in the 737 files.
