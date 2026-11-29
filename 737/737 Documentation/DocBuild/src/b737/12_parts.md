# Parts, suppliers and background

## Knobs

Boeing knob types and the quantity of each.

![Knob types and quantities](images/knobs.png)

## Supplier price comparison

Prices gathered when the cockpit was being planned; they are historical. E = euro, gbp = pounds, cad = Canadian dollars; unmarked figures have no currency recorded.

| Item | Fly Engravity | SimWorld | glb | Flight Deck Solutions | Open Cockpits |
|---|---|---|---|---|---|
| Forward overhead panel | 549E | | 485gbp | 1800cad | |
| Forward overhead panels and frame | | 617E | | Frame only 450cad | |
| MCP | 999E | | | | |
| MCP EL | 499E | | | | |
| Six pack recall | 79.95 | | | | |
| AFDS | | | | 60cad | |
| MIP interface board | 199 | | | | |
| Clipboard | | | 35gbp | | |
| Landing gear lever | 199E | | 139gbp | 280cad | 134E |
| Tiller | | | | | 182E |
| MIP frame, central | | 105.9E | | | |
| MIP frame, lower | | 73.17E | | | |
| MIP frame, first officer | | 121.95E | | | |
| MIP frame, captain | | 121.95E | | | |
| MIP annunciators | | 27.64E | | | |
| Switches for overhead and other panels | 289E (toggle) | | | | |
| Audio panel pair | 399E | | | 350cad each | |
| EFIS Pro | 299E | | | | |
| EFIS | 199E | | | | |
| Master caution switch | 41E | | | | |
| Fire warning switch | 41E | | | | |
| Dzus replica fasteners | | 10 for 5E | 8 for 6.5gbp | | |
| 128 input card for overhead | | | | 250cad | |

Notes from buying:

- The panel hole sizes dictated SimWorld switches for the forward overhead: ordinary switches do not clear in several positions.
- Open Cockpits annunciators are better finished than SimWorld's, which need black paint round the edges.
- Also bought or noted: seat cushions, glareshields, J-rails for the seats from RevSim, and the CP Flight kit.

## Choice of avionics software

FSUIPC is a general interface to the flight simulator but does not provide every input and output a cockpit needs. The cockpit combines hardware from several makers (Flight Deck Solutions, Fly Engravity, RevSim, Open Cockpits), so the avionics software has to handle all of them. The candidates were Project Magenta, Sim-Avionics and ProSim737; **ProSim737** is what is used. The Sim-Avionics user manual remains in the folder.

## Reference documents

| File | Contents |
|---|---|
| `b737fom.pdf` | Boeing 737 flight manual (Continental, 2002) |
| `FDS/FDS-SYS-MAN-V5.pdf` | FDS interface board user guide |
| `MIP/*.pdf` | CP Flight operation manuals |
| `Sim-Avionics/FSUIPC Help.pdf` | Introduction to FSUIPC offsets |
| `SimAvionics-Usernamual.pdf` | Sim-Avionics user manual |
| `B737NG-SYS-Config-Jan0808-1.doc` | Earlier FDS overhead wiring chart (SYS board socket pins) |
