using TMPro;
using UnityEngine;

namespace Offroad
{
    /// <summary>
    /// The look of the interface in one place: colours, sizes and distances, letters, shapes. No page has values of its own. Sizes are
    /// in points: a phone held across is 430 high.
    /// </summary>
    public static class Look
    {
        // Colours. One signal colour. Green only for "on and well", red only for danger, and never a colour alone. The project mixes
        // light and not numbers, so half see-through is about 0.8 here. Letters on Panel keep 4.5 to 1 before a bright sky.
        public static readonly Color Ground = Hex(0x0A0F10);
        public static readonly Color Panel = Hex(0x0A1011, 0.94f);
        public static readonly Color Glass = Hex(0x0A1011, 0.80f);     // round buttons over the picture
        public static readonly Color Dim = Hex(0x070B0C, 0.86f);       // over the world while the game stands still
        public static readonly Color Shut = Hex(0x070B0C, 0.95f);      // the same below a page that is read
        public static readonly Color Card = Hex(0x1A2222);             // an entry of a list
        public static readonly Color Border = Hex(0x8FA09C, 0.34f);
        public static readonly Color StrongBorder = Hex(0xC3CDC8, 0.62f);
        public static readonly Color Track = Hex(0x3A4544);            // the empty part of a bar
        public static readonly Color Text = Hex(0xF2F3EE);
        public static readonly Color Quiet = Hex(0xB5BFBA);
        public static readonly Color Signal = Hex(0xF2A93B);
        public static readonly Color OnSignal = Hex(0x15130C);
        public static readonly Color Good = Hex(0x86CF6E);
        public static readonly Color Danger = Hex(0xFF7058);
        public static readonly Color DeepDanger = Hex(0x8E3222);       // behind words, while something that cannot be taken back is held
        public static readonly Color Held = Hex(0xFFFFFF, 0.03f);
        public static readonly Color Nothing = new Color(0f, 0f, 0f, 0f);

        // Letters, points.
        public const float Name = 46f, Title = 30f, Word = 18f, Body = 14f, Small = 12.5f, Speed = 46f, Gear = 32f;
        /// <summary>Between capitals, hundredths of the letter's size.</summary>
        public const float Spaced = 7f, WideSpaced = 22f;

        // Distances, points.
        public const float Margin = 24f, Gap = 10f, Corner = 4f, Touch = 48f, Round = 54f;

        // Movement, s.
        public const float Fade = 0.22f;

        private static TMP_FontAsset _heading, _body;
        private static Sprite[] _shapes;
        private static Sprite _drivePedal, _brakePedal, _steeringWheel;

        /// <summary>Titles, words on buttons, figures. To change the typeface, change these two files.</summary>
        public static TMP_FontAsset Heading => _heading != null ? _heading : _heading = Resources.Load<TMP_FontAsset>("Interface/Heading");
        /// <summary>Everything that is read as a line.</summary>
        public static TMP_FontAsset Letters => _body != null ? _body : _body = Resources.Load<TMP_FontAsset>("Interface/Text");

        public static Sprite Of(Shape shape)
        {
            if (_shapes == null || _shapes[0] == null) Cut();
            return _shapes[(int)shape];
        }

        public static Sprite DrivePedal { get { if (_drivePedal == null) Cut(); return _drivePedal; } }
        public static Sprite BrakePedal { get { if (_brakePedal == null) Cut(); return _brakePedal; } }

        /// <summary>Apart from the others: only those who steer with it load it.</summary>
        public static Sprite SteeringWheel
        {
            get
            {
                if (_steeringWheel == null)
                {
                    var picture = Resources.Load<Texture2D>("Interface/SteeringWheel");
                    _steeringWheel = Cut(picture, 0, 0, picture.width, picture.height, 0);
                }
                return _steeringWheel;
            }
        }

        private static void Cut()
        {
            var sheet = Resources.Load<Texture2D>("Interface/Shapes");
            _shapes = new Sprite[ShapeSheet.Cells.Length];
            for (int i = 0; i < _shapes.Length; i++)
            {
                ShapeSheet.Cell c = ShapeSheet.Cells[i];
                int inset = i == (int)Shape.Fill ? 4 : 0; // only its inside: stretched, a soft edge would be seen
                _shapes[i] = Cut(sheet, c.X + inset, c.Y + inset, c.Width - inset * 2, c.Height - inset * 2, c.Border);
            }
            var pedals = Resources.Load<Texture2D>("Interface/Pedals");
            _drivePedal = Cut(pedals, 8, 8, 200, 416, 0);
            _brakePedal = Cut(pedals, 224, 8, 280, 248, 0);
        }

        private static Sprite Cut(Texture2D sheet, int x, int y, int width, int height, int border) => Sprite.Create(sheet, new Rect(x, sheet.height - y - height, width, height),
            new Vector2(0.5f, 0.5f), 100f * ShapeSheet.Density, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        private static Color Hex(int rgb, float alpha = 1f) => new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);
    }
}
