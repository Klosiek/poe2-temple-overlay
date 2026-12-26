using System;
using System.Collections.Generic;

namespace TempleOverlay
{
    /// <summary>
    /// Fewest tiles that still have to be placed between the connected temple and a goal. A path card goes only where an open arm meets it.
    /// A room joins a path on every side, but no path can start from it, so it can close a gap where a path does not fit.
    /// </summary>
    class Ways
    {
        public const int None = 99;
        // what stands on a tile: something that exists or a path with support, a path that gets its support from the far end, a room, a room between a restricted room and a path
        const int Solid = 0, Loose = 1, Filler = 2, Bridge = 3;
        readonly Board b; readonly int[] cost = new int[324], from = new int[324];
        [ThreadStatic] static int[] one, two; // reused, a plan builds many thousands of these
        int[] now, next; int top = -1, later = -1; // tiles to look at with the current cost and with one more

        public Ways(Board board, bool[] seen)
        {
            if (one == null) { one = new int[1300]; two = new int[1300]; }
            now = one; next = two; b = board; for (int s = 0; s < 324; s++) { cost[s] = None; from[s] = -1; }
            for (int i = 0; i < 81; i++) if (seen[i]) { cost[i * 4] = 0; now[++top] = i * 4; }
            for (int c = 0; top >= 0; c++)
            {
                while (top >= 0) { int s = now[top--]; if (cost[s] == c) Expand(s); }
                int[] t = now; now = next; next = t; top = later; later = -1;
            }
        }

        void Expand(int s)
        {
            int i = s / 4, kind = s % 4; Room p = b.Rooms[i]; if (p == Room.Architect) return; // the route ends at the boss
            for (int d = 0; d < 4; d++)
            {
                int j = Rules.Step(i, d); if (j < 0) continue;
                Room q = b.Rooms[j]; bool arm = q == Room.Path && (b.Arms[j] >> (d + 2) % 4 & 1) == 1;
                if (q != Room.Empty)
                {
                    bool joins = p != Room.Empty ? Rules.Joined(b, i, d) : kind == Solid ? q != Room.Path || arm : kind == Loose ? arm
                        : q == Room.Path || kind == Filler && (q == Room.Architect || Rules.IsRestricted(q));
                    if (joins) Relax(s, j * 4, 0);
                }
                else if (p == Room.Path) { if ((b.Arms[i] >> d & 1) == 1) Relax(s, j * 4 + Solid, 1); Relax(s, j * 4 + Filler, 1); }
                else if (p != Room.Empty) { Relax(s, j * 4 + Loose, 1); if (Rules.IsRestricted(p)) Relax(s, j * 4 + Bridge, 1); }
                else if (kind == Solid) { Relax(s, j * 4 + Solid, 1); Relax(s, j * 4 + Filler, 1); }
                else if (kind != Bridge) Relax(s, j * 4 + Loose, 1);
            }
        }

        void Relax(int s, int t, int step)
        {
            if (step == 0 && cost[t] == cost[s] && s % 4 == Solid && from[t] >= 0 && from[t] % 4 >= Filler && b.Rooms[s / 4] == Room.Empty) from[t] = s; // a path does as well as a room
            if (cost[s] + step >= cost[t]) return;
            cost[t] = cost[s] + step; from[t] = s; if (step == 0) now[++top] = t; else next[++later] = t;
        }

        /// <summary>Tiles to place until the goal is connected. An empty goal counts itself.</summary>
        public int To(int goal) { return b.Rooms[goal] != Room.Empty ? cost[goal * 4] : Math.Min(cost[goal * 4 + Solid], cost[goal * 4 + Filler]); }

        /// <summary>Puts the missing tiles on a copy of the board and adds them to the route.</summary>
        public Board Fill(int goal, List<int> route, ref bool room)
        {
            Board c = b.Clone(); int s = goal * 4 + (b.Rooms[goal] == Room.Empty && cost[goal * 4 + Filler] < cost[goal * 4] ? Filler : Solid);
            for (; s >= 0; s = from[s])
            {
                int i = s / 4; if (b.Rooms[i] != Room.Empty) continue;
                bool path = s % 4 <= Loose; c.Rooms[i] = path ? Room.Path : Room.Vault; c.Arms[i] = path ? 15 : 0; room |= !path; route.Add(i);
            }
            return c;
        }

        /// <summary>What is missing to connect one or two goals. Shared tiles count once.</summary>
        public class Need { public int Total; public bool Blocked, Room; public List<int> Route = new List<int>(); }

        public static Need Of(Board b, bool exact, params int[] goals)
        {
            Need best = null; Ways w = new Ways(b, Planner.Reach(b));
            List<int> open = new List<int>(); foreach (int g in goals) if (w.To(g) > 0) open.Add(g);
            if (open.Count == 0) return new Need();
            Try(b, w, open.ToArray(), ref best);
            if (open.Count < 2 || best.Total == Math.Max(w.To(open[0]), w.To(open[1]))) return best;
            Try(b, w, new int[] { open[1], open[0] }, ref best);
            if (exact && !best.Blocked) for (int v = 0; v < 81; v++) if (b.Rooms[v] == Room.Empty && w.cost[v * 4] < best.Total) Try(b, w, new int[] { v, open[0], open[1] }, ref best); // one trunk with a fork at v
            return best;
        }

        static void Try(Board b, Ways w, int[] order, ref Need best)
        {
            Need n = new Need();
            for (int k = 0; k < order.Length; k++)
            {
                if (k > 0) w = new Ways(b, Planner.Reach(b));
                if (w.To(order[k]) >= None) { n.Total += None; n.Blocked = true; continue; }
                b = w.Fill(order[k], n.Route, ref n.Room);
            }
            n.Total += n.Route.Count; if (best == null || n.Total < best.Total) best = n;
        }
    }

    /// <summary>
    /// Looks for the fewest cards that connect every goal, when the general search has not found a way. Cuts every branch that needs more
    /// tiles than there are cards left, even if each empty tile could be filled with anything.
    /// </summary>
    class Finisher
    {
        const int Limit = 5000; // boards, keeps the answer under a second
        readonly List<Card> cards; readonly int[] goals; readonly Func<Board, int, Card, bool> allowed; int looked; HashSet<string> seen;

        public Finisher(List<Card> cards, int[] goals, Func<Board, int, Card, bool> allowed) { this.cards = cards; this.goals = goals; this.allowed = allowed; }

        public List<Move> Find(Board b)
        {
            int[][] d; int most = 0; foreach (Card c in cards) if (c.Room != Room.Empty && !Rules.IsRestricted(c.Room)) most++;
            for (int k = Bound(b, out d); k <= most && looked < Limit; k++)
            {
                seen = new HashSet<string>(); List<Move> m = new List<Move>(); if (Go(b, 0, k, m)) return m;
            }
            return null;
        }

        bool Go(Board b, int used, int left, List<Move> moves)
        {
            int[][] d; int need = Bound(b, out d); if (need > left || ++looked > Limit) return false;
            if (need == 0) return true;
            List<KeyValuePair<int, Move>> next = new List<KeyValuePair<int, Move>>(); List<Board> boards = new List<Board>(); bool[] old = Planner.Reach(b);
            for (int c = 0; c < cards.Count; c++)
            {
                if ((used >> c & 1) == 1 || cards[c].Room == Room.Empty || Planner.Twin(cards, used, c)) continue;
                for (int i = 0; i < 81; i++)
                {
                    if (b.Rooms[i] != Room.Empty) continue;
                    int through = 999; for (int x = 0; x < d.Length; x++) for (int y = x + 1; y < d.Length; y++) through = Math.Min(through, d[x][i] + d[y][i] - 1);
                    if (through > left || !allowed(b, i, cards[c])) continue;
                    Board q = b.Clone(); Rules.Place(q, i, cards[c].Room, cards[c].Arms);
                    if (Planner.Cuts(old, q, i) || !seen.Add(Planner.Key(q, used | 1 << c))) continue;
                    int[][] e; int more = Bound(q, out e); if (more > left - 1) continue;
                    Move m = new Move(); m.Card = c; m.Cell = i; next.Add(new KeyValuePair<int, Move>(more * 1000 + boards.Count, m)); boards.Add(q);
                }
            }
            next.Sort(delegate(KeyValuePair<int, Move> x, KeyValuePair<int, Move> y) { return x.Key.CompareTo(y.Key); });
            foreach (KeyValuePair<int, Move> n in next)
            {
                moves.Add(n.Value); if (Go(boards[n.Key % 1000], used | 1 << n.Value.Card, left - 1, moves)) return true;
                moves.RemoveAt(moves.Count - 1); if (looked > Limit) return false;
            }
            return false;
        }

        /// <summary>Never more than the real number of missing tiles.</summary>
        int Bound(Board b, out int[][] d)
        {
            d = new int[goals.Length + 1][]; bool[] on = Planner.Reach(b); d[0] = Near(b, on, -1); int best = 999;
            for (int g = 0; g < goals.Length; g++) d[g + 1] = Near(b, null, goals[g]);
            for (int i = 0; i < 81; i++) { int w = b.Rooms[i] == Room.Empty ? 1 : 0, s = d[0][i]; for (int g = 1; g < d.Length; g++) s += d[g][i] - w; best = Math.Min(best, s); }
            return best;
        }

        int[] Near(Board b, bool[] on, int one)
        {
            int[] d = new int[81]; for (int i = 0; i < 81; i++) d[i] = 200;
            Queue<int> now = new Queue<int>(), next = new Queue<int>();
            for (int i = 0; i < 81; i++) if (on != null ? on[i] : i == one) { d[i] = b.Rooms[i] == Room.Empty ? 1 : 0; now.Enqueue(i); }
            while (now.Count > 0 || next.Count > 0)
            {
                if (now.Count == 0) { Queue<int> t = now; now = next; next = t; }
                int i = now.Dequeue(); if (b.Rooms[i] == Room.Architect && i != one) continue;
                for (int s = 0; s < 4; s++)
                {
                    int j = Rules.Step(i, s); if (j < 0) continue;
                    bool empty = b.Rooms[j] == Room.Empty; if (!empty && b.Rooms[i] != Room.Empty && !Rules.Joined(b, i, s)) continue;
                    int v = d[i] + (empty ? 1 : 0); if (v < d[j]) { d[j] = v; (empty ? next : now).Enqueue(j); }
                }
            }
            return d;
        }
    }
}
