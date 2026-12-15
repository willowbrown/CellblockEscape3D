using System;
using System.Collections.Generic;
using System.Linq;

namespace PrisonBreak
{

struct Hit
{
    public float Dist, U;
    public int Side, MX, MY;
    public char Tile;
}

/// <summary>The prison: tile map, doors, raycasting.</summary>
sealed class World
{
    public const int W = 44, H = 30;
    public readonly char[,] Map = new char[W, H];      // '#' wall, '.' floor, D/Y/R doors, E exit
    public readonly byte[,] Style = new byte[W, H];
    public readonly float[,] Open = new float[W, H];
    public readonly bool[,] Opening = new bool[W, H];
    public readonly List<(int x, int y)> Doors = new();
    public readonly List<(char c, float x, float y)> Things = new();
    public float ExitX = 43.5f, ExitY = 18.5f;
    public float StartX = 2.5f, StartY = 2.5f, StartAngle = MathF.PI / 2;
    public string Name = "CELLBLOCK 9", Intro = "", YHint = "mess hall", RHint = "Warden's office";
    public int Theme; public bool NeedYellow = true;

    public World(int level)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++) { Map[x, y] = '#'; Style[x, y] = Tex.Concrete; }
        if (level == 1) Level1(); else if (level == 2) Level2(); else if (level >= 3) Generate(level); else Level0();
    }

    void Room(int x0, int y0, int x1, int y1, int style)
    {
        for (int y = y0 - 1; y <= y1 + 1; y++)
            for (int x = x0 - 1; x <= x1 + 1; x++)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) continue;
                bool inside = x >= x0 && x <= x1 && y >= y0 && y <= y1;
                if (inside) Map[x, y] = '.';
                else if (Map[x, y] == '#') Style[x, y] = (byte)style;
            }
    }

    void Door(int x, int y, char type, int style)
    {
        Map[x, y] = type; Style[x, y] = (byte)style;
        Doors.Add((x, y));
    }

    void Pillar(int x, int y, int style) { Map[x, y] = '#'; Style[x, y] = (byte)style; }
    void T(char c, float x, float y) => Things.Add((c, x + 0.5f, y + 0.5f));

    void Level0()
    {
        // --- Cell block (your cell is the first one) ---
        int[] cx = { 1, 6, 11, 16 };
        foreach (int c in cx) Room(c, 1, c + 3, 3, Tex.Concrete);
        Room(1, 5, 19, 6, Tex.Concrete);                         // cell-block corridor
        foreach (int c in cx)
        {
            for (int x = c; x <= c + 3; x++) { Map[x, 4] = '#'; Style[x, 4] = Tex.Bars; }
            Door(c + 1, 4, 'D', Tex.DoorSteel);
        }

        // --- Laundry (south of cell block) ---
        Room(1, 8, 18, 13, Tex.Tile);
        Door(9, 7, 'D', Tex.DoorSteel);
        foreach (int x in new[] { 4, 8, 12, 16 }) Pillar(x, 10, Tex.Crate);

        // --- Mess hall ---
        Room(21, 3, 33, 9, Tex.Brick);
        Door(20, 5, 'D', Tex.DoorSteel);
        foreach (var (x, y) in new[] { (24, 5), (24, 7), (28, 5), (28, 7), (31, 5), (31, 7) }) Pillar(x, y, Tex.Crate);

        // --- South corridor ---
        Room(20, 11, 42, 12, Tex.Concrete);
        Door(19, 11, 'D', Tex.DoorSteel);          // laundry -> corridor
        Door(27, 10, 'D', Tex.DoorSteel);          // mess hall -> corridor

        // --- Admin wing (yellow keycard) ---
        Room(35, 5, 42, 8, Tex.Wood);
        Door(34, 6, 'Y', Tex.DoorYellow);
        Room(36, 1, 41, 3, Tex.Wood);              // warden's office
        Door(38, 4, 'D', Tex.DoorSteel);
        Map[41, 10] = '.'; Style[41, 10] = Tex.Concrete;
        Door(41, 9, 'D', Tex.DoorSteel);           // admin -> south corridor

        // --- Yard (red keycard) ---
        Room(20, 14, 42, 22, Tex.Concrete);
        Door(30, 13, 'R', Tex.DoorRed);
        foreach (var (x, y) in new[] { (25, 17), (25, 20), (30, 17), (30, 20), (35, 17), (35, 20), (39, 18), (22, 18) })
            Pillar(x, y, Tex.Crate);
        Map[43, 18] = 'E'; Style[43, 18] = Tex.Exit;
        Doors.Add((43, 18));

        // --- Items ---
        T('p', 3, 6);  T('a', 7, 2);  T('m', 12, 2);  T('a', 17, 2);
        T('m', 2, 13); T('a', 17, 9); T('s', 17, 13);
        T('a', 22, 9); T('m', 33, 9); T('k', 33, 3);
        T('a', 25, 12); T('m', 36, 12);
        T('a', 36, 8); T('m', 42, 5);
        T('a', 36, 2); T('K', 40, 1);
        T('m', 21, 15); T('a', 21, 21); T('a', 41, 22); T('m', 33, 22);

        // --- Enemies: g guard, G riot guard, W warden ---
        T('g', 16, 6); T('g', 18, 5);
        T('g', 5, 9);  T('g', 14, 12); T('g', 10, 12);
        T('g', 24, 4); T('g', 30, 4);  T('g', 26, 8);  T('g', 31, 8);
        T('g', 32, 11); T('g', 37, 12);
        T('G', 37, 6); T('G', 40, 7);
        T((char)0x100, 38, 2);
        T('g', 24, 16); T('g', 28, 21); T('g', 34, 15); T('g', 38, 21);
        T('G', 36, 19); T('G', 41, 16);
        T('d', 8, 12); T('d', 22, 20); T('S', 41, 21); T('B', 33, 16);
        Intro = "Riot in Cellblock 9. Your cell door is open. Find a weapon and get out.";
    }

    void Level1()
    {
        Name = "INFIRMARY & KITCHENS"; Theme = 1; NeedYellow = true;
        YHint = "kitchen"; RHint = "boiler room";
        Intro = "The riot reached the infirmary. Somebody let the dogs out.";
        StartX = 2.5f; StartY = 3.5f; StartAngle = 0; ExitX = 43.5f; ExitY = 14.5f;

        Room(1, 1, 9, 6, Tex.Tile);                // infirmary (start)
        Room(11, 1, 24, 5, Tex.Concrete);          // hall
        Room(11, 7, 24, 13, Tex.Tile);             // kitchen
        Room(1, 8, 9, 16, Tex.Tile);               // morgue
        Room(26, 1, 40, 8, Tex.Metal);             // boiler room
        Room(26, 10, 42, 18, Tex.Sewer);           // sewer tunnels
        Door(10, 3, 'D', Tex.DoorSteel);
        Door(17, 6, 'D', Tex.DoorSteel);
        Door(5, 7, 'D', Tex.DoorSteel);
        Door(10, 10, 'D', Tex.DoorSteel);
        Door(25, 3, 'Y', Tex.DoorYellow);
        Door(33, 9, 'R', Tex.DoorRed);
        foreach (var (x, y) in new[] { (14, 9), (14, 11), (18, 9), (18, 11), (22, 9), (22, 11) }) Pillar(x, y, Tex.Crate);
        foreach (var (x, y) in new[] { (31, 3), (31, 6), (35, 4), (35, 7), (39, 5) }) Pillar(x, y, Tex.Metal);
        foreach (var (x, y) in new[] { (30, 13), (34, 13), (38, 13), (30, 16), (34, 16), (38, 16) }) Pillar(x, y, Tex.Sewer);
        Map[43, 14] = 'E'; Style[43, 14] = Tex.Exit; Doors.Add((43, 14));

        T('m', 8, 2); T('a', 3, 5); T('a', 15, 2); T('m', 23, 4);
        T('k', 23, 12); T('a', 12, 12); T('m', 12, 8);
        T('a', 3, 10); T('m', 8, 15); T('a', 2, 15);
        T('K', 39, 2); T('a', 28, 7); T('m', 30, 2); T('a', 38, 7);
        T('m', 27, 17); T('a', 41, 11); T('a', 28, 11); T('m', 41, 17);

        T('g', 16, 3); T('g', 20, 2); T('d', 22, 4);
        T('g', 15, 10); T('d', 20, 12); T('G', 19, 12); T('g', 21, 8);
        T('d', 4, 12); T('d', 7, 13); T('g', 5, 15);
        T('S', 36, 2); T('G', 29, 4); T('G', 34, 6); T((char)0x101, 38, 3);
        T('d', 28, 14); T('d', 36, 12); T('S', 40, 17); T('g', 32, 11); T('G', 38, 15); T('B', 31, 17);
    }

    void Level2()
    {
        Name = "THE PERIMETER"; Theme = 2; NeedYellow = false;
        YHint = "garage"; RHint = "guard tower";
        Intro = "The perimeter. Snipers on the walls and Captain Mercer in the tower.";
        StartX = 2.5f; StartY = 15.5f; StartAngle = 0; ExitX = 43.5f; ExitY = 17.5f;

        Room(1, 12, 8, 18, Tex.Concrete);          // loading dock (start)
        Room(10, 12, 16, 17, Tex.Metal);           // gatehouse
        Room(10, 1, 24, 10, Tex.Brick);            // garage
        Room(18, 12, 26, 18, Tex.Metal);           // armory
        Room(26, 1, 40, 10, Tex.Concrete);         // guard tower
        Room(29, 12, 42, 22, Tex.Concrete);        // killing yard
        Door(9, 15, 'D', Tex.DoorSteel);
        Door(13, 11, 'D', Tex.DoorSteel);
        Door(17, 15, 'Y', Tex.DoorYellow);
        Door(25, 5, 'D', Tex.DoorSteel);
        Door(33, 11, 'R', Tex.DoorRed);
        foreach (var (x, y) in new[] { (13, 4), (13, 7), (17, 4), (17, 7), (21, 4), (21, 7) }) Pillar(x, y, Tex.Crate);
        foreach (var (x, y) in new[] { (31, 6), (35, 6), (37, 8), (33, 3) }) Pillar(x, y, Tex.Crate);
        foreach (var (x, y) in new[] { (32, 15), (32, 19), (36, 15), (36, 19), (40, 15), (40, 19) }) Pillar(x, y, Tex.Crate);
        Map[43, 17] = 'E'; Style[43, 17] = Tex.Exit; Doors.Add((43, 17));

        T('m', 2, 13); T('a', 3, 17); T('a', 11, 13);
        T('k', 23, 2); T('m', 11, 9); T('a', 24, 9);
        T('a', 19, 13); T('a', 25, 17); T('m', 19, 17); T('m', 25, 13);
        T('K', 39, 2); T('a', 27, 9); T('m', 39, 9);
        T('m', 30, 13); T('a', 30, 21); T('m', 41, 22); T('a', 34, 22);

        T('g', 13, 14); T('d', 14, 16);
        T('g', 14, 2); T('S', 23, 9); T('G', 19, 5); T('g', 16, 9); T('d', 12, 3);
        T('G', 22, 15);
        T((char)0x102, 37, 3); T('G', 30, 3); T('S', 28, 8); T('g', 34, 8); T('B', 33, 5);
        T('B', 34, 17); T('B', 38, 14); T('S', 41, 13); T('S', 41, 21); T('d', 30, 20); T('d', 31, 14);
        T('G', 36, 17); T('g', 30, 17);
    }

    // ------------------------------------------------------------------ procedural levels 4-12
    sealed class GenDef
    {
        public string Name, Intro; public int Theme, Pillar; public int[] Walls;
        public GenDef(string n, string i, int theme, int pillar, params int[] walls) { Name = n; Intro = i; Theme = theme; Pillar = pillar; Walls = walls; }
    }

    static readonly GenDef[] Defs =
    {
        new GenDef("MAINTENANCE TUNNELS", "Down in the pipes, something is breeding. Watch for the Rat King.", 4, Tex.Sewer, Tex.Sewer, Tex.Concrete),
        new GenDef("PRISON PHARMACY", "Locked cabinets and a doctor with no bedside manner.", 1, Tex.Crate, Tex.Tile, Tex.Concrete, Tex.Metal),
        new GenDef("POWER PLANT", "The lights flicker. Someone is skipping through the building.", 3, Tex.Metal, Tex.Metal, Tex.Concrete),
        new GenDef("ISOLATION BLOCK", "No windows. No witnesses. One very large sergeant.", 0, Tex.Crate, Tex.Concrete, Tex.Bars),
        new GenDef("DEATH ROW", "Something here never needed a gun to be feared. You hear nothing.", 0, Tex.Crate, Tex.Brick, Tex.Concrete),
        new GenDef("THE QUARRY", "Fresh air at last. The biggest inmate in the yard blocks the road.", 2, Tex.Crate, Tex.Concrete, Tex.Brick),
        new GenDef("GUARD BARRACKS", "Bunks, lockers and the Commander's riot squad.", 0, Tex.Crate, Tex.Wood, Tex.Brick),
        new GenDef("CONTROL TOWER", "Two voices over the intercom. Both are laughing.", 3, Tex.Metal, Tex.Metal, Tex.Tile),
        new GenDef("DIRECTOR'S BUNKER", "The man who built this place. He is not going to let you walk out.", 3, Tex.Metal, Tex.Metal, Tex.Wood, Tex.Concrete),
    };

    void Generate(int lv)
    {
        var d = Defs[lv - 3];
        Name = d.Name; Intro = d.Intro; Theme = d.Theme; NeedYellow = true;
        YHint = "search the rooms near the start"; RHint = "somewhere past the yellow door";
        var rnd = new Random(4242 + lv * 131);
        int[] xs = { 1, 12, 23, 34 }, xe = { 10, 21, 32, 42 }, ys = { 1, 10, 20 }, ye = { 8, 18, 28 };

        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
                Room(xs[c], ys[r], xe[c], ye[r], d.Walls[rnd.Next(d.Walls.Length)]);

        IEnumerable<int> Nb(int u)
        {
            int c = u % 4, r = u / 4;
            if (c < 3) yield return u + 1;
            if (c > 0) yield return u - 1;
            if (r < 2) yield return u + 4;
            if (r > 0) yield return u - 4;
        }
        (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);

        int S = rnd.Next(3) * 4, X = rnd.Next(3) * 4 + 3;
        var parent = new int[12]; Array.Fill(parent, -1);
        var visited = new bool[12]; var tree = new List<(int, int)>();
        var stack = new Stack<int>(); stack.Push(S); visited[S] = true;
        while (stack.Count > 0)
        {
            int u = stack.Peek();
            var nb = Nb(u).Where(v => !visited[v]).ToList();
            if (nb.Count == 0) { stack.Pop(); continue; }
            int v = nb[rnd.Next(nb.Count)];
            visited[v] = true; parent[v] = u; tree.Add(Key(u, v)); stack.Push(v);
        }
        var pn = new List<int>();
        for (int v = X; v != -1; v = parent[v]) pn.Add(v);
        pn.Reverse();
        int L = pn.Count - 1, iY = (L - 1) / 2, iR = L - 1;
        var eY = Key(pn[iY], pn[iY + 1]); var eR = Key(pn[iR], pn[iR + 1]);

        HashSet<int> Reach(int start)
        {
            var seen = new HashSet<int> { start }; var q = new Queue<int>(); q.Enqueue(start);
            while (q.Count > 0)
            {
                int u = q.Dequeue();
                foreach (var v in Nb(u))
                {
                    var k = Key(u, v);
                    if (!tree.Contains(k) || k == eY || k == eR || seen.Contains(v)) continue;
                    seen.Add(v); q.Enqueue(v);
                }
            }
            return seen;
        }
        var A = Reach(S); var B = Reach(pn[iY + 1]); var Cc = Reach(X);

        var edges = new List<((int, int) e, char type)>();
        foreach (var e in tree) edges.Add((e, e == eY ? 'Y' : e == eR ? 'R' : rnd.NextDouble() < 0.3 ? 'A' : 'D'));
        int extra = 0;
        for (int u = 0; u < 12 && extra < 3; u++)
            foreach (var v in Nb(u))
            {
                var k = Key(u, v);
                if (u > v || tree.Contains(k) || extra >= 3) continue;
                bool same = (A.Contains(u) && A.Contains(v)) || (B.Contains(u) && B.Contains(v)) || (Cc.Contains(u) && Cc.Contains(v));
                if (same && rnd.NextDouble() < 0.5) { edges.Add((k, 'D')); extra++; }
            }

        var reserved = new HashSet<(int, int)>();
        foreach (var (e, type) in edges)
        {
            int a = e.Item1, b = e.Item2, ca = a % 4, ra = a / 4;
            bool horiz = ra == b / 4;
            if (horiz)
            {
                int wx = xe[Math.Min(ca, b % 4)] + 1;
                if (type == 'A') { for (int y = ys[ra]; y <= ye[ra]; y++) Map[wx, y] = '.'; continue; }
                int dy = rnd.Next(ys[ra] + 1, ye[ra]);
                Door(wx, dy, type == 'A' ? 'D' : type, type == 'Y' ? Tex.DoorYellow : type == 'R' ? Tex.DoorRed : Tex.DoorSteel);
                reserved.Add((wx - 1, dy)); reserved.Add((wx + 1, dy));
            }
            else
            {
                int wy = ye[Math.Min(ra, b / 4)] + 1;
                int dx = rnd.Next(xs[ca] + 1, xe[ca]);
                if (type == 'A') { for (int x = xs[ca]; x <= xe[ca]; x++) Map[x, wy] = '.'; continue; }     // open archway (was left as an unopenable 'A' tile)
                Door(dx, wy, type, type == 'Y' ? Tex.DoorYellow : type == 'R' ? Tex.DoorRed : Tex.DoorSteel);
                reserved.Add((dx, wy - 1)); reserved.Add((dx, wy + 1));
            }
        }

        // exit gate on the east wall of the exit room
        int er = X / 4, ey = rnd.Next(ys[er] + 2, ye[er] - 1);
        Map[43, ey] = 'E'; Style[43, ey] = Tex.Exit; Doors.Add((43, ey));
        ExitX = 43.5f; ExitY = ey + 0.5f; reserved.Add((42, ey));

        // room dressing
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
            {
                double roll = rnd.NextDouble();
                if (roll < 0.35)
                {
                    for (int x = xs[c] + 2; x <= xe[c] - 2; x += 3)
                        for (int y = ys[r] + 2; y <= ye[r] - 2; y += 3)
                            Pillar(x, y, d.Pillar);
                }
                else if (roll < 0.6)
                {
                    int cx = (xs[c] + xe[c]) / 2, cy = (ys[r] + ye[r]) / 2;
                    for (int x = cx; x <= cx + 1; x++) for (int y = cy; y <= cy + 1; y++) Pillar(x, y, d.Pillar);
                }
            }

        // start position
        var taken = new HashSet<(int, int)>();
        (int, int) Spot(int room, bool near)
        {
            int c = room % 4, r = room / 4;
            int cx = (xs[c] + xe[c]) / 2, cy = (ys[r] + ye[r]) / 2;
            for (int i = 0; i < 80; i++)
            {
                int x = near ? cx + rnd.Next(-1, 2) : rnd.Next(xs[c], xe[c] + 1), y = near ? cy + rnd.Next(-1, 2) : rnd.Next(ys[r], ye[r] + 1);
                if (Map[x, y] == '.' && !reserved.Contains((x, y)) && !taken.Contains((x, y))) { taken.Add((x, y)); return (x, y); }
            }
            for (int y = ys[r]; y <= ye[r]; y++)
                for (int x = xs[c]; x <= xe[c]; x++)
                    if (Map[x, y] == '.' && !reserved.Contains((x, y)) && !taken.Contains((x, y))) { taken.Add((x, y)); return (x, y); }
            return (cx, cy);
        }

        var st = Spot(S, true);
        StartX = st.Item1 + 0.5f; StartY = st.Item2 + 0.5f; StartAngle = 0;
        for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) taken.Add((st.Item1 + dx, st.Item2 + dy));

        void Put(char ch, int room, bool near = false) { var p = Spot(room, near); T(ch, p.Item1, p.Item2); }

        // keys
        var aList = A.Where(r => r != S).ToList(); if (aList.Count == 0) aList.Add(S);
        Put('k', aList[rnd.Next(aList.Count)]);
        var bList = B.ToList();
        Put('K', bList[rnd.Next(bList.Count)]);

        // boss + escorts
        if (lv == 10)
        {
            var p1 = Spot(X, true); var p2 = Spot(X, false);
            T((char)(0x100 + 10), p1.Item1, p1.Item2); T((char)(0x100 + 12), p2.Item1, p2.Item2);
        }
        else { var p = Spot(X, true); T((char)(0x100 + lv), p.Item1, p.Item2); }

        char Roll()
        {
            int w = rnd.Next(0, 12 + (lv - 3));
            if (w < 4) return 'g';
            if (w < 7) return 'G';
            if (w < 9) return 'd';
            if (w < 11) return lv >= 4 ? 'S' : 'g';
            return lv >= 5 ? 'B' : 'G';
        }

        for (int room = 0; room < 12; room++)
        {
            int n = room == S ? 0 : room == X ? 2 + (lv - 3) / 3 : 1 + rnd.Next(0, 2) + (lv - 3) / 3;
            for (int i = 0; i < n; i++) Put(Roll(), room);
            if (room == S) { Put('a', room, true); Put('m', room, true); continue; }
            if (rnd.NextDouble() < 0.75) Put('a', room);
            if (rnd.NextDouble() < 0.4 || room == X) Put('m', room);
            if ((B.Contains(room) || Cc.Contains(room)) && rnd.NextDouble() < 0.5) Put('a', room);
        }

        // extra health boxes (separate random stream so the rest of the level layout is unchanged)
        var rnd2 = new Random(9100 + lv * 17);
        for (int room = 0; room < 12; room++)
        {
            if (room == S) continue;
            int c = room % 4, r = room / 4, extraN = (room == X ? 2 : 1) + (rnd2.NextDouble() < 0.4 ? 1 : 0);
            bool late = lv >= 6;                                   // levels 7-12: more health and ammo
            if (late) extraN += 1;
            int ammoN = late ? (room == X ? 3 : 2) : 0;
            for (int k = 0; k < extraN + ammoN; k++)
                for (int tries = 0; tries < 60; tries++)
                {
                    int x = rnd2.Next(xs[c], xe[c] + 1), y = rnd2.Next(ys[r], ye[r] + 1);
                    if (Map[x, y] == '.' && !reserved.Contains((x, y)) && !taken.Contains((x, y))) { taken.Add((x, y)); T(k < extraN ? 'm' : 'a', x, y); break; }
                }
        }
    }

    public bool Blocked(float x, float y)
    {
        int mx = (int)MathF.Floor(x), my = (int)MathF.Floor(y);
        if (mx < 0 || my < 0 || mx >= W || my >= H) return true;
        char c = Map[mx, my];
        if (c == '.') return false;
        if (c == 'D' || c == 'Y' || c == 'R') return Open[mx, my] < 0.75f;
        return true;
    }

    public bool Walkable(float x, float y, float r) =>
        !Blocked(x - r, y - r) && !Blocked(x + r, y - r) && !Blocked(x - r, y + r) && !Blocked(x + r, y + r);

    public void Move(ref float x, ref float y, float dx, float dy, float r)
    {
        if (Walkable(x + dx, y, r)) x += dx;
        if (Walkable(x, y + dy, r)) y += dy;
    }

    public bool Passable(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return false;
        char c = Map[x, y];
        return c == '.' || c == 'D';
    }

    /// <summary>DDA raycast. Ray direction need not be normalised; Dist is in units of the ray.</summary>
    public Hit Cast(float ox, float oy, float dx, float dy)
    {
        int mx = (int)MathF.Floor(ox), my = (int)MathF.Floor(oy);
        float ddx = dx == 0 ? 1e30f : MathF.Abs(1f / dx);
        float ddy = dy == 0 ? 1e30f : MathF.Abs(1f / dy);
        int sx, sy; float sdx, sdy;
        if (dx < 0) { sx = -1; sdx = (ox - mx) * ddx; } else { sx = 1; sdx = (mx + 1f - ox) * ddx; }
        if (dy < 0) { sy = -1; sdy = (oy - my) * ddy; } else { sy = 1; sdy = (my + 1f - oy) * ddy; }
        int side = 0;
        for (int i = 0; i < 128; i++)
        {
            if (sdx < sdy) { sdx += ddx; mx += sx; side = 0; }
            else { sdy += ddy; my += sy; side = 1; }
            if (mx < 0 || my < 0 || mx >= W || my >= H)
                return new Hit { Dist = 200, Side = side, MX = Math.Clamp(mx, 0, W - 1), MY = Math.Clamp(my, 0, H - 1), Tile = '#' };
            char t = Map[mx, my];
            if (t == '.') continue;
            float dist = side == 0 ? sdx - ddx : sdy - ddy;
            float wx = side == 0 ? oy + dist * dy : ox + dist * dx;
            wx -= MathF.Floor(wx);
            if ((side == 0 && dx > 0) || (side == 1 && dy < 0)) wx = 1f - wx;
            if ((t == 'D' || t == 'Y' || t == 'R') && wx < Open[mx, my]) continue;
            return new Hit { Dist = dist, Side = side, MX = mx, MY = my, U = wx, Tile = t };
        }
        return new Hit { Dist = 200, Tile = '#' };
    }

    public bool HasLOS(float x0, float y0, float x1, float y1)
    {
        float dx = x1 - x0, dy = y1 - y0;
        float d = MathF.Sqrt(dx * dx + dy * dy);
        if (d < 0.01f) return true;
        return Cast(x0, y0, dx / d, dy / d).Dist >= d - 0.05f;
    }
}
}
