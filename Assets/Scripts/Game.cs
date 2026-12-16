using System;
using System.Collections.Generic;

namespace PrisonBreak
{

enum Kind { Guard, Riot, Warden, Dog, Sniper, Brute, Boss }
enum ItemKind { Ammo, Medkit, KeyY, KeyR, Shotgun, Pistol }
enum GState { Title, Playing, Paused, Dead, Won, LevelDone }

sealed class Enemy
{
    public float X, Y, Hp, MaxHp, Radius, Scale, Speed, Range, Vision, Cool0, Cool1;
    public int Dmg0, Dmg1, State;           // State: 0 idle, 1 hunting
    public bool Melee;
    public float Acc0 = 0.9f, AccFall = 0.07f, FirstReact = 0.45f;
    public Kind K;
    public bool Dead;
    public float AttackTimer = 1f, FlashTimer, HurtTimer, LostTimer, ReactTimer, Facing, TurnTimer;

    // boss / special abilities
    public bool IsBoss, Enraged, Spawned, Taunted;
    public int BossId = -1, Flags, BurstN = 3, BurstLeft;
    public BossDef Def;
    public Enemy Summoner;
    public float BurstTimer, ChargeT, ChargeCd = 3f, BlinkCd = 4f, SummonCd = 3f;

    public int SpriteIdx => IsBoss ? 6 + BossId : (int)K;
    public bool Has(int f) => (Flags & f) != 0;
    public const float EnemyHpScale = 0.75f;   // 1 = original difficulty; lower = enemies die faster

    public static Enemy Make(Kind k, float x, float y, Random r, int level)
    {
        var e = new Enemy { K = k, X = x, Y = y, Facing = (float)(r.NextDouble() * Math.PI * 2) };
        switch (k)
        {
            case Kind.Riot:
                e.Hp = 110; e.Speed = 1.7f; e.Range = 8; e.Vision = 11; e.Dmg0 = 8; e.Dmg1 = 13; e.Cool0 = 0.8f; e.Cool1 = 1.3f; e.Radius = 0.32f; e.Scale = 0.88f; break;
            case Kind.Dog:
                e.Hp = 30; e.Speed = 4.2f; e.Range = 1.0f; e.Vision = 12; e.Dmg0 = 6; e.Dmg1 = 10; e.Cool0 = 0.6f; e.Cool1 = 0.8f; e.Radius = 0.25f; e.Scale = 0.62f; e.Melee = true; break;
            case Kind.Sniper:
                e.Hp = 40; e.Speed = 1.2f; e.Range = 18; e.Vision = 18; e.Dmg0 = 14; e.Dmg1 = 22; e.Cool0 = 2.2f; e.Cool1 = 3.2f; e.Radius = 0.28f; e.Scale = 0.8f;
                e.Acc0 = 0.95f; e.AccFall = 0.015f; e.FirstReact = 1.1f; break;
            case Kind.Brute:
                e.Hp = 190; e.Speed = 2.5f; e.Range = 1.15f; e.Vision = 12; e.Dmg0 = 14; e.Dmg1 = 22; e.Cool0 = 0.9f; e.Cool1 = 1.3f; e.Radius = 0.38f; e.Scale = 1.0f; e.Melee = true; break;
            default:
                e.Hp = 50; e.Speed = 2.0f; e.Range = 9; e.Vision = 11; e.Dmg0 = 5; e.Dmg1 = 9; e.Cool0 = 0.9f; e.Cool1 = 1.6f; e.Radius = 0.28f; e.Scale = 0.8f; break;
        }
        e.Hp *= 1f + 0.05f * level;       // later prisons are tougher
        e.Hp *= EnemyHpScale * Game.HpMuls[Game.Diff]; e.MaxHp = e.Hp;
        e.AttackTimer = e.Cool1;
        return e;
    }

    public static Enemy MakeBoss(int id, float x, float y, Random r)
    {
        var d = Bosses.All[id];
        var e = new Enemy
        {
            K = Kind.Boss, IsBoss = true, BossId = id, Def = d, X = x, Y = y, Facing = (float)(r.NextDouble() * Math.PI * 2),
            Hp = d.Hp * EnemyHpScale * Game.HpMuls[Game.Diff], MaxHp = d.Hp * EnemyHpScale * Game.HpMuls[Game.Diff], Speed = d.Speed, Range = d.Range, Vision = d.Vision, Dmg0 = d.D0, Dmg1 = d.D1,
            Cool0 = d.Cool0, Cool1 = d.Cool1, Radius = d.Radius, Scale = d.Scale, Acc0 = d.Acc0, AccFall = d.AccFall,
            FirstReact = d.FirstReact, Flags = d.Flags, BurstN = d.BurstN, Melee = (d.Flags & BF.Melee) != 0
        };
        e.AttackTimer = e.Cool1;
        return e;
    }
}

sealed class Item
{
    public float X, Y;
    public ItemKind K;
    public bool Taken;
}

sealed class PlayerInput
{
    public bool Fwd, Back, Left, Right, Run, Fire, TurnL, TurnR;
    public float MouseDX, MouseDY;
    public int Switch;
}

sealed class Game
{
    // difficulty: 0 easy, 1 normal, 2 hard (normal is the standard tuning)
    public static int Diff = 1;
    public static readonly string[] DiffNames = { "EASY", "NORMAL", "HARD" };
    public static readonly float[] HpMuls = { 0.7f, 1f, 1.4f }, DmgMuls = { 0.6f, 1f, 1.4f }, HealMuls = { 1.25f, 1f, 0.7f }, AmmoMuls = { 1.5f, 1f, 0.75f }, ScoreMuls = { 0.7f, 1f, 1.5f };
    static int Pts(int v) => (int)MathF.Round(v * ScoreMuls[Diff], MidpointRounding.AwayFromZero);
    public int Score, LevelBonus; int sScore;
    static int Scaled(float v, float mul) => (int)MathF.Round(v * mul, MidpointRounding.AwayFromZero);

    public World W;
    public List<Enemy> Enemies;
    public List<Item> Items;
    public GState St = GState.Title;

    public float PX, PY, Ang, Pitch, Health;
    public int Bullets, Shells, Weapon, Kills, TotalEnemies;
    public bool HasPistol, HasShotgun, KeyY, KeyR;
    public float FireCd, Recoil, HurtFlash, MuzzleFlash, BobT, BobAmt, Time, MsgT;
    public string Msg = "";
    public float BobPx => MathF.Sin(BobT * 2f) * 2.2f * BobAmt;

    readonly Random rnd = new Random();
    readonly int[,] flow = new int[World.W, World.H];
    readonly List<Enemy> pending = new();
    float flowT;

    public int Level;
    public const int LevelCount = 12;
    float sHealth; int sBullets, sShells, sKills, sTotal, sWeapon; bool sPistol, sShotgun; float sTime;

    public Game() { Reset(); }

    /// <summary>Start a brand-new run from level 1.</summary>
    public void Reset()
    {
        Level = 0; Health = 100; Bullets = Shells = Weapon = Kills = TotalEnemies = 0; Time = 0; Score = LevelBonus = 0;
        HasPistol = HasShotgun = false;
        StartLevel();
    }

    public void NextLevel()
    {
        Level = Math.Min(Level + 1, LevelCount - 1);
        Health = MathF.Min(100, Health + 30);
        StartLevel();
        St = GState.Playing;
    }

    /// <summary>Restart the current level with the inventory you arrived with.</summary>
    public void Retry()
    {
        Health = MathF.Max(sHealth, 60); HasPistol = sPistol; HasShotgun = sShotgun;
        Bullets = sPistol ? Math.Max(sBullets, 15) : 0; Shells = sShotgun ? Math.Max(sShells, 4) : 0;
        Kills = sKills; TotalEnemies = sTotal; Time = sTime; Weapon = sWeapon; Score = sScore;
        BuildLevel();
        St = GState.Playing;
    }

    void StartLevel()
    {
        sHealth = Health; sBullets = Bullets; sShells = Shells; sPistol = HasPistol; sShotgun = HasShotgun;
        sKills = Kills; sTotal = TotalEnemies; sTime = Time; sWeapon = Weapon; sScore = Score;
        BuildLevel();
    }

    void BuildLevel()
    {
        W = new World(Level);
        Enemies = new List<Enemy>();
        Items = new List<Item>();
        pending.Clear();
        foreach (var (c, x, y) in W.Things)
        {
            if (c >= 0x100) { Enemies.Add(Enemy.MakeBoss(c - 0x100, x, y, rnd)); continue; }
            switch (c)
            {
                case 'g': Enemies.Add(Enemy.Make(Kind.Guard, x, y, rnd, Level)); break;
                case 'G': Enemies.Add(Enemy.Make(Kind.Riot, x, y, rnd, Level)); break;
                case 'd': Enemies.Add(Enemy.Make(Kind.Dog, x, y, rnd, Level)); break;
                case 'S': Enemies.Add(Enemy.Make(Kind.Sniper, x, y, rnd, Level)); break;
                case 'B': Enemies.Add(Enemy.Make(Kind.Brute, x, y, rnd, Level)); break;
                case 'a': Items.Add(new Item { X = x, Y = y, K = ItemKind.Ammo }); break;
                case 'm': Items.Add(new Item { X = x, Y = y, K = ItemKind.Medkit }); break;
                case 'k': Items.Add(new Item { X = x, Y = y, K = ItemKind.KeyY }); break;
                case 'K': Items.Add(new Item { X = x, Y = y, K = ItemKind.KeyR }); break;
                case 's': Items.Add(new Item { X = x, Y = y, K = ItemKind.Shotgun }); break;
                case 'p': Items.Add(new Item { X = x, Y = y, K = ItemKind.Pistol }); break;
            }
        }
        TotalEnemies += Enemies.Count;
        PX = W.StartX; PY = W.StartY; Ang = W.StartAngle; Pitch = 0;
        KeyY = KeyR = false;
        if (Weapon == 0) Weapon = HasShotgun ? 2 : HasPistol ? 1 : 0;
        FireCd = Recoil = HurtFlash = MuzzleFlash = BobT = BobAmt = 0;
        Say(W.Intro, 6);
        flowT = 0;
    }

    public string Objective()
    {
        if (!HasPistol) return "Find a weapon in the corridor outside your cell";
        bool needY = W.NeedYellow && !KeyY;
        if (!KeyR && !needY) return $"Take the RED keycard ({W.RHint})";
        if (needY) return $"Find the YELLOW keycard ({W.YHint})";
        return "Reach the EAST GATE";
    }

    /// <summary>Boss health bar info (only while a boss is hunting you).</summary>
    public bool BossBar(out string name, out float frac)
    {
        name = null; frac = 0;
        float hp = 0, max = 0; bool aware = false;
        foreach (var e in Enemies)
        {
            if (!e.IsBoss) continue;
            name ??= e.Def.Name;
            max += e.MaxHp; if (!e.Dead) { hp += e.Hp; if (e.State == 1) aware = true; }
        }
        if (name == null || !aware || hp <= 0) return false;
        frac = Math.Clamp(hp / max, 0f, 1f);
        return true;
    }

    public void Say(string m, float t = 3f) { Msg = m; MsgT = t; }

    public void Update(float dt, PlayerInput inp)
    {
        if (St != GState.Playing) return;
        Time += dt;

        // --- look ---
        Ang += inp.MouseDX * 0.0022f + ((inp.TurnR ? 1 : 0) - (inp.TurnL ? 1 : 0)) * dt * 2.3f;
        Pitch = Math.Clamp(Pitch - inp.MouseDY * 0.35f, -110f, 110f);

        // --- move ---
        float f = (inp.Fwd ? 1 : 0) - (inp.Back ? 1 : 0);
        float s = (inp.Right ? 1 : 0) - (inp.Left ? 1 : 0);
        if (f != 0 && s != 0) { f *= 0.7071f; s *= 0.7071f; }
        float sp = (inp.Run ? 5.2f : 3.2f) * dt;
        float ca = MathF.Cos(Ang), sa = MathF.Sin(Ang);
        float dx = (ca * f - sa * s) * sp, dy = (sa * f + ca * s) * sp;
        W.Move(ref PX, ref PY, dx, dy, 0.22f);
        bool moving = f != 0 || s != 0;
        if (moving) { BobT += dt * (inp.Run ? 11f : 8f); BobAmt = MathF.Min(1f, BobAmt + dt * 6f); }
        else BobAmt = MathF.Max(0f, BobAmt - dt * 5f);

        // --- timers ---
        FireCd -= dt; Recoil = MathF.Max(0, Recoil - dt * 6f);
        HurtFlash = MathF.Max(0, HurtFlash - dt * 1.6f);
        MuzzleFlash = MathF.Max(0, MuzzleFlash - dt);
        MsgT -= dt;

        // --- weapons ---
        if (inp.Switch == 1 && HasPistol) Weapon = 1;
        if (inp.Switch == 2 && HasShotgun) Weapon = 2;
        inp.Switch = 0;
        if (inp.Fire && FireCd <= 0 && Weapon != 0) Shoot();

        UpdateDoors(dt);
        UpdatePickups();

        flowT -= dt;
        if (flowT <= 0) { BuildFlow(); flowT = 0.25f; }
        foreach (var e in Enemies) if (!e.Dead) UpdateEnemy(e, dt);
        if (pending.Count > 0) { Enemies.AddRange(pending); pending.Clear(); }

        float de = Dist(PX, PY, W.ExitX, W.ExitY);
        if (de < 1.5f && St == GState.Playing) { LevelBonus = Pts(1000 + (int)MathF.Max(0, 300 - (Time - sTime)) * 4 + (int)Health * 5 + (Level >= LevelCount - 1 ? 5000 : 0)); Score += LevelBonus; St = Level >= LevelCount - 1 ? GState.Won : GState.LevelDone; if (St == GState.Won) Sfx.Fanfare(); else Sfx.Win(); }
    }

    // ---------------------------------------------------------------- doors
    void UpdateDoors(float dt)
    {
        foreach (var (x, y) in W.Doors)
        {
            char t = W.Map[x, y];
            if (t == 'E') continue;
            float cx = x + 0.5f, cy = y + 0.5f;
            float dp = Dist(PX, PY, cx, cy);
            if (t == 'Y' || t == 'R')
            {
                if (dp < 1.6f)
                {
                    bool has = t == 'Y' ? KeyY : KeyR;
                    if (has) { W.Map[x, y] = 'D'; t = 'D'; Say(W.Style[x, y] == Tex.DoorYellow ? "Yellow keycard accepted." : "Red keycard accepted.", 2.5f); }
                    else if (MsgT <= 0.5f) Say(t == 'Y' ? "Locked. You need the YELLOW keycard." : "Locked. You need the RED keycard.", 2.5f);
                }
            }
            if (t != 'D') continue;
            bool near = dp < 1.5f;
            if (!near) foreach (var e in Enemies) if (!e.Dead && Dist(e.X, e.Y, cx, cy) < 1.5f) { near = true; break; }
            if (near && !W.Opening[x, y] && dp < 7f) Sfx.Door();
            W.Opening[x, y] = near;
            float target = near ? 1f : 0f;
            ref float o = ref W.Open[x, y];
            if (o < target) o = MathF.Min(target, o + dt * 2.4f); else if (o > target) o = MathF.Max(target, o - dt * 1.6f);
        }
    }

    // ---------------------------------------------------------------- pickups
    void UpdatePickups()
    {
        foreach (var it in Items)
        {
            if (it.Taken || Dist(PX, PY, it.X, it.Y) > 0.6f) continue;
            switch (it.K)
            {
                case ItemKind.Ammo: Bullets += Scaled(12, AmmoMuls[Diff]); Shells += HasShotgun ? Scaled(3, AmmoMuls[Diff]) : 0; Say("Picked up ammo."); break;
                case ItemKind.Medkit:
                    if (Health >= 100) continue;
                    { int heal = Scaled(50, HealMuls[Diff]); Health = MathF.Min(100, Health + heal); Say("Patched yourself up. +" + heal + " health."); break; }
                case ItemKind.KeyY: KeyY = true; Say("Got the YELLOW keycard.", 4); break;
                case ItemKind.KeyR: KeyR = true; Say("Got the RED keycard!", 4); break;
                case ItemKind.Shotgun: HasShotgun = true; Shells += 6; Weapon = 2; Say("Shotgun! (press 1 / 2 to switch weapons)", 4); break;
                case ItemKind.Pistol: HasPistol = true; Bullets += 24; if (Weapon == 0) Weapon = 1; Say("Found a pistol. Hold LEFT MOUSE to fire.", 5); break;
            }
            it.Taken = true;
            Sfx.Pickup();
        }
    }

    // ---------------------------------------------------------------- player shooting
    void Shoot()
    {
        bool shotgun = Weapon == 2;
        ref int ammo = ref (shotgun ? ref Shells : ref Bullets);
        if (ammo <= 0) { FireCd = 0.3f; Sfx.Click(); Say("Out of ammo!", 1.5f); return; }
        ammo--;
        FireCd = shotgun ? 0.85f : 0.3f;
        Recoil = 1f; MuzzleFlash = 0.07f;
        if (shotgun) Sfx.Shotgun(); else Sfx.Pistol();

        // gunfire wakes nearby guards
        foreach (var e in Enemies)
            if (!e.Dead && e.State == 0 && Dist(PX, PY, e.X, e.Y) < 14f) { e.State = 1; e.ReactTimer = 0.5f; }

        int pellets = shotgun ? 7 : 1;
        float spread = shotgun ? 0.075f : 0.01f;
        for (int p = 0; p < pellets; p++)
        {
            float a = Ang + ((float)rnd.NextDouble() - 0.5f) * 2f * spread;
            float dx = MathF.Cos(a), dy = MathF.Sin(a);
            float wall = W.Cast(PX, PY, dx, dy).Dist;
            Enemy best = null; float bestT = wall;
            foreach (var e in Enemies)
            {
                if (e.Dead) continue;
                float ex = e.X - PX, ey = e.Y - PY;
                float t = ex * dx + ey * dy;
                if (t <= 0.1f || t >= bestT) continue;
                float perp = MathF.Abs(ex * dy - ey * dx);
                if (perp < e.Radius) { best = e; bestT = t; }
            }
            if (best == null) continue;
            float dmg = shotgun ? 13f * Math.Clamp(1.25f - bestT / 9f, 0.3f, 1f) : 22f + rnd.Next(0, 6);
            if (best.Has(BF.Armor)) dmg *= 0.8f;
            best.Hp -= dmg; best.HurtTimer = 0.15f; best.State = 1; best.LostTimer = 0;
            if (best.ReactTimer > 0.3f) best.ReactTimer = 0.3f;
            if (best.Hp <= 0 && !best.Dead) Kill(best);
        }
    }

    void Kill(Enemy e)
    {
        e.Dead = true;
        if (!e.Spawned) { Kills++; Score += Pts(e.IsBoss ? 1500 : e.K == Kind.Brute ? 200 : e.K == Kind.Riot || e.K == Kind.Sniper ? 150 : 100); }
        Sfx.Die();
        if (!e.IsBoss) return;
        Say($"{e.Def.Name} defeated!", 4);
        Items.Add(new Item { X = e.X, Y = e.Y, K = ItemKind.Medkit });
        Items.Add(new Item { X = e.X + 0.5f, Y = e.Y, K = ItemKind.Ammo });
        foreach (var m in Enemies) if (m.Summoner == e && !m.Dead) m.Dead = true;   // its minions collapse
    }

    public void HurtPlayer(float dmg)
    {
        if (St != GState.Playing) return;
        dmg *= DmgMuls[Diff];
        Health -= dmg;
        HurtFlash = MathF.Min(1f, HurtFlash + 0.5f);
        if (Health <= 0) { Health = 0; St = GState.Dead; Sfx.Lose(); }
        else Sfx.Hurt();
    }

    // ---------------------------------------------------------------- enemy AI
    void BuildFlow()
    {
        for (int y = 0; y < World.H; y++) for (int x = 0; x < World.W; x++) flow[x, y] = int.MaxValue;
        int px = (int)PX, py = (int)PY;
        var q = new Queue<(int, int)>();
        flow[px, py] = 0; q.Enqueue((px, py));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            int d = flow[x, y] + 1;
            for (int i = 0; i < 4; i++)
            {
                int nx = x + (i == 0 ? 1 : i == 1 ? -1 : 0), ny = y + (i == 2 ? 1 : i == 3 ? -1 : 0);
                if (!W.Passable(nx, ny) || flow[nx, ny] <= d) continue;
                flow[nx, ny] = d; q.Enqueue((nx, ny));
            }
        }
    }

    void EnemyFire(Enemy e, float d)
    {
        e.FlashTimer = 0.2f;
        bool spread = e.Has(BF.Spread);
        bool sniper = e.K == Kind.Sniper || (e.IsBoss && e.Def.Weapon == 3);
        if (d < 22f) { if (spread) Sfx.Shotgun(); else if (sniper) Sfx.Sniper(); else Sfx.EnemyShot(); }
        if (spread)
        {
            for (int i = 0; i < 5; i++)
                if (rnd.NextDouble() < Math.Clamp(0.78f - d * 0.09f, 0.04f, 0.7f)) HurtPlayer(rnd.Next(e.Dmg0, e.Dmg1 + 1));
            return;
        }
        float chance = Math.Clamp(e.Acc0 - d * e.AccFall, 0.2f, 0.95f);
        if (rnd.NextDouble() < chance) HurtPlayer(rnd.Next(e.Dmg0, e.Dmg1 + 1));
    }

    void SpawnMinion(Enemy boss)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = (float)(rnd.NextDouble() * Math.PI * 2), r = 1.2f + (float)rnd.NextDouble() * 1.2f;
            float x = boss.X + MathF.Cos(a) * r, y = boss.Y + MathF.Sin(a) * r;
            if (!W.Walkable(x, y, 0.32f)) continue;
            var m = Enemy.Make(boss.Def.Minion, x, y, rnd, Level);
            m.State = 1; m.Spawned = true; m.Summoner = boss; m.ReactTimer = 0.3f;
            pending.Add(m);
            Sfx.Zap();
            return;
        }
    }

    void BossAbilities(Enemy e, float dt, bool los, float d)
    {
        float haste = e.Enraged ? 0.7f : 1f;
        if (e.Has(BF.Blink) && (e.BlinkCd -= dt) <= 0)
        {
            e.BlinkCd = (6f + (float)rnd.NextDouble() * 3f) * haste;
            for (int i = 0; i < 16; i++)
            {
                float a = (float)(rnd.NextDouble() * Math.PI * 2), r = 3f + (float)rnd.NextDouble() * 4f;
                float x = PX + MathF.Cos(a) * r, y = PY + MathF.Sin(a) * r;
                if (!W.Walkable(x, y, e.Radius + 0.05f) || !W.HasLOS(x, y, PX, PY)) continue;
                e.X = x; e.Y = y; e.ReactTimer = 0.5f; Sfx.Zap();
                break;
            }
        }
        if (e.Has(BF.Summon) && (e.SummonCd -= dt) <= 0)
        {
            e.SummonCd = (7f + (float)rnd.NextDouble() * 3f) * haste;
            int cap = e.Def.Minion == Kind.Dog ? 4 : 3, alive = 0;
            foreach (var m in Enemies) if (m.Summoner == e && !m.Dead) alive++;
            foreach (var m in pending) if (m.Summoner == e) alive++;
            if (alive < cap) SpawnMinion(e);
        }
        if (e.ChargeT > 0) e.ChargeT -= dt;
        else if (e.Has(BF.Charge) && los && d > 3f && d < 14f && (e.ChargeCd -= dt) <= 0)
        {
            e.ChargeT = 1.2f; e.ChargeCd = 7f + (float)rnd.NextDouble() * 3f; Sfx.Bite();
        }
    }

    void UpdateEnemy(Enemy e, float dt)
    {
        e.FlashTimer -= dt; e.HurtTimer -= dt; e.ReactTimer -= dt;
        if (e.IsBoss)
        {
            if (!e.Enraged && e.Has(BF.Enrage) && e.Hp < e.MaxHp * 0.5f)
            { e.Enraged = true; Say($"{e.Def.Name} is enraged!", 3); }
            if (e.Has(BF.Regen) && e.HurtTimer < -3f && e.Hp < e.MaxHp) e.Hp = MathF.Min(e.MaxHp, e.Hp + e.Def.RegenRate * dt);
        }

        float dxp = PX - e.X, dyp = PY - e.Y;
        float d = MathF.Sqrt(dxp * dxp + dyp * dyp);
        bool los = d < 30f && W.HasLOS(e.X, e.Y, PX, PY);
        float toP = MathF.Atan2(dyp, dxp);
        bool facing = d < 3.5f || MathF.Cos(toP - e.Facing) > 0.05f;
        bool sees = los && d < e.Vision && (e.State == 1 || facing);

        if (e.State == 0)
        {
            e.TurnTimer -= dt;
            if (e.TurnTimer <= 0) { e.Facing = (float)(rnd.NextDouble() * Math.PI * 2); e.TurnTimer = 2f + (float)rnd.NextDouble() * 3f; }
            if (sees)
            {
                e.State = 1; e.ReactTimer = e.FirstReact + (float)rnd.NextDouble() * 0.3f; e.LostTimer = 0;
                if (e.IsBoss && !e.Taunted) { e.Taunted = true; Say($"{e.Def.Name}: \"{e.Def.Taunt}\"", 4); }
            }
            return;
        }

        if (e.IsBoss && !e.Taunted) { e.Taunted = true; Say($"{e.Def.Name}: \"{e.Def.Taunt}\"", 4); }
        if (sees) e.LostTimer = 0; else e.LostTimer += dt;
        if (e.LostTimer > 12f && !e.IsBoss) { e.State = 0; return; }

        if (e.IsBoss) BossAbilities(e, dt, los, d);
        float cdMul = e.Enraged ? 0.65f : 1f;

        if (los && d < e.Range)
        {
            e.Facing = toP;
            if (e.ReactTimer <= 0)
            {
                if (e.BurstLeft > 0)
                {
                    if ((e.BurstTimer -= dt) <= 0)
                    {
                        EnemyFire(e, d); e.BurstLeft--; e.BurstTimer = e.BurstN > 5 ? 0.09f : 0.12f;
                    }
                }
                else if ((e.AttackTimer -= dt) <= 0)
                {
                    e.AttackTimer = (e.Cool0 + (float)rnd.NextDouble() * (e.Cool1 - e.Cool0)) * cdMul;
                    if (e.Melee)
                    {
                        e.FlashTimer = 0.25f;
                        Sfx.Bite();
                        if (d < e.Range + 0.2f && rnd.NextDouble() < 0.9) HurtPlayer(rnd.Next(e.Dmg0, e.Dmg1 + 1));
                    }
                    else if (e.Has(BF.Burst)) { e.BurstLeft = e.BurstN; e.BurstTimer = 0; }
                    else EnemyFire(e, d);
                }
            }
            return;
        }
        e.BurstLeft = 0;

        if (e.ReactTimer > 0) return;

        // choose a movement target: straight at the player if visible, otherwise follow the flow field
        float tx, ty;
        if (los && d < 9f) { tx = PX; ty = PY; }
        else
        {
            int ex = (int)e.X, ey = (int)e.Y;
            int cur = flow[Math.Clamp(ex, 0, World.W - 1), Math.Clamp(ey, 0, World.H - 1)];
            tx = e.X; ty = e.Y;
            if (cur != int.MaxValue && cur > 0)
            {
                int best = cur, bx = ex, by = ey;
                for (int oy = -1; oy <= 1; oy++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        int nx = ex + ox, ny = ey + oy;
                        if (!W.Passable(nx, ny)) continue;
                        if (ox != 0 && oy != 0 && (!W.Passable(ex + ox, ey) || !W.Passable(ex, ey + oy))) continue;
                        int v = flow[nx, ny];
                        if (v < best) { best = v; bx = nx; by = ny; }
                    }
                tx = bx + 0.5f; ty = by + 0.5f;
            }
            else if (cur == 0) { tx = PX; ty = PY; }
        }
        float mx = tx - e.X, my = ty - e.Y;
        float ml = MathF.Sqrt(mx * mx + my * my);
        if (ml > 0.05f)
        {
            mx /= ml; my /= ml;
            e.Facing = MathF.Atan2(my, mx);
            // keep a little distance from other guards
            foreach (var o in Enemies)
            {
                if (o == e || o.Dead) continue;
                float sx = e.X - o.X, sy = e.Y - o.Y;
                float sd = sx * sx + sy * sy;
                if (sd < 0.5f && sd > 0.0001f) { float k = 0.6f / MathF.Sqrt(sd); mx += sx * k * 0.5f; my += sy * k * 0.5f; }
            }
            float sp = e.Speed * (e.ChargeT > 0 ? 2.4f : 1f) * (e.Enraged ? 1.3f : 1f) * dt;
            float x = e.X, y = e.Y;
            if (d > 0.7f) W.Move(ref x, ref y, mx * sp, my * sp, e.Radius);
            e.X = x; e.Y = y;
        }
    }

    static float Dist(float x0, float y0, float x1, float y1)
    {
        float dx = x1 - x0, dy = y1 - y0;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
}
