namespace JetRangerPanelEmulator
{
    // The Servo controller (172.16.1.102): the attitude indicator's pitch and bank servos, the turn and slip indicator's needle and ball servos the 15 caution and warning lamps and the TOT LED.
    public sealed class ServoWindow : BoardWindow
    {
        public override string BoardName => "servo";
        public override int BoardNumber => 102;
        protected override string Heading => "Servo controller";

        readonly Gauge pitch = new(new DialSpec { Token = "PITCH", Min = -30, Max = 30, Rest = 0 }) { FractionPerSecond = 1.5 };
        readonly Gauge bank = new(new DialSpec { Token = "BANK", Min = -90, Max = 90, Rest = 0 }) { FractionPerSecond = 1.5 };
        readonly Gauge turn = new(new DialSpec { Token = "TURN", Min = -6, Max = 6, Rest = 0 }) { FractionPerSecond = 0.6 };      // degrees per second, 3 = standard rate
        readonly Gauge slip = new(new DialSpec { Token = "SLIP", Min = -100, Max = 100, Rest = 0 }) { FractionPerSecond = 0.6 };  // percent of full deflection
        readonly Dictionary<string, bool> lamps = Specs.ServoLamps.ToDictionary(l => l.Token, _ => false);
        bool totLed;   // J28 TOT_LED: not part of the annunciator, so it is drawn on its own

        public ServoWindow(string net) : base(net) { ClientSize = new Size(1120, 470); }

        protected override void HandleData(string token, string value)
        {
            if (token == "PITCH" && Packet.TryNumber(value, out double p)) { pitch.Target = p; pitch.HasValue = true; }
            else if (token == "BANK" && Packet.TryNumber(value, out double b)) { bank.Target = b; bank.HasValue = true; }
            else if (token == "TURN" && Packet.TryNumber(value, out double t)) { turn.Target = t; turn.HasValue = true; }
            else if (token == "SLIP" && Packet.TryNumber(value, out double sl)) { slip.Target = sl; slip.HasValue = true; }
            else if (token == "TOT") totLed = value != "0";
            else if (lamps.ContainsKey(token)) lamps[token] = value != "0";
        }

        protected override void HandleControl(string name, string value)
        {
            if (name == "SWINGPITCH") pitch.Swing();
            else if (name == "SWINGBANK") bank.Swing();
            else if (name == "SWINGTURN") turn.Swing();
            else if (name == "SWINGSLIP") slip.Swing();
        }

        protected override void ResetState()
        {
            pitch.HasValue = bank.HasValue = turn.HasValue = slip.HasValue = false;
            foreach (var k in lamps.Keys.ToList()) lamps[k] = false;
            totLed = false;
        }

        protected override void Animate(double dt)
        {
            pitch.Animate(dt, NoData);
            bank.Animate(dt, NoData);
            turn.Animate(dt, NoData);
            slip.Animate(dt, NoData);
        }

        public override Dictionary<string, string> State()
        {
            var d = new Dictionary<string, string>
            {
                ["PITCH"] = pitch.HasValue ? Num(pitch.Target) : "", ["PITCH.needle"] = Num(pitch.Needle),
                ["BANK"] = bank.HasValue ? Num(bank.Target) : "", ["BANK.needle"] = Num(bank.Needle),
                ["TURN"] = turn.HasValue ? Num(turn.Target) : "", ["TURN.needle"] = Num(turn.Needle),
                ["SLIP"] = slip.HasValue ? Num(slip.Target) : "", ["SLIP.needle"] = Num(slip.Needle),
            };
            foreach (var l in Specs.ServoLamps) d[l.Token] = lamps[l.Token] && !NoData ? "1" : "0";
            d["TOT"] = totLed && !NoData ? "1" : "0";
            return d;
        }

        protected override void Draw(Graphics g, Size size)
        {
            Gfx.Caption(g, "Servo controller .102  (Front Panel Servo PCB)", size.Width / 2f, 16, 15, Color.FromArgb(230, 230, 230), true);
            float r = Math.Min(size.Width * 0.27f, size.Height - 60f) / 2 * 0.95f;
            Gfx.Attitude(g, 20 + r * 1.05f, 40 + (size.Height - 40) / 2f, r, pitch.Needle, bank.Needle, Light);
            Gfx.Caption(g, "PITCH " + pitch.Needle.ToString("0.0") + "   BANK " + bank.Needle.ToString("0.0"), 20 + r * 1.05f, size.Height - 14, 12, Color.FromArgb(190, 190, 190));

            float tx = 20 + r * 2.1f + 30 + r * 1.05f;
            Gfx.TurnSlip(g, tx, 40 + (size.Height - 40) / 2f, r, turn.Needle, slip.Needle, Light);
            Gfx.Caption(g, "TURN " + turn.Needle.ToString("0.0") + " deg/s   SLIP " + slip.Needle.ToString("0") + " %", tx, size.Height - 14, 12, Color.FromArgb(190, 190, 190));

            float x0 = size.Width * 0.6f, w = (size.Width - x0 - 20) / 3f, h = (size.Height - 120) / 5f;
            for (int i = 0; i < Specs.ServoLamps.Length; i++)
            {
                var (token, l1, l2, colour) = Specs.ServoLamps[i];
                int col = i / 5, row = i % 5;
                Gfx.Lamp(g, new RectangleF(x0 + col * w + 4, 44 + row * h + 4, w - 8, h - 8), l1, l2, colour, lamps[token] && !NoData, Light);
            }
            Gfx.Led(g, x0 + 1.5f * w, size.Height - 48, 13, Gfx.Red, totLed && !NoData, "TOT", Light);
        }
    }
}
