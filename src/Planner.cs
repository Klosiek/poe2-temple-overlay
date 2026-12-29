using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TempleOverlay
{
    enum Mode { AtziriRush, RawCurrency }

    class Move { public int Card; public int Cell; } // cards after the last one on the table come from Uromoti's Medallions

    enum State { Unknown, Build, Ready }

    class Plan
    {
        public List<Move> Moves = new List<Move>();
        public List<Card> Cards;
        public string Status = "";      // the answer to "keep building or run the temple?"
        public State State;
        public string Goal = "";
        public string Note = "";
        public string Level = "";       // reminder for temple level 81, the console does not show the level
        public bool Forced; // nothing helps, but one card must be placed
        public bool Weak;   // nothing helps
        public int Pick = -1; // restricted card to click first: the game shows its tiles only after the click
        public bool Restricted;
        public List<int> Route = new List<int>(); // empty tiles that still need a path
        public int Target = -1;                   // the boss or Royal Access that the route leads to
        public double Before, After;
        public int Sacrifice = -1, Victim = -1;   // Sacrifice Room card and the room to destroy with it
    }

    class Planner
    {
        const int Beam = 200;
        // Destabilisation, share of the connected tiles that disappears. Estimates from players and planners, GGG gives no numbers.
        const double CloseLoss = 0.10, BossLoss = 0.30;

        class Node { public Board B; public int Used, Order; public double S; public List<Move> M = new List<Move>(); }

        readonly Mode mode; bool wantAtziri, forced; int onTable; Card chosen; Board start;

        Planner(Mode m) { mode = m; }

        public static Plan Make(Reading r, Mode m)
        {
            Planner p = new Planner(m);
            foreach (Room q in r.Board.Rooms) if (q == Room.RoyalAccess) p.wantAtziri = true;
            return p.Search(r);
        }

        Plan Search(Reading r)
        {
            Plan plan = new Plan(); plan.Cards = new List<Card>(r.Cards); onTable = r.Cards.Count;
            foreach (Medal m in r.Medals) if (m.Kind == MedalKind.Uromoti && m.Room != Room.Empty) { Card c = new Card(); c.Room = m.Room; c.Pos = m.Pos; plan.Cards.Add(c); }
            List<Card> cards = plan.Cards;
            bool hidden = r.Board.Rooms[Rules.Start] == Room.Empty;
            if (hidden) { r.Board.Rooms[Rules.Start] = Room.Path; r.Board.Arms[Rules.Start] = 15; } // the entrance tile is always there, a tooltip may hide it
            bool restricted = false, access = false;
            foreach (Card c in r.Cards) { restricted |= Rules.IsRestricted(c.Room); access |= c.Room == Room.RoyalAccess; }
            if (restricted) { PlanRestricted(r, plan, access); TagMedals(r, plan, true); return plan; }
            if (mode == Mode.AtziriRush) plan.Goal = wantAtziri ? "Goal: Royal Access, then Atziri" : "Goal: Architect";
            else plan.Goal = "Goal: loot bonuses, max 3 rooms of a kind";

            Node root = new Node(); root.B = r.Board.Clone(); root.S = Score(root.B); plan.Before = root.S;
            // with all six cards on the table the game shows "Place a Room" and does not start: one card has to go down
            chosen = Selected(root.B, cards); start = root.B; forced = onTable == 6;
            Node best = Climb(root, cards);
            bool[] linked = Reach(r.Board); bool cut = hidden;
            for (int i = 0; i < 81; i++) cut |= r.Board.Rooms[i] == Room.Path && !linked[i];
            if (!cut && mode == Mode.AtziriRush && Target(root.B) >= 0 && !Finished(Result(root.B, best.M, cards)))
            {
                List<Move> end = new Finisher(cards, Goals(root.B), delegate(Board b, int i, Card c) { return Allowed(b, i, c); }).Find(root.B);
                if (end != null)
                {
                    Node n = new Node(); n.B = Result(root.B, end, cards); n.M = end; foreach (Move m in end) n.Used |= 1 << m.Card;
                    n.S = Score(n.B) - MedalCost(n.Used); best = Climb(n, cards);
                }
            }
            plan.Forced = best.M.Count > 0 && best.S <= root.S + 1e-6;
            plan.Moves = best.M; plan.After = best.S; if (!plan.Forced) Prune(plan, r.Board, cards);
            plan.Weak = plan.Forced || best.M.Count == 0;
            if (onTable == 0 && best.M.Count == 0) plan.Note = "No cards to place";
            else if (best.M.Count == 0 && forced) plan.Note = "No card fits anywhere on the board";
            else if (best.M.Count == 0) plan.Note = "No card helps, click Run Temple without placing any";
            else if (plan.Forced) plan.Note = best.M.Count == 1 ? "No card helps, but one must be placed: this one hurts least" : "One card must be placed and none helps: these together hurt least";
            else if (plan.Moves.Count < cards.Count) plan.Note = "Do not place cards without a number";
            if (r.Has(MedalKind.Puhuarte) != null && onTable > 0 && plan.Weak) plan.Note = "Weak cards. Use Puhuarte's Medallion to reroll them";
            Buffer f = Spares(Result(r.Board, plan.Moves, cards));
            plan.Goal = (mode == Mode.AtziriRush ? "Buffer: " + f.Spare + " of " + f.Need + " tiles" : plan.Goal) + "   Destabilisation: about " + f.Close + " on closing, " + f.Boss + " after a boss";
            SetStatus(plan, r, cards); if (mode == Mode.RawCurrency) PickVictim(plan, Result(r.Board, plan.Moves, cards));
            if (cut) { plan.Status = "BOARD PARTLY HIDDEN"; plan.State = State.Unknown; }
            if (cut) plan.Note = "Some paths do not reach the entrance. If a tooltip covers them, move the mouse away";
            TagMedals(r, plan, false);
            return plan;
        }

        // half of the processor stays free for the game
        static readonly ParallelOptions half = new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 2)) };

        /// <summary>Adds cards step by step and keeps the best boards of each step.</summary>
        Node Climb(Node root, List<Card> cards)
        {
            int keep = cards.Count > 6 ? Beam / 2 : Beam, table = (1 << onTable) - 1; bool must = forced && (root.Used & table) == 0; // a medallion room does not take a card off the table
            Node best = root; List<Node> level = new List<Node>(); level.Add(root);
            for (int step = 0; step < cards.Count; step++)
            {
                List<Node> next = new List<Node>(); HashSet<string> seen = new HashSet<string>();
                foreach (Node n in level)
                {
                    bool[] old = Reach(n.B);
                    for (int c = 0; c < cards.Count; c++)
                    {
                        if ((n.Used >> c & 1) == 1 || cards[c].Room == Room.Empty || Twin(cards, n.Used, c)) continue;
                        for (int i = 0; i < 81; i++)
                        {
                            if (!Allowed(n.B, i, cards[c])) continue;
                            Board b = n.B.Clone(); Rules.Place(b, i, cards[c].Room, cards[c].Arms);
                            if (!seen.Add(Key(b, n.Used | 1 << c))) continue;
                            if (Cuts(old, b, i) && !(must && best == root && step == 0)) continue;
                            Node k = new Node(); k.B = b; k.Used = n.Used | 1 << c; k.M.AddRange(n.M);
                            Move mv = new Move(); mv.Card = c; mv.Cell = i; k.M.Add(mv); k.Order = next.Count; next.Add(k);
                        }
                    }
                }
                if (next.Count == 0) break;
                Parallel.For(0, next.Count, half, delegate(int x) { next[x].S = Score(next[x].B) - MedalCost(next[x].Used); });
                next.Sort(delegate(Node a, Node b) { int c = b.S.CompareTo(a.S); return c != 0 ? c : a.Order.CompareTo(b.Order); });
                Node top = must ? next.Find(delegate(Node n) { return (n.Used & table) != 0; }) : next[0];
                if (top != null && (top.S > best.S + 1e-6 || must && best == root)) best = top;
                if (next.Count > keep) next.RemoveRange(keep, next.Count - keep);
                level = next;
            }
            return best;
        }

        /// <summary>An identical earlier card is not used yet, so this one gives the same result.</summary>
        public static bool Twin(List<Card> cards, int used, int c)
        {
            for (int e = 0; e < c; e++) if ((used >> e & 1) == 0 && cards[e].Room == cards[c].Room && cards[e].Arms == cards[c].Arms) return true;
            return false;
        }

        /// <summary>The rules, and for the card selected in the game also the tiles that it paints green.</summary>
        bool Allowed(Board b, int i, Card c)
        {
            if (Rules.IsRestricted(c.Room) || !Rules.CanPlace(b, i, c.Room, c.Arms)) return false;
            return chosen == null || c.Room != chosen.Room || c.Arms != chosen.Arms || start.Green[i] || !Rules.CanPlace(start, i, c.Room, c.Arms);
        }

        /// <summary>A garrison that changes its type can lose its neighbours. True when the new room or an old one would end up cut off.</summary>
        public static bool Cuts(bool[] old, Board b, int placed)
        {
            Room r = b.Rooms[placed]; if (r != Room.Spymaster && r != Room.Synthflesh && !Rules.IsGarrison(r)) return false;
            bool[] now = Reach(b); bool touches = false;
            for (int i = 0; i < 81; i++) if (old[i] && !now[i]) return true;
            for (int d = 0; d < 4; d++) { int j = Rules.Step(placed, d); touches |= j >= 0 && old[j]; }
            return touches && !now[placed];
        }

        static Board Result(Board b, List<Move> moves, List<Card> cards)
        {
            b = b.Clone(); foreach (Move m in moves) Rules.Place(b, m.Cell, cards[m.Card].Room, cards[m.Card].Arms); return b;
        }

        /// <summary>Tiles that must be connected before the run.</summary>
        int[] Goals(Board b) { return wantAtziri ? new int[] { Target(b), Rules.Gate } : new int[] { Target(b) }; }
        bool Finished(Board b) { bool[] seen = Reach(b); foreach (int g in Goals(b)) if (!seen[g]) return false; return true; }

        /// <summary>First the Architect. Then Royal Access, because completing it unlocks Atziri's chamber.</summary>
        int Target(Board b) { return Array.IndexOf(b.Rooms, wantAtziri ? Room.RoyalAccess : Room.Architect); }

        /// <summary>
        /// The game paints green the tiles allowed for the selected card or medallion. Finds that card by its tiles, so the plan
        /// never uses a tile that the game refuses. Returns null when no card fits.
        /// </summary>
        static Card Selected(Board b, List<Card> cards)
        {
            Card best = null; double top = 0.6;
            foreach (Card c in cards)
            {
                if (c.Room == Room.Empty) continue;
                int both = 0, any = 0;
                for (int i = 0; i < 81; i++) { bool can = Rules.CanPlace(b, i, c.Room, c.Arms); if (can && b.Green[i]) both++; if (can || b.Green[i]) any++; }
                if (any > 0 && (double)both / any > top) { top = (double)both / any; best = c; }
            }
            return best;
        }

        /// <summary>How many tiles a closing takes, and how many spare tiles can go before the route is hit.</summary>
        class Buffer { public int Tiles, Spare, Need, Close, Boss; }

        /// <summary>
        /// Destabilisation removes the ends of branches. Tiles that are not needed for the route shield it, so the best number of
        /// spare tiles equals the loss after a boss: fewer and the route shrinks, more only adds rooms to clear and to lose.
        /// </summary>
        Buffer Spares(Board b)
        {
            int loops; bool[] seen = Reach(b, out loops), keep = new bool[81]; Buffer f = new Buffer(); int[] degree = new int[81]; bool[] on = new bool[81];
            for (int i = 0; i < 81; i++) { on[i] = seen[i]; if (seen[i] && i != Rules.Start && b.Rooms[i] != Room.Architect && b.Rooms[i] != Room.Atziri) f.Tiles++; }
            keep[Rules.Start] = true; Hold(b, seen, keep, Rules.Gate);
            int goal = Target(b); if (goal >= 0) Hold(b, seen, keep, goal);
            for (int i = 0; i < 81; i++) for (int d = 0; d < 4; d++) if (on[i] && Rules.Joined(b, i, d)) degree[i]++;
            bool again = true;
            while (again) // peel off every branch that does not lead to a goal
            {
                again = false;
                for (int i = 0; i < 81; i++)
                {
                    if (!on[i] || keep[i] || degree[i] > 1) continue;
                    on[i] = false; again = true; f.Spare++;
                    for (int d = 0; d < 4; d++) if (Rules.Joined(b, i, d)) degree[Rules.Step(i, d)]--;
                }
            }
            f.Close = (int)Math.Ceiling(f.Tiles * CloseLoss); f.Boss = (int)Math.Ceiling(f.Tiles * BossLoss); f.Need = f.Boss; return f;
        }

        /// <summary>Marks the goal, or the path tile nearest to it while the route is not finished.</summary>
        static void Hold(Board b, bool[] seen, bool[] keep, int goal)
        {
            if (seen[goal]) { keep[goal] = true; return; }
            int best = -1, near = 99;
            for (int i = 0; i < 81; i++)
            {
                if (!seen[i] || b.Rooms[i] != Room.Path) continue;
                int d = Math.Abs(i % 9 - goal % 9) + Math.Abs(i / 9 - goal / 9); if (d < near) { near = d; best = i; }
            }
            if (best >= 0) keep[best] = true;
        }

        public const int RawRooms = 25;

        /// <summary>Tells whether to keep building or to run the temple now. The Architect comes first: his death gives the Royal Access Chamber that opens the way to Atziri.</summary>
        void SetStatus(Plan plan, Reading r, List<Card> cards)
        {
            Board b = Result(r.Board, plan.Moves, cards);
            int n = plan.Moves.Count; string first = n == 0 ? "" : n == 1 ? "PLACE 1 CARD, THEN " : "PLACE " + n + " CARDS, THEN ";
            if (mode == Mode.RawCurrency)
            {
                int rooms = RoomCount(b); bool full = rooms >= RawRooms; plan.State = n > 0 || !full ? State.Build : State.Ready;
                plan.Status = first + (full ? "RUN: temple is ready" : "RUN and keep building") + " (" + rooms + " of about " + RawRooms + " rooms)"; return;
            }
            int target = Target(b);
            if (target < 0) { plan.Status = "ARCHITECT NOT FOUND ON THE BOARD"; return; }
            Ways w = new Ways(b, Reach(b)); int left = w.To(target), door = wantAtziri ? w.To(Rules.Gate) : 0; Ways.Need need = Ways.Of(b, true, Goals(b)); plan.Route = need.Route;
            string step = wantAtziri ? "STEP 2 OF 2: " : "STEP 1 OF 2: "; plan.Target = target;
            if (wantAtziri) plan.Level = TreePlan.LevelLine;
            plan.State = left + door == 0 && n == 0 ? State.Ready : State.Build;
            if (left + door == 0)
            {
                plan.Status = step + first + (wantAtziri ? "RUN: ROYAL ACCESS, THEN ATZIRI" : "RUN AND KILL THE ARCHITECT");
                if (n > 0) return;
                if (!wantAtziri) plan.Note = "The Architect gives Royal Access. Place it before you leave the temple console";
                else plan.Note = "Complete Royal Access first, it unlocks Atziri";
                return;
            }
            string key = wantAtziri ? "Royal Access" : "the Architect", gate = "Atziri's door", text;
            if (need.Blocked) text = left >= Ways.None && door >= Ways.None ? "no way left for a path to " + key + " or " + gate : left >= Ways.None ? "no way left for a path to " + key : door >= Ways.None ? "no way left for a path to " + gate : "the ways to " + key + " and " + gate + " block each other";
            else text = need.Total + (need.Total == 1 ? " tile to " : " tiles to ") + (left == 0 ? gate : door == 0 ? key : key + " and " + gate);
            plan.Status = step + first + "KEEP BUILDING: " + text;
            if (plan.Weak && onTable > 0 && (forced || r.Has(MedalKind.Puhuarte) != null)) return; // the note already says what to do with weak cards
            if (need.Route.Count == 0) plan.Note = "Destabilisation removes rooms and can open the way. Run the temple and come back for new cards";
            else plan.Note = (need.Total == 1 ? "The dashed tile is still missing" + (need.Room ? ", it needs a room (not a Dynamo or Sealed Vault)" : "") : "Dashed tiles are still missing" + (need.Room ? ", one of them needs a room (not a Dynamo or Sealed Vault)" : "")) + ". Run the temple, leave without clearing, and come back for new cards";
        }

        /// <summary>Connected rooms, without paths and boss rooms.</summary>
        static int RoomCount(Board b)
        {
            int n = 0; bool[] seen = Reach(b);
            for (int i = 0; i < 81; i++) if (seen[i] && b.Rooms[i] > Room.Path && b.Rooms[i] != Room.Architect && b.Rooms[i] != Room.Atziri) n++;
            return n;
        }

        /// <summary>Drops moves that the result does not need.</summary>
        void Prune(Plan plan, Board start, List<Card> cards)
        {
            for (int skip = plan.Moves.Count - 1; skip >= 0; skip--)
            {
                List<Move> rest = new List<Move>(plan.Moves); rest.RemoveAt(skip);
                if (forced && !rest.Exists(delegate(Move m) { return m.Card < onTable; })) continue;
                Board b = start.Clone(); bool ok = true;
                foreach (Move m in rest)
                {
                    Card c = cards[m.Card];
                    bool[] old = Reach(b); if (!Allowed(b, m.Cell, c)) { ok = false; break; }
                    Rules.Place(b, m.Cell, c.Room, c.Arms); if (Cuts(old, b, m.Cell)) { ok = false; break; }
                }
                if (!ok) continue;
                int used = 0; foreach (Move m in rest) used |= 1 << m.Card;
                double s = Score(b) - MedalCost(used); if (s >= plan.After - 1e-6) { plan.Moves = rest; plan.After = s; }
            }
        }

        /// <summary>The Sacrifice Room card isn't placed: it destroys a room and upgrades the Sacrificial Chamber. Finds a room that is worth less than the upgrade.</summary>
        void PickVictim(Plan plan, Board b)
        {
            int card = plan.Cards.FindIndex(delegate(Card c) { return c.Room == Room.Sacrifice; }), altar = Array.IndexOf(b.Rooms, Room.Sacrificial); bool[] seen = Reach(b);
            if (card < 0 || altar < 0 || !seen[altar]) return;
            double best = Raw(b, -1) + 0.5; int rooms = RoomCount(b);
            for (int i = 0; i < 81; i++)
            {
                if (i == altar || !seen[i] || b.Rooms[i] < Room.Garrison || b.Rooms[i] > Room.Vault) continue;
                Board c = b.Clone(); c.Rooms[i] = Room.Empty; Rules.Transform(c); if (!Reach(c)[altar] || RoomCount(c) < rooms - 1) continue; // nothing else may be cut off
                double v = Raw(c, altar); if (v > best) { best = v; plan.Victim = i; plan.Sacrifice = card; }
            }
            if (plan.Victim >= 0 && plan.State != State.Unknown) plan.Note = (plan.Moves.Count > 0 ? "Place the numbered cards, then use" : "Use") + " Sacrifice Room on the room marked S";
        }

        /// <summary>A medallion room is kept for later unless it clearly pays.</summary>
        double MedalCost(int used) { double c = 0; for (int i = onTable; used >> i != 0; i++) if ((used >> i & 1) == 1) c += 3; return c; }

        static int First(Board b, params Room[] wanted)
        {
            foreach (Room w in wanted) { int i = Array.IndexOf(b.Rooms, w); if (i >= 0) return i; }
            return -1;
        }

        /// <summary>What to do with each medallion in the panel on the right.</summary>
        void TagMedals(Reading r, Plan plan, bool restricted)
        {
            Board b = r.Board.Clone(); bool raw = mode == Mode.RawCurrency, weak = plan.Weak && !plan.Status.Contains("THEN RUN AND KILL") && !plan.Status.Contains("RUN: ") && plan.State != State.Ready; int card = r.Cards.Count;
            foreach (Move m in plan.Moves) Rules.Place(b, m.Cell, plan.Cards[m.Card].Room, plan.Cards[m.Card].Arms);
            bool locked = false, raised = false, swapped = false;
            foreach (Medal m in r.Medals)
            {
                m.Tag = "keep"; m.Cell = -1;
                switch (m.Kind)
                {
                    case MedalKind.Uromoti:
                        if (m.Room == Room.Empty) break;
                        int mine = card++; if (plan.Moves.Exists(delegate(Move q) { return q.Card == mine; })) m.Tag = "";
                        break;
                    case MedalKind.Juatalotli:
                        if (locked) break;
                        if (!raw && plan.State != State.Ready) { if (plan.Status.Contains("RUN")) m.Tag = "after cards"; break; } // worth it only right before a boss
                        m.Cell = raw ? First(b, Room.Spymaster, Room.Commander, Room.Legion) : DoorEnd(b);
                        if (m.Cell >= 0) { m.Tag = "lock"; locked = true; }
                        break;
                    case MedalKind.Quipolatl:
                        if (!raw || raised) break;
                        double now = Raw(b, -1), best = now + 1;
                        for (int i = 0; i < 81; i++) { if (b.Rooms[i] < Room.Garrison || b.Rooms[i] >= Room.Vault) continue; double v = Raw(b, i); if (v > best) { best = v; m.Cell = i; } }
                        if (m.Cell >= 0) { m.Tag = "+1 tier"; raised = true; }
                        break;
                    case MedalKind.Hayoxi:
                        if (!raw || swapped) break;
                        m.Cell = First(b, Room.TabletVault, Room.JiquaniVault);
                        if (m.Cell >= 0) { m.Tag = "reroll"; swapped = true; }
                        break;
                    case MedalKind.Xopec: m.Tag = "if cap < 60"; break;
                    case MedalKind.Azcapa: m.Tag = "if cap < 6"; break;
                    case MedalKind.Estazunti: m.Tag = restricted ? "use now" : "after Architect"; break;
                    case MedalKind.Puhuarte: if (!restricted && weak && r.Cards.Count > 0) m.Tag = "use now"; break;
                    case MedalKind.Zantipi: if (raw) m.Tag = "use"; break;
                }
            }
        }

        /// <summary>The connected tile nearest to Atziri's door. The game doesn't let you lock Royal Access, and the door never moves, so this tile is worth keeping.</summary>
        static int DoorEnd(Board b)
        {
            int loops, best = -1, near = 99; bool[] seen = Reach(b, out loops);
            for (int i = 0; i < 81; i++)
            {
                if (!seen[i] || i == Rules.Start || b.Rooms[i] >= Room.Architect) continue;
                int d = 2 * (Math.Abs(i % 9 - Rules.Gate % 9) + i / 9) + (b.Rooms[i] == Room.Path ? 0 : 1); if (d < near) // no path can start from a room
                    { near = d; best = i; }
            }
            return best;
        }

        public static string Key(Board b, int used)
        {
            char[] k = new char[82]; k[81] = (char)used;
            for (int i = 0; i < 81; i++) k[i] = (char)((int)b.Rooms[i] * 16 + b.Arms[i] + 1);
            return new string(k);
        }

        // ---- rooms offered after killing the Architect ----
        void PlanRestricted(Reading r, Plan plan, bool access)
        {
            plan.Goal = "Restricted rooms after the Architect"; plan.State = State.Build; plan.Status = access && mode == Mode.AtziriRush ? "PLACE ROYAL ACCESS: it opens the way to Atziri" : "PLACE A RESTRICTED ROOM";
            int card = -1;
            Room[] order = { Room.RoyalAccess, Room.CurrencyVault, Room.GemVault, Room.UniqueVault, Room.JiquaniVault, Room.TabletVault };
            foreach (Room want in order) if (card < 0) for (int c = 0; c < r.Cards.Count; c++) if (r.Cards[c].Room == want && card < 0) card = c;
            // in raw mode Atziri is not the target, so the currency vault goes first
            if (mode == Mode.RawCurrency) for (int c = 0; c < r.Cards.Count; c++) if (r.Cards[c].Room == Room.CurrencyVault) { card = c; break; }
            int cell = -1; double best = 1e9; Room room = r.Cards[card].Room; int near = new Ways(r.Board, Reach(r.Board)).To(Rules.Gate);
            for (int i = 0; i < 81; i++) if (r.Board.Green[i])
                {
                    // the room blocks its tile, so count again with the room on it
                    Board b = r.Board.Clone(); Rules.Place(b, i, room, 0); Ways w = new Ways(b, Reach(b)); double v;
                    if (room == Room.RoyalAccess) v = Ways.Of(b, true, i, Rules.Gate).Total + 0.01 * w.To(i);
                    else v = w.To(i) + 2 * (w.To(Rules.Gate) - near);
                    if (v < best - 1e-9) { best = v; cell = i; }
                }
            string name = Rules.Name(room); plan.Restricted = true;
            if (cell < 0) plan.Pick = card;
            if (cell < 0) plan.Note = "Click the " + name + " card, then press F to see the best green tile";
            else { Move m = new Move(); m.Card = card; m.Cell = cell; plan.Moves.Add(m); plan.Note = "The marked tile is for " + name; }
        }

        // ---- shared graph helpers ----
        public static bool[] Reach(Board b) { int loops; return Reach(b, out loops); }
        static bool[] Reach(Board b, out int loops)
        {
            bool[] seen = new bool[81]; loops = 0;
            if (b.Rooms[Rules.Start] == Room.Empty) return seen;
            int[] q = new int[81]; int top = 0; q[0] = Rules.Start; seen[Rules.Start] = true; int n = 0, e = 0;
            while (top >= 0)
            {
                int i = q[top--]; n++;
                for (int d = 0; d < 4; d++) if (Rules.Joined(b, i, d))
                    {
                        int j = Rules.Step(i, d);
                        if (b.Rooms[i] == Room.Architect || b.Rooms[j] == Room.Architect) { seen[j] = true; continue; } // the boss room closes no loop
                        e++; if (!seen[j]) { seen[j] = true; q[++top] = j; }
                    }
            }
            loops = e / 2 - n + 1; return seen;
        }

        const int Blocked = 25; // counts for the score as many missing tiles, but not so many that nothing else matters
        double Score(Board b) { return mode == Mode.AtziriRush ? Rush(b) : Raw(b, -1); }

        const double Done = 400; // a finished route beats everything else

        // ---- mode 1: shortest way to the bosses, with just enough spare tiles to survive destabilisation ----
        double Rush(Board b)
        {
            int loops, boss = Array.IndexOf(b.Rooms, Room.Architect); bool[] seen = Reach(b, out loops); double s = 0;
            if (wantAtziri)
            {
                int key = Target(b); Ways.Need n = Ways.Of(b, false, key, Rules.Gate);
                if (n.Total == 0) s += Done;
                s -= 10 * Math.Min(n.Total, 2 * Blocked);
                if (seen[key] && n.Total > 0) s -= 15; // Royal Access destabilises once accessible, so it must not be opened before the door is reached
                if (boss >= 0 && seen[boss]) s -= 6;   // no need to open the second boss
            }
            else
            {
                Ways w = new Ways(b, seen); int left = boss >= 0 ? w.To(boss) : 0;
                if (boss >= 0) s += left == 0 ? Done : -10 * Math.Min(left, Blocked);
                s -= 3 * Math.Min(w.To(Rules.Gate), 12); // grow towards Atziri at the same time
            }
            s -= 2 * loops;
            Buffer f = Spares(b); s -= 2.5 * Math.Max(0, f.Need - f.Spare) + 2 * Math.Max(0, f.Spare - f.Need);
            // half of the rooms must be cleared to open a boss door, so rooms cost time and paths do not
            for (int i = 0; i < 81; i++) if (seen[i]) s -= b.Rooms[i] == Room.Path ? 0.1 : b.Rooms[i] < Room.Vault ? 0.4 : b.Rooms[i] == Room.Vault ? 0.2 : 0;
            return s;
        }

        // ---- mode 2: loot bonuses under the halved diminishing returns ----
        static readonly double[] Pack = { 8, 12, 16 }, Normal = { 0, 10, 15 }, Barracks = { 0, 25, 35 }, Std = { 10, 25, 35 }, Chest = { 15, 30, 45 }, Boost = { 8, 15, 22 };

        static double Sum(List<int>[] tiers, Room r, double[] table)
        {
            List<int> t = tiers[(int)r]; if (t == null) return 0;
            t.Sort(); t.Reverse(); double s = 0;
            for (int i = 0; i < t.Count; i++) s += table[t[i] - 1] * Math.Pow(0.5, Math.Max(0, i - 2)); // 4th copy counts half, 5th a quarter
            return s;
        }

        static int Count(Board b, int i, Predicate<Room> f)
        {
            int n = 0; for (int d = 0; d < 4; d++) { int j = Rules.Step(i, d); if (j >= 0 && f(b.Rooms[j])) n++; } return n;
        }
        static int Any(Board b, int i, Room r) { return Count(b, i, delegate(Room q) { return q == r; }) > 0 ? 1 : 0; }

        public static int[] Tiers(Board b, bool[] seen)
        {
            int[] t = new int[81], power = new int[81];
            for (int i = 0; i < 81; i++) if (seen[i] && b.Rooms[i] == Room.Generator)
                {
                    t[i] = 1 + Any(b, i, Room.Thaumaturge) + Any(b, i, Room.Sacrificial);
                    int range = 2 + t[i]; int[] ds = new int[81]; for (int k = 0; k < 81; k++) ds[k] = -1;
                    Queue<int> q = new Queue<int>(); q.Enqueue(i); ds[i] = 0;
                    while (q.Count > 0)
                    {
                        int c = q.Dequeue(); power[c]++; Room r = b.Rooms[c];
                        if (ds[c] >= range || r == Room.Smithy || r == Room.Golem || r == Room.Synthflesh || r == Room.Transcendent) continue;
                        for (int d = 0; d < 4; d++) if (Rules.Joined(b, c, d)) { int j = Rules.Step(c, d); if (ds[j] < 0) { ds[j] = ds[c] + 1; q.Enqueue(j); } }
                    }
                }
            for (int i = 0; i < 81; i++)
            {
                int p = Math.Min(1, power[i]);
                switch (b.Rooms[i])
                {
                    case Room.Garrison: t[i] = 1 + Any(b, i, Room.Commander) + Any(b, i, Room.Armoury); break;
                    case Room.Legion: t[i] = 1 + Any(b, i, Room.Spymaster) + Any(b, i, Room.Armoury); break;
                    case Room.Transcendent: t[i] = 1 + Any(b, i, Room.Synthflesh) + p; break;
                    case Room.Commander: t[i] = Math.Max(1, Math.Min(3, Count(b, i, delegate(Room q) { return q == Room.Garrison || q == Room.Transcendent; }))); break;
                    case Room.Armoury: t[i] = 1 + Any(b, i, Room.Smithy) + Any(b, i, Room.Alchemy); break;
                    case Room.Smithy: t[i] = 1 + Any(b, i, Room.Golem) + p; break;
                    case Room.Golem: t[i] = 1 + Math.Min(2, power[i]); break;
                    case Room.Synthflesh: t[i] = 1 + Any(b, i, Room.Surgeon) + p; break;
                    case Room.Alchemy: t[i] = 1 + Math.Min(2, Count(b, i, delegate(Room q) { return q == Room.Thaumaturge; })); break;
                    case Room.Thaumaturge: t[i] = 1 + Any(b, i, Room.Sacrificial); break;
                    case Room.Corruption: t[i] = 1 + Math.Min(2, Count(b, i, delegate(Room q) { return q == Room.Thaumaturge || q == Room.Sacrificial; })); break;
                    case Room.Generator: if (t[i] == 0) t[i] = 1; break;
                    default: t[i] = 1; break;
                }
            }
            return t;
        }

        double Raw(Board b, int raised)
        {
            int loops; bool[] seen = Reach(b, out loops); int[] tier = Tiers(b, seen);
            if (raised >= 0) tier[raised] = Math.Min(3, tier[raised] + 1);
            List<int>[] by = new List<int>[27]; int fragile = 0, open = 0, paths = 0;
            for (int i = 0; i < 81; i++)
            {
                if (!seen[i]) continue;
                Room r = b.Rooms[i];
                if (r == Room.Path)
                {
                    paths++;
                    for (int d = 0; d < 4; d++) { int j = Rules.Step(i, d); if (j >= 0 && b.Rooms[j] == Room.Empty) open++; }
                    continue;
                }
                if (by[(int)r] == null) by[(int)r] = new List<int>();
                by[(int)r].Add(tier[i]);
                if ((r == Room.Alchemy || r == Room.Corruption) && tier[i] >= 3) fragile++; // destabilise once used
            }
            double g = 1 + Sum(by, Room.Golem, Boost) / 100, x = 1 + Sum(by, Room.Spymaster, Boost) / 100, h = 1 + Sum(by, Room.Thaumaturge, Boost) / 100;
            double packs = Sum(by, Room.Garrison, Pack) * g, normal = Sum(by, Room.Garrison, Normal) * g, legion = Sum(by, Room.Legion, Barracks) * g;
            double magic = Sum(by, Room.Transcendent, Barracks) * x, rare = Sum(by, Room.Commander, Std) * g, human = Sum(by, Room.Armoury, Std) * g;
            double chest = Sum(by, Room.Smithy, Chest) * g, rarity = Sum(by, Room.Alchemy, Std) * x, mod = Sum(by, Room.Corruption, Std) * h, rareChest = Sum(by, Room.Sacrificial, Chest) * h;
            double loot = Math.Log(1 + packs / 100) + Math.Log(1 + legion / 100) + Math.Log(1 + 0.25 * magic / 100) + Math.Log(1 + 0.5 * (normal + rare + 0.6 * human) / 100)
                + Math.Log(1 + 0.5 * rarity / 100) + Math.Log(1 + 0.15 * mod / 100) + 0.5 * (Math.Log(1 + 0.5 * chest / 100) + Math.Log(1 + 0.3 * rareChest / 100));
            // small helpers that only pay off with later cards
            double hub = Math.Min(3, Cnt(by, Room.Golem)) * 0.02 + Math.Min(2, Cnt(by, Room.Generator)) * 0.03 + Math.Min(1, Cnt(by, Room.Spymaster)) * 0.03 + Math.Min(2, Cnt(by, Room.Thaumaturge)) * 0.02;
            int extra = 0; foreach (List<int> l in by) if (l != null) extra += Math.Max(0, l.Count - 3);
            return 100 * (loot + hub - 0.3 * extra - 0.5 * loops - 0.25 * fragile + 0.012 * Math.Min(open, 8) - 0.004 * paths);
        }
        static int Cnt(List<int>[] by, Room r) { return by[(int)r] == null ? 0 : by[(int)r].Count; }
    }
}
