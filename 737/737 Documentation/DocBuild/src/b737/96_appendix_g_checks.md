# Appendix G - Points to check {-}

## To confirm on the cockpit

| # | Point | Chapter |
|---|---|---|
| 1 | Which arrangement is in use: Sim16 plus Sim15, a single primary PC, or the new computer? Start-up order, roles and addresses depend on it | 2, 3 |
| 2 | ProSim and SIOC versions (1.45 queried; SIOC 4.5B1 on screen, 5.0B5 in the notes) | 3 |
| 3 | Which display is primary on the MIP PC (3 in the notes, 1 in the screenshot), and the current display window positions | 4 |
| 4 | Which ProSim `config.xml` is live, and why its simulator setting is MSFS | 6 |
| 5 | Addresses on 192.168.1.x, and the target 192.168.2.111 in the overhead sketch | 5 |
| 6 | Which COM port the Matrix Orbital display uses (listed at COM4, as is CP Flight), and which other COM ports are in use | 5 |
| 7 | Name of the overhead BU0836 board (`386-A`) | 5 |
| 8 | Which board and axis each dimmer uses | 6 |
| 9 | Which of the two `throttlePROSIM_V17.ssi` files is current | 7 |
| 10 | Arduino board type, and the use of pin 10 beside the Ethernet shield | 9 |

## Disagreements between the sources

| # | Point |
|---|---|
| 11 | ProSim maps both outflow valve switches, open and close, to FDS input 107 (Appendix A) |
| 12 | ProSim maps both *Lights Strobe On* and *Wing Anti-Ice On* to FDS input 101 (Appendix A) |
| 13 | The wiring chart gives chart pin 75 for both *Alt Flaps ARM* and *Alt Flaps Down* |
| 14 | ProSim maps *Right Inboard* and *Right Outboard* brightness to the same axis, 256 (Appendix C) |
| 15 | `Values_Used_in_Splitter.txt` gives LED 4 for reverser 1, which it also gives to a slat; the splitter and sketch use LED 7 |
| 16 | The splitter sends the IRS display messages but the sketch ignores them |
| 17 | Several wiring chart labels do not match the ProSim function on the same pin, for example around the engine start switch positions (Appendices A and B) |
| 18 | ProSim maps the engine low oil pressure lamps and the flight control low pressure lamps to the same outputs, 0 and 1 (Appendix B) |

## What was not carried over from v012

| v012 content | Reason |
|---|---|
| Router, wireless and Windows passwords | Left out on purpose; keep them privately |
| Full ProSim configuration listing | The file is in `Prosim Settings`; its mappings are in Appendices A to C |
| Rotary encoder example sketch and Arduino interrupt tables | General Arduino reference material |
| CP Flight and Sim-Avionics compatibility text, FDS product description, Sim-Avionics price list | Suppliers' text; the manuals are in the folder |
| Blank support matrix and empty headings | No content |
