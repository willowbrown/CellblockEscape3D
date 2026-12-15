using UnityEngine;

namespace PrisonBreak
{

static class BF
{
    public const int Burst = 1, Charge = 2, Summon = 4, Spread = 8, Armor = 16, Regen = 32, Blink = 64, Enrage = 128, Melee = 256;
}

sealed class BossDef
{
    public string Name, Taunt;
    public float Hp, Speed, Range, Vision = 14, Cool0, Cool1, Radius, Scale, Acc0 = 0.9f, AccFall = 0.07f, FirstReact = 0.6f, RegenRate = 4f;
    public int D0, D1, Flags, BurstN = 3;
    public Kind Minion = Kind.Dog;
    // look: Head 0 cap, 1 helmet, 2 hood, 3 bald, 4 mask, 5 chef hat
    // Weapon 0 pistol, 1 shotgun, 2 melee, 3 rifle, 4 minigun, 5 electric
    // Extra 0 none, 1 red tie, 2 crown, 3 chains, 4 gold trim, 5 bloody apron
    public int Head, Weapon, Extra;
    public bool Big;
    public Color32 Uni, Pants, Cap, Aura = new Color32(0, 0, 0, 0), Eye = new Color32(20, 16, 14, 255);
}

static class Bosses
{
    static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
    static Color32 A(int r, int g, int b, int a) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    // Index == boss id.  Id 12 is the second Gemini Twin.
    public static readonly BossDef[] All =
    {
        new BossDef { Name = "WARDEN HARGROVE", Taunt = "You'll never leave my prison!", Hp = 260, Speed = 1.5f, Range = 10, Vision = 14, D0 = 10, D1 = 16, Cool0 = .5f, Cool1 = .9f, Radius = .36f, Scale = .98f,
            Flags = BF.Enrage, Uni = C(236,236,226), Pants = C(58,56,64), Cap = C(190,190,190), Head = 3, Weapon = 0, Extra = 1 },
        new BossDef { Name = "THE BUTCHER", Taunt = "Fresh meat!", Hp = 320, Speed = 2.2f, Range = 1.2f, D0 = 18, D1 = 28, Cool0 = 1.0f, Cool1 = 1.4f, Radius = .4f, Scale = 1.08f,
            Flags = BF.Melee | BF.Charge, Big = true, Uni = C(200,200,195), Pants = C(74,52,40), Cap = C(240,240,240), Head = 5, Weapon = 2, Extra = 5 },
        new BossDef { Name = "CAPTAIN MERCER", Taunt = "Halt! Drop your weapon!", Hp = 300, Speed = 1.6f, Range = 9, D0 = 4, D1 = 8, Cool0 = 1.3f, Cool1 = 1.8f, Radius = .36f, Scale = 1.0f,
            Flags = BF.Spread | BF.Armor, Uni = C(74,86,60), Pants = C(48,56,40), Cap = C(60,70,50), Head = 1, Weapon = 1, Extra = 4, Eye = C(255,60,40) },
        new BossDef { Name = "THE RAT KING", Taunt = "My subjects will feast!", Hp = 240, Speed = 2.1f, Range = 1.1f, D0 = 10, D1 = 16, Cool0 = .8f, Cool1 = 1.2f, Radius = .34f, Scale = .95f,
            Flags = BF.Melee | BF.Summon, Minion = Kind.Dog, Uni = C(96,74,52), Pants = C(62,48,34), Cap = C(200,170,50), Head = 3, Weapon = 2, Extra = 2 },
        new BossDef { Name = "DOCTOR VOSS", Taunt = "Hold still. This won't hurt a bit.", Hp = 280, Speed = 1.8f, Range = 11, D0 = 6, D1 = 10, Cool0 = 1.2f, Cool1 = 1.6f, Radius = .32f, Scale = .95f,
            Flags = BF.Burst | BF.Regen, BurstN = 3, RegenRate = 6, Uni = C(232,240,236), Pants = C(50,72,66), Cap = C(130,200,150), Head = 4, Weapon = 0, Aura = A(70,255,120,60), Eye = C(80,255,120) },
        new BossDef { Name = "THE ELECTRICIAN", Taunt = "Feel the current!", Hp = 300, Speed = 1.7f, Range = 12, D0 = 9, D1 = 14, Cool0 = .9f, Cool1 = 1.4f, Radius = .32f, Scale = .98f,
            Flags = BF.Blink, Uni = C(214,184,40), Pants = C(60,60,70), Cap = C(235,205,50), Head = 1, Weapon = 5, Aura = A(80,170,255,70), Eye = C(120,220,255) },
        new BossDef { Name = "SERGEANT KANE", Taunt = "You're not getting past me.", Hp = 340, Speed = 1.1f, Range = 12, D0 = 3, D1 = 6, Cool0 = 2.4f, Cool1 = 3.2f, Radius = .4f, Scale = 1.12f,
            Flags = BF.Burst | BF.Armor, BurstN = 6, Acc0 = .62f, AccFall = .06f, Big = true, Uni = C(82,86,92), Pants = C(44,46,50), Cap = C(62,66,72), Head = 1, Weapon = 4, Eye = C(255,50,50) },
        new BossDef { Name = "THE GHOST", Taunt = "I see you.", Hp = 220, Speed = 2.0f, Range = 20, Vision = 20, D0 = 20, D1 = 30, Cool0 = 2.0f, Cool1 = 2.8f, Acc0 = .95f, AccFall = .01f, FirstReact = 1.0f, Radius = .3f, Scale = .92f,
            Flags = BF.Blink, Uni = C(205,205,215), Pants = C(120,120,135), Cap = C(235,235,245), Head = 2, Weapon = 3, Aura = A(200,200,255,50), Eye = C(10,10,20) },
        new BossDef { Name = "MAD OX", Taunt = "RAAAAGH!", Hp = 340, Speed = 2.2f, Range = 1.2f, D0 = 12, D1 = 20, Cool0 = 1.3f, Cool1 = 1.7f, Radius = .44f, Scale = 1.18f,
            Flags = BF.Melee | BF.Charge | BF.Enrage, Big = true, Uni = C(160,108,76), Pants = C(92,62,42), Cap = C(160,108,76), Head = 3, Weapon = 2, Extra = 3, Eye = C(255,255,255) },
        new BossDef { Name = "COMMANDER ROURKE", Taunt = "Riot squad, on me!", Hp = 340, Speed = 1.6f, Range = 10, D0 = 8, D1 = 14, Cool0 = .7f, Cool1 = 1.1f, Radius = .34f, Scale = 1.0f,
            Flags = BF.Summon | BF.Enrage, Minion = Kind.Riot, Uni = C(32,32,44), Pants = C(22,22,30), Cap = C(34,34,46), Head = 0, Weapon = 0, Extra = 4 },
        new BossDef { Name = "THE GEMINI TWINS", Taunt = "Two against one. Fair.", Hp = 200, Speed = 2.0f, Range = 10, D0 = 7, D1 = 11, Cool0 = .8f, Cool1 = 1.2f, Radius = .32f, Scale = .95f,
            Flags = BF.Burst | BF.Enrage, BurstN = 3, Uni = C(190,40,40), Pants = C(80,22,22), Cap = C(120,22,22), Head = 4, Weapon = 0, Eye = C(255,230,60) },
        new BossDef { Name = "DIRECTOR BLACK", Taunt = "Nobody escapes my prison.", Hp = 700, Speed = 1.7f, Range = 14, Vision = 16, D0 = 8, D1 = 14, Cool0 = .8f, Cool1 = 1.2f, Radius = .34f, Scale = 1.05f,
            Flags = BF.Burst | BF.Blink | BF.Summon | BF.Enrage | BF.Regen, BurstN = 3, RegenRate = 2.5f, Minion = Kind.Riot, Uni = C(18,18,24), Pants = C(12,12,18), Cap = C(235,235,235), Head = 3, Weapon = 0, Extra = 1, Aura = A(255,40,40,60), Eye = C(255,50,50) },
        new BossDef { Name = "THE GEMINI TWINS", Taunt = "Two against one. Fair.", Hp = 200, Speed = 2.0f, Range = 10, D0 = 7, D1 = 11, Cool0 = .8f, Cool1 = 1.2f, Radius = .32f, Scale = .95f,
            Flags = BF.Burst | BF.Enrage, BurstN = 3, Uni = C(50,84,200), Pants = C(24,34,84), Cap = C(24,40,120), Head = 4, Weapon = 0, Eye = C(255,230,60) },
    };
}
}
