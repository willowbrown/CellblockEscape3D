using System;
using UnityEngine;

namespace PrisonBreak
{
    /// <summary>Procedurally generated 64x64 textures (no asset files).</summary>
    static class Tex
    {
        public const int S = 64;
        public const int Concrete = 0, Brick = 1, Tile = 2, Bars = 3, DoorSteel = 4, DoorYellow = 5,
                         DoorRed = 6, Exit = 7, Wood = 8, Crate = 9, Sewer = 10, Metal = 11;

        public static Texture2D[] Walls, Floors, Ceilings;
        static System.Random rnd = new System.Random(7);
        static int N(int a) => rnd.Next(-a, a + 1);
        static int C(int v) => v < 0 ? 0 : v > 255 ? 255 : v;
        static Color32 Rgb(int r, int g, int b) => new Color32((byte)C(r), (byte)C(g), (byte)C(b), 255);

        static Texture2D Make(Func<int, int, Color32> f)
        {
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    px[(S - 1 - y) * S + x] = f(x, y);          // flip so the top of the pattern is up in Unity
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Repeat;
            t.Apply();
            return t;
        }

    public static void Init()
    {
        Walls = new Texture2D[12];
        Walls[Concrete] = Make((x, y) =>
        {
            int v = 118 + N(9);
            if (x % 32 == 0 || y % 32 == 0) v -= 30;
            if ((x * 7 + y * 13) % 89 == 0) v -= 22;
            if (y > 52) v -= (y - 52) * 2;
            return Rgb(v, v, v + 4);
        });
        Walls[Brick] = Make((x, y) =>
        {
            int row = y / 8, off = (row % 2) * 8, bx = (x + off) % 16;
            if (y % 8 == 0 || bx == 0) { int m = 160 + N(8); return Rgb(m, m, m - 6); }
            int id = ((row * 5 + (x + off) / 16) * 37) % 23;
            return Rgb(148 + id * 2 + N(9), 66 + id + N(7), 52 + N(7));
        });
        Walls[Tile] = Make((x, y) =>
        {
            if (x % 16 == 0 || y % 16 == 0) return Rgb(60, 88, 88);
            int v = N(5) - (y > 48 ? (y - 48) : 0);
            return Rgb(138 + v, 184 + v, 178 + v);
        });
        Walls[Bars] = Make((x, y) =>
        {
            bool rail = y < 4 || (y >= 30 && y < 34) || y >= 60;
            int m = x % 8;
            if (rail) return Rgb(95 + N(5), 98 + N(5), 108 + N(5));
            if (m >= 2 && m < 5) { int hl = m == 2 ? 30 : 0; return Rgb(120 + hl + N(4), 124 + hl + N(4), 138 + hl + N(4)); }
            int bg = 26 + N(3);
            return Rgb(bg, bg, bg + 6);
        });
        Walls[DoorSteel] = MakeDoor(100, 106, 116, false);
        Walls[DoorYellow] = MakeDoor(205, 168, 30, true);
        Walls[DoorRed] = MakeDoor(165, 36, 36, true);
        Walls[Exit] = MakeExit();
        Walls[Wood] = Make((x, y) =>
        {
            int plank = x / 8;
            if (x % 8 == 0) return Rgb(42, 26, 16);
            int v = N(5) + (plank % 3) * 8;
            int grain = (int)(MathF.Sin((y + plank * 9) * 0.45f) * 6);
            return Rgb(122 + v + grain, 80 + v + grain, 46 + v + grain);
        });
        Walls[Crate] = Make((x, y) =>
        {
            bool border = x < 5 || x > 58 || y < 5 || y > 58;
            if (border) return Rgb(78 + N(4), 50 + N(4), 28 + N(3));
            if (Math.Abs(x - y) < 3 || Math.Abs(x + y - 63) < 3) return Rgb(100 + N(4), 66 + N(4), 36);
            return Rgb(160 + N(8), 112 + N(7), 64 + N(6));
        });

        Floors = new Texture2D[5]; Ceilings = new Texture2D[5];
        Floors[0] = Make((x, y) =>
        {
            int v = 74 + N(6);
            if (x % 32 == 0 || y % 32 == 0) v -= 28;
            return Rgb(v, v, v + 4);
        });
        Ceilings[0] = Make((x, y) =>
        {
            if (x > 24 && x < 40 && y > 24 && y < 40) return Rgb(215, 215, 175);
            if (x > 22 && x < 42 && y > 22 && y < 42) return Rgb(60, 60, 55);
            int v = 46 + N(4);
            if (x % 32 == 0 || y % 32 == 0) v -= 14;
            return Rgb(v, v, v + 5);
        });

        Walls[Sewer] = Make((x, y) =>
        {
            int row = y / 8, off = (row % 2) * 8, bx = (x + off) % 16;
            int moss = (int)(MathF.Sin(x * 0.3f + y * 0.11f) * 14) + (y > 40 ? (y - 40) : 0);
            if (y % 8 == 0 || bx == 0) return Rgb(70 + N(5), 82 + N(5) + moss / 2, 66 + N(5));
            int id = ((row * 5 + (x + off) / 16) * 37) % 23;
            return Rgb(82 + id + N(7), 98 + id + moss + N(7), 76 + N(6));
        });
        Walls[Metal] = Make((x, y) =>
        {
            int n = N(3);
            if (x % 32 == 0 || y % 32 == 0) return Rgb(52 + n, 56 + n, 62 + n);
            int dx = Math.Min(x % 32, 31 - x % 32), dy = Math.Min(y % 32, 31 - y % 32);
            if (dx >= 3 && dx <= 4 && dy >= 3 && dy <= 4) return Rgb(150, 154, 160);
            int shade = (x % 32 < 2 || y % 32 < 2) ? 14 : 0;
            return Rgb(86 + shade + n, 92 + shade + n, 100 + shade + n);
        });
        Floors[1] = Make((x, y) =>
        {
            bool a = ((x / 16) + (y / 16)) % 2 == 0;
            int v = (a ? 150 : 112) + N(4);
            if (x % 16 == 0 || y % 16 == 0) v -= 30;
            return Rgb(v - 8, v, v);
        });
        Ceilings[1] = Make((x, y) =>
        {
            if (x > 20 && x < 44 && y > 24 && y < 40) return Rgb(235, 240, 235);
            if (x > 18 && x < 46 && y > 22 && y < 42) return Rgb(80, 84, 84);
            int v = 120 + N(4);
            if (x % 32 == 0 || y % 32 == 0) v -= 26;
            return Rgb(v, v + 2, v + 2);
        });
        Floors[2] = Make((x, y) =>
        {
            int v = 52 + N(6);
            if (y > 28 && y < 34 && x % 32 < 20) return Rgb(200 + N(6), 170 + N(6), 30);
            if ((x * 5 + y * 11) % 61 == 0) v += 18;
            return Rgb(v, v, v + 2);
        });
        Ceilings[2] = Make((x, y) =>
        {
            int v = 0;
            if ((x * 31 + y * 17) % 97 == 0) v = 150 + N(60);
            return Rgb(10 + v, 12 + v, 30 + v);
        });

        Floors[3] = Make((x, y) =>
        {
            int v = 38 + N(3);
            if (x % 8 == 0 || y % 8 == 0) v += 26;
            if (x % 32 < 3) return Rgb(190 + N(6), 105 + N(5), 20);
            return Rgb(v, v + 1, v + 4);
        });
        Ceilings[3] = Make((x, y) =>
        {
            if (x > 26 && x < 38 && y > 26 && y < 38) return Rgb(250, 180, 90);
            if (y % 32 >= 8 && y % 32 <= 14) return Rgb(86 + N(4), 70 + N(4), 58 + N(3));
            int v = 30 + N(3);
            if (x % 32 == 0) v += 20;
            return Rgb(v, v, v + 4);
        });
        Floors[4] = Make((x, y) =>
        {
            int puddle = (int)(MathF.Sin(x * 0.21f) * MathF.Cos(y * 0.17f) * 14);
            return Rgb(44 + puddle / 2 + N(3), 62 + puddle + N(3), 50 + puddle / 2 + N(3));
        });
        Ceilings[4] = Make((x, y) =>
        {
            int row = y / 8, off = (row % 2) * 8, bx = (x + off) % 16;
            if (y % 8 == 0 || bx == 0) return Rgb(30, 36, 30);
            return Rgb(46 + N(4), 54 + N(4), 44 + N(4));
        });

        }

    static Texture2D MakeDoor(int r, int g, int b, bool hazard)
    {
        return Make((x, y) =>
        {
            int n = N(4);
            bool border = x < 3 || x > 60 || y < 3 || y > 60;
            if (border) return Rgb(r / 2 + n, g / 2 + n, b / 2 + n);
            bool inset = (x == 8 || x == 55) && y >= 8 && y <= 55 || (y == 8 || y == 55) && x >= 8 && x <= 55;
            if (inset) return Rgb(r * 2 / 3 + n, g * 2 / 3 + n, b * 2 / 3 + n);
            if (y >= 14 && y <= 21 && x >= 22 && x <= 42) return Rgb(10, 12, 16);
            if (x >= 50 && x <= 53 && y >= 30 && y <= 38) return Rgb(210, 210, 215);
            if (hazard && y >= 48 && y <= 56 && x > 9 && x < 54)
                return ((x + y) / 6) % 2 == 0 ? Rgb(220, 190, 30) : Rgb(25, 25, 25);
            int dx = Math.Min(Math.Abs(x - 5), Math.Abs(x - 58)), dy = Math.Min(Math.Abs(y - 5), Math.Abs(y - 58));
            if (dx < 2 && dy < 2) return Rgb(r + 50, g + 50, b + 50);
            return Rgb(r + n, g + n, b + n);
        });
    }

        static Texture2D MakeExit() => Make((x, y) =>
        {
            int n = N(4);
            if (x < 3 || x > 60 || y < 3 || y > 60) return Rgb(20 + n, 70 + n, 35 + n);
            int m = x % 8;
            if (m >= 2 && m < 5) return Rgb(70 + n, 200 + n, 100 + n);
            return Rgb(25 + n, 100 + n, 50 + n);
        });
    }
}
