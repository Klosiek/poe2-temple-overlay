using System;
using System.Collections.Generic;
using System.Drawing;

namespace TempleOverlay
{
    // Plans boards given as text, one per line: "mode;board;cards", for example
    //   0;4,8=Path:15 4,7=Path:5 2,3=Architect;Path:10 Garrison Vault
    // mode 0 = Atziri rush, 1 = raw currency. Arms: 1 up-right, 2 down-right, 4 down-left, 8 up-left.
    // Extra board tokens: "3,3=Green" marks a highlighted tile, "medal=Juatalotli" or "medal=Uromoti/Garrison" adds a medallion.
    static class PlanText
    {
        static void Main()
        {
            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line.Trim() == "") continue;
                string[] f = line.Split(';'); Reading r = new Reading(); r.Found = true; r.K = 1;
                foreach (string t in f[1].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] kv = t.Split('=');
                    if (kv[0] == "medal") { string[] m = kv[1].Split('/'); Medal d = new Medal(); d.Kind = (MedalKind)Enum.Parse(typeof(MedalKind), m[0]); if (m.Length > 1) d.Room = (Room)Enum.Parse(typeof(Room), m[1]); r.Medals.Add(d); continue; }
                    string[] p = kv[0].Split(','), v = kv[1].Split(':'); int i = int.Parse(p[0]) + 9 * int.Parse(p[1]);
                    if (v[0] == "Green") { r.Board.Green[i] = true; continue; }
                    r.Board.Rooms[i] = (Room)Enum.Parse(typeof(Room), v[0]); if (v.Length > 1) r.Board.Arms[i] = int.Parse(v[1]);
                }
                foreach (string t in f[2].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] v = t.Split(':'); Card c = new Card(); c.Room = (Room)Enum.Parse(typeof(Room), v[0]); if (v.Length > 1) c.Arms = int.Parse(v[1]); r.Cards.Add(c);
                }
                Plan q; DateTime t0 = DateTime.Now;
                try { q = Planner.Make(r, (Mode)int.Parse(f[0])); } catch (Exception e) { Console.WriteLine("ERROR " + e.ToString().Replace('\n', ' ')); continue; }
                List<string> o = new List<string>(); foreach (Move m in q.Moves) { Card c = q.Cards[m.Card]; o.Add(m.Card + ":" + c.Room + (c.Room == Room.Path ? ":" + c.Arms : "") + "@" + m.Cell % 9 + "," + m.Cell / 9); }
                List<string> w = new List<string>(); foreach (int i in q.Route) w.Add(i % 9 + "," + i / 9);
                List<string> md = new List<string>(); foreach (Medal m in r.Medals) md.Add(m.Kind + "=" + m.Tag + (m.Cell >= 0 ? "@" + m.Cell % 9 + "," + m.Cell / 9 : ""));
                Console.WriteLine(q.State + "|" + q.Status + "|" + q.Note + "|" + q.Goal + "|moves " + string.Join(" ", o.ToArray()) + "|route " + string.Join(" ", w.ToArray()) + "|pick " + q.Pick + "|medals " + string.Join(" ", md.ToArray()) + "|ms " + (int)(DateTime.Now - t0).TotalMilliseconds);
            }
        }
    }
}
