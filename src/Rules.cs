using System;
using System.Collections.Generic;

namespace TempleOverlay
{
    enum Room { Empty, Path, Garrison, Transcendent, Legion, Commander, Armoury, Smithy, Generator, Synthflesh, Surgeon, Spymaster, Golem, Alchemy, Thaumaturge, Corruption, Sacrificial, Vault, Architect, RoyalAccess, CurrencyVault, TabletVault, GemVault, UniqueVault, JiquaniVault, Atziri, Other, Sacrifice } // Other: a room without an icon here, such as the Extraction Chamber. Sacrifice: a card only, it destroys a room to upgrade the Sacrificial Chamber

    class Board
    {
        public Room[] Rooms = new Room[81];
        public int[] Arms = new int[81];
        public bool[] Green = new bool[81];
        public int[] Edge = new int[81 * 4]; // what the screen shows between two tiles: 1 open, -1 wall, 0 not readable
        public Board Clone()
        {
            Board b = new Board(); Rooms.CopyTo(b.Rooms, 0); Arms.CopyTo(b.Arms, 0); b.Green = Green; b.Edge = Edge; return b;
        }
        public Room At(int i) { return Rooms[i]; }
    }

    static class Rules
    {
        // directions: 0 up-right (y-1), 1 down-right (x+1), 2 down-left (y+1), 3 up-left (x-1)
        public static readonly int[] DirX = { 1, 1, -1, -1 };
        public static readonly int[] DirY = { -1, 1, 1, -1 };
        public const int Start = 76;   // tile above the entrance
        public const int Gate = 4;     // tile next to Atziri's chamber
        public static readonly Room[] Drawable;
        static readonly string[] icon = { "", "", "G", "TB", "LB", "C", "A", "S", "D", "Y", "F", "X", "W", "L", "T", "R", "Z", "V", "AR", "RA", "V1", "V2", "V3", "V4", "V5", "AT", "", "" };
        static readonly string[] name = { "?", "Path", "Garrison", "Transcendent", "Legion", "Commander", "Armoury", "Smithy", "Generator", "Synthflesh", "Flesh Surgeon", "Spymaster", "Golem Works", "Alchemy Lab", "Thaumaturge", "Corruption", "Sacrificial", "Sealed Vault", "Architect", "Royal Access", "Kishara's Vault", "Tablet Vault", "Vault of Reverence", "Ancient Reliquary Vault", "Jiquani's Vault", "Atziri", "Special room", "Sacrifice Room" };
        static readonly bool[,] pair = new bool[28, 28];

        static Rules()
        {
            List<Room> l = new List<Room>();
            for (Room r = Room.Garrison; r <= Room.JiquaniVault; r++) l.Add(r);
            Drawable = l.ToArray();
            Link(Room.Garrison, Room.Commander, Room.Armoury, Room.Spymaster, Room.Synthflesh);
            Link(Room.Legion, Room.Armoury, Room.Spymaster);
            Link(Room.Transcendent, Room.Commander, Room.Synthflesh);
            Link(Room.Armoury, Room.Smithy, Room.Alchemy);
            Link(Room.Smithy, Room.Golem);
            Link(Room.Generator, Room.Thaumaturge, Room.Sacrificial);
            Link(Room.Synthflesh, Room.Surgeon);
            Link(Room.Alchemy, Room.Thaumaturge);
            Link(Room.Thaumaturge, Room.Corruption, Room.Sacrificial);
            Link(Room.Corruption, Room.Sacrificial);
        }
        static void Link(Room a, params Room[] bs) { foreach (Room b in bs) { pair[(int)a, (int)b] = true; pair[(int)b, (int)a] = true; } }

        public static string IconName(Room r) { return icon[(int)r]; }
        public static string Name(Room r) { return name[(int)r]; }
        public static int Bits(int v) { int n = 0; while (v != 0) { n += v & 1; v >>= 1; } return n; }
        public static bool IsGarrison(Room r) { return r == Room.Garrison || r == Room.Transcendent || r == Room.Legion; }
        /// <summary>Rooms offered after the Architect; they go only on tiles picked by the game.</summary>
        public static bool IsRestricted(Room r) { return r >= Room.RoyalAccess && r <= Room.JiquaniVault; }

        public static int Step(int i, int d)
        {
            int x = i % 9, y = i / 9;
            switch (d)
            {
                case 0: return y > 0 ? i - 9 : -1;
                case 1: return x < 8 ? i + 1 : -1;
                case 2: return y < 8 ? i + 9 : -1;
                default: return x > 0 ? i - 1 : -1;
            }
        }

        /// <summary>Do the tiles at i and its neighbour in direction d join?</summary>
        public static bool Joined(Board b, int i, int d)
        {
            int j = Step(i, d); if (j < 0) return false;
            Room p = b.Rooms[i], q = b.Rooms[j];
            if (p == Room.Empty || q == Room.Empty) return false;
            if (b.Edge[i * 4 + d] != 0 && (p == Room.Path) == (q == Room.Path)) return b.Edge[i * 4 + d] > 0; // seen on the screen, stronger than any rule
            if (p == Room.Path && q == Room.Path) return (b.Arms[i] >> d & 1) == 1 && (b.Arms[j] >> ((d + 2) % 4) & 1) == 1;
            if (p == Room.Path || q == Room.Path || p == Room.Architect || q == Room.Architect) return true;
            if (IsRestricted(p) || IsRestricted(q)) return true; // seen in the game for Royal Access with four different rooms
            if (p == Room.Other && q == Room.Other) return true;
            return pair[(int)p, (int)q];
        }

        static bool Has(Board b, int i, Room r)
        {
            for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0 && (b.Rooms[j] == r || r == Room.Garrison && IsGarrison(b.Rooms[j]))) return true; }
            return false;
        }

        /// <summary>Neighbour of type a exists and does not already touch another room of type r.</summary>
        static bool Free(Board b, int i, Room a, Room r)
        {
            for (int d = 0; d < 4; d++)
            {
                int j = Step(i, d); if (j < 0) continue;
                Room n = b.Rooms[j];
                if (n != a && !(a == Room.Garrison && IsGarrison(n))) continue;
                if (r == Room.Armoury && n == Room.Transcendent || r == Room.Synthflesh && n == Room.Legion) continue; // these do not join
                if (!Has(b, j, r)) return true;
            }
            return false;
        }

        static bool CommanderBehindGarrison(Board b, int i)
        {
            for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0 && IsGarrison(b.Rooms[j]) && Has(b, j, Room.Commander)) return true; }
            return false;
        }

        public static bool CanPlace(Board b, int i, Room r, int arms)
        {
            if (b.Rooms[i] != Room.Empty || r == Room.Sacrifice) return false;
            if (IsRestricted(r)) return b.Green[i];
            if (r == Room.Path)
            {
                for (int d = 0; d < 4; d++)
                {
                    int j = Step(i, d); if (j < 0 || (arms >> d & 1) == 0) continue;
                    if (b.Rooms[j] == Room.Path && (b.Arms[j] >> ((d + 2) % 4) & 1) == 1) return true;
                }
                return false;
            }
            if (r == Room.Sacrificial) foreach (Room q in b.Rooms) if (q == Room.Sacrificial) return false;
            if (r == Room.Generator || r == Room.Vault)
            {
                // the game allowed the Dynamo only at open sides of paths; the Sealed Vault is treated the same way to be safe
                for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0 && b.Rooms[j] == Room.Path && (b.Arms[j] >> (d + 2) % 4 & 1) == 1) return true; }
                return false;
            }
            if (Has(b, i, Room.Path)) return true;
            switch (r)
            {
                case Room.Garrison: return Has(b, i, Room.Commander) || Has(b, i, Room.Armoury) || Has(b, i, Room.Spymaster) || Free(b, i, Room.Synthflesh, Room.Garrison);
                case Room.Commander:
                    for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0 && (b.Rooms[j] == Room.Garrison || b.Rooms[j] == Room.Transcendent) && !Has(b, j, Room.Spymaster)) return true; }
                    return false;
                case Room.Armoury: return Has(b, i, Room.Smithy) || Has(b, i, Room.Alchemy) || Free(b, i, Room.Garrison, Room.Armoury);
                case Room.Smithy: return Has(b, i, Room.Golem) || Free(b, i, Room.Armoury, Room.Smithy);
                case Room.Golem: return Free(b, i, Room.Smithy, Room.Golem);
                case Room.Spymaster: return Has(b, i, Room.Garrison) && !CommanderBehindGarrison(b, i);
                case Room.Synthflesh: return Has(b, i, Room.Surgeon) || Free(b, i, Room.Garrison, Room.Synthflesh) && !CommanderBehindGarrison(b, i);
                case Room.Surgeon: return Has(b, i, Room.Synthflesh);
                case Room.Alchemy: return Has(b, i, Room.Thaumaturge) || Free(b, i, Room.Armoury, Room.Alchemy);
                case Room.Thaumaturge: return Has(b, i, Room.Sacrificial) || Has(b, i, Room.Generator) || Has(b, i, Room.Alchemy) || Free(b, i, Room.Corruption, Room.Thaumaturge);
                case Room.Corruption: return Has(b, i, Room.Sacrificial) || Has(b, i, Room.Thaumaturge);
                case Room.Sacrificial: return Has(b, i, Room.Generator) || Has(b, i, Room.Corruption) || Has(b, i, Room.Thaumaturge);
            }
            return false;
        }

        /// <summary>Garrison changes type next to a Spymaster or a Synthflesh Lab.</summary>
        public static void Transform(Board b)
        {
            for (int i = 0; i < 81; i++)
            {
                if (!IsGarrison(b.Rooms[i])) continue;
                Room now = Has(b, i, Room.Spymaster) ? Room.Legion : Has(b, i, Room.Synthflesh) ? Room.Transcendent : Room.Garrison;
                if (now == b.Rooms[i]) continue;
                b.Rooms[i] = now; b.Edge = (int[])b.Edge.Clone(); // the screen showed the walls of the old type
                for (int d = 0; d < 4; d++) { int j = Step(i, d); if (j >= 0) { b.Edge[i * 4 + d] = 0; b.Edge[j * 4 + (d + 2) % 4] = 0; } }
            }
        }

        public static int Place(Board b, int i, Room r, int arms)
        {
            b.Rooms[i] = r; b.Arms[i] = r == Room.Path ? arms : 0; Transform(b); return i;
        }
    }
}
