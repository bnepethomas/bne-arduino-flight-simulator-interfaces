/*

  ////////////////////---||||||||||********||||||||||---\\\\\\\\\\\\\\\\\\\\
  //||                  FUNCTION = Jet Ranger Servo                     ||\\
  //||            ARDUINO PROCESSOR TYPE = Arduino Mega 2560            ||\\
  //||      ARDUINO CHIP SERIAL NUMBER = SN -                           ||\\
  //||                    CONNECTED COM PORT = COM                      ||\\
  //||            ****DO CHECK S/N BEFORE UPLOAD NEW DATA****           ||\\
  ////////////////////---||||||||||********||||||||||---\\\\\\\\\\\\\\\\\\\\


*/
// One row of a calibration table: an input value (deg) and the raw servo position (pos) for it. Declared here, before any function, so that the prototypes
// the Arduino builder generates can refer to it.
struct DegToServoPosEntry {
  long deg;
  int pos;
};

// Master flag for throwing debug messages
bool Debug_Display = false;

#define GREEN_STATUS_LED_PORT 14
#define RED_STATUS_LED_PORT 15  // RED LED is used for monitoring ethernet

#define BACK_LIGHTS 5  // PCB: D5 = BACKLIGHT_PWM

// Backlight control. The backlight follows the main bus (BPWR:1/0 from the bridge: 1 = main bus 20 V or more) and the last
// brightness command (C,B:0-15). Until a C,B command has been received it uses BacklightDefaultPwm; once one has, the last
// commanded level is used every time power is applied. While the main bus is below 20 V the backlight is off.
// It is also off while the no-data watchdog has fired (no UDP packet for 30 s, including after power-up with no PC), and comes back
// at the same level when data resumes.
#define BacklightDefaultPwm 65
bool backlightPowered = true;        // true until the bridge reports the main bus is down
bool backlightNoData = false;        // true while the no-data watchdog has fired
int backlightCommandedPwm = -1;      // PWM from the last C,B command; -1 = none received yet

// ---------------------------------------------------------------------------------------------------------------------------------------------
// Start-up backlight. From reset every controller keeps its backlight ON (at the commanded or default level), whatever the no-data watchdog or the
// bridge's BPWR says, until the 13 Stepper controller, which is the last to finish its start-up, announces that start-up is complete. The announcement
// is the text "STARTUPDONE" sent to UDP port 13138 of every other controller (a port of its own, so it never counts as data for the 30 second no-data
// watchdog). The hold then ends: the backlight goes off and the bridge switches it on again (BPWR:1) as usual. If the announcement never comes (the
// Stepper controller is off) the hold ends by itself after STARTUP_BACKLIGHT_MAX_MS.
// ---------------------------------------------------------------------------------------------------------------------------------------------
#define STARTUP_SYNC_PORT 13138
#define STARTUP_BACKLIGHT_MAX_MS 180000UL
#define STARTUP_BACKLIGHT_PWM 255          // 100 percent while the start-up hold is on, whatever was commanded
#define AFTER_STARTUP_BACKLIGHT_PWM 179    // 70 percent: the commanded level when the hold ends (the backlight then goes off until BPWR:1)
bool backlightStartupHold = true;
void applyBacklight();
void endBacklightStartupHold(const String& why);
void refreshAfterStartupHold();   // redraws the OLEDs and puts the indicator lamps back to their normal state

void applyBacklight() {
  int pwm = 0;
  if (backlightStartupHold) pwm = STARTUP_BACKLIGHT_PWM;   // 100 percent until the Stepper controller announces start-up is complete
  else if (backlightPowered && !backlightNoData) pwm = (backlightCommandedPwm >= 0) ? backlightCommandedPwm : BacklightDefaultPwm;
  analogWrite(BACK_LIGHTS, pwm);
}

// Ends the start-up hold: the backlight goes off, and stays off until the bridge reports the main bus is up (BPWR:1).
void endBacklightStartupHold(const String& why) {
  if (!backlightStartupHold) return;
  backlightStartupHold = false;
  backlightPowered = false;
  backlightCommandedPwm = AFTER_STARTUP_BACKLIGHT_PWM;   // 70 percent from now on, until a C,B command changes it
  applyBacklight();
  SendDebug("Start-up backlight off (" + why + ")");
  refreshAfterStartupHold();
}
#define FLASH_TIME 200

unsigned long NEXT_STATUS_TOGGLE_TIMER = 0;
bool RED_LED_STATE = false;
bool GREEN_LED_STATE = true;
unsigned long timeSinceRedLedChanged = 0;


// ################################ BEGIN ETHERNET #######################################
#define Ethernet_In_Use 1


int Reflector_In_Use = 1;

// When Using Arduino Due this is not supported
/*
#define DCSBIOS_IRQ_SERIAL
#include "DcsBios.h"
*/

// Ethernet Related
#include <SPI.h>
#include <Ethernet.h>
#include <EthernetUdp.h>

// These local Mac and IP Address will be reassigned early in startup based on
// the device ID as set by address pins
byte mac[] = { 0xA8, 0x61, 0x0A, 0x9E, 0x83, 0x02 };
String sMac = "A8:61:0A:9E:83:02";
IPAddress ip(172, 16, 1, 102);
String strMyIP = "172.16.1.102";

// Raspberry Pi is Target
IPAddress reflectorIP(172, 16, 1, 10);
String strreflectorIP = "X.X.X.X";




// UDP_TO_HID board (USB-HID bridge) - receives "<idx>,<state>" button events,
// see SendButtonToHid() below.
IPAddress hidIP(172, 16, 1, 11);
const unsigned int hidPort = 4210;

const unsigned int localport = 7788;
const unsigned int localdebugport = 7795;
const unsigned int MSFSport = 13136;
const unsigned int aliveport = 13137;
const unsigned int reflectorport = 27000;


int packetSize;
int debugLen;
EthernetUDP udp;
EthernetUDP debugUDP;
EthernetUDP max7219udp;  // Max7219
EthernetUDP MSFSudp;     // Listens to MSFS light commands
EthernetUDP aliveudp;    // Sends keepalives to monitoring application
EthernetUDP startupSyncUdp;  // Start-up backlight announcement (UDP port 13138)

int MSFSpacketsize;
int MSFSLen;

const unsigned long aliveinterval = 10000;
long lastalivesent = 0;
const unsigned long incomingcheckinterval = 5;
long lastincomingpacketcheck = 0;
bool servosZeroed = false;
// No-data watchdog threshold - see the ResetGaugesToZero() call in loop().
const unsigned long noDataTimeoutMs = 30000;


#define EthernetStartupDelay 500
#define ES1_RESET_PIN 53

const unsigned long delayBeforeSendingPacket = 3000;
unsigned long ethernetStartTime = 0;
String BoardName = "Jet Ranger Servo: ";

char packetBuffer[1000];     //buffer to store the incoming data
char outpacketBuffer[1000];  //buffer to store the outgoing data

// ---------------------------------------------------------------------------------------------------------------------------------------------
// Firmware version. RAISE FIRMWARE_BUILD BY ONE EVERY TIME THIS SKETCH IS CHANGED (and FIRMWARE_VERSION for a larger change). The board sends the
// version, the build number and the date and time it was compiled to the debug stream at start-up and whenever it receives "C,VERSION:1", so the
// code on a board can be checked against the sketch.
// ---------------------------------------------------------------------------------------------------------------------------------------------
#define FIRMWARE_NAME "Servo Controller"
#define FIRMWARE_VERSION "1.0"
#define FIRMWARE_BUILD 12

String firmwareText() {
  return String(F(FIRMWARE_NAME " firmware ")) + F(FIRMWARE_VERSION) + F(" build ") + String(FIRMWARE_BUILD) + F(" compiled ") + F(__DATE__ " " __TIME__);
}

// The firmware version for the heartbeat: " FW:1.0.2" is version 1.0, build 2. The Health Monitor shows it in its voltage table.
String firmwareHeartbeatText() {
  return String(F(" FW:")) + F(FIRMWARE_VERSION) + F(".") + String(FIRMWARE_BUILD);
}

void SendDebug(String MessageToSend) {
  MessageToSend = BoardName + MessageToSend;
  if ((Reflector_In_Use == 1) && (Ethernet_In_Use == 1)) {
    udp.beginPacket(reflectorIP, reflectorport);
    udp.print(MessageToSend);
    udp.endPacket();
  }
}

// ################################ END ETHERNET #######################################


// ********************** Added Smoothing Filter for AOA Indexer Brightness
// Not used in UIP combined controller
// From https://github.com/jonnieZG/EWMA
#include <Ewma.h>

// ********************* End Smoothing Filter *************




// ################################ BEGIN WARNING LIGHTS #######################################

String Rotor_RPM_Low = "0";       //RLOW
String Engine_Out = "0";          //EOUT
String Trans_Oil_Pressure = "0";  //TOPW
String Trans_Oil_Temp = "0";
;                              //TOTW
String Battery_Temp = "0";     //BTMP
String Battery_Hot = "0";      //BHOT
String Trans_Chip = "0";       //TC
String Baggage_Door = "0";     //BD
String Engine_Chip = "0";      //EC
String TR_Chip = "0";          //TRC
String Fuel_Pump = "0";        //FPMP
String AFT_Fuel_Filter = "0";  //FFLTR
String Gen_Fail = "0";         //GENF
String Low_Fuel = "0";         //LOWF
String SC_Fail = "0";          //SCF
String TOT_Warning = "0";      //TOT

#define D_Rotor_RPM_Low A2
#define D_Engine_Out A1
#define D_Trans_Oil_Pressure A3
#define D_Trans_Oil_Temp A4
#define D_Battery_Temp A6
#define D_Battery_Hot A5
#define D_Trans_Chip A9
#define D_Baggage_Door A10
#define D_Engine_Chip A7
#define D_TR_Chip A8
#define D_Fuel_Pump A11
#define D_AFT_Fuel_Filter A12
#define D_Gen_Fail A13
#define D_Low_Fuel A14
#define D_SC_Fail A15
#define D_TOT_LED 46  // PCB: D46 = PWM_TOT_LED, through R21 (220R) to J28 TOT_LED (switched on/off only: Servo.h uses the D46 timer)
#define SPARE1 XX
#define SPARE2 XX
#define SPARE3 XX

void InitialiseWarningLights() {
  pinMode(D_Rotor_RPM_Low, OUTPUT);
  pinMode(D_Engine_Out, OUTPUT);
  pinMode(D_Trans_Oil_Pressure, OUTPUT);
  pinMode(D_Trans_Oil_Temp, OUTPUT);
  pinMode(D_Battery_Temp, OUTPUT);
  pinMode(D_Battery_Hot, OUTPUT);
  pinMode(D_Trans_Chip, OUTPUT);
  pinMode(D_Baggage_Door, OUTPUT);
  pinMode(D_Engine_Chip, OUTPUT);
  pinMode(D_TR_Chip, OUTPUT);
  pinMode(D_Fuel_Pump, OUTPUT);
  pinMode(D_AFT_Fuel_Filter, OUTPUT);
  pinMode(D_Gen_Fail, OUTPUT);
  pinMode(D_Low_Fuel, OUTPUT);
  pinMode(D_SC_Fail, OUTPUT);
  pinMode(D_TOT_LED, OUTPUT);

  allOn();
}

// While the start-up hold is on every warning lamp stays lit, whatever the data says; the lamps' remembered states are applied when it ends.
void lampWrite(uint8_t pin, bool state) {
  digitalWrite(pin, backlightStartupHold ? HIGH : state);
}

void setWarningLightAll(bool State) {
  lampWrite(D_Rotor_RPM_Low, State);
  lampWrite(D_Engine_Out, State);
  lampWrite(D_Trans_Oil_Pressure, State);
  lampWrite(D_Trans_Oil_Temp, State);
  lampWrite(D_Battery_Temp, State);
  lampWrite(D_Battery_Hot, State);
  lampWrite(D_Trans_Chip, State);
  lampWrite(D_Baggage_Door, State);
  lampWrite(D_Engine_Chip, State);
  lampWrite(D_TR_Chip, State);
  lampWrite(D_Fuel_Pump, State);
  lampWrite(D_AFT_Fuel_Filter, State);
  lampWrite(D_Gen_Fail, State);
  lampWrite(D_Low_Fuel, State);
  lampWrite(D_SC_Fail, State);
  lampWrite(D_TOT_LED, State);
}


void allOff() {
  setWarningLightAll(false);
}

void allOn() {
  setWarningLightAll(true);
}

// ################################ END WARNING LIGHTS #######################################



// ################################ BEGIN SERVO #######################################


bool frontPanelDataChanged = false;
const unsigned long servoCheckInterval = 5;
long lastServoCheck = 0;


String ATTITUDE_INDICATOR_BANK_DEGREES = "";   // BANK
String ATTITUDE_INDICATOR_PITCH_DEGREES = "";  // PITCH
String ELECTRICAL_MASTER_BATTERY = "";         // BATSW
String navCom1Status = "";                     // NAVCOMM1
String AIRSPEED_2 = "";

bool powerAvailable = true;

#include <Servo.h>

Servo ROLL_SERVO;
Servo PITCH_SERVO;
Servo TURN_SERVO;
Servo SLIP_SERVO;





#define PITCH_PORT 26  // PCB: D26 = PWM_PITCH (J42 PITCH)
#define ROLL_PORT 27   // PCB: D27 = PWM_ROLL (J43 ROLL)
// Turn and slip indicator, on the two servo ports that were unused: the turn needle on the ELEC LOAD port and the slip ball on the FUEL LOAD port.
#define TURN_PORT 28   // PCB: D28 = PWM_TURN (J44 TURN)
#define SLIP_PORT 29   // PCB: D29 = PWM_SLIP (J45 SLIP)


enum Servos {
  AttitudeIndicatorBankDegrees,
  AttitudeIndicatorPitchDegrees,
  TurnIndicatorRate,
  SlipIndicatorBall,
  Number_of_Servos
};

// TURN was measured on the bench on 25 December 2026: centre 88, standard rate left 69, standard rate right 107, full scale left 51, full scale right 127. SLIP was measured on the bench on 25 December 2026: centre 90, full left 167, full right 16 (descending, like pitch). Calibrate them as described at TURN_DEG_TABLE
// below, then put the measured end and centre positions here too, so the self-test sweeps and the no-data reset use the same numbers.
//                       BANK PITCH TURN SLIP
int aServMinPosition[] = { 5, 166, 51, 167 };
int aServMaxPosition[] = { 179, 70, 127, 16 };
int aServZeroPosition[] = { 93, 113, 88, 90 };
int aServoPosition[] = { 000, 000, 000, 000 };
int aTargetServoPosition[] = { 444, 555, 90, 90 };
long aServoLastupdate[] = { 000, 000, 000, 000 };
bool aServoIdle[] = { 0, 0, 0, 0 };














// Attitude Pitch degrees-to-servo-position calibration table, hand-measured
// on the bench (same struct/interpolation pattern the stepper sketches use
// for their own real-unit calibration tables, e.g. EGT_C_TABLE in
// JET_RANGER_STEPPER_CONTROLLER.ino). "pos" is the raw servo position for
// PITCH_SERVO.write() (0-180, same units as aServMinPosition[]/
// aServMaxPosition[]/aServZeroPosition[] above). Descending pos as deg
// increases (-30 -> 179, 0 -> 113, +30 -> 70) matches this servo's existing
// min/max/zero convention. Sorted ascending by deg - pitchDegToServoPos()
// below relies on that order. Replaces the previous raw-passthrough
// behaviour, where the incoming "PITCH" value was assumed to already be a
// pre-converted servo position computed on the sender's side - the wire
// value is real degrees now.
// (struct DegToServoPosEntry is declared near the top of the file, before the first function, so that the Arduino-generated prototypes can use it.)

const DegToServoPosEntry PITCH_DEG_TABLE[] = {
  { -30, 179 },
  { 0, 113 },
  { 30, 70 },
};
const int PITCH_DEG_TABLE_SIZE = sizeof(PITCH_DEG_TABLE) / sizeof(PITCH_DEG_TABLE[0]);

// Converts a requested attitude pitch in degrees into a servo position by
// linear interpolation between the two nearest PITCH_DEG_TABLE rows. A deg
// value outside the table's -30..30 range is clamped to whichever end is
// nearest rather than extrapolated.
int pitchDegToServoPos(float deg) {
  if (deg <= PITCH_DEG_TABLE[0].deg) return PITCH_DEG_TABLE[0].pos;
  if (deg >= PITCH_DEG_TABLE[PITCH_DEG_TABLE_SIZE - 1].deg) return PITCH_DEG_TABLE[PITCH_DEG_TABLE_SIZE - 1].pos;

  for (int i = 0; i < PITCH_DEG_TABLE_SIZE - 1; i++) {
    long degLo = PITCH_DEG_TABLE[i].deg;
    long degHi = PITCH_DEG_TABLE[i + 1].deg;
    if (deg >= degLo && deg <= degHi) {
      int posLo = PITCH_DEG_TABLE[i].pos;
      int posHi = PITCH_DEG_TABLE[i + 1].pos;
      return posLo + (int)round((double)(deg - degLo) * (posHi - posLo) / (double)(degHi - degLo));
    }
  }
  return PITCH_DEG_TABLE[0].pos;  // unreachable - every deg is covered by the clamps or the loop above
}

// Pitch
void SetPITCH(int TargetValue) {
  if (PITCH_SERVO.attached() == false) {
    PITCH_SERVO.attach(PITCH_PORT);
  }
  aServoLastupdate[AttitudeIndicatorPitchDegrees] = millis();
  aServoIdle[AttitudeIndicatorPitchDegrees] = false;

  PITCH_SERVO.write(TargetValue);
}

// Attitude Bank/Roll degrees-to-servo-position calibration table,
// hand-measured on the bench (reuses the DegToServoPosEntry struct
// PITCH_DEG_TABLE above). "pos" is the raw servo position for
// ROLL_SERVO.write(). Endpoints (5/179) and the 0deg point (93) all match
// aServMinPosition[]/aServMaxPosition[]/aServZeroPosition[] exactly -
// aServZeroPosition[]'s Bank entry was updated from 91 to 93 to match
// this table's bench-measured 0deg point, so the setup-time self-test
// sweep and the no-data-watchdog's ResetGaugesToZero() both now return
// this servo to the same position bankDegToServoPos(0) does. Sorted
// ascending by deg - bankDegToServoPos() below relies on that order.
// Replaces the previous
// raw-passthrough behaviour, where the incoming "BANK" value was assumed
// to already be a pre-converted servo position - the wire value is real
// degrees now, same as PITCH above.
const DegToServoPosEntry BANK_DEG_TABLE[] = {
  { -90, 5 },
  { 0, 93 },
  { 90, 179 },
};
const int BANK_DEG_TABLE_SIZE = sizeof(BANK_DEG_TABLE) / sizeof(BANK_DEG_TABLE[0]);

// Converts a requested attitude bank/roll in degrees into a servo
// position by linear interpolation between the two nearest
// BANK_DEG_TABLE rows (same pattern as pitchDegToServoPos() above). A deg
// value outside the table's -90..90 range is clamped to whichever end is
// nearest rather than extrapolated.
int bankDegToServoPos(float deg) {
  if (deg <= BANK_DEG_TABLE[0].deg) return BANK_DEG_TABLE[0].pos;
  if (deg >= BANK_DEG_TABLE[BANK_DEG_TABLE_SIZE - 1].deg) return BANK_DEG_TABLE[BANK_DEG_TABLE_SIZE - 1].pos;

  for (int i = 0; i < BANK_DEG_TABLE_SIZE - 1; i++) {
    long degLo = BANK_DEG_TABLE[i].deg;
    long degHi = BANK_DEG_TABLE[i + 1].deg;
    if (deg >= degLo && deg <= degHi) {
      int posLo = BANK_DEG_TABLE[i].pos;
      int posHi = BANK_DEG_TABLE[i + 1].pos;
      return posLo + (int)round((double)(deg - degLo) * (posHi - posLo) / (double)(degHi - degLo));
    }
  }
  return BANK_DEG_TABLE[0].pos;  // unreachable - every deg is covered by the clamps or the loop above
}

// Roll
void SetROLL(int TargetValue) {
  if (ROLL_SERVO.attached() == false) {
    ROLL_SERVO.attach(ROLL_PORT);
  }
  aServoLastupdate[AttitudeIndicatorBankDegrees] = millis();
  aServoIdle[AttitudeIndicatorBankDegrees] = false;

  ROLL_SERVO.write(TargetValue);
}






// Turn needle: degrees per second (right turn positive, 3 = standard rate, the "2 MIN" mark) to servo position. Ball: percent of full deflection
// (right positive) to servo position. Both tables are FIRST GUESSES, a straight line through the centre at 90: measure them on the bench with the raw
// codes TURNRAW and SLIPRAW (e.g. D,TURNRAW:120), which bypass the tables, and enter the positions where the needle sits on the standard-rate marks and
// the ball sits centred and against each end (both tables below are measured). If a needle moves the wrong way, swap the two end positions. Sorted ascending by the first number.
const DegToServoPosEntry TURN_DEG_TABLE[] = {
  { -6, 51 },    // full scale left, measured 25 December 2026
  { -3, 69 },    // standard rate left (the L mark), measured
  { 0, 88 },     // centred, measured
  { 3, 107 },    // standard rate right (the R mark), measured
  { 6, 127 },    // full scale right, measured
};
const int TURN_DEG_TABLE_SIZE = sizeof(TURN_DEG_TABLE) / sizeof(TURN_DEG_TABLE[0]);

const DegToServoPosEntry SLIP_PCT_TABLE[] = {
  { -100, 167 },   // full left, measured 25 December 2026
  { 0, 90 },       // centred
  { 100, 16 },     // full right
};
const int SLIP_PCT_TABLE_SIZE = sizeof(SLIP_PCT_TABLE) / sizeof(SLIP_PCT_TABLE[0]);

// Linear interpolation in a DegToServoPosEntry table, clamped to its ends (the same rule as pitchDegToServoPos() and bankDegToServoPos()).
int tableToServoPos(const DegToServoPosEntry* table, int size, float x) {
  if (x <= table[0].deg) return table[0].pos;
  if (x >= table[size - 1].deg) return table[size - 1].pos;
  for (int i = 0; i < size - 1; i++) {
    long lo = table[i].deg;
    long hi = table[i + 1].deg;
    if (x >= lo && x <= hi) {
      return table[i].pos + (int)round((double)(x - lo) * (table[i + 1].pos - table[i].pos) / (double)(hi - lo));
    }
  }
  return table[0].pos;
}

// Turn needle
void SetTURN(int TargetValue) {
  if (TURN_SERVO.attached() == false) {
    TURN_SERVO.attach(TURN_PORT);
  }
  aServoLastupdate[TurnIndicatorRate] = millis();
  aServoIdle[TurnIndicatorRate] = false;

  TURN_SERVO.write(TargetValue);
}

// Slip ball
void SetSLIP(int TargetValue) {
  if (SLIP_SERVO.attached() == false) {
    SLIP_SERVO.attach(SLIP_PORT);
  }
  aServoLastupdate[SlipIndicatorBall] = millis();
  aServoIdle[SlipIndicatorBall] = false;

  SLIP_SERVO.write(TargetValue);
}

void UpdateServoPos() {
  bool positionUpdated = false;

  // Walk though all Servos and see if we need to update a servo location
  for (int i = 0; i < Number_of_Servos; i++) {
    positionUpdated = false;

    if (aTargetServoPosition[i] > aServoPosition[i]) {
      aServoPosition[i]++;
      positionUpdated = true;
    } else if (aTargetServoPosition[i] < aServoPosition[i]) {
      aServoPosition[i]--;
      positionUpdated = true;
    }

    if (positionUpdated == true) {
      switch (i) {
        case AttitudeIndicatorBankDegrees:
          SetROLL(aServoPosition[AttitudeIndicatorBankDegrees]);
          break;
        case AttitudeIndicatorPitchDegrees:
          SetPITCH(aServoPosition[AttitudeIndicatorPitchDegrees]);
          break;
        case TurnIndicatorRate:
          SetTURN(aServoPosition[TurnIndicatorRate]);
          break;
        case SlipIndicatorBall:
          SetSLIP(aServoPosition[SlipIndicatorBall]);
          break;
        default:
          break;
      }
    }
  }
}

// No-data watchdog - see the timeout check in loop() below. Sets every
// gauge's *target* position back to its calibrated zero
// (aServZeroPosition[], the same array setup()'s post-self-test-sweep
// block and every real "CODE:0" UDP packet's map(0, ...) would resolve
// to) and lets the normal UpdateServoPos() ±1-per-tick easing (right
// below) carry each servo there smoothly, exactly like any other target
// change. Deliberately does NOT write the servos directly the way an
// earlier, since-removed commented-out draft of this feature did - that
// approach wrote the physical position immediately but left
// aServoPosition[]/aTargetServoPosition[] stale, so the next real UDP
// value would have made UpdateServoPos() ease from the wrong remembered
// position instead of the just-zeroed one.
void ResetGaugesToZero() {
  for (int i = 0; i < Number_of_Servos; i++) {
    aTargetServoPosition[i] = aServZeroPosition[i];
  }
  setWarningLightAll(false);

  // The backlight goes out too (applyBacklight() keeps it off while backlightNoData is set).
  backlightNoData = true;
  applyBacklight();

  // Also reset the remembered per-lamp states. HandleOutputValuePair() only
  // drives a lamp when the incoming value differs from these strings, so
  // leaving a stale "1" here would make the sim's next "1" look unchanged
  // and the lamp would stay dark after a timeout.
  Rotor_RPM_Low = "0";
  Engine_Out = "0";
  Trans_Oil_Pressure = "0";
  Trans_Oil_Temp = "0";
  Battery_Temp = "0";
  Battery_Hot = "0";
  Trans_Chip = "0";
  Baggage_Door = "0";
  Engine_Chip = "0";
  TR_Chip = "0";
  Fuel_Pump = "0";
  AFT_Fuel_Filter = "0";
  Gen_Fail = "0";
  Low_Fuel = "0";
  SC_Fail = "0";
  TOT_Warning = "0";
}

// After the hold: each warning lamp goes back to the state the bridge last sent for it (all off if nothing has been sent, or the no-data timeout has cleared them).
void refreshAfterStartupHold() {
  lampWrite(D_Rotor_RPM_Low, Rotor_RPM_Low == "1");
  lampWrite(D_Engine_Out, Engine_Out == "1");
  lampWrite(D_Trans_Oil_Pressure, Trans_Oil_Pressure == "1");
  lampWrite(D_Trans_Oil_Temp, Trans_Oil_Temp == "1");
  lampWrite(D_Battery_Temp, Battery_Temp == "1");
  lampWrite(D_Battery_Hot, Battery_Hot == "1");
  lampWrite(D_Trans_Chip, Trans_Chip == "1");
  lampWrite(D_Baggage_Door, Baggage_Door == "1");
  lampWrite(D_Engine_Chip, Engine_Chip == "1");
  lampWrite(D_TR_Chip, TR_Chip == "1");
  lampWrite(D_Fuel_Pump, Fuel_Pump == "1");
  lampWrite(D_AFT_Fuel_Filter, AFT_Fuel_Filter == "1");
  lampWrite(D_Gen_Fail, Gen_Fail == "1");
  lampWrite(D_Low_Fuel, Low_Fuel == "1");
  lampWrite(D_SC_Fail, SC_Fail == "1");
  lampWrite(D_TOT_LED, TOT_Warning == "1");
}

int ServoIdleTime = 1000;
void CheckServoIdleTime() {

  // PITCH
  if (aServoIdle[AttitudeIndicatorPitchDegrees] == false) {
    //Need to see if we have hit time to detach
    if ((millis() - aServoLastupdate[AttitudeIndicatorPitchDegrees]) >= ServoIdleTime) {
      if (PITCH_SERVO.attached() == true) {
        PITCH_SERVO.detach();
      }
      aServoIdle[AttitudeIndicatorPitchDegrees] = true;
      SendDebug("Detaching Pitch Servo");
    }
  };

  // ROLL
  if (aServoIdle[AttitudeIndicatorBankDegrees] == false) {
    //Need to see if we have hit time to detach
    if ((millis() - aServoLastupdate[AttitudeIndicatorBankDegrees]) >= ServoIdleTime) {
      if (ROLL_SERVO.attached() == true) {
        ROLL_SERVO.detach();
      }
      aServoIdle[AttitudeIndicatorBankDegrees] = true;
      SendDebug("Detaching Roll Servo");
    }
  };

  // TURN (no debug message: the turn needle moves and rests often)
  if (aServoIdle[TurnIndicatorRate] == false) {
    if ((millis() - aServoLastupdate[TurnIndicatorRate]) >= ServoIdleTime) {
      if (TURN_SERVO.attached() == true) {
        TURN_SERVO.detach();
      }
      aServoIdle[TurnIndicatorRate] = true;
    }
  };

  // SLIP
  if (aServoIdle[SlipIndicatorBall] == false) {
    if ((millis() - aServoLastupdate[SlipIndicatorBall]) >= ServoIdleTime) {
      if (SLIP_SERVO.attached() == true) {
        SLIP_SERVO.detach();
      }
      aServoIdle[SlipIndicatorBall] = true;
    }
  };
}


// ################################ END SERVO #######################################


// ########################################## BEGIN MSFS DATA RECEIVER ########################################

// This code is based on UIP_MAX7219_NEXTRON_POWER_RELAY in the Hornet Project


void ProcessReceivedMSFSString() {


  // Reading values from packetBuffer which is global
  // All received values are strings for readability
  // NHandles multiple attribute Values in a single packet
  //    D,1:0,2:1,3:1,4:1,5:0,6:0,7:0,8:0,9:1,10:1


  bool bLocalDebug = true;
  char *ParameterNamePtr;
  char *ParameterValuePtr;

  //if (Debug_Display || bLocalDebug ) SendDebug("Processing Packet :" + String(millis()));
  // SendDebug("Processing MSFS Packet");

  bLocalDebug = false;

  String sWrkStr = "";

  const char *delim = ",";

  // Break the received packet into a series of tokens
  // If there is no match the pointer will be null, other points to first parameter
  ParameterNamePtr = strtok(packetBuffer, delim);



  String ParameterNameString(ParameterNamePtr);
  //if (Debug_Display || bLocalDebug ) SendDebug("Parameter Name " + String(ParameterNameString));
  //SendDebug("Parameter Name " + String(ParameterNameString));
  // Print all of the values received as a outer loop
  // and then split inner values
  /* get the first token */

  /* walk through other tokens */

  String wrkstring = "";

  //if (Debug_Display || bLocalDebug )
  //if (ParameterNamePtr != NULL) SendDebug("First Value is: " + String(ParameterNamePtr));
  if (ParameterNameString[0] == 'D') {
    //Handling a Data Packet
    //if (Debug_Display || bLocalDebug ) SendDebug("Handling a Data Packet");
    ParameterNamePtr = strtok(NULL, delim);

    while (ParameterNamePtr != NULL) {
      //if (Debug_Display || bLocalDebug ) SendDebug( "Processing " + String(ParameterNamePtr) );

      wrkstring = String(ParameterNamePtr);
      HandleOutputValuePair(wrkstring);


      ParameterNamePtr = strtok(NULL, delim);
    }



    return;
    // End Handling a Data Packet
  } else if (ParameterNameString[0] == 'C') {
    // Handling a Control Packet
    //if (Debug_Display || bLocalDebug ) SendDebug("Handling a Control Packet");

    ParameterNamePtr = strtok(NULL, delim);

    while (ParameterNamePtr != NULL) {
      //if (Debug_Display || bLocalDebug )SendDebug( "Processing " + String(ParameterNamePtr) );

      wrkstring = String(ParameterNamePtr);
      HandleControlString(wrkstring);

      ParameterNamePtr = strtok(NULL, delim);
    }


    return;

    // Handling a Control Packet
  } else {
    // Unknown Packet Type
    //if (Debug_Display || bLocalDebug ) SendDebug("Unknown Packet Type - ignoring packet");
    return;
  }
}

void HandleOutputValuePair(String str) {

  // We are expected a LedNumber which has XRRCC where X = Max7219 Unit, RR Row, CC Column
  bool bLocalDebug = false;


  //if (Debug_Display || bLocalDebug ) SendDebug("Handling " + str);
  //SendDebug("Handling " + str);

  int delimeterlocation = 0;
  String workstring = "";
  String ParameterName = "";
  String ParameterValue = "";



  delimeterlocation = str.indexOf(':');

  if (delimeterlocation == 0) {
    if (Debug_Display || bLocalDebug) SendDebug("**** WARNING no delimiter passed ****** Looking for :");
  } else {
    //if (Debug_Display || bLocalDebug ) SendDebug("Delimiter is located a position " + String(delimeterlocation));
    ParameterName = getValue(str, ':', 0);
    //if (Debug_Display || bLocalDebug ) SendDebug("lednumber is " + lednumber);
    ParameterValue = getValue(str, ':', 1);
    //if (Debug_Display || bLocalDebug ) SendDebug("ledvalue is " + ledvalue);

    // As the value could contain the null at the end of the string trim it out
    ParameterValue.trim();
    if (ParameterName == "BPWR") {
      // Backlight power from the bridge: 1 = main bus 20 V or more, 0 = off. See applyBacklight().
      bool powered = ParameterValue.toInt() != 0;
      if (powered != backlightPowered) {
        backlightPowered = powered;
        applyBacklight();
        SendDebug(powered ? "Backlight power on" : "Backlight power off");
      }
    } else if (ParameterName == "BANK") {
      //SendDebug("Received Bank: " + ParameterValue);
      // Real degrees now, via the bench-measured BANK_DEG_TABLE above
      // (-90deg->5, 0deg->93, +90deg->179) - no longer a raw pass-through
      // servo position. Parsed as float so the one-decimal wire value
      // reaches the interpolation before rounding to a servo position,
      // same as PITCH below.
      aTargetServoPosition[AttitudeIndicatorBankDegrees] = bankDegToServoPos(ParameterValue.toFloat());
    } else if (ParameterName == "PITCH") {
      //SendDebug("Received Pitch: " + ParameterValue);
      // Real degrees now, via the bench-measured PITCH_DEG_TABLE above
      // (-30deg->179, 0deg->113, +30deg->70), same pattern as BANK above.
      // Parsed as float so the one-decimal wire value reaches the
      // interpolation before rounding to a servo position.
      aTargetServoPosition[AttitudeIndicatorPitchDegrees] = pitchDegToServoPos(ParameterValue.toFloat());
    } else if (ParameterName == "BANKRAW") {
      // Distinct raw-position code, bypassing bankDegToServoPos() above -
      // same "<CODE>RAW" pattern the stepper sketches use for their own
      // calibrated gauges.
      aTargetServoPosition[AttitudeIndicatorBankDegrees] = ParameterValue.toInt();
    } else if (ParameterName == "PITCHRAW") {
      // Distinct raw-position code, bypassing pitchDegToServoPos() above.
      aTargetServoPosition[AttitudeIndicatorPitchDegrees] = ParameterValue.toInt();
    } else if (ParameterName == "TURN") {
      // Turn needle in degrees per second (right positive, 3 = standard rate), through TURN_DEG_TABLE.
      aTargetServoPosition[TurnIndicatorRate] = tableToServoPos(TURN_DEG_TABLE, TURN_DEG_TABLE_SIZE, ParameterValue.toFloat());
    } else if (ParameterName == "SLIP") {
      // Slip ball in percent of full deflection (right positive), through SLIP_PCT_TABLE.
      aTargetServoPosition[SlipIndicatorBall] = tableToServoPos(SLIP_PCT_TABLE, SLIP_PCT_TABLE_SIZE, ParameterValue.toFloat());
    } else if (ParameterName == "TURNRAW") {
      // Raw servo position for calibrating the turn needle (bypasses TURN_DEG_TABLE).
      aTargetServoPosition[TurnIndicatorRate] = constrain(ParameterValue.toInt(), 0, 180);
    } else if (ParameterName == "SLIPRAW") {
      // Raw servo position for calibrating the slip ball (bypasses SLIP_PCT_TABLE).
      aTargetServoPosition[SlipIndicatorBall] = constrain(ParameterValue.toInt(), 0, 180);
    } else if (ParameterName == "RLOW") {
      if (Rotor_RPM_Low != ParameterValue) {
        //SendDebug("Rotor Low RPM changed");
        Rotor_RPM_Low = ParameterValue;
        if (Rotor_RPM_Low == "1") {
          lampWrite(D_Rotor_RPM_Low, true);
        } else {
          lampWrite(D_Rotor_RPM_Low, false);
        }
      };
    } else if (ParameterName == "EOUT") {
      if (Engine_Out != ParameterValue) {
        //SendDebug("Transmission Temperature changed");
        Engine_Out = ParameterValue;
        if (Engine_Out == "1") {
          lampWrite(D_Engine_Out, true);
        } else {
          lampWrite(D_Engine_Out, false);
        }
      };
    } else if (ParameterName == "TOPW") {
      if (Trans_Oil_Pressure != ParameterValue) {
        //SendDebug("Transmission Pressure changed");
        Trans_Oil_Pressure = ParameterValue;
        if (Trans_Oil_Pressure == "1") {
          lampWrite(D_Trans_Oil_Pressure, true);
        } else {
          lampWrite(D_Trans_Oil_Pressure, false);
        }
      };
    } else if (ParameterName == "TOTW") {
      //SendDebug("Received Transmission Temperature: " + ParameterValue);
      if (Trans_Oil_Temp != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Trans_Oil_Temp = ParameterValue;
        if (Trans_Oil_Temp == "1") {
          lampWrite(D_Trans_Oil_Temp, true);
        } else {
          lampWrite(D_Trans_Oil_Temp, false);
        }
      };
    } else if (ParameterName == "BTMP") {
      if (Battery_Temp != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Battery_Temp = ParameterValue;
        if (Battery_Temp == "1") {
          lampWrite(D_Battery_Temp, true);
        } else {
          lampWrite(D_Battery_Temp, false);
        }
      };
    } else if (ParameterName == "BHOT") {
      if (Battery_Hot != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Battery_Hot = ParameterValue;
        if (Battery_Hot == "1") {
          lampWrite(D_Battery_Hot, true);
        } else {
          lampWrite(D_Battery_Hot, false);
        }
      };
    } else if (ParameterName == "TC") {
      if (Trans_Chip != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Trans_Chip = ParameterValue;
        if (Trans_Chip == "1") {
          lampWrite(D_Trans_Chip, true);
        } else {
          lampWrite(D_Trans_Chip, false);
        }
      };
    } else if (ParameterName == "BD") {

      if (Baggage_Door != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Baggage_Door = ParameterValue;
        if (Baggage_Door == "1") {
          lampWrite(D_Baggage_Door, true);
        } else {
          lampWrite(D_Baggage_Door, false);
        }
      };
    } else if (ParameterName == "EC") {

      if (Engine_Chip != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Engine_Chip = ParameterValue;
        if (Engine_Chip == "1") {
          lampWrite(D_Engine_Chip, true);
        } else {
          lampWrite(D_Engine_Chip, false);
        }
      };
    } else if (ParameterName == "TRC") {
      if (TR_Chip != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        TR_Chip = ParameterValue;
        if (TR_Chip == "1") {
          lampWrite(D_TR_Chip, true);
        } else {
          lampWrite(D_TR_Chip, false);
        }
      };
    } else if (ParameterName == "FPMP") {
      if (Fuel_Pump != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Fuel_Pump = ParameterValue;
        if (Fuel_Pump == "1") {
          lampWrite(D_Fuel_Pump, true);
        } else {
          lampWrite(D_Fuel_Pump, false);
        }
      };
    } else if (ParameterName == "FFLTR") {
      if (AFT_Fuel_Filter != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        AFT_Fuel_Filter = ParameterValue;
        if (AFT_Fuel_Filter == "1") {
          lampWrite(D_AFT_Fuel_Filter, true);
        } else {
          lampWrite(D_AFT_Fuel_Filter, false);
        }
      };
    } else if (ParameterName == "GENF") {
      if (Gen_Fail != ParameterValue) {
        SendDebug("Transmission Temperature changed");
        Gen_Fail = ParameterValue;
        if (Gen_Fail == "1") {
          lampWrite(D_Gen_Fail, true);
        } else {
          lampWrite(D_Gen_Fail, false);
        }
      };
    } else if (ParameterName == "LOWF") {
      if (Low_Fuel != ParameterValue) {
        Low_Fuel = ParameterValue;
        if (Low_Fuel == "1") {
          lampWrite(D_Low_Fuel, true);
        } else {
          lampWrite(D_Low_Fuel, false);
        }
      };
    } else if (ParameterName == "SCF") {
      if (SC_Fail != ParameterValue) {
        SC_Fail = ParameterValue;
        if (SC_Fail == "1") {
          lampWrite(D_SC_Fail, true);
        } else {
          lampWrite(D_SC_Fail, false);
        }
      };
    } else if (ParameterName == "TOT") {
      // The TOT warning light. Only the bridge sets it; the TOT CLEAR switch does not.
      if (TOT_Warning != ParameterValue) {
        TOT_Warning = ParameterValue;
        lampWrite(D_TOT_LED, TOT_Warning == "1");
      };
    } else if (ParameterName == "NAVCOM1") {
      SendDebug("Received NAVCOM1: " + ParameterValue);
      if (navCom1Status != ParameterValue) {
        SendDebug("NAVCOM1 Status Changed");
        // Only set if it has been more 500mS since last update from local encoder
        navCom1Status = ParameterValue;
        if (navCom1Status == "0")
          powerAvailable = false;
        else
          powerAvailable = true;
      };
    }
    return;
  }
}


// Pitch/Bank self-test sweeps: drive the servo directly from its min to max
// position and back, then park it at its calibrated zero. Used by setup()
// and, ungated, by the UDP control commands "C,SWINGPITCH:1" and
// "C,SWINGBANK:1" (value ignored). Afterwards the position/target arrays
// are synced to zero so UpdateServoPos() doesn't ease away from where the
// servo physically is; the gauge then rests at zero until the next data.
void swingPitch() {
  SendDebug("Start Pitch swing");
  SetPITCH(aServMinPosition[AttitudeIndicatorPitchDegrees]);
  for (int i = 0; i <= 100; i++) {
    SetPITCH(int(map(i, 0, 100, long(aServMinPosition[AttitudeIndicatorPitchDegrees]), long(aServMaxPosition[AttitudeIndicatorPitchDegrees]))));
    delay(10);
  }
  for (int i = 100; i >= 0; i--) {
    SetPITCH((map(i, 0, 100, long(aServMinPosition[AttitudeIndicatorPitchDegrees]), long(aServMaxPosition[AttitudeIndicatorPitchDegrees]))));
    delay(10);
  }
  SetPITCH(aServZeroPosition[AttitudeIndicatorPitchDegrees]);
  aServoPosition[AttitudeIndicatorPitchDegrees] = aServZeroPosition[AttitudeIndicatorPitchDegrees];
  aTargetServoPosition[AttitudeIndicatorPitchDegrees] = aServZeroPosition[AttitudeIndicatorPitchDegrees];
  SendDebug("End Pitch swing");
}

void swingBank() {
  SendDebug("Start Bank swing");
  SetROLL(aServMinPosition[AttitudeIndicatorBankDegrees]);
  for (int i = 0; i <= 100; i++) {
    SetROLL(int(map(i, 0, 100, long(aServMinPosition[AttitudeIndicatorBankDegrees]), long(aServMaxPosition[AttitudeIndicatorBankDegrees]))));
    delay(10);
  }
  for (int i = 100; i >= 0; i--) {
    SetROLL((map(i, 0, 100, long(aServMinPosition[AttitudeIndicatorBankDegrees]), long(aServMaxPosition[AttitudeIndicatorBankDegrees]))));
    delay(10);
  }
  SetROLL(aServZeroPosition[AttitudeIndicatorBankDegrees]);
  aServoPosition[AttitudeIndicatorBankDegrees] = aServZeroPosition[AttitudeIndicatorBankDegrees];
  aTargetServoPosition[AttitudeIndicatorBankDegrees] = aServZeroPosition[AttitudeIndicatorBankDegrees];
  SendDebug("End Bank swing");
}

// Turn needle and slip ball self-test sweeps (C,SWINGTURN:1 and C,SWINGSLIP:1, value ignored): min to max and back, then park at zero, as above.
void swingServo(int idx, void (*setter)(int), const char* name) {
  SendDebug(String("Start ") + name + " swing");
  for (int i = 0; i <= 100; i++) {
    setter(int(map(i, 0, 100, long(aServMinPosition[idx]), long(aServMaxPosition[idx]))));
    delay(10);
  }
  for (int i = 100; i >= 0; i--) {
    setter(int(map(i, 0, 100, long(aServMinPosition[idx]), long(aServMaxPosition[idx]))));
    delay(10);
  }
  setter(aServZeroPosition[idx]);
  aServoPosition[idx] = aServZeroPosition[idx];
  aTargetServoPosition[idx] = aServZeroPosition[idx];
  SendDebug(String("End ") + name + " swing");
}

// ###################### Remote reset over UDP ######################
// UDP control packet "C,RESET:1" reboots this board (value ignored). Done with
// the AVR watchdog, which resets the whole chip: debug message, a short delay so
// it can leave the network, then the watchdog is armed for 2s and the board
// waits for it. The 2s timeout is deliberately long: the Mega's bootloader may
// not switch the watchdog off, so a short timeout could reset it again before
// the sketch starts. The .init3 function below turns the watchdog off first
// thing after any reset (the standard avr-libc pattern) so the sketch never
// runs with it armed.
#include <avr/wdt.h>
void DisableWatchdogAtStartup() __attribute__((naked)) __attribute__((section(".init3"))) __attribute__((used));
void DisableWatchdogAtStartup() {
  MCUSR = 0;
  wdt_disable();
}

void RebootBoard() {
  SendDebug("RESET command received - rebooting in 2s");
  delay(100);
  wdt_enable(WDTO_2S);
  while (true) {
  }
}
// ###################################################################

void HandleControlString(String str) {
  bool bLocalDebug = false;
  //if (Debug_Display || bLocalDebug ) SendDebug("Handling Control String :" + str);

  // Currnetly just handling Brightness - eg C,B:3

  int delimeterlocation = 0;
  String command = "";
  String setting = "";


  delimeterlocation = str.indexOf(':');

  if (delimeterlocation == 0) {
    //if (Debug_Display || bLocalDebug ) SendDebug("**** WARNING no delimiter passed ****** Looking for :");
  } else {
    //if (Debug_Display || bLocalDebug ) SendDebug("Delimiter is located a position " + String(delimeterlocation));
    command = getValue(str, ':', 0);
    //if (Debug_Display || bLocalDebug ) SendDebug("command is :" + command);
    setting = getValue(str, ':', 1);
    //if (Debug_Display || bLocalDebug ) SendDebug("setting is :" + setting);

    int isetting = setting.toInt();

    // On-demand servo self-test sweeps (value ignored): C,SWINGPITCH:1 and
    // C,SWINGBANK:1
    if (command == "SWINGPITCH") {
      swingPitch();
    } else if (command == "SWINGBANK") {
      swingBank();
    } else if (command == "SWINGTURN") {
      swingServo(TurnIndicatorRate, SetTURN, "Turn");
    } else if (command == "SWINGSLIP") {
      swingServo(SlipIndicatorBall, SetSLIP, "Slip");
    } else if (command == "VERSION") {
      SendDebug(firmwareText());
    } else if (command == "RESET") {
      RebootBoard();
    }

    // Panel brightness: C,B:0 .. C,B:15 (0 = off, 15 = full). Remembered, and applied now if the main bus is powered
    // (otherwise it is applied when power returns - see applyBacklight()).
    if (command == "B") {
      backlightCommandedPwm = map(constrain(isetting, 0, 15), 0, 15, 0, 255);
      applyBacklight();
      SendDebug("Brightness " + String(constrain(isetting, 0, 15)) + " -> PWM " + String(backlightCommandedPwm) + (backlightPowered ? "" : " (main bus off, applied when power returns)"));
    }
  }

  return;
}

String getValue(String data, char separator, int index) {
  int found = 0;
  int strIndex[] = { 0, -1 };
  int maxIndex = data.length() - 1;

  for (int i = 0; i <= maxIndex && found <= index; i++) {
    if (data.charAt(i) == separator || i == maxIndex) {
      found++;
      strIndex[0] = strIndex[1] + 1;
      strIndex[1] = (i == maxIndex) ? i + 1 : i;
    }
  }
  return found > index ? data.substring(strIndex[0], strIndex[1]) : "";
}

boolean isValidNumber(String str) {
  boolean isNum = false;
  if (!(str.charAt(0) == '+' || str.charAt(0) == '-' || isDigit(str.charAt(0)))) return false;

  for (byte i = 1; i < str.length(); i++) {
    if (!(isDigit(str.charAt(i)) || str.charAt(i) == '.')) return false;
  }
  return true;
}


// ########################################## END MSFS DATA RECEIVER ########################################

// ################################ BEGIN DEBOUNCED INPUTS ############################
// Front-panel push switches, each wired between its Arduino pin and GND (see
// the Jet Ranger Front Panel Servo PCB: SW1 TOT_CLEAR -> D43, SW3
// WARNING_MUTE -> D47, SW2 FUEL_VALVE -> D48), so the pins use the internal
// pull-up and read LOW when the switch is closed. Each input is debounced
// (a new reading must stay unchanged for InputDebounceMs before it is
// accepted) and every accepted transition (a) sends a debug message
// ("<NAME> CLOSED"/"<NAME> OPEN") to the reflector and (b) is forwarded to the
// UDP_TO_HID board as joystick button "<idx>,<1|0>" (closed = 1 = pressed),
// the same "idx,state" format JET_RANGER_UPPER_CONTROLLER uses. idx 0-31 are
// Joystick 1's buttons 0-31, so the three inputs below are Joystick 1 buttons
// 7, 8 and 9 (as numbered by the HID board's own log, "Joystick1 button N").
#define InputDebounceMs 30

// Joystick 1 button numbers on the UDP_TO_HID board.
#define HID_BUTTON_WARNING_MUTE 7
#define HID_BUTTON_TOT_CLEAR 8
#define HID_BUTTON_FUEL_VALVE 9

// Forwards a switch state to UDP_TO_HID. Format: "idx,state".
void SendButtonToHid(int idx, int state) {
  if (Ethernet_In_Use == 1) {
    udp.beginPacket(hidIP, hidPort);
    udp.print(String(idx) + "," + String(state));
    udp.endPacket();
  }
}

struct DebouncedInput {
  const char* name;
  byte pin;
  int hidButton;          // Joystick 1 button number on the UDP_TO_HID board
  bool stableClosed;      // last accepted (debounced) state, true = switch closed (pin LOW)
  bool lastReadClosed;    // most recent raw reading
  unsigned long lastChangeMillis;  // when the raw reading last changed
};

DebouncedInput debouncedInputs[] = {
  { "TOT CLEAR", 43, HID_BUTTON_TOT_CLEAR, false, false, 0 },
  { "WARNING MUTE", 47, HID_BUTTON_WARNING_MUTE, false, false, 0 },
  { "FUEL VALVE", 48, HID_BUTTON_FUEL_VALVE, false, false, 0 },
};
const byte NUM_DEBOUNCED_INPUTS = sizeof(debouncedInputs) / sizeof(debouncedInputs[0]);

// Sets the pins to INPUT_PULLUP and takes the current reading as the starting
// (already-stable) state, so no spurious transition is reported at boot.
void InitialiseInputs() {
  for (byte i = 0; i < NUM_DEBOUNCED_INPUTS; i++) {
    pinMode(debouncedInputs[i].pin, INPUT_PULLUP);
    bool closed = (digitalRead(debouncedInputs[i].pin) == LOW);
    debouncedInputs[i].stableClosed = closed;
    debouncedInputs[i].lastReadClosed = closed;
    debouncedInputs[i].lastChangeMillis = millis();
  }
}

// Call every loop(): non-blocking, reports each debounced transition.
void ServiceInputs() {
  for (byte i = 0; i < NUM_DEBOUNCED_INPUTS; i++) {
    DebouncedInput& in = debouncedInputs[i];
    bool closed = (digitalRead(in.pin) == LOW);
    if (closed != in.lastReadClosed) {
      in.lastReadClosed = closed;
      in.lastChangeMillis = millis();
    } else if (closed != in.stableClosed && (millis() - in.lastChangeMillis) >= InputDebounceMs) {
      in.stableClosed = closed;
      SendDebug(String(in.name) + (closed ? " CLOSED" : " OPEN") + " -> HID button " + String(in.hidButton));
      SendButtonToHid(in.hidButton, closed ? 1 : 0);
    }
  }
}
// ################################ END DEBOUNCED INPUTS ##############################

// ################################ BEGIN SETUP #######################################

// The 5 V rail (the ADC's AVcc reference) in volts, measured against the internal 1.1 V band-gap, as text for the heartbeat: " V5:5.02". The
// JetRangerHealthMonitor matches heartbeats by their first word, so the voltage after it does not change which board it is, and the monitor shows the
// last reading from each board.
String vccHeartbeatText() {
  ADMUX = _BV(REFS0) | _BV(MUX4) | _BV(MUX3) | _BV(MUX2) | _BV(MUX1);
  ADCSRB &= ~_BV(MUX5);
  delay(2);  // let the band-gap settle after the reference change
  long sum = 0;
  for (int i = 0; i < 9; i++) {
    ADCSRA |= _BV(ADSC);
    while (bit_is_set(ADCSRA, ADSC)) {}
    if (i > 0) sum += ADC;  // first conversion thrown away
  }
  long reading = sum / 8;
  if (reading <= 0) return "";
  return " V5:" + String(1125.3f / reading, 2);
}

void setup() {

  pinMode(GREEN_STATUS_LED_PORT, OUTPUT);
  pinMode(RED_STATUS_LED_PORT, OUTPUT);
  pinMode(BACK_LIGHTS, OUTPUT);
  applyBacklight();   // default level until a brightness command or the main bus says otherwise
  digitalWrite(GREEN_STATUS_LED_PORT, true);
  digitalWrite(RED_STATUS_LED_PORT, false);

  InitialiseWarningLights();
  InitialiseInputs();

  if (Ethernet_In_Use == 1) {

    // Using manual reset instead of tying to Arduino Reset
    pinMode(ES1_RESET_PIN, OUTPUT);
    digitalWrite(ES1_RESET_PIN, LOW);
    delay(2);
    digitalWrite(ES1_RESET_PIN, HIGH);

    Ethernet.begin(mac, ip);
    // W5500's own ARP/send retry timeout: default 200ms x 8 retries = up to 1600ms
    // blocked inside udp.beginPacket()/endPacket() any time a send fails to get an
    // ARP reply (e.g. the reflector PC or HID board is down). Cut to 10ms so a dead
    // destination can't stall the servo easing in loop(). Retry count left at its default (8),
    // so worst case is now ~80ms instead of ~1600ms.
    Ethernet.setRetransmissionTimeout(10);
    udp.begin(localport);
    MSFSudp.begin(MSFSport);
    aliveudp.begin(aliveport);
    startupSyncUdp.begin(STARTUP_SYNC_PORT);

    ethernetStartTime = millis() + delayBeforeSendingPacket;
    while (millis() <= ethernetStartTime) {
      delay(FLASH_TIME);
      digitalWrite(RED_STATUS_LED_PORT, false);
      delay(FLASH_TIME);
      digitalWrite(RED_STATUS_LED_PORT, true);
    }

    SendDebug("Ethernet Started " + strMyIP + " " + sMac);
    SendDebug(firmwareText());

    digitalWrite(D_Rotor_RPM_Low, true);
    digitalWrite(D_Engine_Out, true);
    digitalWrite(D_SC_Fail, true);
    digitalWrite(D_Low_Fuel, true);
    digitalWrite(D_Gen_Fail, true);
    digitalWrite(D_Fuel_Pump, true);
    digitalWrite(D_AFT_Fuel_Filter, true);
    digitalWrite(D_TR_Chip, true);
    digitalWrite(D_Baggage_Door, true);
    digitalWrite(D_Trans_Chip, true);
    digitalWrite(D_Engine_Chip, true);
    digitalWrite(D_Battery_Temp, true);
    digitalWrite(D_Battery_Hot, true);
    digitalWrite(D_Trans_Oil_Temp, true);
    digitalWrite(D_Trans_Oil_Pressure, true);
    digitalWrite(D_TOT_LED, true);


    // Zero Servos

    SetPITCH(aServZeroPosition[AttitudeIndicatorPitchDegrees]);
    PITCH_SERVO.write(aServZeroPosition[AttitudeIndicatorPitchDegrees]);

    SetROLL(aServZeroPosition[AttitudeIndicatorBankDegrees]);
    ROLL_SERVO.write(aServZeroPosition[AttitudeIndicatorBankDegrees]);




    // Pitch, then Roll - same sweeps the SWINGPITCH/SWINGBANK UDP control
    // commands run on demand (see swingPitch()/swingBank() above).
    swingPitch();
    // Give the pitch a little time to settle before rolling
    delay(300);
    swingBank();

    // Park both servos fully at their calibrated zero. The sweep above
    // drives the servos directly, so aServoPosition[]/aTargetServoPosition[]
    // must be brought into line with where they physically are - otherwise
    // loop()'s UpdateServoPos() would ease from the stale 0 towards the
    // array's initial placeholder targets ({444, 555}) the moment setup
    // finishes, instead of holding zero until real data arrives. Same
    // reasoning ResetGaugesToZero()'s comment gives for the watchdog.
    for (int i = 0; i < Number_of_Servos; i++) {
      aServoPosition[i] = aServZeroPosition[i];
      aTargetServoPosition[i] = aServZeroPosition[i];
    }
    SetPITCH(aServZeroPosition[AttitudeIndicatorPitchDegrees]);
    SetROLL(aServZeroPosition[AttitudeIndicatorBankDegrees]);
    // The turn needle and slip ball are not swept at power-up (C,SWINGTURN:1 and C,SWINGSLIP:1 do that); they are only centred.
    SetTURN(aServZeroPosition[TurnIndicatorRate]);
    SetSLIP(aServZeroPosition[SlipIndicatorBall]);
    // Let the servos finish travelling back before setup ends.
    delay(500);

    // Every warning lamp off - setWarningLightAll(false) covers all 16 pins
    // (the old hand-written list left D_Rotor_RPM_Low switched ON here).
    setWarningLightAll(false);
  }


  // Start the no-data timeout from the END of setup(), not from reset
  // (lastincomingpacketcheck doubles as "last data received" - see the
  // watchdog in loop()), so the long self-test sweep can't use up the 30s.
  lastincomingpacketcheck = millis();
  servosZeroed = false;

  // Report where each input starts, so a transition message always has a
  // known "before".
  // Also send each starting state to UDP_TO_HID so its virtual joystick
  // matches the switches (matters for the FUEL VALVE toggle, which can rest
  // closed).
  for (byte i = 0; i < NUM_DEBOUNCED_INPUTS; i++) {
    SendDebug(String(debouncedInputs[i].name) + (debouncedInputs[i].stableClosed ? " initial CLOSED" : " initial OPEN"));
    SendButtonToHid(debouncedInputs[i].hidButton, debouncedInputs[i].stableClosed ? 1 : 0);
  }

  SendDebug("Setup Complete");
}

// ################################ END SETUP #######################################



// Listens for the Stepper controller's "STARTUPDONE" on UDP port 13138 and enforces the time-out of the start-up backlight hold.
void serviceStartupSync() {
  if (Ethernet_In_Use == 1 && startupSyncUdp.parsePacket() > 0) {
    char syncBuffer[24];
    int len = startupSyncUdp.read(syncBuffer, sizeof(syncBuffer) - 1);
    if (len < 0) len = 0;
    syncBuffer[len] = 0;
    if (strncmp(syncBuffer, "STARTUPDONE", 11) == 0) endBacklightStartupHold("start-up complete, announced by the Stepper controller");
  }
  if (backlightStartupHold && millis() >= STARTUP_BACKLIGHT_MAX_MS) endBacklightStartupHold("time-out");
}

void loop() {
  serviceStartupSync();

  ServiceInputs();

  if (millis() >= NEXT_STATUS_TOGGLE_TIMER) {
    GREEN_LED_STATE = !GREEN_LED_STATE;
    RED_LED_STATE = !GREEN_LED_STATE;

    digitalWrite(GREEN_STATUS_LED_PORT, GREEN_LED_STATE);
    digitalWrite(RED_STATUS_LED_PORT, RED_LED_STATE);

    NEXT_STATUS_TOGGLE_TIMER = millis() + FLASH_TIME;
  }

  if ((millis() - lastalivesent) >= aliveinterval) {
    if (Ethernet_In_Use == 1) {
      aliveudp.beginPacket(reflectorIP, aliveport);
      aliveudp.print("SERVO");
      aliveudp.print(vccHeartbeatText());
      aliveudp.print(firmwareHeartbeatText());
      aliveudp.endPacket();
    }
    lastalivesent = millis();
  }


  if ((millis() - lastincomingpacketcheck) >= incomingcheckinterval) {

    MSFSpacketsize = MSFSudp.parsePacket();
    if (MSFSpacketsize > 0) {
      // SendDebug("Received a MSFS Packet");   // not sent: one line for every packet, about ten a second

      MSFSLen = MSFSudp.read(packetBuffer, 1000);

      if (MSFSLen > 0) {
        packetBuffer[MSFSLen] = 0;
      }
      if (MSFSpacketsize) {

        ProcessReceivedMSFSString();
        //SendDebug("Exiting MSFS Processing");
      }
      lastincomingpacketcheck = millis();
      servosZeroed = false;
      if (backlightNoData) {
        backlightNoData = false;
        applyBacklight();   // data is back: the backlight returns to the commanded (or default) level if the main bus is up
        SendDebug("Backlight restored - UDP data resumed");
      }
    }
  }

  // No-data watchdog: if no MSFS UDP packet has been received for
  // noDataTimeoutMs, ease every gauge back to its calibrated zero (see
  // ResetGaugesToZero() above) and clear all warning lights.
  // lastincomingpacketcheck doubles as "last data received" here since
  // it's only advanced inside the `if (MSFSpacketsize > 0)` block above,
  // not on every poll tick. servosZeroed latches the reset so it only
  // fires once per outage (cleared back to false the moment real data
  // resumes, above) rather than every loop() while still timed out. This
  // replaces an earlier, incomplete draft of the same idea that used to
  // sit here commented out - see ResetGaugesToZero()'s comment for what
  // was wrong with it.
  if (servosZeroed == false && (millis() - lastincomingpacketcheck) >= noDataTimeoutMs) {
    SendDebug(BoardName + " - no UDP data for " + String(noDataTimeoutMs / 1000) + "s, gauges reset to calibrated zero");
    ResetGaugesToZero();
    servosZeroed = true;
  }

  if ((millis() - lastServoCheck) >= servoCheckInterval) {
    UpdateServoPos();
    CheckServoIdleTime();
    lastServoCheck = millis();
  }
}
