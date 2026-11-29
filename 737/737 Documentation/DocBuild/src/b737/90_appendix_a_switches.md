# Appendix A - Overhead switch inputs {-}

Generated from `Prosim Settings/config.xml` (ProSim function and port) and `737-Overhead-wiring-011.docx` (chart pin and label). On the FDS board the wiring chart numbers pins from 1 and ProSim numbers ports from 0, so **chart pin = ProSim port + 1**. A blank cell means that source has nothing for that port. Where the two names do not describe the same switch, check the wiring before relying on either.

> Inputs that the ProSim configuration maps to more than one function: 101 (Lights Strobe On / Wing Anti-Ice On), 107 (Outflow valve Open / Outflow valve Close).

| ProSim port | Chart pin | ProSim function | Wiring chart label |
|---|---|---|---|
| 0 | 1 | Elec Pnl DC TR2 | ELEC PANEL DC TR2 |
| 1 | 2 | Elec Pnl DC TEST | ELEC PANEL DC TEST |
| 2 | 3 | Elec Pnl DC STBY PWR |  |
| 3 | 4 | Elec Pnl DC TR1 | ELEC PANEL DC TR1 |
| 4 | 5 | Elec Pnl DC TR3 | ELEC PANEL DC TR3 |
| 5 | 6 | Elec Pnl DC BAT BUS | ELEC PANEL DC STBY PWR |
| 6 | 7 | Elec Pnl DC BAT | ELEC PANEL DC BAT BUS |
| 7 | 8 | Elec Pnl DC AUX BAT | ELEC PANEL DC BAT |
| 8 | 9 | Yaw damper On | Yaw Damper |
| 9 | 10 | Display source All on 2 | SOURCE ALL ON 2 |
| 10 | 11 | FMC Both on R | FMC R |
| 11 | 12 | Display source All on 1 | SOURCE ALL ON 1 |
| 12 | 13 | Display source Auto | SOURCE AUTO |
| 13 | 14 | IRS Both on L | IRIS L |
| 14 | 15 | FMC Both on L | FMC L |
| 15 | 16 | IRS Both on R | IRIS R |
| 16 | 17 | No Smoking On | NO SMOKING ON |
| 17 | 18 | Emer Exit Lights On | EMER EXIT LIGHTS |
| 19 | 20 | Display Control Panel Both on 2 |  |
| 20 | 21 | Seatbelt On | SEATBELT ON / CONTROL BOTH 2 |
| 21 | 22 | Display Control Panel Both on 1 | CONTROL BOTH 1 |
| 22 | 23 | No Smoking Off | NO SMOKING OFF |
| 23 | 24 | Seatbelt Off | SEATBELT OFF |
| 24 | 25 | Ground Power On | GRD PWR |
| 25 | 26 | Bus transfer switch Auto | GEN BUS AUTO |
| 26 | 27 | Attend Pushed | ATTEND |
| 27 | 28 | Ground call On | GROUND CALL |
| 28 | 29 | Alt horn cutout Pushed | ALT HORN CUTOUT |
| 31 | 32 | Vocie recorder test Pushed | CVR TEST |
| 32 | 33 | GEN 2 On | GEN 2 ON |
| 33 | 34 | APU GEN 2 Off | APU GEN 2 OFF |
| 34 | 35 | APU GEN 2 On | APU GEN 2 ON |
| 35 | 36 | APU GEN 1 Off | APU GEN 1 OFF |
| 36 | 37 | GEN 2 Off | GEN 2 OFF |
| 37 | 38 | GEN 1 Off | GEN 1 OFF |
| 38 | 39 | GEN 1 On | GEN 1 ON |
| 39 | 40 | APU GEN 1 On | APU GEN 1 ON |
| 40 | 41 | Pneumatic Isolation switch Open | PNEUMATIC ISOLATION VALVE OPEN |
| 41 | 42 | Pack 2 Off | PACK 2 OFF |
| 42 | 43 | Pack 1 Off | PACK 1 OFF |
| 43 | 44 | Pack 1 High | PACK 1 HIGH |
| 44 | 45 | Pack 2 High | PACK 2 HIGH |
| 45 | 46 | OVHT test On | OVHT TEST |
| 47 | 48 | Pneumatic Isolation switch Close | PNEUMATIC ISOLATION VALVE CLOSE |
| 48 | 49 | APU switch Start | APU START |
| 49 | 50 | Light Main Retract L Off | RETRACTABLE L |
| 50 | 51 | Lights Runway turnoff L On | RUNWAY TURNOFF L |
| 51 | 52 | Light Main Retract R Off | RETRACTABLE R |
| 52 | 53 | Light Main Fixed L Off | FIXED L |
| 53 | 54 | Lights Runway turnoff R On | RUNWAY TURNOFF R |
| 54 | 55 | Light Main Fixed R Off | FIXED R |
| 55 | 56 | APU switch Off | APU OFF |
| 57 | 58 | Fuel Right Fwd On | FWD 2 |
| 58 | 59 | Fuel Center Right On | FUEL CENTER R |
| 59 | 60 | Crossfeed On | CROSS FEED ON |
| 60 | 61 | Fuel Center Left On | FUEL CENTER L |
| 61 | 62 | Fuel Right Aft On | AFT 2 |
| 62 | 63 | Fuel Left Aft On | AFT 1 |
| 63 | 64 | Fuel Left Fwd On | FWD 1 |
| 64 | 65 | Window heat test PWR TEST | WINDOW HEAT POWER TEST |
| 65 | 66 | Window heat FWD L On | WINDOW HEAT L FWD |
| 66 | 67 | Window heat Side L On | WINDOW HEAT L SIDE |
| 67 | 68 | Window heat FWD R On | WINDOW HEAT R FWD |
| 68 | 69 | Probe heat B On | PROBE B |
| 69 | 70 | Probe heat A On | PROBE A |
| 70 | 71 | Window heat test OVHT | WINDOW HEAT OVHT |
| 71 | 72 | Window heat Side R On | WINDOW HEAT R SIDE |
| 72 | 73 | VHF NAV Both on 2 | VHF Nav Both on 2 |
| 73 | 74 | VHF NAV Both on 1 | VHF Nav Both on 1 |
| 74 | 75 | Alternate flaps Arm | Alt Flaps ARM (covered) / Alt Flaps Down |
| 75 | 76 | Flt Ctrl B B On | Stby Rud B |
| 76 | 77 | Flt Ctrl A A On | Stby Rud A |
| 77 | 78 | Alternate flaps ctrl Down |  |
| 78 | 79 | Spoiler A On | Spoiler A |
| 79 | 80 | Spoiler B On | Spoiler B |
| 80 | 81 | Elec Pnl AC GEN1 | ELEC PANEL AC GEN 1 |
| 81 | 82 | Elec Pnl AC STBY PWR | ELEC PANEL AC STBY PWR |
| 83 | 84 | Elec Pnl AC GRD PWR | ELEC PANEL AC GRD PWR |
| 84 | 85 | Elec Pnl AC INV | ELEC PANEL AC INV |
| 85 | 86 | Elec Pnl AC APU GEN | ELEC PANEL AC APU GEN |
| 86 | 87 | Elec Pnl AC TEST | ELEC PANEL AC TEST |
| 87 | 88 | Elec Pnl AC GEN2 | ELEC PANEL AC GEN 2 |
| 88 | 89 | Disconnect 2 Normal | DISCONNECT 2 NORMAL |
| 89 | 90 | Standby power switch Auto |  |
| 90 | 91 | Disconnect 1 Normal | DISCONNECT 1 NORMAL |
| 91 | 92 | Equip cooling exhaust Alternate |  |
| 92 | 93 | Equip cooling supply Alternate |  |
| 93 | 94 | Galley On | GALLEY |
| 94 | 95 | Battery switch On | BAT (Master) |
| 95 | 96 | Elec maint Pushed | ELECT MAINT |
| 96 | 97 | Eng Anti-Ice 1 On | ENG ANTI-ICE 1 |
| 97 | 98 | Hyd ELEC1 On | HYD PUMPS B ELEC 1 |
| 98 | 99 | Hyd ENG2 On | HYD PUMPS B ENG 2 |
| 99 | 100 | Recirc Fan R Auto | R RECIRC FAN AUTO |
| 100 | 101 | Hyd ELEC2 On | HYD PUMPS A ELEC 2 |
| 101 | 102 | Lights Strobe On / Wing Anti-Ice On | WING ANTI-ICE |
| 102 | 103 | Eng Anti-Ice 2 On | ENG ANTI-ICE 2 |
| 103 | 104 | Hyd ENG1 On | HYD PUMPS A ENG 1 |
| 104 | 105 | Bleed 2 On | BLEED 2 |
| 105 | 106 | Pressurization Man | PRESSURIZATION MAN |
| 106 | 107 | Pressurization Altn | PRESSURIZATION ALTN |
| 107 | 108 | Outflow valve Open / Outflow valve Close |  |
| 108 | 109 | Bleed APU On | BLEED APU |
| 109 | 110 | Lights Wheel well On | WHEEL WELL |
| 110 | 111 | Pressurization Auto | PRESSURIZATION AUTO |
| 111 | 112 | Bleed 1 On | BLEED 1 ON |
| 112 | 113 | Start 2 CONT | ENGINE START CONT (2) |
| 113 | 114 | Start 1 GRD | ENGINE START OFF (1) |
| 114 | 115 | Start 1 Off | ENGINE START GRD (1) |
| 115 | 116 | Start 1 CONT | ENGINE START CONT (1) |
| 116 | 117 | Start 2 FLT | ENGINE START FLT (2) |
| 117 | 118 | Start 2 GRD | ENGINE START GRD (2) |
| 118 | 119 | Start 1 FLT | ENGINE START FLT (1) |
| 119 | 120 | Start 2 Off | ENGINE START OFF (2) |
| 120 | 121 | Ignition select Left | ENGINE START L |
| 121 | 122 | Ignition select Right | ENGINE START R |
| 122 | 123 | Lights Taxi On | TAXI |
| 123 | 124 | Lights Anti collision On | ANTI COLLISION |
| 124 | 125 | Lights Wing On | WING |
| 125 | 126 |  | POSITION STROBE AND STEADY |
| 126 | 127 | Lights Position On | POSITION STEADY |
| 127 | 128 | Lights Logo On | LOGO |
