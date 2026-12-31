using System.Globalization;
using System.Text;

namespace MSFSWinformsAutoCS
{
    // One sample of the simulator values the panel boards need, in real units. Filled from the
    // SimConnect data definition (Form1.cs) and turned into per-board UDP packets below.
    public sealed class SimSnapshot
    {
        public double AltitudeFeet;
        public double AirspeedKnots;
        public double VerticalSpeedFpm;
        public double RadarAltFeet;
        public double PitchDegrees;          // as the sim reports it (positive = nose down)
        public double BankDegrees;
        public double TurnRateDegPerSec;     // turn needle: degrees per second, right turn positive (3 = standard rate)
        public double SlipPercent;           // slip ball: percent of full deflection, -100 (left) to +100 (right)
        public double RotorRpmPct;
        public double EngineRpmPct;          // GENERAL ENG PCT MAX RPM (turbine speed)
        public double TorquePct;
        public double ElectricalLoadAmps;
        public double IttCelsius;
        public double OilTempCelsius;
        public double FuelGallons;
        public double N1Pct;
        public double OilPressurePsi;
        public double TransPressurePsi;
        public double TransTempCelsius;
        public double FuelPressurePsi;
        public double MainBusVolts;
        public double AvionicsBusVolts;
        public double AmbientCelsius;
        public double KohlsmanMillibars;
        public double ZuluSeconds;           // seconds since midnight UTC
        public bool AvionicsMaster;
        public bool FlyInside;               // the FlyInside B206 (aircraft-specific estimates in use)
        public bool CowaSim;                 // the CowaSim Jet Ranger (aircraft-specific estimates in use)
        public bool TotWarning;              // the TOT warning light is lit (only the CowaSim Jet Ranger provides it)
        public double ElectricalLoadFullScaleAmps = Payloads.DefaultElectricalLoadFullScaleAmps;   // amps that read 100 % on the LOAD gauge
        public double Com1Active, Com1Standby, Com2Active, Com2Standby;   // MHz
        public double Nav1Active, Nav1Standby, Nav2Active, Nav2Standby;   // MHz
        public double LatitudeDeg, LongitudeDeg;   // degrees, south and west negative
        public double HeadingTrueDeg;              // degrees true
        public int ZuluYear, ZuluMonth, ZuluDay;   // the simulator's UTC date (the time of day is ZuluSeconds)
        public PanelLedState Leds;                 // autopilot and audio panel LEDs (see PanelLedState)
        public int ApHeading, ApCourse;            // the autopilot heading bug and the NAV1 OBS, degrees (north is 360)
        public int ApAirspeed, ApVerticalSpeed, ApAltitude;   // the autopilot airspeed (knots), vertical speed (feet per minute) and altitude (feet)
        public int SasGreen, SasWhite;             // the CowanSim HeloSAS annunciator lights (bit fields: 1 SAS, 2 HDG, 4 NAV, 8 SPD, 16 ALT, 32 VRT)
        public double AdfKhz;                      // the active ADF frequency, kHz
        public bool DmeValid;                      // NAV1 has a DME station in range
        public double DmeDistanceNm, DmeSpeedKnots;   // distance to the DME station (nautical miles) and the speed towards it (knots)
        public string DmeIdent = "";               // the DME station identifier (capitals, up to 4 characters)
    }

    // The 19 LEDs on the Auto Pilot and Audio panels, driven by the Radio controller's MAX7219.
    public struct PanelLedState
    {
        // Auto Pilot panel
        public bool Crs, Hdg, Ias, Alt, Appr, Fd, Bc, ApEngage;
        // Audio panel
        public bool Com1, Both, Nav2, Dme, Outer, Inner, Com2, Nav1, Mkr, Adf, Middle;
    }

    // Builds the "D,CODE:value,..." packets for each board. Same board split and real-unit
    // codes as FSUIPCWinformsAutoCS: each board converts the real units to steps / servo
    // positions with its own calibration tables.
    public static class Payloads
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // The main bus must be at least this high for the gauges / radar altimeter to be powered.
        public const double GaugePowerVolts = 20.0;
        // The radio bus (avionics bus, or main bus if the avionics bus reads 0) must be at least this
        // high for the COM/NAV displays to be on.
        public const double RadioPowerVolts = 24.0;
        // The main bus must be at least this high for the four Dual Stepper OLEDs to be on.
        public const double OledPowerVolts = 24.0;
        // The TRANSMISSION OIL PRESSURE lamp comes on below this pressure.
        public const double TransmissionPressureWarningPsi = 40.0;
        // The FlyInside B206 reads only about 35 psi at normal rotor speed, so it has a lower threshold (the lamp
        // comes on below about 86 percent rotor speed).
        public const double FlyInsideTransmissionPressureWarningPsi = 30.0;
        // The GEN FAIL lamp comes on when the engine speed (turbine, percent) is below this.
        public const double GeneratorFailEngineRpmPct = 10.0;

        // Total electrical load that reads 100 % on the LOAD gauge. The Dual Stepper's ELECTRICALLOAD
        // is a percentage; the sim gives amps. 300 A is a round number chosen so the FlyInside B206's
        // 143 A reads about 48 % (its cockpit LOAD gauge shows about 50 %); not checked at other loads.
        public const double DefaultElectricalLoadFullScaleAmps = 300.0;

        public static double ElectricalLoadPercent(SimSnapshot s)
            // The sign of ELECTRICAL TOTAL LOAD AMPS flips with the direction of the current (negative while the
            // battery, not the generator, supplies the bus, e.g. with the engine stopped), so the magnitude is used.
            => Math.Clamp(Math.Abs(s.ElectricalLoadAmps) / s.ElectricalLoadFullScaleAmps * 100.0, 0.0, 100.0);

        static string F0(double v) => Math.Round(v).ToString("F0", Inv);
        static string F1(double v) => v.ToString("F1", Inv);

        public static bool GaugesPowered(SimSnapshot s) => s.MainBusVolts >= GaugePowerVolts;
        // Bus voltage that decides whether the COM/NAV displays are on: the avionics bus, or the
        // main bus when the aircraft does not report the avionics bus (it reads exactly 0, as on
        // the FlyInside B206).
        public static double RadioBusVolts(SimSnapshot s) => s.AvionicsBusVolts > 0 ? s.AvionicsBusVolts : s.MainBusVolts;
        public static bool RadioPowered(SimSnapshot s) => RadioBusVolts(s) >= RadioPowerVolts;
        public static bool OledsPowered(SimSnapshot s) => s.MainBusVolts >= OledPowerVolts;

        // The 15 warning lamps and the TOT LED on the Servo board (code, display name). Order is the order they
        // are sent in. MSFS has no SimVar for most of them: see LampState for the ones that are derived,
        // the others stay off (see PROGRAM_SUMMARY.md).
        public static readonly (string Code, string Name)[] Lamps =
        {
            ("EOUT", "ENGINE OUT"),
            ("TOPW", "TRANSMISSION OIL PRESSURE"),
            ("BHOT", "BATTERY HOT"),
            ("EC",   "ENGINE CHIP"),
            ("BD",   "BAGGAGE DOOR"),
            ("GENF", "GENERATOR FAIL"),
            ("TOTW", "TRANSMISSION OIL TEMPERATURE"),
            ("RLOW", "ROTOR LOW RPM"),
            ("FFLTR","AFT FUEL FILTER"),
            ("BTMP", "BATTERY TEMPERATURE"),
            ("TC",   "TRANSMISSION CHIP"),
            ("TRC",  "TAIL ROTOR CHIP"),
            ("FPMP", "FUEL PUMP"),
            ("LOWF", "LOW FUEL"),
            ("SCF",  "SC FAIL"),
            ("TOT",  "TOT WARNING"),
        };

        public static bool LampState(string code, SimSnapshot s)
        {
            switch (code)
            {
                case "EOUT": return s.EngineRpmPct < 60;      // turbine below 60 percent
                case "RLOW": return s.RotorRpmPct <= 95;      // rotor at or below 95 percent
                case "LOWF": return s.FuelGallons <= 17;      // 17 US gallons or less
                case "GENF": return s.EngineRpmPct < GeneratorFailEngineRpmPct;   // engine speed below 10 percent
                // Transmission oil pressure below 40 psi (30 psi for the FlyInside B206). Only when a pressure is available: the FlyInside B206's
                // estimate (which falls to 0 with the rotor), or any aircraft whose SimVar reads above 0 (most
                // report 0 for it, which would keep the lamp on all the time).
                case "TOPW": return (s.FlyInside || s.CowaSim || s.TransPressurePsi > 0)
                    && s.TransPressurePsi < (s.FlyInside ? FlyInsideTransmissionPressureWarningPsi : TransmissionPressureWarningPsi);
                case "TOT": return s.TotWarning;              // MSFS has no standard TOT warning light: CowaSim only (see Form1.ToSnapshot)
                default: return false;
            }
        }

        // ",CODE:1" / ",CODE:0" for every lamp (all lamps off when the main bus is unpowered).
        public static string LampPayload(SimSnapshot s)
        {
            var sb = new StringBuilder();
            bool powered = GaugesPowered(s);
            foreach (var (code, _) in Lamps)
                sb.Append(',').Append(code).Append(':').Append(powered && LampState(code, s) ? '1' : '0');
            return sb.ToString();
        }

        // Servo board (.102): attitude pitch/bank in degrees to one decimal, the turn needle (degrees per second) and slip ball
        // (percent of full deflection), plus the lamp codes.
        // Pitch is negated: the sim reports nose-down positive, the servo table is nose-up positive.
        public static string Servo(SimSnapshot s)
            => "D,BPWR:" + (GaugesPowered(s) ? "1" : "0")      // backlight on only while the main bus is 20 V or more
             + ",PITCH:" + F1(-s.PitchDegrees) + ",BANK:" + F1(s.BankDegrees)
             + ",TURN:" + F1(s.TurnRateDegPerSec) + ",SLIP:" + F0(Math.Clamp(s.SlipPercent, -100, 100)) + LampPayload(s);

        // ADF Controller (.107): backlight power only (it also feeds the board's no-data timeout).
        // The ADF controller (.107): backlight power and the simulator's ADF frequency (kHz) for its display (left out when the simulator reports none).
        public static string Adf(SimSnapshot s)
            => "D,BPWR:" + (GaugesPowered(s) ? "1" : "0") + (s.AdfKhz >= 190 && s.AdfKhz <= 1799 ? ",ADF:" + ((int)Math.Round(s.AdfKhz)).ToString(Inv) : "");

        // The radar altimeter is powered from the main bus: 0 when unpowered.
        public static string RadarAltitude(SimSnapshot s)
            => GaugesPowered(s) ? F0(s.RadarAltFeet) : "0";

        // Single-board Stepper (.105): airspeed (one decimal), VSI, radar altitude, fuel, torque,
        // turbine outlet temperature and gas producer.
        public static string Stepper(SimSnapshot s)
            => "D,BPWR:" + (GaugesPowered(s) ? "1" : "0")      // backlight on only while the main bus is 20 V or more
             + ",IAS:" + F1(s.AirspeedKnots)
             + ",VSI:" + ((int)s.VerticalSpeedFpm).ToString(Inv)
             + ",AGL:" + RadarAltitude(s)
             + ",FUEL:" + F0(s.FuelGallons)
             + ",TQ:" + F0(s.TorquePct)
             + ",ITT:" + F0(s.IttCelsius)
             + ",N1:" + F0(s.N1Pct);

        // HHMM for the Clock OLED.
        public static int ZuluHHMM(SimSnapshot s)
        {
            int total = (int)s.ZuluSeconds;
            int hours = (total / 3600) % 24;
            int minutes = (total % 3600) / 60;
            return hours * 100 + minutes;
        }

        // Dual Stepper (.106). PWR leads the packet so the board applies it before ALT/ZULU/TEMP.
        public static string DualStepper(SimSnapshot s)
            => "D,PWR:" + (OledsPowered(s) ? "1" : "0")
             + ",BPWR:" + (GaugesPowered(s) ? "1" : "0")        // backlight on only while the main bus is 20 V or more
             + ",ALT:" + F0(s.AltitudeFeet)
             + ",RPMR:" + s.RotorRpmPct.ToString("F1", Inv)
             + ",RPME:" + s.EngineRpmPct.ToString("F1", Inv)
             + ",ZULU:" + ZuluHHMM(s).ToString(Inv)
             + ",OILT:" + F0(s.OilTempCelsius)
             + ",OILP:" + F0(s.OilPressurePsi)
             + ",XMSNT:" + F0(s.TransTempCelsius)
             + ",XMSNP:" + F0(s.TransPressurePsi)
             + ",FUELLOAD:" + F0(s.FuelPressurePsi)
             + ",ELECTRICALLOAD:" + F0(ElectricalLoadPercent(s))
             + ",TEMP:" + F0(s.AmbientCelsius) + "C";

        // Kollsman setting as inHg x 100 (2992 = 29.92 inHg) from millibars.
        public static int BaroInHgx100(SimSnapshot s) => (int)Math.Round(s.KohlsmanMillibars * 2.953);

        // Lowrance AirMap GPS interface (LowranceAirMapGps, UDP 27002): latitude, longitude, altitude (feet),
        // airspeed (knots) and true heading (degrees).
        public static string Gps(SimSnapshot s)
            => "D,LAT:" + s.LatitudeDeg.ToString("F6", Inv) + ",LON:" + s.LongitudeDeg.ToString("F6", Inv)
             + ",ALT:" + F0(s.AltitudeFeet) + ",IAS:" + F1(s.AirspeedKnots) + ",HDG:" + F1(s.HeadingTrueDeg)
             + SimUtc(s);

        // ",UTC:yyyyMMddHHmmss.fff" - the simulator's UTC date and time - or nothing when the date is not valid (the
        // GPS interface then uses the PC clock).
        public static string SimUtc(SimSnapshot s)
        {
            if (s.ZuluYear < 1 || s.ZuluYear > 9999 || s.ZuluMonth < 1 || s.ZuluMonth > 12 || s.ZuluDay < 1 || s.ZuluDay > DateTime.DaysInMonth(s.ZuluYear, s.ZuluMonth))
                return "";
            DateTime utc = new DateTime(s.ZuluYear, s.ZuluMonth, s.ZuluDay, 0, 0, 0, DateTimeKind.Utc).AddSeconds(Math.Clamp(s.ZuluSeconds, 0, 86399.999));
            return ",UTC:" + utc.ToString("yyyyMMddHHmmss.fff", Inv);
        }

        // Frequencies as the radio board expects them: MHz with three decimals.
        public static string Freq(double mhz) => mhz.ToString("F3", Inv);

        // The panel LEDs as ",LED_CRS:1,LED_HDG:0,...". All 0 while the radio bus is below 24 V, like the radio displays.
        public static string LedTokens(PanelLedState l, bool powered)
        {
            string B(bool v) => (powered && v) ? "1" : "0";
            return ",LED_CRS:" + B(l.Crs)
                 + ",LED_HDG:" + B(l.Hdg)
                 + ",LED_IAS:" + B(l.Ias)
                 + ",LED_ALT:" + B(l.Alt)
                 + ",LED_APPR:" + B(l.Appr)
                 + ",LED_FD:" + B(l.Fd)
                 + ",LED_BC:" + B(l.Bc)
                 + ",LED_APENG:" + B(l.ApEngage)
                 + ",LED_COM1:" + B(l.Com1)
                 + ",LED_BOTH:" + B(l.Both)
                 + ",LED_NAV2:" + B(l.Nav2)
                 + ",LED_DME:" + B(l.Dme)
                 + ",LED_OUTER:" + B(l.Outer)
                 + ",LED_INNER:" + B(l.Inner)
                 + ",LED_COM2:" + B(l.Com2)
                 + ",LED_NAV1:" + B(l.Nav1)
                 + ",LED_MKR:" + B(l.Mkr)
                 + ",LED_ADF:" + B(l.Adf)
                 + ",LED_MID:" + B(l.Middle);
        }

        // A bearing as a whole number of degrees from 1 to 360 (north is 360, as on an autopilot display).
        public static int Bearing(double degrees)
        {
            int d = (int)Math.Round(degrees) % 360;
            if (d < 0) d += 360;
            return d == 0 ? 360 : d;
        }

        // The five autopilot values for the Auto Pilot display: ",APHDG:090,APCRS:110,APIAS:80,APVS:0,APALT:3200".
        public static string ApValueTokens(SimSnapshot s)
            => ",APHDG:" + s.ApHeading.ToString("000", Inv)
             + ",APCRS:" + s.ApCourse.ToString("000", Inv)
             + ",APIAS:" + s.ApAirspeed.ToString(Inv)
             + ",APVS:" + s.ApVerticalSpeed.ToString(Inv)
             + ",APALT:" + s.ApAltitude.ToString(Inv);

        // The DME readout for the DME display: ",DMEDIST:12.3,DMESPD:120" (nautical miles to one decimal, knots). -1 for both when NAV1 has no DME,
        // and a negative speed (moving away from the station) is sent as 0.
        public static string DmeTokens(SimSnapshot s)
            => s.DmeValid
                ? ",DMEDIST:" + Math.Max(0.0, s.DmeDistanceNm).ToString("F1", Inv) + ",DMESPD:" + Math.Max(0, (int)Math.Round(s.DmeSpeedKnots)).ToString(Inv) + ",DMEID:" + (s.DmeIdent.Length > 0 ? s.DmeIdent : "-")
                : ",DMEDIST:-1,DMESPD:-1,DMEID:-";

        // The station identifier as sent: letters and digits only, in capitals, at most 4 characters (the Radio's display has room for 4).
        public static string CleanIdent(string? ident)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (ident ?? "").ToUpperInvariant())
                if (char.IsAsciiLetterOrDigit(c) && sb.Length < 4) sb.Append(c);
            return sb.ToString();
        }

        // The lit LEDs for the on-screen readout, for example "AP, HDG, ALT" or "none" (before the radio power rule: what the simulator reports).
        static string Lit(params (bool On, string Name)[] leds)
        {
            var names = leds.Where(l => l.On).Select(l => l.Name).ToList();
            return names.Count == 0 ? "none" : string.Join(", ", names);
        }
        public static string LitAutoPilotLeds(PanelLedState l)
            => Lit((l.ApEngage, "AP ENGAGE"), (l.Crs, "CRS"), (l.Hdg, "HDG"), (l.Ias, "IAS"), (l.Alt, "ALT"), (l.Appr, "APPR"), (l.Fd, "FD"), (l.Bc, "BC"));
        public static string LitAudioLeds(PanelLedState l)
            => Lit((l.Com1, "COM1"), (l.Both, "BOTH"), (l.Nav2, "NAV2"), (l.Dme, "DME"), (l.Outer, "OUTER"), (l.Inner, "INNER"), (l.Com2, "COM2"), (l.Nav1, "NAV1"), (l.Mkr, "MKR"), (l.Adf, "ADF"), (l.Middle, "MIDDLE"));

        // The DME for the on-screen readout: "BNE  12.3 NM  120 KT" or "none".
        public static string DmeReadout(SimSnapshot s)
            => s.DmeValid
                ? (s.DmeIdent.Length > 0 ? s.DmeIdent + "  " : "") + s.DmeDistanceNm.ToString("F1", Inv) + " NM  " + Math.Max(0, (int)Math.Round(s.DmeSpeedKnots)).ToString(Inv) + " KT"
                : "none";

        // Radio board (.101).
        public static string Radio(SimSnapshot s)
            => "D,C1A:" + Freq(s.Com1Active)
             + ",C1S:" + Freq(s.Com1Standby)
             + ",C2A:" + Freq(s.Com2Active)
             + ",C2S:" + Freq(s.Com2Standby)
             + ",N1A:" + Freq(s.Nav1Active)      // the NAV active frequencies (the standby ones stay local to the Radio)
             + ",N2A:" + Freq(s.Nav2Active)
             + ",MAINBUS:" + F1(s.MainBusVolts)
             + ",NAVCOM1:" + (RadioPowered(s) ? "1" : "0")
             + ",BPWR:" + (GaugesPowered(s) ? "1" : "0")        // backlight on only while the main bus is 20 V or more
             + LedTokens(s.Leds, RadioPowered(s))
             + ApValueTokens(s)
             + DmeTokens(s);
    }
}
