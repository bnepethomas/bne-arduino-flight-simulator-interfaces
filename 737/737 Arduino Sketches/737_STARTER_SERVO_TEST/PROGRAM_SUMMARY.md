# 737_STARTER_SERVO_TEST

Bench test for the 737 engine starter servo, run on the Jet Ranger Front Panel Servo board (Mega 2560).

- Servo on the SLIP port (J45, D29).
- Wiring: the Hitec HS-55 plug did not have the same pin order as the HS-311. Its pins were moved to match the HS-311: black, red, yellow.
- Commands over USB serial, 115200 baud, newline or carriage return terminated. `?` lists them.
- `t` moves to 150, then 40, then back to 150, and detaches the servo. It uses the `d` and `h` settings, with a hold of at least 500 ms.
- Defaults: rest 60, push 180 (the 737 overhead sketch writes 200, which `Servo.write()` limits to 180), full speed, 1000 ms hold at each end.
- The servo is not driven until the first movement command. Settings are lost on reset.
- No network. It replaces `JET_RANGER_SERVO_CONTROLLER` on the board until that sketch is uploaded again.
