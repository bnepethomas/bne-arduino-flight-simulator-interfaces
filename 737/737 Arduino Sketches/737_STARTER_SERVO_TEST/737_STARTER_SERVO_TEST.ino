/*
  737 starter servo bench test

  Runs on the Jet Ranger Front Panel Servo board (Arduino Mega 2560), with the
  737 engine starter servo plugged into the SLIP servo port (J45, D29 = PWM_SLIP).

  Wiring: the Hitec HS-55 plug did not have the same pin order as the HS-311. Its
  pins were moved to match the HS-311: black, red, yellow.
  All commands come from the USB serial port at 115200 baud; no network is used.

  This replaces JET_RANGER_SERVO_CONTROLLER on the board while it is loaded.
  Upload that sketch again when testing is finished.

  The servo is not driven until the first movement command.
  Type ? for the command list.
*/

#include <Servo.h>

#define SERVO_PORT 29  // Jet Ranger servo PCB J45 SLIP

// Starting values from _737-Overhead-Arduino: 60 is the rest position and 200 pushes
// the starter switch back to OFF. Servo.write() limits angles to 180, so 200 = 180.
int restPos = 60;
int pushPos = 180;
int stepMs = 0;              // ms per degree; 0 = full servo speed, as in the 737 overhead sketch
unsigned long holdMs = 1000; // time spent at each end of a swing

// The "t" test: TEST_START -> TEST_END -> TEST_START, then the servo is detached.
const int TEST_START = 150;
const int TEST_END = 40;
const unsigned long TEST_MIN_HOLD_MS = 500;  // travel time, so h 0 cannot cut a move short

Servo servo;
int currentPos = 60;
int targetPos = 60;

// The position the servo is moving to or holding at.
enum Phase { IDLE, AT_REST, AT_PUSH, TEST_OUT, TEST_LOW, TEST_BACK };
Phase phase = IDLE;
long swingsLeft = 0;  // -1 = keep swinging until x
long swingsDone = 0;

unsigned long lastStep = 0;
unsigned long arrivedAt = 0;

char line[24];
byte lineLen = 0;

void printHelp() {
  Serial.println(F("737 starter servo test - servo on the SLIP port (J45)"));
  Serial.println(F("  s        one swing: rest -> push -> rest"));
  Serial.println(F("  s 10     ten swings"));
  Serial.println(F("  c        swing continuously"));
  Serial.println(F("  t        150 -> 40 -> 150, then detach"));
  Serial.println(F("  x        stop and return to rest"));
  Serial.println(F("  r / p    go to the rest / push position"));
  Serial.println(F("  90       go to position 90 (0-180)"));
  Serial.println(F("  + / -    move 1 degree (+5 / -5 for five)"));
  Serial.println(F("  a 60     set the rest position"));
  Serial.println(F("  b 180    set the push position"));
  Serial.println(F("  d 5      ms per degree (0 = full speed)"));
  Serial.println(F("  h 1000   ms held at each end"));
  Serial.println(F("  off      stop driving the servo"));
  Serial.println(F("  ?        this list and the current settings"));
}

void printSettings() {
  Serial.print(F("rest=")); Serial.print(restPos);
  Serial.print(F(" push=")); Serial.print(pushPos);
  Serial.print(F(" step=")); Serial.print(stepMs);
  Serial.print(F("ms/deg hold=")); Serial.print(holdMs);
  Serial.print(F("ms position=")); Serial.print(currentPos);
  Serial.println(servo.attached() ? F(" (driven)") : F(" (not driven)"));
}

// Starts a move. The first move after power-up or "off" goes at full speed,
// because the servo does not report where it is.
void moveTo(int pos) {
  targetPos = constrain(pos, 0, 180);
  if (!servo.attached()) {
    currentPos = targetPos;
    servo.write(currentPos);
    servo.attach(SERVO_PORT);
  } else if (stepMs == 0) {
    currentPos = targetPos;
    servo.write(currentPos);
  }
  arrivedAt = millis();
}

void startSwings(long count) {
  swingsLeft = count;
  swingsDone = 0;
  phase = AT_REST;  // begin from the rest position
  moveTo(restPos);
}

void stopSwinging() {
  phase = IDLE;
  swingsLeft = 0;
}

void serviceMove() {
  if (currentPos == targetPos || millis() - lastStep < (unsigned long)stepMs) return;
  lastStep = millis();
  currentPos += (targetPos > currentPos) ? 1 : -1;
  servo.write(currentPos);
  arrivedAt = millis();
}

// The hold time runs from the last position written, so at full speed it also has
// to cover the servo's travel time.
void serviceSwing() {
  if (phase == IDLE || currentPos != targetPos) return;
  unsigned long wait = holdMs;
  if (phase >= TEST_OUT && wait < TEST_MIN_HOLD_MS) wait = TEST_MIN_HOLD_MS;
  if (millis() - arrivedAt < wait) return;

  if (phase == TEST_OUT) {
    phase = TEST_LOW;
    moveTo(TEST_END);
  } else if (phase == TEST_LOW) {
    phase = TEST_BACK;
    moveTo(TEST_START);
  } else if (phase == TEST_BACK) {
    phase = IDLE;
    servo.detach();
    Serial.println(F("test done, servo detached"));
  } else if (phase == AT_REST) {
    phase = AT_PUSH;
    moveTo(pushPos);
  } else {  // AT_PUSH
    phase = AT_REST;
    moveTo(restPos);
    swingsDone++;
    Serial.print(F("swing ")); Serial.println(swingsDone);
    if (swingsLeft > 0 && --swingsLeft == 0) phase = IDLE;
  }
}

void handleCommand(char* cmd) {
  while (*cmd == ' ') cmd++;
  if (*cmd == 0) return;

  if (strcasecmp(cmd, "off") == 0) {
    stopSwinging();
    servo.detach();
    Serial.println(F("servo not driven"));
    return;
  }

  if (isDigit(cmd[0])) {
    stopSwinging();
    moveTo(atoi(cmd));
    Serial.print(F("position ")); Serial.println(targetPos);
    return;
  }

  char key = tolower(cmd[0]);
  bool hasValue = cmd[1] != 0;
  long value = atol(cmd + 1);

  switch (key) {
    case 's':
      startSwings(hasValue && value > 0 ? value : 1);
      Serial.println(F("swinging"));
      break;
    case 'c':
      startSwings(-1);
      Serial.println(F("swinging continuously, x to stop"));
      break;
    case 't':
      stopSwinging();
      phase = TEST_OUT;
      moveTo(TEST_START);
      Serial.println(F("testing 150 -> 40 -> 150"));
      break;
    case 'x':
      stopSwinging();
      moveTo(restPos);
      Serial.println(F("stopped, at rest"));
      break;
    case 'r':
    case 'p':
      stopSwinging();
      moveTo(key == 'r' ? restPos : pushPos);
      Serial.print(F("position ")); Serial.println(targetPos);
      break;
    case '+':
    case '-': {
      stopSwinging();
      int amount = hasValue ? abs((int)value) : 1;
      moveTo(targetPos + (key == '+' ? amount : -amount));
      Serial.print(F("position ")); Serial.println(targetPos);
      break;
    }
    case 'a':
    case 'b':
    case 'd':
    case 'h':
      if (!hasValue) {
        Serial.println(F("that command needs a number"));
        break;
      }
      if (key == 'a') restPos = constrain(value, 0, 180);
      if (key == 'b') pushPos = constrain(value, 0, 180);
      if (key == 'd') stepMs = constrain(value, 0, 100);
      if (key == 'h') holdMs = constrain(value, 0, 10000);
      printSettings();
      break;
    case '?':
      printHelp();
      printSettings();
      break;
    default:
      Serial.println(F("unknown command, ? for help"));
      break;
  }
}

void setup() {
  Serial.begin(115200);
  printHelp();
  printSettings();
}

void loop() {
  while (Serial.available()) {
    char ch = Serial.read();
    if (ch == '\r' || ch == '\n') {
      line[lineLen] = 0;
      lineLen = 0;
      handleCommand(line);
    } else if (lineLen < sizeof(line) - 1) {
      line[lineLen++] = ch;
    }
  }

  serviceMove();
  serviceSwing();
}
