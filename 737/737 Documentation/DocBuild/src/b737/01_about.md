# About the simulator

A Boeing 737-800 cockpit. The project was originally David Proud's and was picked up in 2011.

## About this document

This is the technical document for the simulator. It was written on 30 November 2026 from **Petes 737v012** (`737/Petes 737v012.odt`, dated June 2026), which is now frozen and kept unchanged as the record of that version. New information goes here.

Besides v012, the document draws on the other files in the `737` folder: the start-up sheet, the overhead wiring charts, the Arduino sketches, the Windows and Raspberry Pi programs, and the saved ProSim, display, audio and SIOC settings.

> Much of this information dates from 2016 and 2017, and the sources do not always agree. It has not been checked against the cockpit while writing this document. Items that need checking are noted where they occur and collected in Appendix G.

The router administrator login and the Windows account logins are deliberately left out; keep them somewhere private. The wireless passphrase is given in the network chapter.

## Main parts

| Part | Supplier or product |
|---|---|
| Avionics software | ProSim737 |
| Flight simulator | Prepar3D, with FSUIPC and WideFS |
| Visuals | Three projectors, warped with TruView |
| Main instrument panel and radios | Fly Engravity and CP Flight |
| Throttle quadrant | Revolution Simproducts (RevSim), motorised |
| Overhead | Flight Deck Solutions panel and FDS I/O board |
| Gauges and servos | Open Cockpits cards, Flight Illusion instruments |
| Analogue inputs | Leo Bodnar BU0836 USB boards |
| Home-built | Overhead Arduino, ProSim splitter program, stick shaker on a Raspberry Pi |

![System overview](diagrams/system_overview.svg)

![Cockpit hardware and the software that reads it](diagrams/cockpit_io.svg)

## Where the files are

All paths are below the `737` folder of the repository.

| Folder or file | Contents |
|---|---|
| `737 Documentation` | This document and the files that build it |
| `Petes 737v012.odt`, `Petes 737v011.docx` | Earlier versions of the notes |
| `737 Startup.odt` | Start-up and fault-finding sheet |
| `737-Overhead-wiring-011.docx` | Overhead wiring chart (the earlier chart is `737-Overhead-wiring.docx`) |
| `737 Arduino Sketches` | Overhead Arduino sketch and an earlier display and servo sketch |
| `C# Code` | ProSim splitter, UDP receiver, reboot and shutdown senders |
| `737 Python` | Stick shaker program for the Raspberry Pi |
| `Prosim Settings` | ProSim and SIOC configuration files and screenshots |
| `737 Configurations` | Display, audio and throttle quadrant settings and installers |
| `MIP`, `FDS`, `Sim-Avionics` | Suppliers' manuals |
| `737 Photos` | Reference photographs of real cockpits |
