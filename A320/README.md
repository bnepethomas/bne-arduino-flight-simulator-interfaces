# A320 Cockpit

Built around the WinCtrl (WinWing) A320 half cockpit.

## WinCtrl devices

Support was checked on 2026-12-05 from published pages and reviews. Nothing here has been tested on this cockpit.

| Device | Fenix A320 (MSFS): SimAppPro | Fenix A320 (MSFS): MobiFlight profile | ToLiss (X-Plane): SimAppPro |
|---|---|---|---|
| MCDU (Captain) | Supported | Yes | Supported |
| FCU | Supported | Yes | Supported |
| EFIS | Supported | Yes | Not confirmed |
| RMP | Supported | Yes | Supported (one article says through a WinCtrl plugin) |
| TCAS | Supported | Yes | Supported |
| ECAM | Supported | Yes | Supported |
| NWS tiller | Supported | Button and lighting; assign the steering axis in the sim | Supported |
| URSA Minor 32 throttle | Supported | Yes | Supported |
| PAC (speed brake, flaps, parking brake, rudder trim) | Supported; connects through the throttle | Yes | Supported |
| AGP (clock, gear and auto brake panel) | Not confirmed | Yes | Not confirmed |

## SimAppPro support for other aircraft

WinCtrl's own support list did not load, so check the supported aircraft list inside SimAppPro. DCS and Prepar3D are listed as SimAppPro platforms generally, but nothing found confirms these Airbus panels work there.

| Device | Other MSFS aircraft named | Other X-Plane aircraft named |
|---|---|---|
| MCDU | FlyByWire, FSLabs A321 | |
| FCU, EFIS | FlyByWire, FSLabs A321 | FlightFactor A320 (EFIS) |
| RMP | FlyByWire, iniBuilds | FlightFactor A320 |
| TCAS | iniBuilds | FlightFactor A320 |
| ECAM | FSLabs A321, iniBuilds | FlightFactor A320 |
| NWS tiller, throttle, PAC | FlyByWire, FSLabs A321, iniBuilds | |
| AGP | FSLabs A321, FlyByWire (only a backlight fix mentioned) | |

- AGP: release notes say the DATE button and the GPS and RUN switches are not supported yet because the aircraft does not provide them.

## Software notes

- With Fenix, try SimAppPro on its own first. MobiFlight is the fallback, and may be needed for the AGP.
- MobiFlight (v11 or later) and SimAppPro cannot both drive the MCDU. SimAppPro must be fully closed when MobiFlight has it.
- A review says the PAC lighting sync and vibration need SimAppPro running.
- A review says the RMP needs WinCtrl software running in the background.
- The MobiFlight profile bundle covers the Fenix only.

## Software costs

Looked up on 2026-12-05. None of these are confirmed current official store prices. Prices are in US dollars except ProSim, and exclude local tax and currency conversion. The PC, display screens and further hardware are not included.

| Option | Simulator | A320 add-on | Total |
|---|---|---|---|
| MSFS 2024 + FlyByWire A32NX | $69.99 | Free | about $70 |
| MSFS 2024 + Fenix (A320 only) | $69.99 | $67.17 | about $137 |
| MSFS 2024 + Fenix (A319, A320, A321) | $69.99 | $120.90 | about $191 |
| X-Plane 12 + ToLiss A320neo | $79.99 | $89.99 | about $170 |
| ProSim A320 | Also needs a simulator for the outside view | €1,500 (about €1,785 with VAT), plus about €99–120 a year for updates | €1,500 or more |

- The Fenix prices may predate its Version 3 release. The MSFS price is from an older Steam listing.
- X-Plane 12 has been seen at $59.99 from resellers.
- The ToLiss A321 is $89.99, and its neo add-on is a further $29.95.
- MobiFlight is free. SimAppPro is WinCtrl's own software for its hardware.
- MobiFlight documentation lists ProSim A320 support for the WinCtrl MCDU. ProSim support for the other panels is not confirmed.

## 2D display panels (MSFS 2024)

Looked up on 2026-12-05 from guides and forum posts. Not tested on this cockpit. To pop a supported cockpit display out into its own window, hold Right Alt and left-click it, then drag it to another monitor.

| Aircraft | 2D displays | Known catches |
|---|---|---|
| Fenix A320 | Right Alt-click pop-outs. Also has a built-in external MCDU, and V3 was announced with an EFB for a tablet or second screen. | A March 2026 forum thread reports displays failing to appear after a sim update. |
| FlyByWire A32NX | Right Alt-click pop-outs. | FlyByWire says pop-out doesn't work for some screens and puts that down to MSFS. |
| ProSim A320 | Believed to draw its own display windows. Not checked. | The most expensive option. |

- The Captain's PFD and ND and the upper and lower ECAM need their own monitor or monitors.
- Pop Out Panel Manager (free) saves and restores window layouts. A forum post says it isn't fully supported with Fenix.
- GlassOut (paid) is an alternative aimed at reducing the frame rate cost of native pop-outs. Check that it supports the chosen aircraft first.
- Clickable flat versions of the overhead or pedestal panels have not been researched.

## Sources

- [How do I pop out cockpit displays in MSFS?](https://flyawaysimulation.com/ask/answers/pop-out-cockpit-instruments-microsoft-flight-simulator/)
- [MSFS forums: Fenix A320 pop-up windows](https://forums.flightsimulator.com/t/fenix-a320-pop-up-windows/622204)
- [MSFS forums: black displays in Fenix A320](https://forums.flightsimulator.com/t/black-displays-in-fenix-a320/759928)
- [MSFS forums: Pop Out Panel Manager](https://forums.flightsimulator.com/t/msfs-pop-out-panel-manager-with-touch-panel-support/460613?page=53)
- [MSFS forums: GlassOut](https://forums.flightsimulator.com/t/glassout-no-more-pop-out-panel/766135)
- [Flightsim.to: External MCDU Fenix A320](https://flightsim.to/addon/110063/external-mcdu-fenix-a320)
- [Windows Forum: Fenix A320 V3 update](https://windowsforum.com/news/fenix-a320-v3-free-update-for-msfs-2020-and-2024-rebuilt-flight-model-fms-and-ecam.448965/?amp=1)
- [FlyByWire: A32NX known issues](https://docs.flybywiresim.com/aircraft/support/known-issues/known-issues-a32nx/)
- [Threshold: Fenix A320 lineup pricing](https://thresholdx.net/fnx3203311/)
- [Steam: Microsoft Flight Simulator 2024](https://store.steampowered.com/app/2537590/)
- [Sporty's: X-Plane 12](https://www.sportys.com/x-plane-12-flight-simulator-software.html)
- [X-Plane.org Store: ToLiss A320neo](https://store.x-plane.org/Airbus-A320-Neo-by-Toliss-XP12-and-XP11_p_1717.html)
- [X-Plane.org Store: ToLiss A321](https://store.x-plane.org/Airbus-A321-XP12-by-Toliss_p_1632.html)
- [ProSim shop: ProSimA320](https://shop.prosim-ar.com/prosima320.html?dir=asc&mode=list&order=price)
- [Soar by Wire: ProSim licence change](https://soarbywire.wordpress.com/2024/03/17/prosim-change-of-user-license-agreement/)
- [simFLIGHT: SimAppPro 1.16.90 and 1.16.91 notes](https://www.simflight.com/2026/03/13/winctrl-simapppro-recent-major-update-v1-16-90-v1-16-91/)
- [MSFS Addons: 32 TCAS launch](https://msfsaddons.com/2026/04/15/winctrl-launches-the-32-tcas-panel-squawk-codes-and-tcas-control-in-physical-hardware-for-77-50/)
- [Cruiselevel: TCAS, RMP and ECAM review (German)](https://cruiselevel.de/review-winctrl-32-tcas-32-rmp-und-32-ecam/)
- [Flight Simulator Lab: 32 PAC Metal](https://flightsimulatorlab.com/gear/winwing-32-pac-metal/)
- [WinCtrl: SimAppPro page](https://eu.winctrl.com/view/simapppro.html)
- [Complete WinCtrl MobiFlight bundle for Fenix A32X](https://flightsim.to/addon/105600/complete-winctrl-mobiflight-bundle-for-fenix-a32x)
- [MobiFlight documentation: WinCtrl CDU](https://docs.mobiflight.com/game-controllers/winctrl/winctrl-cdu/)
- [simFLIGHT: 32 NWS tiller launch](https://www.simflight.com/2026/06/30/winctrl-launches-32-nws-full-scale-airliner-tiller-flight-simulation/)
- [simFLIGHT: 32 RMP review](https://www.simflight.com/2026/06/21/winctrl-32-rmp-review/)
- [MSFS Addons: URSA Minor 32 throttle and 32 PAC review](https://msfsaddons.com/2026/11/16/winctrl-ursa-minor-32-throttle-metal-32-pac-metal-review-when-in-doubt-add-thrust/)
- [CockpitForge: MCDU aircraft compatibility](https://cockpitforge.com/blog/winwing-winctrl-mcdu-compatible-aircraft-msfs-xplane)
