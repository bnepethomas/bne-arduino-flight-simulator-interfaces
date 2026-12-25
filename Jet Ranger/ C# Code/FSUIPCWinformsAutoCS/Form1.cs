using FSUIPC;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FSUIPCTest
{
    public partial class Form1 : Form
    {

        private UdpClient udpServer;
        private const int listenPort = 27001;
        private const int eventPort = 27003;   // the ADF and Upper controller's events for the PC: UPPER_KEY:<key> for each press on the Upper keypad


        // =====================================
        // DECLARE OFFSETS YOU WANT TO USE HERE
        // =====================================
        private Offset<uint> airspeed = new Offset<uint>(0x02BC);
        private Offset<uint> avionicsMaster = new Offset<uint>(0x2E80);
        private Offset<uint> turbineOut = new Offset<uint>(0x08F0);
        

        private Offset<UInt16> engOilPress = new Offset<UInt16>(0x08BA);
        private Offset<UInt16> engOilTemp = new Offset<UInt16>(0x08B8);

        private Offset<int> transOilPress = new Offset<int>(0x0900);
        private Offset<uint> transOilTemp = new Offset<uint>(0x0904);

        private Offset<uint> fuelPercentQty = new Offset<uint>(0x0B74);
        private Offset<uint> fuelCapacity = new Offset<uint>(0x0B78);

        private Offset<double> battLoadAmps = new Offset<double>(0x282C);
        private Offset<uint> fuelPressure = new Offset<uint>(0x08F8);

        private Offset<uint> torquePercent = new Offset<uint>(0x08F4);
        private Offset<uint> turbineOutTemp = new Offset<uint>(0x08F0);

        private Offset<uint> gasProducer = new Offset<uint>(0x0898);

        private Offset<UInt16> rotorRPM = new Offset<UInt16>(0x0908);
        private Offset<UInt16> engN2= new Offset<UInt16>(0x0896);

        private Offset<Int16> altitude = new Offset<Int16>(0x3324);

        // Position and heading for the Lowrance AirMap GPS interface (LowranceAirMapGps).
        // 0x0560 latitude: 90 degrees = 10001750 * 65536 * 65536. 0x0568 longitude: 360 degrees = 65536^4.
        // 0x0570 altitude in metres (64-bit, 32 bits of fraction). 0x0580 true heading: 360 degrees = 65536^2.
        private Offset<long> gpsLatitude = new Offset<long>(0x0560);
        private Offset<long> gpsLongitude = new Offset<long>(0x0568);
        private Offset<long> gpsAltitudeMetres = new Offset<long>(0x0570);
        private Offset<uint> gpsHeadingTrue = new Offset<uint>(0x0580);
        private Offset<int> vSI = new Offset<int>(0x02C8);
        private Offset<uint> radioAltimeter = new Offset<uint>(0x31E4);

        // Zulu (UTC) time-of-day, standard documented FSUIPC offsets - drives
        // the Clock OLED on the OLED Dual Stepper Controller (172.16.1.106).
        private Offset<byte> zuluHours = new Offset<byte>(0x0238);
        // Ambient (outside) air temperature, degrees C x 256 - shown as text ("21C") on the
        // Dual Stepper's Temperature OLED. Standard FSUIPC offset; not checked against DodoSim.
        private Offset<short> ambientTemp = new Offset<short>(0x0E8C);
        private Offset<byte> zuluMinutes = new Offset<byte>(0x0239);

        private Offset<double> attitudePitch = new Offset<double>(0x2F70);
        private Offset<double> attitudeBank = new Offset<double>(0x2F78);
        // Turn and slip indicator (Servo board turn needle and slip ball, on the J44 TURN and J45 SLIP servo ports, D28 and D29).
        private Offset<float> turnRate = new Offset<float>(0x0384);     // turn needle: degrees per second (32-bit float), 3 = standard rate, -3 to +3 is the 2-minute left/right range; 0x03A0 is the FSUIPC monitored value, not the turn rate
        // Slip ball. The aircraft's own turn coordinator ball (offset 0x0380) does not move for the Jet Ranger, so the ball is driven from the side-slip angle
        // (INCIDENCE BETA, offset 0x2ED8, radians): SLIP_FULL_SCALE_DEG degrees of side slip is full deflection. The value is smoothed, and held at zero below
        // SLIP_MIN_AIRSPEED_KNOTS because the angle is meaningless in a hover. The sign (positive = ball to the right) has not been checked against the simulator.
        private Offset<double> sideSlip = new Offset<double>(0x2ED8);
        private const double SLIP_FULL_SCALE_DEG = 10.0;
        private const double SLIP_MIN_AIRSPEED_KNOTS = 15.0;
        private const double SLIP_SMOOTHING = 0.25;            // fraction of the way to the new value taken on each update
        private double slipSmoothedPercent = 0.0;

        private readonly Offset<long> _annunciators = new Offset<long>(0x2F28);

        private Offset<double> mainBusVoltage = new Offset<double>(0x2840);
        private Offset<double> avionicsBusVoltage = new Offset<double>(0x2850);

        private Offset<UInt16> comm1Frequency = new Offset<UInt16>(0x034E);

        // Pulled Straight from the FSUIPC SDK documentation, these are the offsets for the radio stack.
        private Offset<ushort> com1 = new Offset<ushort>("RadioStack", 0x034E);
        private Offset<ushort> com1Standby = new Offset<ushort>("RadioStack", 0x311A);
        private Offset<ushort> com2 = new Offset<ushort>("RadioStack", 0x3118);
        private Offset<ushort> com2Standby = new Offset<ushort>("RadioStack", 0x311C);
        private Offset<ushort> nav1 = new Offset<ushort>("RadioStack", 0x0350);
        private Offset<ushort> nav1Standby = new Offset<ushort>("RadioStack", 0x311E);
        private Offset<ushort> nav2 = new Offset<ushort>("RadioStack", 0x0352);
        private Offset<ushort> nav2Standby = new Offset<ushort>("RadioStack", 0x3120);
        private Offset<ushort> transponder = new Offset<ushort>("RadioStack", 0x0354);
        // ADF frequencies are split over 2 offsets, the 'main' and 'extended'.
        // Make sure you declare both.
        private Offset<ushort> adf1Main = new Offset<ushort>("RadioStack", 0x034C);
        private Offset<ushort> adf1Extended = new Offset<ushort>("RadioStack", 0x0356);

        // Autopilot, flight director, audio panel and marker beacon state, for the 19 MAX7219 LEDs on the Radio controller
        // (Auto Pilot and Audio panels). Standard FSUIPC offsets (see "FSUIPC for Programmers.pdf"); the DodoSim aircraft may not
        // drive all of them.
        private Offset<int> apMaster = new Offset<int>("RadioStack", 0x07BC);
        private Offset<int> apNav1Lock = new Offset<int>("RadioStack", 0x07C4);
        private Offset<int> apHeadingLock = new Offset<int>("RadioStack", 0x07C8);
        private Offset<int> apAltitudeLock = new Offset<int>("RadioStack", 0x07D0);
        private Offset<int> apAirspeedHold = new Offset<int>("RadioStack", 0x07DC);
        private Offset<int> apApproachHold = new Offset<int>("RadioStack", 0x0800);
        private Offset<int> apBackCourseHold = new Offset<int>("RadioStack", 0x0804);
        private Offset<int> flightDirectorActive = new Offset<int>("RadioStack", 0x2EE0);
        private Offset<byte> audioSwitches = new Offset<byte>("RadioStack", 0x3122);    // bit 7 COM1 tx, 6 COM2 tx, 5 COM both, 4 NAV1, 3 NAV2, 2 marker, 1 DME, 0 ADF1
        private Offset<short> markerInner = new Offset<short>("RadioStack", 0x0BAC);
        private Offset<short> markerMiddle = new Offset<short>("RadioStack", 0x0BAE);
        private Offset<short> markerOuter = new Offset<short>("RadioStack", 0x0BB0);

        // The values set on the autopilot, shown on the Auto Pilot panel's OLED: heading (degrees * 65536 / 360), altitude (metres * 65536), airspeed (knots),
        // vertical speed (feet per minute) and the NAV1 OBS (course, degrees).
        private Offset<ushort> apHeadingValue = new Offset<ushort>("RadioStack", 0x07CC);
        private Offset<int> apAltitudeValue = new Offset<int>("RadioStack", 0x07D4);
        private Offset<short> apAirspeedValue = new Offset<short>("RadioStack", 0x07E2);
        private Offset<short> apVerticalSpeedValue = new Offset<short>("RadioStack", 0x07F2);
        private Offset<ushort> nav1Obs = new Offset<ushort>("RadioStack", 0x0C4E);

        // The DME readout for the Radio controller's DME display: NAV1's DME distance (nautical miles * 10) and speed (knots * 10), and the bit that says NAV1 has a DME
        // (bit 4 of the radio and autopilot status word at 0x3300).
        private Offset<ushort> dme1Distance = new Offset<ushort>("RadioStack", 0x0300);
        private Offset<short> dme1Speed = new Offset<short>("RadioStack", 0x0302);
        private Offset<ushort> radioStatusFlags = new Offset<ushort>("RadioStack", 0x3300);
        private Offset<string> nav1Ident = new Offset<string>("RadioStack", 0x3000, 6);   // NAV1 (VOR1) identifier, 6 bytes with the zero terminator




        // Bit index -> annunciator name (as documented for offset 0x2F28)
        private static readonly (int Bit, string Name, string ShortCode, bool CurrentState)[] AnnunciatorBits =
        {
            (0,  "ENGINE_OUT", "EOUT", false),                          // Validated     ENG_OUT
            (1,  "TRANSMISSION_PRESSURE_FAIL", "TOPW", false),    // Validated
            (2,  "BATTERY_HOT", "BHOT", false),                          // Validated     
            (3,  "ENGINE_CHIP", "EC", false),             // Validated
            (4,  "BAGGAGE_DOOR", "BD", false),                  // Validated
            (5,  "SPARE_4", "SCF", false),
            (6,  "GENERATOR_FAIL", "GENF", false),                // Validated
            (7,  "SIMCONNECT_FAIL", "SCF", false),
            (8,  "TRANSMISSION_TEMPERATURE_FAIL", "TOTW", false),  //TRANSMISSION_TEMPERATURE_FAIL   
            (9,  "LOW_INLET_PRESSURE", "SCF", false),             // Validated
            (10, "ROTOR_LOW", "RLOW", false),                      // Validated    ROTOR_LOW
            (11, "FUEL_FILTER_FAIL", "FFLTR", false),
            (12, "BATTERY_WARM", "BTMP", false),                           // Validated    
            (13, "TRANSMISSION_CHIP", "TC", false),              // Validated    
            (14, "TAIL_ROTOR_CHIP", "TRC", false),                // Validated
            (15, "FUEL_PUMP_FAIL", "FPMP", false),                 // Validated
            (16, "SPARE_2", "SCF", false),
            (17, "SPARE_3", "SCF", false),
            (18, "FUEL_LOW", "LOWF", false),                       // Validated
            (19, "SPARE_5", "SCF", false),
            (20, "TURBINE_OVER_TEMP_LIGHT", "TOT", false),        // Validated
        };




        // A ListView or set of labels to show the light states
        private ListView _lightList;


        enum Servos
        {
            AirSpeed,
            VerticalSpeed,
            AttitudeIndicatorBankDegrees,
            AttitudeIndicatorPitchDegrees,
            RotorRpmPct1,
            GeneralEngPctMaxRpm1,
            EngTorquePercent1,
            ElectricalTotalLoadAmps,
            TurbEngItt1,
            EngOilTemperature1,
            FuelTotalQuantity,
            TurbEngCorrectedN11,
            EngOilPressure1,
            EngTransmissionPressure1,
            EngTransmissionTemperature1,
            PlaneAltAboveGround,
            FuelLoad,
            ElectricalLoad,
            Number_Of_Servos,
        }

        enum ServoShortCodes
        {
            IAS,
            VSI,
            BANK,
            PITCH,
            RPMR,
            RPME,
            TQ,
            AMPS,
            ITT,
            OILT,
            FUEL,
            N1,
            OILP,
            XMSNP,
            XMSNT,
            AGL,
            FLOAD,
            ELOAD,
        }
        enum GROUP_ID
        {
            GROUP0,
        }

        string UDP_Playload;
        string Output_Payload;
        UdpClient udpClient = new UdpClient();
        UdpClient frontPanelClient = new UdpClient();
        UdpClient OutputClient = new UdpClient();
        // JET_RANGER_STEPPER_CONTROLLER (172.16.1.105) and
        // JET_RANGER_OLED_DUAL_STEPPER_CONTROLLER (172.16.1.106) listen on the
        // same port (13136) as the Servo Controller and parse the same
        // "D,CODE:value,..." format; both stepper boards get their own
        // separate, minimal payloads built fresh each tick
        // (stepperPayload/dualStepperPayload below).
        UdpClient stepperClient = new UdpClient();
        UdpClient dualStepperClient = new UdpClient();
        // ADF Controller (172.16.1.107): gets the backlight power (BPWR) like the other boards, which also feeds its no-data timeout.
        UdpClient adfClient = new UdpClient();
        // Aircraft information for the GPS interface (LowranceAirMapGps): lat, lon, altitude, airspeed and
        // heading, sent twice a second. Change GpsHost if the GPS interface runs on another PC.
        UdpClient gpsClient = new UdpClient();
        const string GpsHost = "127.0.0.1";
        const int GpsPort = 27002;
        DateTime GpsTimeLastPacketSent = DateTime.MinValue;
        DateTime RadioTimeLastPacketSent;
        DateTime FrontPanelTimeLastPacketSent = DateTime.Now;
        TimeSpan span;
        int mS;

        // --- Radio interface state (ported from SimConnect_to_UDP's UpdateRadios/RADIOS handling) ---
        private bool radioFrequencyChanged = false;

        // The five autopilot values for the Auto Pilot display as ",APHDG:090,APCRS:110,APIAS:80,APVS:0,APALT:3200": heading and course as three digits
        // (north is 360), airspeed in knots, vertical speed in feet per minute and altitude in feet.
        private string BuildPanelValuePayload()
        {
            int heading = ((int)Math.Round(apHeadingValue.Value * 360.0 / 65536.0)) % 360;
            if (heading == 0) heading = 360;
            int course = nav1Obs.Value % 360;
            if (course == 0) course = 360;
            int altitudeFeet = (int)Math.Round(apAltitudeValue.Value / 65536.0 * 3.28084);
            return ",APHDG:" + heading.ToString("000")
                 + ",APCRS:" + course.ToString("000")
                 + ",APIAS:" + apAirspeedValue.Value.ToString()
                 + ",APVS:" + apVerticalSpeedValue.Value.ToString()
                 + ",APALT:" + altitudeFeet.ToString();
        }

        // The DME readout for the DME display as ",DMEDIST:12.3,DMESPD:120" (nautical miles to one decimal, knots). -1 for both when NAV1 has no DME;
        // a negative speed (moving away from the station) is sent as 0.
        // The DodoSim 206's SAS (stability augmentation system and autopilot) keeps its annunciator LEDs in local variables (found in DodoSim206.gau): bit 1 (value 1) = yellow
        // (primed or standby), bit 2 (value 2) = green (engaged). They are read with FSUIPC's local variable access about 5 times a second. The SAS must be enabled in the DodoSim settings first.
        // Mapping to the Auto Pilot panel LEDs: SAS = AP ENGAGE, HDG = HDG, NAV = CRS, SPD = IAS, ALT = ALT (VRT has no LED on the panel).
        private readonly Dictionary<string, double> dodoSas = new()
        {
            ["SasSasLed"] = 0, ["SasHdgLed"] = 0, ["SasNavLed"] = 0, ["SasSpdLed"] = 0, ["SasAltLed"] = 0, ["SasVrtLed"] = 0, ["SasPwrLed"] = 0,
        };
        private DateTime dodoSasNextRead = DateTime.MinValue;

        private void ReadDodoSas()
        {
            if (DateTime.Now < dodoSasNextRead) return;
            dodoSasNextRead = DateTime.Now.AddMilliseconds(200);
            try
            {
                foreach (string key in dodoSas.Keys.ToList()) dodoSas[key] = FSUIPCConnection.ReadLVar("DodoSim_" + key);
            }
            catch
            {
                dodoSasNextRead = DateTime.Now.AddSeconds(5);   // the variables could not be read (FSUIPC without local variable access): try again later
            }
        }

        // Bit 1 = yellow, bit 2 = green (the SAS LED read 6, green with another bit set, with the SAS in attitude hold and a mode on); the green bit means engaged.
        private bool DodoGreen(string key) => (((int)Math.Round(dodoSas[key])) & 2) != 0;

        // The DME station identifier: letters and digits only, in capitals, at most 4 characters (the Radio's display has room for 4).
        private string DmeIdent()
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in (nav1Ident.Value ?? "").ToUpperInvariant())
                if (char.IsAsciiLetterOrDigit(c) && sb.Length < 4) sb.Append(c);
            return sb.ToString();
        }

        // The DME for the on-screen readout: "BNE  12.3 NM  120 KT" or "none".
        private string DmeReadoutText()
        {
            if ((radioStatusFlags.Value & 0x0010) == 0) return "none";
            string ident = DmeIdent();
            return (ident.Length > 0 ? ident + "  " : "") + (dme1Distance.Value / 10.0).ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
                 + " NM  " + Math.Max(0, (int)Math.Round(dme1Speed.Value / 10.0)).ToString(System.Globalization.CultureInfo.InvariantCulture) + " KT";
        }

        // The Auto Pilot and Audio LEDs the simulator reports as lit, and the Auto Pilot display values, for the on-screen readout.
        private string AutoPilotReadoutText()
        {
            string Lit(params (bool On, string Name)[] leds)
            {
                var names = leds.Where(l => l.On).Select(l => l.Name).ToList();
                return names.Count == 0 ? "none" : string.Join(", ", names);
            }
            byte audio = audioSwitches.Value;
            string apLeds = Lit((apMaster.Value != 0 || DodoGreen("SasSasLed"), "AP ENGAGE"), (apNav1Lock.Value != 0 || DodoGreen("SasNavLed"), "CRS"), (apHeadingLock.Value != 0 || DodoGreen("SasHdgLed"), "HDG"), (apAirspeedHold.Value != 0 || DodoGreen("SasSpdLed"), "IAS"),
                                (apAltitudeLock.Value != 0 || DodoGreen("SasAltLed"), "ALT"), (apApproachHold.Value != 0, "APPR"), (flightDirectorActive.Value != 0, "FD"), (apBackCourseHold.Value != 0, "BC"));
            string audioLeds = Lit(((audio & 0x80) != 0, "COM1"), ((audio & 0x20) != 0, "BOTH"), ((audio & 0x08) != 0, "NAV2"), ((audio & 0x02) != 0, "DME"), (markerOuter.Value != 0, "OUTER"),
                                   (markerInner.Value != 0, "INNER"), ((audio & 0x40) != 0, "COM2"), ((audio & 0x10) != 0, "NAV1"), ((audio & 0x04) != 0, "MKR"), ((audio & 0x01) != 0, "ADF"), (markerMiddle.Value != 0, "MIDDLE"));
            return "Auto Pilot LEDs lit: " + apLeds + Environment.NewLine + "Auto Pilot display: " + BuildPanelValuePayload().TrimStart(',').Replace("AP", "").Replace(",", "  ").Replace(":", " ") + Environment.NewLine
                 + "Audio LEDs lit: " + audioLeds + Environment.NewLine
                 + "DodoSim SAS LEDs (0 off, 1 yellow, 2 green): SAS " + dodoSas["SasSasLed"] + "  HDG " + dodoSas["SasHdgLed"] + "  NAV " + dodoSas["SasNavLed"] + "  SPD " + dodoSas["SasSpdLed"]
                 + "  ALT " + dodoSas["SasAltLed"] + "  VRT " + dodoSas["SasVrtLed"] + "  PWR " + dodoSas["SasPwrLed"] + Environment.NewLine;
        }

        private string BuildDmePayload()
        {
            if ((radioStatusFlags.Value & 0x0010) == 0) return ",DMEDIST:-1,DMESPD:-1,DMEID:-";
            double nauticalMiles = dme1Distance.Value / 10.0;
            int knots = Math.Max(0, (int)Math.Round(dme1Speed.Value / 10.0));
            return ",DMEDIST:" + nauticalMiles.ToString("F1", System.Globalization.CultureInfo.InvariantCulture)
                 + ",DMESPD:" + knots.ToString(System.Globalization.CultureInfo.InvariantCulture)
                 + ",DMEID:" + (DmeIdent().Length > 0 ? DmeIdent() : "-");
        }

        // The 19 LEDs on the Auto Pilot and Audio panels (driven by the Radio controller's MAX7219) as
        // ",LED_CRS:1,LED_HDG:0,...". Everything is 0 while the avionics bus is below 24 V (powered = false), like the radio displays.
        private string BuildPanelLedPayload(bool powered)
        {
            byte audio = audioSwitches.Value;
            Func<bool, string> f = v => (powered && v) ? "1" : "0";
            return ",LED_CRS:" + f(apNav1Lock.Value != 0 || DodoGreen("SasNavLed"))
                 + ",LED_HDG:" + f(apHeadingLock.Value != 0 || DodoGreen("SasHdgLed"))
                 + ",LED_IAS:" + f(apAirspeedHold.Value != 0 || DodoGreen("SasSpdLed"))
                 + ",LED_ALT:" + f(apAltitudeLock.Value != 0 || DodoGreen("SasAltLed"))
                 + ",LED_APPR:" + f(apApproachHold.Value != 0)
                 + ",LED_FD:" + f(flightDirectorActive.Value != 0)
                 + ",LED_BC:" + f(apBackCourseHold.Value != 0)
                 + ",LED_APENG:" + f(apMaster.Value != 0 || DodoGreen("SasSasLed"))
                 + ",LED_COM1:" + f((audio & 0x80) != 0)
                 + ",LED_BOTH:" + f((audio & 0x20) != 0)
                 + ",LED_NAV2:" + f((audio & 0x08) != 0)
                 + ",LED_DME:" + f((audio & 0x02) != 0)
                 + ",LED_OUTER:" + f(markerOuter.Value != 0)
                 + ",LED_INNER:" + f(markerInner.Value != 0)
                 + ",LED_COM2:" + f((audio & 0x40) != 0)
                 + ",LED_NAV1:" + f((audio & 0x10) != 0)
                 + ",LED_MKR:" + f((audio & 0x04) != 0)
                 + ",LED_ADF:" + f((audio & 0x01) != 0)
                 + ",LED_MID:" + f(markerMiddle.Value != 0);
        }
        private String com1ActiveFrequency = "";
        private String com1StandbyFrequency = "";
        private String com2ActiveFrequency = "";
        private String com2StandbyFrequency = "";
        private String nav1ActiveFrequency = "";
        private string squawkNow = "";   // the simulator's transponder (squawk) code
        private string adfKeypadStatus = "no entry yet";
        private string adfFreqStatus = "none yet";
        private double adf1Khz = 0;   // the simulator's active ADF frequency, kHz
        private String nav2ActiveFrequency = "";
        private String MainBusVoltage = "";
        private String CIRCUIT_NAVCOM1_ON = "";
        private String panelLedText = "";    // ",LED_CRS:0,LED_HDG:1,..." as last sent in the radio packet
        private String panelValueText = "";  // ",APHDG:090,APCRS:110,..." as last sent in the radio packet
        private String panelDmeText = "";    // ",DMEDIST:12.3,DMESPD:120" as last sent in the radio packet


        // Will calaculate the position of the servo based on the value received from simconnect and the min and max positions defined for each servo.
        // instead of asking the Mega to do that.  This is because the servos have different ranges and it is easier to manage that in code than on the Mega.
        // The ServoZeroPosition array is to deal with gauges such as VSI and Pitch and Bank which have a zero position in the middle of the range.
        // This allows the code to calculate the position of the servo based on the value received from simconnect and the min and max positions defined
        // for each servo, as well as the zero position for those servos that have a zero position in the middle of the range.


        //                                    ASP  VSI  BNK  PCH  RPMR RPME TQ   AMPS ITT  OILT FUEL N1  OILP  XMNP XMNT  AGL FLOAD ELOAD

        //                                    ASP  VSI  BNK  PCH  RPMR RPME TQ   AMPS ITT  OILT FUEL N1  OILP XMNP XMNT AGL FLOAD ELOAD
        long[] ServMinPosition = new long[]  { 173,178,   5, 166, 177, 137, 176, 527, 159, 124, 159, 170, 82, 178, 134, 222, 131, 89 };
        long[] ServMaxPosition = new long[]  { 10,  14, 179,  70,  23,   6,  37, 740,  44, 175,  51,  30, 34, 128, 180, 222, 167, 46 };
        long[] ServZeroPosition = new long[] { 173, 93,  91, 113, 177, 137, 176, 527, 159, 124, 159, 170, 82, 178, 134, 222, 131, 89 };


        long[] ServoPosition = new long[] { 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000, 000 };

        StructFrontPanel sFrontPanel = new StructFrontPanel();

        // Variables to hold front panel data
        // Using StructFrontPanel
        bool frontPanelDataChanged = false;
        // Used to determine if we need tp update certain elements are power has become available.
        bool CIRCUIT_NAVCOM1_CHANGED_ON = false;

        private String ALTITUDE = "";                           // ALT
        private String AIRSPEED = "";                           // IAS
        private String VERTICAL_SPEED = "";                     // VSI
        private String PLANE_ALT_ABOVE_GROUND = "";             // AGL
        private String ATTITUDE_INDICATOR_BANK_DEGREES = "";   // BANK
        private String ATTITUDE_INDICATOR_PITCH_DEGREES = "";  // PITCH
        private String ROTOR_RPM_PCT_1 = "";                    // RPMR
        private String GENERAL_ENG_PCT_MAX_RPM_1 = "";          // RPME
        private String ENG_TORQUE_PERCENT_1 = "";               // TQ
        private String ELECTRICAL_TOTAL_LOAD_AMPS = "";         // AMPS
        private String TURB_ENG_ITT_1 = "";                     // ITT
        private String ENG_OIL_TEMPERATURE_1 = "";              // OILT
        private String FUEL_TOTAL_QUANTITY = "";                // FUEL
        private String TURB_ENG_CORRECTED_N1_1 = "";            // N1
        private String ENG_OIL_PRESSURE_1 = "";                 // OILP 
        private String ENG_TRANSMISSION_PRESSURE_1 = "";        // XMSNP
        private String ENG_TRANSMISSION_TEMPERATURE_1 = "";     // XMSNT
        private String FUEL_LOAD = "";                          // FLOAD
        private String ELECTRICAL_LOAD = "";                    // ELOAD
        private String ELECTRICAL_MASTER_BATTERY = "";          // BATSW
        private String AIRSPEED_2 = "";

        private bool Rotor_RPM_Low = false;         //RLOW
        private bool Engine_Out = false;            //EOUT
        private bool Trans_Oil_Pressure = false;    //TOPW
        private bool Trans_Oil_Temp = false;        //TOTW
        private bool Battery_Temp = false;          //BTMP
        private bool Battery_Hot = false;           //BHOT
        private bool Trans_Chip = false;            //TC
        private bool Baggage_Door = false;          //BD
        private bool Engine_Chip = false;           //EC
        private bool TR_Chip = false;               //TRC
        private bool Fuel_Pump = false;             //FPMP
        private bool AFT_Fuel_Filter = false;       //FFLTR
        private bool Gen_Fail = false;              //GENF
        private bool Low_Fuel = false;              //LOWF
        private bool SC_Fail = false;               //SCF

        // The destination check boxes: the real boards, the panel emulators, or both (command line --emulators, --emulators-only, --emulator-net).
        private readonly BoardTargets targets = new();
        private const int RadioRefreshMs = 500;   // the radio packet goes out at least this often (twice a second), whether or not anything changed
        private readonly Button btnPackets = new() { Text = "Show packets...", Location = new Point(190, 42), Size = new Size(112, 27) };
        private PacketMonitorForm? packetMonitor;

        // The packet monitor: every packet as it is sent to the boards, with a filter by target board.
        private void ShowPackets()
        {
            if (packetMonitor == null || packetMonitor.IsDisposed) packetMonitor = new PacketMonitorForm(targets, targets.PacketFilter);
            packetMonitor.Show(this);
            packetMonitor.Activate();
        }
        private readonly CheckBox chkBoards = new() { Text = "Send to the boards", Checked = true, AutoSize = true, Location = new Point(22, 44) };
        private readonly CheckBox chkEmulators = new() { Text = "Send to the emulators", AutoSize = true, Location = new Point(22, 68) };
        // The data out text box has a vertical scroll bar. Setting Text moves the view back to the top, so the readout is only rewritten when it changed, and the
        // scroll position is put back afterwards: the box can be scrolled while the data keeps updating.
        [DllImport("user32.dll")] private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int EM_LINESCROLL = 0x00B6, EM_GETFIRSTVISIBLELINE = 0x00CE;
        private void ShowReadout(string text)
        {
            if (textBox1.Text == text) return;
            int firstLine = SendMessage(textBox1.Handle, EM_GETFIRSTVISIBLELINE, 0, 0);
            textBox1.Text = text;
            SendMessage(textBox1.Handle, EM_LINESCROLL, 0, firstLine);
        }

        private readonly Button btnAbout = new() { Text = "About...", Location = new Point(190, 72), Size = new Size(112, 27) };
        // Pause freezes the data out text box (what is on screen); the data keeps going to the boards.
        private readonly CheckBox chkPause = new() { Text = "Pause data out", AutoSize = true, Location = new Point(22, 94) };

        private void SetUpTargets()
        {
            targets.ReadCommandLine(Environment.GetCommandLineArgs());
            chkBoards.Checked = targets.ToBoards;
            chkEmulators.Checked = targets.ToEmulators;
            chkBoards.CheckedChanged += (_, _) => targets.ToBoards = chkBoards.Checked;
            chkEmulators.CheckedChanged += (_, _) => targets.ToEmulators = chkEmulators.Checked;
            textBox1.ScrollBars = ScrollBars.Vertical;
            textBox1.Top += 74;                 // make room under the Avionics Master box for the two check boxes and the Pause box
            textBox1.Height -= 74;
            btnAbout.Click += (_, _) => { using var about = new AboutForm("Jet Ranger FSUIPC Bridge", "Reads Prepar3D and FSX through FSUIPC and sends the gauge, lamp and radio data to the Jet Ranger cockpit boards over UDP."); about.ShowDialog(this); };
            // The data out text box grows and shrinks with the window (the lamp list stays against the right edge). Set at Load, once the window has its final size.
            Load += (_, _) =>
            {
                textBox1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                if (_lightList != null) _lightList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            };
            btnPackets.Click += (_, _) => ShowPackets();
            if (targets.ShowPacketsAtStart) Shown += (_, _) => ShowPackets();
            Controls.Add(btnPackets);
            Controls.Add(chkBoards);
            Controls.Add(chkEmulators);
            Controls.Add(btnAbout);
            Controls.Add(chkPause);
        }

        public Form1()
        {
            InitializeComponent();
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon; } catch { }   // the bridge icon (bridge.ico, set as the application icon in the project file)
            SetUpTargets();
            targets.Register(udpClient, "172.16.1.101");
            targets.Register(frontPanelClient, "172.16.1.102");
            targets.Register(stepperClient, "172.16.1.105");
            targets.Register(dualStepperClient, "172.16.1.106");
            targets.Register(adfClient, "172.16.1.107");
            configureForm();
            BuildLightList();
            // Start the connection timer to look for a flight sim
            this.timerConnection.Start();
            // Start listening for radio/battery/alternator commands from the Radio/Upper controller boards
            StartListener();
            StartUpperKeyListener();
        }

        // This method is called every 1 second by the connection timer.
        private void timerConnection_Tick(object sender, EventArgs e)
        {
            // Try to open the connection
            try
            {
                FSUIPCConnection.Open();
                // If there was no problem, stop this timer and start the main timer
                this.timerConnection.Stop();
                this.timerMain.Start();
                // Update the connection status
                configureForm();
            }
            catch
            {
                // No connection found. Don't need to do anything, just keep trying
            }
        }

        // Sends "D,LAT:..,LON:..,ALT:..(feet),IAS:..(knots),HDG:..(degrees true),UTC:yyyyMMddHHmmss" to the GPS interface every 500 ms.
        // Errors (for example the GPS interface not running) are ignored; it falls back to its default location.
        private void SendGpsPacket(double airspeedKnots)
        {
            if ((DateTime.Now - GpsTimeLastPacketSent).TotalMilliseconds < 500) return;
            GpsTimeLastPacketSent = DateTime.Now;
            try
            {
                double lat = gpsLatitude.Value * 90.0 / (10001750.0 * 65536.0 * 65536.0);
                double lon = gpsLongitude.Value * 360.0 / (65536.0 * 65536.0 * 65536.0 * 65536.0);
                double altFt = gpsAltitudeMetres.Value / 4294967296.0 * 3.28084;
                double hdg = gpsHeadingTrue.Value * 360.0 / (65536.0 * 65536.0);
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                string payload = "D,LAT:" + lat.ToString("F6", inv) + ",LON:" + lon.ToString("F6", inv)
                    + ",ALT:" + altFt.ToString("F0", inv) + ",IAS:" + airspeedKnots.ToString("F1", inv)
                    + ",HDG:" + hdg.ToString("F1", inv);
                // The simulator's UTC date and time (the FSUIPC client library reads the Zulu time and date offsets).
                try
                {
                    DateTime simUtc = FSUIPCConnection.UTCDateTime;
                    payload += ",UTC:" + simUtc.ToString("yyyyMMddHHmmss", inv);
                }
                catch (Exception) { /* leave the time out; the GPS interface then uses the PC clock */ }
                byte[] data = Encoding.ASCII.GetBytes(payload);
                targets.SendDirect(gpsClient, BoardTargets.GpsName, data);
            }
            catch (Exception) { }
        }

        // This method runs 20 times per second (every 50ms). This is set on the timerMain properties.
        private void timerMain_Tick(object sender, EventArgs e)
        {
            // Call process() to read/write data to/from FSUIPC
            // We do this in a Try/Catch block incase something goes wrong
            try
            {
                FSUIPCConnection.Process();

                SendGpsPacket((double)this.airspeed.Value / 128d);

                // Update the information on the form
                // (See the Examples Application for more information on using Offsets).

                // 1. Airspeed
                double airspeedKnots = (double)this.airspeed.Value / 128d;
                sFrontPanel.AIRSPEED = airspeedKnots;
                sFrontPanel.AIRSPEED_2 = airspeedKnots;  

                // 2. Master Avionics
                this.chkAvionicsMaster.Checked = avionicsMaster.Value > 0;

                // Turbine Out
                double turbineOutPercent = (double)this.turbineOut.Value / 16384;
                sFrontPanel.TURB_ENG_ITT_1 = turbineOutPercent;

                // Gas Producer
                double gasProducerPercent = (double)this.gasProducer.Value / 16384 * 100;
                sFrontPanel.TURB_ENG_CORRECTED_N1_1 = gasProducerPercent;

                // Engine Oil Pressure
                double engOilPressValue = (double)this.engOilPress.Value / 16384 * 55;
                sFrontPanel.ENG_OIL_PRESSURE_1 = engOilPressValue;
                // Engine Oil Temperature
                double engOilTempValue = (double)this.engOilTemp.Value / 16384 * 140 ;
                sFrontPanel.ENG_OIL_TEMPERATURE_1 = engOilTempValue;


                // Transmission Oil Pressure
                double transOilPressValue = (double)this.transOilPress.Value / 16384;
                sFrontPanel.ENG_TRANSMISSION_PRESSURE_1 = transOilPressValue;
                // Transmission Oil Temperature
                double transOilTempValue = (double)this.transOilTemp.Value / 16384;
                sFrontPanel.ENG_TRANSMISSION_TEMPERATURE_1 = transOilTempValue;

                // Fuel Percent Quantity
                double fuelPercentQtyPercent = (double)this.fuelPercentQty.Value / (65536 * 128);

                // Fuel Capacity
                double fuelCapacityValue = (double)this.fuelCapacity.Value;
                double fuelCapacityGallons = fuelPercentQtyPercent * fuelCapacityValue;
                sFrontPanel.FUEL_TOTAL_QUANTITY = fuelCapacityGallons;

                // Battery Load Amps   
                double battLoadAmpsValue = (double)this.battLoadAmps.Value;
                sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS = battLoadAmpsValue;
                // Fuel Pressure
                double fuelPressureValue = (double)this.fuelPressure.Value / 144;
                sFrontPanel.FUEL_PRESSURE = fuelPressureValue;

                // Engine Torque
                double torquePercentValue = (double)this.torquePercent.Value / 16384 * 100;
                sFrontPanel.ENG_TORQUE_PERCENT_1 = torquePercentValue;

                // Turbine Out Temperature
                double turbineOutTempValue = (double)this.turbineOutTemp.Value / 16384;
                sFrontPanel.TURB_ENG_ITT_1 = turbineOutTempValue;

                // Rotor RPM
                double rotorRPMValue = (double)this.rotorRPM.Value / 16384 * 100;
                sFrontPanel.ROTOR_RPM_PCT_1 = rotorRPMValue;

                // Engine N2
                double engN2Value = (double)this.engN2.Value / 16384 * 100;
                sFrontPanel.GENERAL_ENG_PCT_MAX_RPM_1 = engN2Value;

                // Altitude
                double altitudeValue = (double)this.altitude.Value;
                sFrontPanel.ALTITUDE = altitudeValue;
                // Vertical Speed Indicator
                double vSIValue = (double)this.vSI.Value * 60 * 3.28084 / 256;
                sFrontPanel.VERTICAL_SPEED = vSIValue;
                // Radio Altimeter 
                double radioAltimeterValue = (double)this.radioAltimeter.Value / 65536 * 3.28084;
                // 65536 * 3.28084
                sFrontPanel.PLANE_ALT_ABOVE_GROUND = radioAltimeterValue;

                // Attitude Pitch
                double attitudePitchValue = (double)this.attitudePitch.Value;
                sFrontPanel.ATTITUDE_INDICATOR_PITCH_DEGREES = attitudePitchValue;
                // Attitude Bank
                double attitudeBankValue = (double)this.attitudeBank.Value;
                sFrontPanel.ATTITUDE_INDICATOR_BANK_DEGREES = attitudeBankValue;
                // Turn and slip indicator: the turn needle in degrees per second (offset 0x0384, a float, 3 = standard rate) and the
                // slip ball in percent of full deflection (from the side-slip angle, offset 0x2ED8). The same numbers go to the Servo board in its packet.
                double turnRateValue = turnRate.Value;
                double sideSlipDegrees = sideSlip.Value * 180.0 / Math.PI;
                double slipTargetPercent = airspeedKnots < SLIP_MIN_AIRSPEED_KNOTS ? 0.0 : Math.Max(-100.0, Math.Min(100.0, sideSlipDegrees / SLIP_FULL_SCALE_DEG * 100.0));
                slipSmoothedPercent += (slipTargetPercent - slipSmoothedPercent) * SLIP_SMOOTHING;
                double slipPercentValue = slipSmoothedPercent;

                // Main Bus Voltage - Drives all Instruments
                double mainBusVoltageValue = (double)this.mainBusVoltage.Value;
                sFrontPanel.ELECTRICAL_MASTER_BATTERY = mainBusVoltageValue;
                // Avionics Bus Voltage - Drives Radio Stack and Avionics
                double avionicsBusVoltageValue = (double)this.avionicsBusVoltage.Value;
                sFrontPanel.CIRCUIT_NAVCOM1_ON = avionicsBusVoltageValue;




                FSUIPCConnection.Process("RadioStack");
                ReadDodoSas();
                FsFrequencyCOM com1Helper = new FsFrequencyCOM(this.com1.Value);
                FsFrequencyCOM com1StandbyHelper = new FsFrequencyCOM(this.com1Standby.Value);
                FsFrequencyCOM com2Helper = new FsFrequencyCOM(this.com2.Value);
                FsFrequencyCOM com2StandbyHelper = new FsFrequencyCOM(this.com2Standby.Value);
                FsFrequencyNAV nav1Helper = new FsFrequencyNAV(this.nav1.Value);
                FsFrequencyNAV nav1StandbyHelper = new FsFrequencyNAV(this.nav1Standby.Value);
                FsFrequencyNAV nav2Helper = new FsFrequencyNAV(this.nav2.Value);
                FsFrequencyNAV nav2StandbyHelper = new FsFrequencyNAV(this.nav2Standby.Value);
                FsFrequencyADF adf1Helper = new FsFrequencyADF(this.adf1Main.Value, this.adf1Extended.Value);
                adf1Khz = (double)adf1Helper.ToDecimal();   // for the ADF controller's display
                FsTransponderCode txHelper = new FsTransponderCode(this.transponder.Value);
                squawkNow = txHelper.ToString();   // for the ADF controller's display

                // --- Radio data to the Radio Controller board (172.16.1.101:13136) ---
                // Ported from SimConnect_to_UDP's DATA_REQUESTS.RADIOS handling.
                if (com1ActiveFrequency != com1Helper.ToString())
                {
                    radioFrequencyChanged = true;
                    com1ActiveFrequency = com1Helper.ToString();
                }

                if (com1StandbyFrequency != com1StandbyHelper.ToString())
                {
                    radioFrequencyChanged = true;
                    com1StandbyFrequency = com1StandbyHelper.ToString();
                }

                if (com2ActiveFrequency != com2Helper.ToString())
                {
                    radioFrequencyChanged = true;
                    com2ActiveFrequency = com2Helper.ToString();
                }

                if (com2StandbyFrequency != com2StandbyHelper.ToString())
                {
                    radioFrequencyChanged = true;
                    com2StandbyFrequency = com2StandbyHelper.ToString();
                }

                // The NAV active frequencies (not the standby ones) go to the Radio so its NAV display follows the simulator.
                if (nav1ActiveFrequency != nav1Helper.ToString())
                {
                    radioFrequencyChanged = true;
                    nav1ActiveFrequency = nav1Helper.ToString();
                }

                if (nav2ActiveFrequency != nav2Helper.ToString())
                {
                    radioFrequencyChanged = true;
                    nav2ActiveFrequency = nav2Helper.ToString();
                }

                if (MainBusVoltage != mainBusVoltageValue.ToString("F1"))
                {
                    radioFrequencyChanged = true;
                    MainBusVoltage = mainBusVoltageValue.ToString("F1");
                }

                // No discrete "circuit navcom1 on" offset is read in this project, so the
                // avionics bus voltage (0x2850) >= 24V is used as the power-available proxy:
                // below 24V the Radio Controller blanks its COM/NAV displays (NAVCOM1:0).
                string navCom1OnFlag = (avionicsBusVoltageValue >= 24) ? "1" : "0";
                if (CIRCUIT_NAVCOM1_ON != navCom1OnFlag)
                {
                    radioFrequencyChanged = true;
                    CIRCUIT_NAVCOM1_ON = navCom1OnFlag;
                }

                // Autopilot values for the Auto Pilot display: a change goes out like a frequency change.
                string panelValueNow = BuildPanelValuePayload();
                if (panelValueText != panelValueNow)
                {
                    radioFrequencyChanged = true;
                    panelValueText = panelValueNow;
                }

                // DME readout for the DME display: a change goes out like a frequency change.
                string panelDmeNow = BuildDmePayload();
                if (panelDmeText != panelDmeNow)
                {
                    radioFrequencyChanged = true;
                    panelDmeText = panelDmeNow;
                }

                // Autopilot and audio panel LEDs: a change goes out like a frequency change.
                string panelLedNow = BuildPanelLedPayload(navCom1OnFlag == "1");
                if (panelLedText != panelLedNow)
                {
                    radioFrequencyChanged = true;
                    panelLedText = panelLedNow;
                }

                span = DateTime.Now - RadioTimeLastPacketSent;
                mS = (int)span.TotalMilliseconds;

                if ((mS >= 200 && radioFrequencyChanged) || mS >= RadioRefreshMs)   // on a change, and in any case twice a second
                {
                    radioFrequencyChanged = false;
                    string radioPayload = "D,C1A:" + com1ActiveFrequency;
                    radioPayload += ",C1S:" + com1StandbyFrequency;
                    radioPayload += ",C2A:" + com2ActiveFrequency;
                    radioPayload += ",C2S:" + com2StandbyFrequency;
                    radioPayload += ",N1A:" + nav1ActiveFrequency;
                    radioPayload += ",N2A:" + nav2ActiveFrequency;
                    radioPayload += ",MAINBUS:" + MainBusVoltage;
                    radioPayload += ",NAVCOM1:" + CIRCUIT_NAVCOM1_ON;
                    radioPayload += ",BPWR:" + (mainBusVoltageValue >= 20 ? "1" : "0");    // backlight on only while the main bus is 20 V or more
                    radioPayload += panelLedText;
                    radioPayload += panelValueText;
                    radioPayload += panelDmeText;
                    Byte[] radioSendData = Encoding.ASCII.GetBytes(radioPayload);
                    targets.Send(udpClient, radioSendData);
                    RadioTimeLastPacketSent = DateTime.Now;
                }

                string outstring = "Turbine Out: " + turbineOutPercent.ToString("F0") + " C" + Environment.NewLine +
                                   "Gas Producer: " + gasProducerPercent.ToString("F1") + "%" + Environment.NewLine +
                                   "Engine Oil Pressure: " + engOilPressValue.ToString("F0") + "PSI " + Environment.NewLine +
                                   "Engine Oil Temperature: " + engOilTempValue.ToString("F0") + " C" + Environment.NewLine +
                                   "Transmission Oil Pressure: " + transOilPressValue.ToString("F1") + " PSI" + Environment.NewLine +
                                   "Transmission Oil Temperature: " + transOilTempValue.ToString("F0") + " C" + Environment.NewLine +
                                   "Fuel Capacity: " + fuelCapacityGallons.ToString("F0") + " Gallons" + Environment.NewLine +
                                   "Battery Load Amps: " + battLoadAmpsValue.ToString("F1") + " A" + Environment.NewLine +
                                   "Fuel Pressure: " + fuelPressureValue.ToString("F1") + " PSI" + Environment.NewLine +
                                   "DME (NAV 1): " + DmeReadoutText() + Environment.NewLine +
                                   AutoPilotReadoutText() +
                                   "Last Upper keypad key: " + upperKeyStatus + Environment.NewLine +
                                   "Last ADF knob frequency from the ADF controller: " + adfFreqStatus + Environment.NewLine +
                                   "Squawk (transponder): " + squawkNow + "   last ADF keypad entry: " + adfKeypadStatus + Environment.NewLine +
                                   "Torque Percent: " + torquePercentValue.ToString("F1") + " %" + Environment.NewLine +
                                   "Turbine Out Temperature: " + turbineOutTempValue.ToString("F1") + " C" + Environment.NewLine +
                                   "Gas Producer: " + gasProducerPercent.ToString("F1") + "%" + Environment.NewLine +
                                   "Air Speed: " + airspeedKnots.ToString("F1") + " Knots" + Environment.NewLine +
                                   "Rotor RPM: " + rotorRPMValue.ToString("F1") + " %" + Environment.NewLine +
                                   "Engine N2: " + engN2Value.ToString("F1") + " %" + Environment.NewLine +
                                   "Altitude: " + altitudeValue.ToString("F0") + " Feet" + Environment.NewLine +
                                   "Vertical Speed Indicator: " + vSIValue.ToString("F0") + " Feet/Minute" + Environment.NewLine +
                                   "Radio Altimeter: " + radioAltimeterValue.ToString("F2") + " Feet" + Environment.NewLine +
                                   "Attitude Pitch: " + attitudePitchValue.ToString("F2") + " Degrees" + Environment.NewLine +
                                   "Attitude Bank: " + attitudeBankValue.ToString("F2") + " Degrees" + Environment.NewLine +
                                   "Turn Rate: " + turnRateValue.ToString("F1") + " Degrees/Second" + Environment.NewLine +
                                   "Slip Ball: " + slipPercentValue.ToString("F0") + " %   (side slip " + sideSlipDegrees.ToString("F1") + " Degrees)" + Environment.NewLine +
                                   "Main Bus Voltage: " + mainBusVoltageValue.ToString("F1") + " V" + Environment.NewLine +
                                   "Avionics Bus Voltage: " + avionicsBusVoltageValue.ToString("F1") + " V" + Environment.NewLine +
                                   "Comm 1: " + com1Helper.ToString() + Environment.NewLine +
                                   "Comm 1 Standby: " + com1StandbyHelper.ToString() + Environment.NewLine +
                                   "Comm 2: " + com2Helper.ToString() + Environment.NewLine +
                                   "Comm 2 Standby: " + com2StandbyHelper.ToString() + Environment.NewLine +
                                   "NAV 1: " + nav1Helper.ToString() + Environment.NewLine +
                                   "NAV 1 Standby: " + nav1StandbyHelper.ToString() + Environment.NewLine +
                                   "NAV 2: " + nav2Helper.ToString() + Environment.NewLine +
                                   "NAV 2 Standby: " + nav2StandbyHelper.ToString() + Environment.NewLine +
                                   "ADF 1 : " + adf1Helper.ToString() + Environment.NewLine +
                                   "Transponder: " + txHelper.ToString();
                


                if (!chkPause.Checked) ShowReadout(outstring);   // Pause data out freezes the text box


                // --- Annunciator bit extraction ---
                long bits = _annunciators.Value;
                UpdateLights(bits);


                UDP_Playload = "D";
                string lampPayload = "";   // annunciator ",CODE:1/0" tokens, also sent on their own to the Servo board
                // Real (unmapped) percent values for the stepperPayload below -
                // RPMR/RPME are captured here (RotorRpm/GeneralEngPctMaxRpm
                // "changed" blocks) and appended to stepperPayload further down,
                // since RSstepper/TSstepper do their own percent-to-step
                // conversion on the board. double (not int) so the one-decimal
                // -place precision sent below isn't truncated away first -
                // both boards' tsPctToSteps()/rsPctToSteps() now take a float
                // for the same reason.
                double rpmrPctForStepper = 0;
                double rpmePctForStepper = 0;
                CIRCUIT_NAVCOM1_CHANGED_ON = false;
                // Flag Power is available for guages through Master Electrical Bus 
                if (mainBusVoltageValue >= 20)
                {
                    sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED = true;               // MASTER BUS
                }
                else
                {
                   sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED = false;
                }

                
                // Data is updated, now send it to the front panel via UDP
                if (ALTITUDE != sFrontPanel.ALTITUDE.ToString("F0")) ;
                {
                    frontPanelDataChanged = true;
                    ALTITUDE = sFrontPanel.ALTITUDE.ToString("F0");
                    UDP_Playload = "D,ALT:" + ALTITUDE;
                };


                if (AIRSPEED != sFrontPanel.AIRSPEED.ToString("F0")) ;
                {
                    frontPanelDataChanged = true;
                    AIRSPEED = sFrontPanel.AIRSPEED.ToString("F0");
                    int a = (int)(sFrontPanel.AIRSPEED);
                    UDP_Playload = UDP_Playload + ",IAS:" + IAS_Process(a).ToString();
                };


                if (ROTOR_RPM_PCT_1 != sFrontPanel.ROTOR_RPM_PCT_1.ToString()
                    || sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED == true) ;
                {
                    // RPMR (Rotor Speed) no longer goes to the front-panel/servo
                    // payload or through RPMR_Process()'s servo-position mapping -
                    // it's driven by RSstepper on the stepper board now, which
                    // does its own real-percent-to-step conversion (RS_PCT_TABLE),
                    // so this app just forwards the raw FSUIPC percent value
                    // (see stepperPayload below).
                    frontPanelDataChanged = true;
                    ROTOR_RPM_PCT_1 = sFrontPanel.ROTOR_RPM_PCT_1.ToString();
                    rpmrPctForStepper = sFrontPanel.ROTOR_RPM_PCT_1;
                }
                    ; // End Rotor RPM


                if (GENERAL_ENG_PCT_MAX_RPM_1 != sFrontPanel.GENERAL_ENG_PCT_MAX_RPM_1.ToString()
                    || sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED == true) ;
                {
                    // RPME (Turbine/Engine Speed) - same reasoning as RPMR above:
                    // now driven by TSstepper on the stepper board (TS_PCT_TABLE),
                    // so this app just forwards the raw FSUIPC percent value.
                    frontPanelDataChanged = true;
                    GENERAL_ENG_PCT_MAX_RPM_1 = sFrontPanel.GENERAL_ENG_PCT_MAX_RPM_1.ToString();
                    rpmePctForStepper = sFrontPanel.GENERAL_ENG_PCT_MAX_RPM_1;
                }
                    ;  // End Engine RPM

                
                if (FUEL_TOTAL_QUANTITY != sFrontPanel.FUEL_TOTAL_QUANTITY.ToString()
                    || sFrontPanel. MASTER_ELECTRICAL_BUS_POWERED == true) ;
                {
                    frontPanelDataChanged = true;
                    FUEL_TOTAL_QUANTITY = sFrontPanel.FUEL_TOTAL_QUANTITY.ToString();
                    int a = (int)(sFrontPanel.FUEL_TOTAL_QUANTITY);
                    UDP_Playload = UDP_Playload + ",FUEL:" + FUEL_Process(a).ToString();
                }
                    ;
                
                if (VERTICAL_SPEED != sFrontPanel.VERTICAL_SPEED.ToString("F0")) ;
                {
                    frontPanelDataChanged = true;
                    VERTICAL_SPEED = sFrontPanel.VERTICAL_SPEED.ToString("F0");
                    int a = (int)(sFrontPanel.VERTICAL_SPEED);
                    UDP_Playload = UDP_Playload + ",VSI:" + VSI_Process(a).ToString();
                }
                    ;

                
                if (PLANE_ALT_ABOVE_GROUND != sFrontPanel.PLANE_ALT_ABOVE_GROUND.ToString("F0")
                    || sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED == true);
                // Radar Altitude is affected by NAVCOM1 power state as the radar altimeter is powered by NAVCOM1. If NAVCOM1 was turned on then we need to update the radar altitude value even if it did not change
                // as it would not have been updated while NAVCOM1 was off
                {
                    frontPanelDataChanged = true;
                    if (sFrontPanel.MASTER_ELECTRICAL_BUS_POWERED == true)
                    { 
                        PLANE_ALT_ABOVE_GROUND = sFrontPanel.PLANE_ALT_ABOVE_GROUND.ToString("F0");
                    }
                    else
                    {
                        PLANE_ALT_ABOVE_GROUND = "0";
                    }
                    ;
                    UDP_Playload = UDP_Playload + ",AGL:" + PLANE_ALT_ABOVE_GROUND;
                }
                    ;

            
                if (ATTITUDE_INDICATOR_BANK_DEGREES != sFrontPanel.ATTITUDE_INDICATOR_BANK_DEGREES.ToString("F3")) ;
                {
                    frontPanelDataChanged = true;
                    ATTITUDE_INDICATOR_BANK_DEGREES = sFrontPanel.ATTITUDE_INDICATOR_BANK_DEGREES.ToString("F3");
                    int a = (int)(sFrontPanel.ATTITUDE_INDICATOR_BANK_DEGREES);
                    UDP_Playload = UDP_Playload + ",BANK:" + ROLL_Process(a).ToString();
                }
                    ;
                if (ATTITUDE_INDICATOR_PITCH_DEGREES != sFrontPanel.ATTITUDE_INDICATOR_PITCH_DEGREES.ToString("F3")) ;
                {
                    frontPanelDataChanged = true;
                    ATTITUDE_INDICATOR_PITCH_DEGREES = sFrontPanel.ATTITUDE_INDICATOR_PITCH_DEGREES.ToString("F3");
                    int a = (int)(sFrontPanel.ATTITUDE_INDICATOR_PITCH_DEGREES);
                    UDP_Playload = UDP_Playload + ",PITCH:" + PITCH_Process(a).ToString();
                }
                    ;

            
                if (ENG_TORQUE_PERCENT_1 != (sFrontPanel.ENG_TORQUE_PERCENT_1 * 4 / 9).ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ENG_TORQUE_PERCENT_1 = (sFrontPanel.ENG_TORQUE_PERCENT_1 * 4 / 9).ToString();
                    int a = (int)(sFrontPanel.ENG_TORQUE_PERCENT_1);

                    UDP_Playload = UDP_Playload + ",TQ:" + TQ_Process(a);
                    ;
                }
                    ;

                if (ELECTRICAL_TOTAL_LOAD_AMPS != (sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS * 40 / 56).ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ELECTRICAL_TOTAL_LOAD_AMPS = (sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS * 40 / 56).ToString();
                    //UDP_Playload = UDP_Playload + ",AMPS:" + ELECTRICAL_TOTAL_LOAD_AMPS;
                    int a = (int)(sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS);
                    UDP_Playload = UDP_Playload + ",ELOAD:" + ELOAD_Process(a).ToString();
                }
                    ;

                if (ELECTRICAL_TOTAL_LOAD_AMPS != (sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS * 40 / 56).ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ELECTRICAL_TOTAL_LOAD_AMPS = (sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS * 40 / 56).ToString();
                    UDP_Playload = UDP_Playload + ",AMPS:" + ELECTRICAL_TOTAL_LOAD_AMPS;
                }
                    ;
                if ( FUEL_LOAD != sFrontPanel.FUEL_PRESSURE.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    FUEL_LOAD = sFrontPanel.FUEL_PRESSURE.ToString();
                    int a = (int)(sFrontPanel.FUEL_PRESSURE);
                    UDP_Playload = UDP_Playload + ",FLOAD:" + FLOAD_Process(a).ToString();
                }
                    ;


                if (TURB_ENG_ITT_1 != sFrontPanel.TURB_ENG_ITT_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    TURB_ENG_ITT_1 = sFrontPanel.TURB_ENG_ITT_1.ToString();
                    int a = (int)(sFrontPanel.TURB_ENG_ITT_1);
                    UDP_Playload = UDP_Playload + ",ITT:" + ITT_Process(a).ToString();
                }
                    ;

                if (ENG_OIL_TEMPERATURE_1 != sFrontPanel.ENG_OIL_TEMPERATURE_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ENG_OIL_TEMPERATURE_1 = sFrontPanel.ENG_OIL_TEMPERATURE_1.ToString();
                    int a = (int)(sFrontPanel.ENG_OIL_TEMPERATURE_1);
                    UDP_Playload = UDP_Playload + ",OILT:" + OILT_Process(a).ToString();
                }
                    ;



                if (TURB_ENG_CORRECTED_N1_1 != sFrontPanel.TURB_ENG_CORRECTED_N1_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    TURB_ENG_CORRECTED_N1_1 = sFrontPanel.TURB_ENG_CORRECTED_N1_1.ToString();
                    int a = (int)(sFrontPanel.TURB_ENG_CORRECTED_N1_1);
                    UDP_Playload = UDP_Playload + ",N1:" + N1_Process(a).ToString();

                }
                    ;

                if (ENG_OIL_PRESSURE_1 != sFrontPanel.ENG_OIL_PRESSURE_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ENG_OIL_PRESSURE_1 = sFrontPanel.ENG_OIL_PRESSURE_1.ToString();
                    int a = (int)(sFrontPanel.ENG_OIL_PRESSURE_1);
                    UDP_Playload = UDP_Playload + ",OILP:" + OILP_Process(a).ToString();
                }
                    ;

                if (ENG_TRANSMISSION_PRESSURE_1 != sFrontPanel.ENG_TRANSMISSION_PRESSURE_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ENG_TRANSMISSION_PRESSURE_1 = sFrontPanel.ENG_TRANSMISSION_PRESSURE_1.ToString();
                    int a = (int)(sFrontPanel.ENG_TRANSMISSION_PRESSURE_1);
                    UDP_Playload = UDP_Playload + ",XMSNP:" + XMSNP_Process(a).ToString();
                }
                    ;

                if (ENG_TRANSMISSION_TEMPERATURE_1 != sFrontPanel.ENG_TRANSMISSION_TEMPERATURE_1.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ENG_TRANSMISSION_TEMPERATURE_1 = sFrontPanel.ENG_TRANSMISSION_TEMPERATURE_1.ToString();
                    int a = (int)(sFrontPanel.ENG_TRANSMISSION_TEMPERATURE_1);
                    UDP_Playload = UDP_Playload + ",XMSNT:" + XMSNT_Process(a).ToString();
                }; 

                if (ELECTRICAL_MASTER_BATTERY != sFrontPanel.ELECTRICAL_MASTER_BATTERY.ToString()) ;
                {
                    frontPanelDataChanged = true;
                    ELECTRICAL_MASTER_BATTERY = sFrontPanel.ELECTRICAL_MASTER_BATTERY.ToString();
                    UDP_Playload = UDP_Playload + ",BATSW:" + ELECTRICAL_MASTER_BATTERY;
                };

                
                for (int lightptr = 0; lightptr < _lightList.Items.Count; lightptr++)
                {
                    if (_lightList.Items[lightptr].SubItems[1].Text == "ON")
                    {
                        frontPanelDataChanged = true;
                        UDP_Playload = UDP_Playload + "," + AnnunciatorBits[lightptr].ShortCode.ToString() + ":1";
                        lampPayload += "," + AnnunciatorBits[lightptr].ShortCode.ToString() + ":1";
                    }
                    else
                    {
                        frontPanelDataChanged = true;
                        UDP_Playload = UDP_Playload + "," + AnnunciatorBits[lightptr].ShortCode.ToString() + ":0";
                        lampPayload += "," + AnnunciatorBits[lightptr].ShortCode.ToString() + ":0";
                    }
                }


                span = DateTime.Now - FrontPanelTimeLastPacketSent;
                mS = (int)span.TotalMilliseconds;
                // displayText("Its been this many mS since sending last packet: " + mS.ToString());

                if (mS >= 100 && frontPanelDataChanged == true)
                {
                    frontPanelDataChanged = false;



                    //UDP_Playload += ",TOPW:" + Trans_Oil_Pressure.ToString();
                    //UDP_Playload += ",TOWT:" + Trans_Oil_Temp.ToString();
                    //UDP_Playload += ",BTMP:" + Battery_Temp.ToString();
                    //UDP_Playload += ",BHOT:" + Battery_Hot.ToString();
                    //UDP_Playload += ",TC:" + Trans_Chip.ToString();
                    //UDP_Playload += ",BD:" + Baggage_Door.ToString();
                    //UDP_Playload += ",EC:" + Engine_Chip.ToString();
                    //UDP_Playload += ",TRC:" + TR_Chip.ToString();
                    //UDP_Playload += ",FPMP:" + Fuel_Pump.ToString();
                    //UDP_Playload += ",FFLTR:" + AFT_Fuel_Filter.ToString();
                    //UDP_Playload += ",GENF:" + Gen_Fail.ToString();
                    //UDP_Playload += ",SCF:" + SC_Fail.ToString();


                    if (UDP_Playload != "D")
                    {
                        // Something has changed so send it
                        // Each board now gets its OWN packet in REAL units - the shared
                        // front-panel packet above is Bell 206 servo-position numbers
                        // (IAS_Process()/VSI_Process()/PITCH_Process()...), which no board takes
                        // any more. The values come straight from sFrontPanel,
                        // the same sources the *_Process() functions map from, so the units
                        // are exactly what those functions expect on input: knots, fpm, feet,
                        // US gallons, percent, degrees C, psi. Each board converts to steps /
                        // servo positions itself with its own calibration tables.
                        var inv = System.Globalization.CultureInfo.InvariantCulture;
                        Func<double, string> f0 = v => Math.Round(v).ToString("F0", inv);
                        Func<double, string> f1 = v => v.ToString("F1", inv);

                        // Servo board (.102, JET_RANGER_SERVO_CONTROLLER): attitude indicator
                        // pitch/bank in degrees to one decimal place (its PITCH_DEG_TABLE /
                        // BANK_DEG_TABLE convert to servo positions) plus the lamp codes.
                        // Pitch is negated exactly as PITCH_Process() did (FSUIPC pitch is
                        // positive nose-down; the servo table is positive nose-up).
                        // TURN is the turn needle in degrees per second (offset 0x0384, a float: 3 = standard rate) and SLIP the
                        // slip ball in percent of full deflection (from the side-slip angle, offset 0x2ED8), for the turn needle and slip ball servos.
                        string servoPayload = "D,BPWR:" + (mainBusVoltageValue >= 20 ? "1" : "0")   // backlight power
                            + ",PITCH:" + f1(-sFrontPanel.ATTITUDE_INDICATOR_PITCH_DEGREES)
                            + ",BANK:" + f1(sFrontPanel.ATTITUDE_INDICATOR_BANK_DEGREES)
                            + ",TURN:" + f1(turnRateValue)
                            + ",SLIP:" + f0(slipPercentValue)
                            + lampPayload;
                        Byte[] servoSendData = Encoding.ASCII.GetBytes(servoPayload);
                        targets.Send(frontPanelClient, servoSendData);

                        // Single-board Stepper (.105, JET_RANGER_STEPPER_CONTROLLER): airspeed
                        // (knots), VSI (fpm), radar altitude AGL (feet - the already
                        // power-gated string above), fuel quantity (US gal), torque (%),
                        // turbine outlet temperature ITT (deg C) and gas producer N1 (%).
                        // RPMR/RPME and ALT are no longer sent here - that board has no such
                        // gauges (turbine/rotor speed and the altimeter moved to the Dual
                        // Stepper).
                        int vsiRawFpm = (int)sFrontPanel.VERTICAL_SPEED;
                        // BPWR: backlight power, 1 while the main bus is 20 V or more.
                        string stepperPayload = "D,BPWR:" + (mainBusVoltageValue >= 20 ? "1" : "0")
                            + ",IAS:" + f1(sFrontPanel.AIRSPEED)
                            + ",VSI:" + vsiRawFpm.ToString(inv)
                            + ",AGL:" + PLANE_ALT_ABOVE_GROUND
                            + ",FUEL:" + f0(sFrontPanel.FUEL_TOTAL_QUANTITY)
                            + ",TQ:" + f0(sFrontPanel.ENG_TORQUE_PERCENT_1)
                            + ",ITT:" + f0(sFrontPanel.TURB_ENG_ITT_1)
                            + ",N1:" + f0(sFrontPanel.TURB_ENG_CORRECTED_N1_1);
                        Byte[] stepperSendData = Encoding.ASCII.GetBytes(stepperPayload);
                        targets.Send(stepperClient, stepperSendData);

                        // Dual Stepper (.106, JET_RANGER_OLED_DUAL_STEPPER_CONTROLLER): altimeter
                        // feet and its OLED, turbine/rotor speed (percent, one decimal), Zulu time
                        // for the Clock OLED (HHMM), engine oil temperature/pressure (deg C /
                        // psi), transmission temperature/pressure (deg C / psi), fuel load
                        // (psi, fuel pressure), electrical load (percent) and outside air
                        // temperature as text for the Temperature OLED (e.g. "21C").
                        int zuluHHMM = (zuluHours.Value * 100) + zuluMinutes.Value;
                        double ambientC = ambientTemp.Value / 256.0;
                        // PWR leads the packet so the board applies it before ALT/ZULU/TEMP: all four
                        // OLEDs (Baro, Altimeter, Clock, Temperature) are blank while the main bus is
                        // below 24 V.
                        string dualStepperPayload = "D,PWR:" + (mainBusVoltageValue >= 24 ? "1" : "0")
                            + ",BPWR:" + (mainBusVoltageValue >= 20 ? "1" : "0")
                            + ",ALT:" + ALTITUDE
                            + ",RPMR:" + rpmrPctForStepper.ToString("F1", inv)
                            + ",RPME:" + rpmePctForStepper.ToString("F1", inv)
                            + ",ZULU:" + zuluHHMM.ToString(inv)
                            + ",OILT:" + f0(sFrontPanel.ENG_OIL_TEMPERATURE_1)
                            + ",OILP:" + f0(sFrontPanel.ENG_OIL_PRESSURE_1)
                            + ",XMSNT:" + f0(sFrontPanel.ENG_TRANSMISSION_TEMPERATURE_1)
                            + ",XMSNP:" + f0(sFrontPanel.ENG_TRANSMISSION_PRESSURE_1)
                            + ",FUELLOAD:" + f0(sFrontPanel.FUEL_PRESSURE)
                            + ",ELECTRICALLOAD:" + f0(sFrontPanel.ELECTRICAL_TOTAL_LOAD_AMPS)
                            + ",TEMP:" + f0(ambientC) + "C";
                        Byte[] dualStepperSendData = Encoding.ASCII.GetBytes(dualStepperPayload);
                        targets.Send(dualStepperClient, dualStepperSendData);

                        // ADF Controller (.107): backlight power and the ADF frequency.
                        Byte[] adfSendData = Encoding.ASCII.GetBytes("D,BPWR:" + (mainBusVoltageValue >= 20 ? "1" : "0")
                            + (adf1Khz >= 190 && adf1Khz <= 1799 ? ",ADF:" + ((int)Math.Round(adf1Khz)).ToString(System.Globalization.CultureInfo.InvariantCulture) : "")
                            + ",BRIDGEKEYS:*#"
                            + ",ADFKEYPAD:SQUAWK"                                              // the ADF keypad enters the squawk code while this bridge runs
                            + (squawkNow.Length == 4 ? ",SQK:" + squawkNow : ""));   // the keys this bridge handles itself on the Upper keypad: the ADF controller does not type them   // and the simulator's ADF frequency (kHz)
                        targets.Send(adfClient, adfSendData);


                        FrontPanelTimeLastPacketSent = DateTime.Now;
                    }

                }


            }
            catch (Exception ex)
            {
                // An error occured. Stop this timer and note it on the form. No dialog box: it would wait to be
                // acknowledged and hold up the bridge (and anything waiting on it).
                this.timerMain.Stop();
                // Close the connection so the connection timer can always open it again
                FSUIPCConnection.Close();
                // Update the connection status
                configureForm();
                textBox1.Text = DateTime.Now.ToString("HH:mm:ss") + " Communication with FSUIPC failed: " + ex.Message
                    + Environment.NewLine + Environment.NewLine + textBox1.Text;
                // start the connection timer
                this.timerConnection.Start();
            }
        }

        // Listens for the radio/battery/alternator/standby-frequency commands the
        // The Upper keypad: the ADF and Upper controller sends "UPPER_KEY:<key>" to port 27003 for each key press. * toggles the ATC menu in Prepar3D / FSX (FSUIPC control ATC), # toggles pause (PAUSE_TOGGLE);
        // the other keys are only noted for now (the keypad also types them through the USB HID board as before).
        private string upperKeyStatus = "no key yet";
        private UdpClient? upperKeyServer;

        private void StartUpperKeyListener()
        {
            Task.Run(async () =>
            {
                try
                {
                    using (upperKeyServer = new UdpClient(eventPort))
                    {
                        while (true)
                        {
                            UdpReceiveResult result = await upperKeyServer.ReceiveAsync();
                            string text = Encoding.ASCII.GetString(result.Buffer).Trim();
                            if (text.StartsWith("ADF_FREQ:"))
                            {
                                string khz = text.Substring("ADF_FREQ:".Length);
                                this.Invoke(new Action(() => HandleAdfFrequency(khz)));
                                continue;
                            }
                            if (text.StartsWith("SQUAWK_SET:"))
                            {
                                string code = text.Substring("SQUAWK_SET:".Length);
                                this.Invoke(new Action(() => HandleSquawkSet(code)));
                                continue;
                            }
                            if (!text.StartsWith("UPPER_KEY:")) continue;   // the ADF controller's other events (frequency, radar follow ID, power status) are not used here
                            string key = text.Substring("UPPER_KEY:".Length);
                            this.Invoke(new Action(() => HandleUpperKey(key)));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);   // for example the port is already in use
                }
            });
        }

        // The ADF controller's knobs: "ADF_FREQ:340" (kHz, sent a moment after the knob stops) sets the simulator's ADF frequency with the generic control ADF_COMPLETE_SET. The parameter is the
        // frequency as BCD digits of kHz x 10000 (340 kHz is 0x3400000, 1340 kHz is 0x13400000), checked against Prepar3D over the whole range 190 to 1799.
        private void HandleAdfFrequency(string text)
        {
            string note;
            if (int.TryParse(text, out int khz) && khz >= 190 && khz <= 1799)
            {
                try
                {
                    FSUIPCConnection.SendControlToFS(FsControl.ADF_COMPLETE_SET, Convert.ToInt32((khz * 10000L).ToString(), 16));
                    note = khz + " kHz set";
                }
                catch (Exception ex)
                {
                    note = khz + " kHz NOT set (" + ex.Message + ")";
                }
            }
            else note = "ignored \"" + text + "\" (190 to 1799 kHz)";
            adfFreqStatus = DateTime.Now.ToString("HH:mm:ss") + " " + note;
        }

        // The ADF keypad's squawk entry: "SQUAWK_SET:1200" sets the transponder code with the generic control XPNDR_SET (the code as four BCD digits).
        private void HandleSquawkSet(string code)
        {
            string note;
            if (code.Length == 4 && code.All(c => c >= '0' && c <= '7'))
            {
                try
                {
                    FSUIPCConnection.SendControlToFS(FsControl.XPNDR_SET, Convert.ToInt32(code, 16));
                    note = "squawk " + code + " set";
                }
                catch (Exception ex)
                {
                    note = "squawk " + code + " NOT set (" + ex.Message + ")";
                }
            }
            else note = "ignored \"" + code + "\" (the squawk is four digits, 0 to 7)";
            adfKeypadStatus = DateTime.Now.ToString("HH:mm:ss") + " " + note;
        }

        private void HandleUpperKey(string key)
        {
            string note = "";
            if (key == "*")
            {
                try
                {
                    FSUIPCConnection.SendControlToFS(FsControl.ATC, 0);   // toggles the ATC menu
                    note = " - ATC menu toggled";
                }
                catch (Exception ex)
                {
                    note = " - ATC menu NOT toggled (" + ex.Message + ")";
                }
            }
            else if (key == "#")
            {
                try
                {
                    FSUIPCConnection.SendControlToFS(FsControl.PAUSE_TOGGLE, 0);   // toggles pause in the simulator
                    note = " - pause toggled";
                }
                catch (Exception ex)
                {
                    note = " - pause NOT toggled (" + ex.Message + ")";
                }
            }
            upperKeyStatus = key + " at " + DateTime.Now.ToString("HH:mm:ss") + note;
        }

        // Radio/Upper controller boards send on UDP port 27001. Ported from
        // SimConnect_to_UDP's StartListener().
        private void StartListener()
        {
            Task.Run(async () =>
            {
                try
                {
                    using (udpServer = new UdpClient(listenPort))
                    {
                        while (true)
                        {
                            UdpReceiveResult result = await udpServer.ReceiveAsync();
                            string receivedData = Encoding.ASCII.GetString(result.Buffer);

                            System.Diagnostics.Debug.WriteLine($"Radio command received: {receivedData} from {result.RemoteEndPoint}");

                            this.Invoke(new Action(() =>
                            {
                                UpdateRadios(receivedData);
                            }));
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Handle socket exceptions (e.g., if port is already in use)
                    Console.WriteLine(ex.Message);
                }
            });
        }

        // Ported from SimConnect_to_UDP's UpdateRadios(), but drives FSUIPC instead
        // of SimConnect. COM1/COM2 swap and COM1 standby-frequency-set use the
        // classic FS control IDs (FsControl.COM_STBY_RADIO_SWAP / COM2_RADIO_SWAP /
        // COM_STBY_RADIO_SET) via FSUIPCConnection.SendControlToFS, which is the
        // FSUIPC equivalent of SimConnect's TransmitClientEvent. Avionics master is
        // set through the offset (0x2E80) already used elsewhere in this file for
        // the on-screen checkbox, since that's a verified-working path rather than
        // an unproven control ID.
        //
        // FSUIPC's classic control list has no direction-aware "set" for battery or
        // alternator (only TOGGLE_MASTER_BATTERY / TOGGLE_MASTER_ALTERNATOR exist),
        // so MASTER_BATTERY_ON/OFF are guarded against the main bus voltage already
        // read every tick, to avoid toggling the wrong way. There's no equivalent
        // offset read in this project to guard the alternator commands, so those
        // remain a blind toggle and may need re-sending if they fire out of sync
        // with the aircraft's actual state.
        // The Auto Pilot, Audio and ADF panel switches and knobs (Radio and ADF controllers): the command is the name of the simulator control,
        // "AP_MASTER", or "HEADING_BUG_INC:5" to repeat it five times for a knob turned quickly. The panels also press joystick buttons on the
        // USB HID board, which can be bound in FSUIPC; these commands are the direct route.
        private static readonly Dictionary<string, FsControl> PanelControls = new Dictionary<string, FsControl>
        {
            // Auto Pilot panel
            { "AP_MASTER", FsControl.AP_MASTER },
            { "AP_HDG_HOLD", FsControl.AP_HDG_HOLD },
            { "AP_NAV1_HOLD", FsControl.AP_NAV1_HOLD },
            { "AP_ALT_HOLD", FsControl.AP_ALT_HOLD },
            { "AP_APR_HOLD", FsControl.AP_APR_HOLD },
            { "TOGGLE_FLIGHT_DIRECTOR", FsControl.TOGGLE_FLIGHT_DIRECTOR },
            { "AP_BC_HOLD", FsControl.AP_BC_HOLD },
            { "AP_PANEL_SPEED_HOLD", FsControl.AP_PANEL_SPEED_HOLD },
            { "VOR1_OBI_INC", FsControl.VOR1_OBI_INC },
            { "VOR1_OBI_DEC", FsControl.VOR1_OBI_DEC },
            { "AP_ALT_VAR_INC", FsControl.AP_ALT_VAR_INC },
            { "AP_ALT_VAR_DEC", FsControl.AP_ALT_VAR_DEC },
            { "AP_VS_VAR_INC", FsControl.AP_VS_VAR_INC },
            { "AP_VS_VAR_DEC", FsControl.AP_VS_VAR_DEC },
            { "AP_SPD_VAR_INC", FsControl.AP_SPD_VAR_INC },
            { "AP_SPD_VAR_DEC", FsControl.AP_SPD_VAR_DEC },
            { "HEADING_BUG_INC", FsControl.HEADING_BUG_INC },
            { "HEADING_BUG_DEC", FsControl.HEADING_BUG_DEC },
            // Audio panel
            { "COM1_TRANSMIT_SELECT", FsControl.COM1_TRANSMIT_SELECT },
            { "COM2_TRANSMIT_SELECT", FsControl.COM2_TRANSMIT_SELECT },
            { "COM_RECEIVE_ALL_TOGGLE", FsControl.COM_RECEIVE_ALL_TOGGLE },
            { "RADIO_VOR1_IDENT_TOGGLE", FsControl.RADIO_VOR1_IDENT_TOGGLE },
            { "RADIO_VOR2_IDENT_TOGGLE", FsControl.RADIO_VOR2_IDENT_TOGGLE },
            { "RADIO_DME1_IDENT_TOGGLE", FsControl.RADIO_DME1_IDENT_TOGGLE },
            { "RADIO_ADF_IDENT_TOGGLE", FsControl.RADIO_ADF_IDENT_TOGGLE },
            { "MARKER_SOUND_TOGGLE", FsControl.MARKER_SOUND_TOGGLE },
            // ADF panel switches
            { "GEAR_UP", FsControl.GEAR_UP },
            { "GEAR_DOWN", FsControl.GEAR_DOWN },
            { "FLAPS_UP", FsControl.FLAPS_UP },
            { "FLAPS_DOWN", FsControl.FLAPS_DOWN },
            { "SPOILERS_ON", FsControl.SPOILERS_ON },
            { "SPOILERS_OFF", FsControl.SPOILERS_OFF },
            { "PARKING_BRAKES", FsControl.PARKING_BRAKES },
        };

        // The landing gear, flaps and speed brake toggle switches send their POSITION as "GEAR_SET:1" (down) / "GEAR_SET:0" (up), "FLAPS_SET:1/0" and
        // "SPOILERS_SET:1/0", every time it changes and every few seconds, so the simulator follows the switch instead of toggling. 1 is gear down, flaps
        // fully down and speed brakes fully out.
        private bool TryPositionCommand(string command)
        {
            int colon = command.IndexOf(':');
            if (colon <= 0) return false;
            string name = command.Substring(0, colon).Trim();
            if (name != "GEAR_SET" && name != "FLAPS_SET" && name != "SPOILERS_SET" && name != "ANTI_ICE_SET") return false;
            int value;
            if (!int.TryParse(command.Substring(colon + 1).Trim(), out value)) return true;
            bool on = value != 0;
            if (name == "GEAR_SET") FSUIPCConnection.SendControlToFS(FsControl.GEAR_SET, on ? 1 : 0);
            else if (name == "ANTI_ICE_SET") FSUIPCConnection.SendControlToFS(FsControl.ANTI_ICE_SET, on ? 1 : 0);
            else if (name == "FLAPS_SET") FSUIPCConnection.SendControlToFS(FsControl.FLAPS_SET, on ? 16383 : 0);
            else FSUIPCConnection.SendControlToFS(FsControl.SPOILERS_SET, on ? 16383 : 0);
            return true;
        }

        // True if the command was one of the panel controls (and has been sent). Checked first, so none of these names can fall through to the
        // COM1 standby frequency parser at the end of UpdateRadios().
        private bool TryPanelCommand(string command)
        {
            string name = command.Trim();
            int count = 1;
            int colon = name.IndexOf(':');
            if (colon > 0)
            {
                if (!int.TryParse(name.Substring(colon + 1), out count)) count = 1;
                name = name.Substring(0, colon);
            }
            FsControl control;
            if (!PanelControls.TryGetValue(name, out control)) return false;
            count = Math.Max(1, Math.Min(count, 50));
            for (int i = 0; i < count; i++)
                FSUIPCConnection.SendControlToFS(control, 0);
            return true;
        }

        private void UpdateRadios(string command)
        {
            if (!FSUIPCConnection.IsOpen) return;
            if (TryPositionCommand(command)) return;
            if (TryPanelCommand(command)) return;

            if (command.Contains("COM1_RADIO_SWAP"))
            {
                FSUIPCConnection.SendControlToFS(FsControl.COM_STBY_RADIO_SWAP, 0);
            }
            else if (command.Contains("COM2_RADIO_SWAP"))
            {
                FSUIPCConnection.SendControlToFS(FsControl.COM2_RADIO_SWAP, 0);
            }
            else if (command.StartsWith("COM2_STANDBY:") || command.StartsWith("NAV1_STANDBY:") || command.StartsWith("NAV2_STANDBY:"))
            {
                // Standby frequency set from the radio controller's COM2 / NAV1 / NAV2 knobs.
                // Sent with a radio name so it reaches the right radio: a bare number (the old
                // format, still used for COM1 below) always retuned COM1 standby, and a NAV
                // frequency outside 118-136.975 reset COM1 standby to 121.50.
                int colon = command.IndexOf(':');
                string radio = command.Substring(0, colon);
                decimal freq;
                if (decimal.TryParse(command.Substring(colon + 1).Trim(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out freq))
                {
                    if (radio == "COM2_STANDBY" && freq >= 118.00m && freq <= 136.975m)
                    {
                        FSUIPCConnection.SendControlToFS(FsControl.COM2_STBY_RADIO_SET, new FsFrequencyCOM(freq).ToBCD());
                    }
                    else if (radio == "NAV1_STANDBY" && freq >= 108.00m && freq <= 117.95m)
                    {
                        FSUIPCConnection.SendControlToFS(FsControl.NAV1_STBY_SET, new FsFrequencyNAV(freq).ToBCD());
                    }
                    else if (radio == "NAV2_STANDBY" && freq >= 108.00m && freq <= 117.95m)
                    {
                        FSUIPCConnection.SendControlToFS(FsControl.NAV2_STBY_SET, new FsFrequencyNAV(freq).ToBCD());
                    }
                }
            }
            else if (command.Contains("NAV2_RADIO_SWAP"))
            {
                // Radio controller NAV2 FREQ SWITCH (matrix row 1, col 0). Needs its own
                // handler for the same reason as NAV1 below.
                FSUIPCConnection.SendControlToFS(FsControl.NAV2_RADIO_SWAP, 0);
            }
            else if (command.Contains("NAV1_RADIO_SWAP"))
            {
                // Radio controller key '9': swap NAV1 active/standby. Must be handled
                // here - any unrecognised string falls through to the COM1 standby
                // frequency parser below and would reset COM1 standby to 121.50.
                FSUIPCConnection.SendControlToFS(FsControl.NAV1_RADIO_SWAP, 0);
            }
            else if (command.Contains("AVIONICS_MASTER_SET"))
            {
                this.avionicsMaster.Value = 1u;
            }
            else if (command.Contains("MASTER_BATTERY_ON"))
            {
                if (this.mainBusVoltage.Value < 20)
                    FSUIPCConnection.SendControlToFS(FsControl.TOGGLE_MASTER_BATTERY, 0);
            }
            else if (command.Contains("MASTER_BATTERY_OFF"))
            {
                if (this.mainBusVoltage.Value >= 20)
                    FSUIPCConnection.SendControlToFS(FsControl.TOGGLE_MASTER_BATTERY, 0);
            }
            else if (command.Contains("ALTERNATOR_ON") || command.Contains("ALTERNATOR_OFF"))
            {
                FSUIPCConnection.SendControlToFS(FsControl.TOGGLE_MASTER_ALTERNATOR, 0);
            }
            else
            {
                const decimal GOTO_FREQUENCY = 121.50m;
                decimal standbyFrequency;

                if (!decimal.TryParse(command, out standbyFrequency))
                {
                    standbyFrequency = GOTO_FREQUENCY;
                }
                if (standbyFrequency < 118.00m || standbyFrequency > 136.975m)
                {
                    standbyFrequency = GOTO_FREQUENCY;
                }

                int bcdFrequency = new FsFrequencyCOM(standbyFrequency).ToBCD();
                FSUIPCConnection.SendControlToFS(FsControl.COM_STBY_RADIO_SET, bcdFrequency);
            }
        }

        // This runs when the master avionics tick has been changed
        private void chkAvionicsMaster_CheckedChanged(object sender, EventArgs e)
        {
            // Update the FSUIPC offset with the new value (1 = Checked/On, 0 = Unchecked/Off)
            this.avionicsMaster.Value = (uint)(this.chkAvionicsMaster.Checked ? 1 : 0);
        }

        private void BuildLightList()
        {
            _lightList = new ListView
            {
                View = View.Details,
                Location = new System.Drawing.Point(320, 20),
                Size = new System.Drawing.Size(300, 460),
                FullRowSelect = true,
                GridLines = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable
            };
            _lightList.Columns.Add("Annunciator", 220);
            _lightList.Columns.Add("State", 70);

            // Pre-create one row per bit
            foreach (var (bit, name, abbreviation, ShortCode) in AnnunciatorBits)
            {
                var item = new ListViewItem(name);
                item.SubItems.Add("OFF");
                item.Tag = bit;
                _lightList.Items.Add(item);
            }

            this.Controls.Add(_lightList);
            this.ClientSize = new System.Drawing.Size(330, 600);
        }

        private void UpdateLights(long bits)
        {
            _lightList.BeginUpdate();
            foreach (ListViewItem item in _lightList.Items)
            {
                int bit = (int)item.Tag;
                bool isOn = IsBitSet(bits, bit);

                item.SubItems[1].Text = isOn ? "ON" : "OFF";
                item.BackColor = isOn
                    ? System.Drawing.Color.FromArgb(255, 90, 90)   // red-ish when active
                    : System.Drawing.Color.White;
            }

            _lightList.EndUpdate();
        }

        /// <summary>Returns true if the given bit index (0-based) is set.</summary>
        private static bool IsBitSet(long value, int bitIndex)
        {
            return (value & (1L << bitIndex)) != 0;
        }


        struct StructFrontPanel
        {
            public String title;
            public double ALTITUDE;                                     // ALT
            public double AIRSPEED;                                     // IAS
            public double VERTICAL_SPEED;                               // VSI
            public double PLANE_ALT_ABOVE_GROUND;                       // AGL
            public double ATTITUDE_INDICATOR_BANK_DEGREES;              // BANK
            public double ATTITUDE_INDICATOR_PITCH_DEGREES;             // PITCH
            public double ROTOR_RPM_PCT_1;                              // RPMR
            public double GENERAL_ENG_PCT_MAX_RPM_1;                    // RPME
            public double ENG_TORQUE_PERCENT_1;                         // TQ
            public double ELECTRICAL_TOTAL_LOAD_AMPS;                   // AMPS
            public double TURB_ENG_ITT_1;                               // ITT
            public double ENG_OIL_TEMPERATURE_1;                        // OILT
            public double FUEL_TOTAL_QUANTITY;                          // FUEL
            public double TURB_ENG_CORRECTED_N1_1;                      // N1
            public double ENG_OIL_PRESSURE_1;                           // OILP 
            public double ENG_TRANSMISSION_PRESSURE_1;                  // XMSNP
            public double ENG_TRANSMISSION_TEMPERATURE_1;               // XMSNT
            public double ELECTRICAL_MASTER_BATTERY;                    // BATSW
            public double CIRCUIT_NAVCOM1_ON;                           // NAVCOM1
            public double FUEL_PRESSURE;                                // FUELP?
            public bool MASTER_ELECTRICAL_BUS_POWERED;                  // MASTER BUS
            public double AIRSPEED_2;                                   // IAS
        };


        private long Mapper(long value, long fromLow, long fromHigh, long toLow, long toHigh)
        {
            /// <summary>
            /// Re-maps a number from one range to another, similar to the Arduino map() function.
            /// </summary>
            /// <param name="value">The input value to map.</param>
            /// <param name="fromLow">The lower bound of the value's current range.</param>
            /// <param name="fromHigh">The upper bound of the value's current range.</param>
            /// <param name="toLow">The lower bound of the value's target range.</param>
            /// <param name="toHigh">The upper bound of the value's target range.</param>
            /// <returns>The mapped value in the target range.</returns>


            // The formula for the Arduino map() function
            // Need to check how this handles the from being higher than the to range
            // and whether it handles values outside the from range.
            // It should handle both of those cases but need to test that.
            return (value - fromLow) * (toHigh - toLow) / (fromHigh - fromLow) + toLow;

        }

        private int TQ_Process(int newValue)
        {
            // If the short code is TQ then we need to convert the value from a percentage to the corresponding value for the front panel
            // The front panel expects a value between 37 and 176 for the torque servo, which corresponds to 0% and 100% respectively.
            // So we need to map the input value (0-100) to the range of 37-176.
            int mappedvalue = (int)Mapper(newValue, 0, 120,
                ServMinPosition[(int)Servos.EngTorquePercent1], ServMaxPosition[(int)Servos.EngTorquePercent1]);
            return mappedvalue;
        }

        private int IAS_Process(long newValue)
        {
            // 0  - 173
            // 20 - 165
            // 40 - 142
            // 60 - 115
            // 80 - 84
            // 90 - 74
            //100 - 55
            //110 - 50
            //120 - 40
            //130 - 29
            //140 - 22
            //150 - 10
            switch (newValue)
            {
                case <= 20:
                    return (int)Mapper(newValue, 0, 20, 173, 165);
                case <= 40:
                    return (int)Mapper(newValue, 20, 40, 165, 142);
                case <= 60:
                    return (int)Mapper(newValue, 40, 60, 142, 115);
                case <= 80:
                    return (int)Mapper(newValue, 60, 80, 115, 84);
                case <= 90:
                    return (int)Mapper(newValue, 80, 90, 84, 74);
                case <= 100:
                    return (int)Mapper(newValue, 90, 100, 74, 55);
                case <= 110:
                    return (int)Mapper(newValue, 100, 110, 55, 50);
                case <= 120:
                    return (int)Mapper(newValue, 110, 120, 50, 40);
                case <= 130:
                    return (int)Mapper(newValue, 120, 130, 40, 29);
                case <= 140:
                    return (int)Mapper(newValue, 130, 140, 29, 22);
                case <= 150:
                    return (int)Mapper(newValue, 140, 150, 22, 10);
                case > 150:
                    return 10; ;

            }
        }


        private int FUEL_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 75,
                ServMinPosition[(uint)(Servos.FuelTotalQuantity)], ServMaxPosition[(uint)(Servos.FuelTotalQuantity)]);
            return mappedvalue;
        }

        private int VSI_Process(long newValue)
        {
            //-6000 - 178
            //-4000 - 161
            //-2000 - 134
            //-1000 - 115
            // 0    - 93
            // 1000 - 70
            // 2000 - 52
            // 4000 - 28
            // 6000 - 15
            switch (newValue)
            {
                case <= -6000:
                    return 178;
                case <= -4000:
                    return (int)Mapper(newValue, -6000, -4000, 178, 161);
                case <= -2000:
                    return (int)Mapper(newValue, -4000, -2000, 161, 134);
                case <= -1000:
                    return (int)Mapper(newValue, -2000, -1000, 134, 115);
                case <= 0:
                    return (int)Mapper(newValue, -1000, 0, 115, 93);
                case <= 1000:
                    return (int)Mapper(newValue, 0, 1000, 93, 70);
                case <= 2000:
                    return (int)Mapper(newValue, 1000, 2000, 70, 52);
                case <= 4000:
                    return (int)Mapper(newValue, 2000, 4000, 52, 28);
                case <= 6000:
                    return (int)Mapper(newValue, 4000, 6000, 28, 15);
                case > 6000:
                    return 15;

                default:
                    return 93;
            }

        }

        private int OILP_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 150,
                ServMinPosition[(uint)(Servos.EngOilPressure1)], ServMaxPosition[(uint)(Servos.EngOilPressure1)]);
            return mappedvalue;
        }
        private int OILT_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 150,
                ServMinPosition[(uint)(Servos.EngOilTemperature1)], ServMaxPosition[(uint)(Servos.EngOilTemperature1)]);
            return mappedvalue;
        }

        private int XMSNP_Process(long newValue)
        {

            int mappedvalue = (int)Mapper(newValue, 0, 110,
                ServMinPosition[(uint)(Servos.EngTransmissionPressure1)], ServMaxPosition[(uint)(Servos.EngTransmissionPressure1)]);
            return mappedvalue;
        }
        private int XMSNT_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 110,
                ServMinPosition[(uint)(Servos.EngTransmissionTemperature1)], ServMaxPosition[(uint)(Servos.EngTransmissionTemperature1)]);
            return mappedvalue;
        }

        private int ITT_Process(long newValue)
        {
            // 0 - 159
            // 1 - 159
            // 600 - 134
            // 700 - 101
            // 800 - 65
            // 900 - 44

            /*
            float myvalue = (float)(newValue);
            myvalue -= 491;
            myvalue = (float)(myvalue * (3.8 / 9.0));
            myvalue = (int)(myvalue);
            newValue = (long)myvalue;
            */
            //myvalue = (myvalue − 491) *(5 / 9));
            switch (newValue)
            {
                case <= 100:
                    return (int)(159);
                case <= 600:
                    return (int)(Mapper(newValue, 100, 600, 159, 134));
                case <= 700:
                    return (int)(Mapper(newValue, 600, 700, 134, 101));
                case <= 800:
                    return (int)(Mapper(newValue, 700, 800, 101, 65));
                case <= 900:
                    return (int)(Mapper(newValue, 800, 900, 65, 44));
                default:
                    return (int)(44);
            }

        }

        private int PITCH_Process(long newValue)
        {
            newValue = newValue * -1;
            int mappedvalue = (int)Mapper(newValue, -90, +90,
                ServMinPosition[(uint)(Servos.AttitudeIndicatorPitchDegrees)], ServMaxPosition[(uint)(Servos.AttitudeIndicatorPitchDegrees)]);
            return mappedvalue;
        }

        private int ROLL_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, -90, 90,
                ServMinPosition[(uint)(Servos.AttitudeIndicatorBankDegrees)], ServMaxPosition[(uint)(Servos.AttitudeIndicatorBankDegrees)]);
            return mappedvalue;
        }

        private int N1_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 100,
                ServMinPosition[(uint)(Servos.TurbEngCorrectedN11)], ServMaxPosition[(uint)(Servos.TurbEngCorrectedN11)]);
            return mappedvalue;
        }

        private int FLOAD_Process(long newValue)
        {
            int mappedvalue = (int)Mapper(newValue, 0, 30,
                ServMinPosition[(uint)(Servos.FuelLoad)], ServMaxPosition[(uint)(Servos.FuelLoad)]);
            return mappedvalue;
        }

        private int ELOAD_Process(long newValue)
        {
             int mappedvalue = (int)Mapper(newValue, 0, 100,
                ServMinPosition[(uint)(Servos.ElectricalLoad)], ServMaxPosition[(uint)(Servos.ElectricalLoad)]);
            return mappedvalue;
        }



        // Configures the status label depending on if we're connected or not 
        private void configureForm()
        {
            if (FSUIPCConnection.IsOpen)
            {
                this.lblConnectionStatus.Text = "Connected to " + FSUIPCConnection.FlightSimVersionConnected.ToString();
                this.lblConnectionStatus.ForeColor = Color.Green;
            }
            else
            {
                this.lblConnectionStatus.Text = "Disconnected. Looking for Flight Simulator...";
                this.lblConnectionStatus.ForeColor = Color.Red;
            }
        }

        // Form is closing so stop all the timers and close FSUIPC Connection
        private void frmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            this.timerConnection.Stop();
            this.timerMain.Stop();
            FSUIPCConnection.Close();
        }


    }
}
