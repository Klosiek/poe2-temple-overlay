using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace TempleOverlay
{
    /// <summary>Picture as float RGB, easy to sample.</summary>
    class Img
    {
        public readonly int W, H;
        public readonly float[] P; // r,g,b
        public readonly float[] A; // alpha 0..1, null when opaque

        public Img(Bitmap src, bool alpha)
        {
            W = src.Width; H = src.Height;
            P = new float[W * H * 3];
            if (alpha) A = new float[W * H];
            BitmapData d = src.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] row = new byte[W * 4];
            for (int y = 0; y < H; y++)
            {
                Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), row, 0, row.Length);
                for (int x = 0; x < W; x++)
                {
                    int i = (y * W + x) * 3;
                    P[i] = row[x * 4 + 2]; P[i + 1] = row[x * 4 + 1]; P[i + 2] = row[x * 4];
                    if (alpha) A[y * W + x] = row[x * 4 + 3] / 255f;
                }
            }
            src.UnlockBits(d);
        }

        /// <summary>Mean colour of a (2r+1) square.</summary>
        public float[] Mean(double cx, double cy, int r)
        {
            float[] s = new float[3]; int n = 0;
            for (int y = (int)Math.Round(cy) - r; y <= Math.Round(cy) + r; y++)
                for (int x = (int)Math.Round(cx) - r; x <= Math.Round(cx) + r; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    int i = (y * W + x) * 3; s[0] += P[i]; s[1] += P[i + 1]; s[2] += P[i + 2]; n++;
                }
            if (n > 0) for (int c = 0; c < 3; c++) s[c] /= n;
            return s;
        }
    }

    /// <summary>Icon scaled to the size it has on screen, reduced to its opaque pixels.</summary>
    class Template
    {
        public readonly Room Room;
        public readonly int Size;
        readonly int[] dx, dy;
        readonly float[] rgb, gray;
        readonly float rgbNorm, grayNorm;

        public Template(Room room, Img im)
        {
            Room = room; Size = im.W;
            List<int> xs = new List<int>(), ys = new List<int>(); List<float> c = new List<float>();
            for (int y = 0; y < im.H; y++) for (int x = 0; x < im.W; x++)
                    if (im.A[y * im.W + x] > 0.6f)
                    {
                        xs.Add(x - im.W / 2); ys.Add(y - im.H / 2);
                        int i = (y * im.W + x) * 3; c.Add(im.P[i]); c.Add(im.P[i + 1]); c.Add(im.P[i + 2]);
                    }
            dx = xs.ToArray(); dy = ys.ToArray(); rgb = c.ToArray(); gray = new float[dx.Length];
            for (int i = 0; i < gray.Length; i++) gray[i] = (rgb[i * 3] + rgb[i * 3 + 1] + rgb[i * 3 + 2]) / 3;
            rgbNorm = Center(rgb); grayNorm = Center(gray);
        }

        static float Center(float[] v)
        {
            double m = 0; foreach (float f in v) m += f; m /= v.Length;
            double n = 0; for (int i = 0; i < v.Length; i++) { v[i] -= (float)m; n += v[i] * v[i]; }
            return (float)Math.Sqrt(n);
        }

        /// <summary>Correlation with the picture, better of colour and grey (unconnected rooms are grey).</summary>
        public float Score(Img s, int cx, int cy, int step)
        {
            if (cx - Size / 2 < 0 || cy - Size / 2 < 0 || cx + Size / 2 >= s.W || cy + Size / 2 >= s.H) return -1;
            double sc = 0, sg = 0, ss = 0, sum = 0, sgg = 0; int n = 0;
            for (int i = 0; i < dx.Length; i += step)
            {
                int p = ((cy + dy[i]) * s.W + cx + dx[i]) * 3;
                float r = s.P[p], g = s.P[p + 1], b = s.P[p + 2];
                sc += r * rgb[i * 3] + g * rgb[i * 3 + 1] + b * rgb[i * 3 + 2];
                ss += r * r + g * g + b * b; float t = r + g + b; sum += t;
                sg += t / 3 * gray[i]; sgg += t * t / 9; n++;
            }
            double k = Math.Sqrt((double)n / dx.Length);
            double vc = ss - sum * sum / (3 * n), vg = sgg - sum * sum / (9 * n);
            if (vg / n < 30) return -1; // flat tile
            double colour = sc / (Math.Sqrt(vc) * rgbNorm * k), grey = sg / (Math.Sqrt(vg) * grayNorm * k);
            return (float)Math.Max(colour, grey - 0.03);
        }

        public float Best(Img s, double cx, double cy, int radius, out int bx, out int by)
        {
            float best = -1; bx = (int)Math.Round(cx); by = (int)Math.Round(cy); int ox = bx, oy = by;
            for (int y = -radius; y <= radius; y += 2) for (int x = -radius; x <= radius; x += 2)
                {
                    float v = Score(s, ox + x, oy + y, 3);
                    if (v > best) { best = v; bx = ox + x; by = oy + y; }
                }
            int cx1 = bx, cy1 = by; best = -1;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float v = Score(s, cx1 + x, cy1 + y, 1);
                    if (v > best) { best = v; bx = cx1 + x; by = cy1 + y; }
                }
            return best;
        }
    }

    class Card
    {
        public Room Room;          // Empty = not recognised
        public int Arms;           // for paths
        public PointF Pos;
    }

    enum MedalKind { Juatalotli, Hayoxi, Quipolatl, Uromoti, Xopec, Azcapa, Estazunti, Puhuarte, Zantipi }

    class Medal
    {
        public MedalKind Kind;
        public Room Room;          // Uromoti: the room it adds
        public PointF Pos;
        public string Tag = "";    // advice filled in by the planner
        public int Cell = -1;      // room to use it on
    }

    class Reading
    {
        public bool Found;
        public double K;                       // screen height / 1080
        public PointF Anchor;                  // centre of Atziri's chamber
        public Board Board = new Board();
        public List<Card> Cards = new List<Card>();
        public List<Medal> Medals = new List<Medal>();
        public Medal Has(MedalKind m) { return Medals.Find(delegate(Medal q) { return q.Kind == m; }); }
        public PointF Cell(int i) { return Cell(i % 9, i / 9); }
        public PointF Cell(int x, int y)
        {
            return new PointF((float)(Anchor.X + 52.0 * K * ((x - 4) - (y + 1))), (float)(Anchor.Y + 44.65 * K * ((x - 4) + (y + 1))));
        }
    }

    class Vision
    {
        readonly string dir;
        double k; readonly List<Template> icons = new List<Template>(); Template frame, atziri; readonly List<Template> medals = new List<Template>();

        public Vision(string iconDir) { dir = iconDir; }

        Img Load(string name, int size)
        {
            using (Bitmap b = Assets.Load(dir, name))
            using (Bitmap r = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(r))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(b, new Rectangle(0, 0, size, size), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
                }
                return new Img(r, true);
            }
        }

        void Prepare(double scale)
        {
            if (Math.Abs(scale - k) < 1e-6) return;
            k = scale; icons.Clear();
            int size = (int)Math.Round(42 * k);
            foreach (Room r in Rules.Drawable) icons.Add(new Template(r, Load(Rules.IconName(r), size)));
            atziri = new Template(Room.Atziri, Load("AT", size));
            medals.Clear(); for (MedalKind m = 0; m <= MedalKind.Zantipi; m++) medals.Add(new Template(Room.Empty, Load("M_" + m.ToString().ToUpperInvariant(), (int)Math.Round(93 * k))));
            frame = new Template(Room.Empty, Load("FRAME", (int)Math.Round(112 * k)));
        }

        public Reading Read(Bitmap bmp)
        {
            Reading res = new Reading(); Img s = new Img(bmp, false);
            Prepare(s.H / 1080.0); res.K = k;
            int ax, ay;
            float a = atziri.Best(s, s.W / 2.0 + 259.5 * k, 297.5 * k, (int)(16 * k), out ax, out ay);
            if (a < 0.5f) return res;
            res.Found = true; res.Anchor = new PointF(ax, ay);
            Normalise(s, res.Anchor);
            List<int> lit = new List<int>(); for (int i = 0; i < 81; i++) ReadCell(s, res, i, lit);
            // while a path card is held over a green tile, the game draws it there with a green frame: it is not placed yet
            if (lit.Count == 1 && lit[0] != Rules.Start && Array.IndexOf(res.Board.Green, true) >= 0) { int i = lit[0]; res.Board.Rooms[i] = Room.Empty; res.Board.Arms[i] = 0; res.Board.Green[i] = true; }
            ReadEdges(s, res);
            ReadCards(s, res);
            ReadMedals(s, res);
            return res;
        }

        /// <summary>Medallions sit at the right edge: up to three rows centred on one height, a second column when there are more.</summary>
        void ReadMedals(Img s, Reading res)
        {
            foreach (double x in new double[] { 61, 169 })
                for (int row = -2; row <= 2; row++)
                {
                    PointF p = new PointF((float)(s.W - x * k), (float)((665 + 54 * row) * k)); float score, best = 0.6f; int bx, by;
                    float[] avg = s.Mean(p.X, p.Y, (int)(30 * k)); if (avg[0] + avg[1] + avg[2] < 60) continue; // empty place
                    Medal m = new Medal(); m.Pos = p; bool found = false;
                    for (int i = 0; i < medals.Count; i++)
                    {
                        float v = medals[i].Best(s, p.X, p.Y, (int)(4 * k), out bx, out by);
                        if (v > best) { best = v; m.Kind = (MedalKind)i; m.Pos = new PointF(bx, by); found = true; }
                    }
                    if (!found) continue;
                    // the same golden tile carries a lock, an arrow or the room that Uromoti adds
                    if (m.Kind == MedalKind.Uromoti || m.Kind == MedalKind.Juatalotli || m.Kind == MedalKind.Quipolatl)
                    {
                        Room r = Identify(s, m.Pos.X, m.Pos.Y - 8 * k, (int)(5 * k), 0.6f, out score);
                        if (r != Room.Empty) { m.Kind = MedalKind.Uromoti; m.Room = r; }
                    }
                    res.Medals.Add(m);
                }
        }

        Room Identify(Img s, double x, double y, int radius, float min, out float score)
        {
            Room best = Room.Empty; score = -1; int bx, by;
            foreach (Template t in icons)
            {
                float v = t.Best(s, x, y, radius, out bx, out by);
                if (v > score) { score = v; best = t.Room; }
            }
            return score >= min ? best : Room.Empty;
        }

        void ReadCell(Img s, Reading res, int i, List<int> lit)
        {
            PointF c = res.Cell(i); float score;
            Room r = Identify(s, c.X, c.Y, (int)(5 * k), 0.5f, out score);
            if (r != Room.Empty) { res.Board.Rooms[i] = r; return; }
            float[] m = s.Mean(c.X, c.Y, (int)(6 * k));
            double glow = 0; // tiles allowed for the selected card shine green along the edges
            for (int d = 0; d < 4; d++)
            {
                float[] e = s.Mean(c.X + Rules.DirX[d] * 20 * k, c.Y + Rules.DirY[d] * 17 * k, (int)(3 * k));
                glow += (e[1] - e[2]) / 4 + Math.Min(0, e[1] - e[0]);
            }
            if (glow > 6 && m[0] <= m[2] + 4.5) { res.Board.Green[i] = true; return; }
            if (m[0] > m[2] + 4.5 && m[0] > 15)
            {
                if (HasIcon(s, c.X, c.Y) || HasFrame(s, c.X, c.Y)) { res.Board.Rooms[i] = Room.Other; return; }
                res.Board.Rooms[i] = Room.Path; if (glow > 6) lit.Add(i);
                res.Board.Arms[i] = ReadArms(s, c.X, c.Y);
            }
        }

        /// <summary>A path is flat in the middle. Anything drawn there is a room, even one that we have no icon for.</summary>
        bool HasIcon(Img s, double cx, double cy)
        {
            double sum = 0, square = 0; int n = 0, r = (int)(11 * k);
            for (int y = -r; y <= r; y += 2) for (int x = -r; x <= r; x += 2)
                {
                    if (x * x + y * y > r * r) continue;
                    float[] c = s.Mean(cx + x, cy + y, 0); double v = (c[0] + c[1] + c[2]) / 3; sum += v; square += v * v; n++;
                }
            return Math.Sqrt(Math.Max(0, square / n - sum * sum / n / n)) > 26; // paths up to 19, icons from 33
        }

        /// <summary>Every room has gold in all four corners of its tile, a path never has. Finds rooms that the game draws without an icon.</summary>
        bool HasFrame(Img s, double cx, double cy)
        {
            for (int d = 0; d < 4; d++)
            {
                double x = cx + (d % 2 == 0 ? 41.3 * (1 - d) : 0) * k, y = cy + (d % 2 == 1 ? 34.6 * (2 - d) : 0) * k, best = 0; int r = (int)Math.Ceiling(3 * k);
                for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) { float[] c = s.Mean(x + u, y + v, 0); if (c[1] <= c[0] + 3) best = Math.Max(best, Gold(c)); } // green is the frame of a highlighted tile
                if (best < 45) return false; // paths up to 25, rooms from 60
            }
            return true;
        }

        static float Gold(float[] c) { return (c[0] + c[1]) / 2 - c[2] * 0.6f; }

        /// <summary>Which of the four exits is open: a golden wall crosses the axis when it is closed.</summary>
        int ReadArms(Img s, double cx, double cy)
        {
            int arms = 0; double floor = Gold(s.Mean(cx, cy, (int)(4 * k)));
            for (int d = 0; d < 4; d++)
            {
                double ux = Rules.DirX[d] * 0.759, uy = Rules.DirY[d] * 0.651, best = 0;
                double wx = Rules.DirX[d] * 0.759, wy = -Rules.DirY[d] * 0.651; // along the wall
                for (double t = 9; t <= 20; t += 0.5)
                {
                    double worst = 1e9;
                    for (int q = -1; q <= 1; q++)
                        worst = Math.Min(worst, Gold(s.Mean(cx + (ux * t + wx * q * 3) * k, cy + (uy * t + wy * q * 3) * k, k > 1.6 ? 1 : 0)));
                    best = Math.Max(best, worst);
                }
                if (best < floor * 1.5 + 4) arms |= 1 << d;
            }
            return arms;
        }

        /// <summary>
        /// Reads which neighbours really join. A golden wall crosses the axis on the side that is closed: about 55 on the gold scale,
        /// against about 15 for an open floor. Other values mean that a tooltip or a number covers the place.
        /// </summary>
        void ReadEdges(Img s, Reading res)
        {
            Board b = res.Board;
            for (int i = 0; i < 81; i++)
                for (int d = 0; d < 2; d++)
                {
                    int j = Rules.Step(i, d); if (j < 0 || b.Rooms[i] == Room.Empty || b.Rooms[j] == Room.Empty || b.Rooms[i] == Room.Path && b.Rooms[j] == Room.Path) continue;
                    int near = Side(s, res.Cell(i), d, b.Rooms[i] == Room.Path), far = Side(s, res.Cell(j), d + 2, b.Rooms[j] == Room.Path);
                    int e = near + far > 0 ? 1 : near + far < -1 ? -1 : 0; // one clear passage is enough, a wall must show on both tiles
                    b.Edge[i * 4 + d] = e; b.Edge[j * 4 + d + 2] = e;
                }
        }

        double WallAt(Img s, PointF c, int d)
        {
            double ux = Rules.DirX[d] * 0.759, uy = Rules.DirY[d] * 0.651, wall = 0;
            for (double t = 20; t <= 32; t += 0.5)
            {
                double worst = 1e9;
                for (int q = -2; q <= 2; q++) worst = Math.Min(worst, Gold(s.Mean(c.X + (ux * t + ux * q * 2.5) * k, c.Y + (uy * t - uy * q * 2.5) * k, k > 1.6 ? 1 : 0)));
                wall = Math.Max(wall, worst);
            }
            return wall;
        }

        void Normalise(Img s, PointF c)
        {
            double[] w = { WallAt(s, c, 0), WallAt(s, c, 1), WallAt(s, c, 3) }; Array.Sort(w);
            if (w[1] < 20 || w[1] > 130 || w[2] > w[0] * 1.4) return;
            float g = (float)(57 / w[1]); for (int i = 0; i < s.P.Length; i++) s.P[i] *= g;
        }

        int Side(Img s, PointF c, int d, bool path)
        {
            double ux = Rules.DirX[d] * 0.759, uy = Rules.DirY[d] * 0.651, wx = Rules.DirX[d] * 0.759, wy = -Rules.DirY[d] * 0.651, wall = 0; bool text = false;
            for (double t = path ? 9 : 20; t <= (path ? 32 : 36); t += 0.5)
            {
                double worst = 1e9;
                for (int q = -2; q <= 2; q++) 
                {
                    float[] w = s.Mean(c.X + (ux * t + wx * q * (path ? 1.5 : 2.5)) * k, c.Y + (uy * t + wy * q * (path ? 1.5 : 2.5)) * k, k > 1.6 ? 1 : 0);
                    if (w[1] > w[0] + 3 && w[2] > 60) text = true;
                    worst = Math.Min(worst, w[1] > w[0] + 3 ? 0 : Gold(w)); // green is the frame of a highlighted tile, not a wall
                }
                wall = Math.Max(wall, worst);
            }
            float[] f = s.Mean(c.X + ux * 26 * k, c.Y + uy * 26 * k, (int)(3 * k)); double floor = f[0] - f[2]; // brown floor in the passage, not a tooltip
            return wall < 30 && floor > 5 ? text ? 0 : 1 : wall > 40 && wall < 80 ? -1 : 0;
        }

        /// <summary>The Sacrifice Room card is a red dagger on a red tile. Its red is twice as strong as its green, every other card stays below 1.35.</summary>
        bool IsSacrifice(Img s, PointF c)
        {
            double red = 0, green = 0; int w = (int)(44 * k), h = (int)(37 * k);
            for (int y = -h; y <= h; y += 2) for (int x = -w; x <= w; x += 2)
                {
                    if (Math.Abs(x) * h + Math.Abs(y) * w > w * h) continue;
                    float[] p = s.Mean(c.X + x, c.Y + y, 0); red += p[0]; green += p[1];
                }
            return red > green * 1.6;
        }

        /// <summary>1 to 6 cards, evenly spaced and centred; the panel can be expanded or collapsed to one column.</summary>
        void ReadCards(Img s, Reading res)
        {
            const double Gap = 108.2, Middle = 523.7;
            List<Card> best = new List<Card>(); double top = 0.3;
            foreach (double col in new double[] { 283, 76 })
            {
                Card[] slot = new Card[11]; bool[] sure = new bool[11]; // half steps: odd and even counts use different slots
                for (int h = 0; h < 11; h++)
                {
                    int bx, by; double y = (Middle + Gap * (h - 5) / 2.0) * k;
                    Card c = new Card(); c.Pos = new PointF((float)(col * k), (float)y);
                    if (frame.Best(s, col * k, y, (int)(6 * k), out bx, out by) > 0.55f) { sure[h] = true; c.Pos = new PointF(bx, by); }
                    slot[h] = c;
                }
                for (int n = 1; n <= 6; n++)
                {
                    double v = 0; List<Card> set = new List<Card>();
                    for (int j = 0; j < n; j++) { int h = 5 - (n - 1) + 2 * j; set.Add(slot[h]); v += sure[h] ? 1 : -0.6; }
                    if (v > top) { top = v; best = set; }
                }
            }
            foreach (Card c in best)
            {
                if (IsSacrifice(s, c.Pos)) { c.Room = Room.Sacrifice; res.Cards.Add(c); continue; }
                float score; c.Room = Identify(s, c.Pos.X, c.Pos.Y, (int)(5 * k), 0.5f, out score);
                if (c.Room == Room.Empty)
                {
                    int arms = ReadArms(s, c.Pos.X, c.Pos.Y);
                    if (Rules.Bits(arms) >= 2 && !HasIcon(s, c.Pos.X, c.Pos.Y)) { c.Room = Room.Path; c.Arms = arms; }
                }
                res.Cards.Add(c);
            }
        }
    }
}
