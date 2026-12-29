using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace TempleOverlay
{
    /// <summary>Draws the advice and the atlas tree. No window code here, so it can be tested on a screenshot.</summary>
    class Painter
    {
        static readonly Color[] tint = { Color.FromArgb(80, 220, 255), Color.FromArgb(255, 200, 60), Color.FromArgb(130, 255, 130), Color.FromArgb(255, 130, 220), Color.FromArgb(255, 145, 80), Color.FromArgb(190, 160, 255) };
        static readonly Color gold = Color.FromArgb(255, 205, 110), soft = Color.FromArgb(225, 220, 205), dim = Color.FromArgb(165, 160, 150), dark = Color.FromArgb(238, 14, 12, 10);
        readonly Bitmap tree;

        public Painter(string iconDir) { tree = Assets.Load(iconDir, "TREE"); }

        public static string ModeName(Mode m) { return m == Mode.AtziriRush ? "1. ATZIRI RUSH" : "2. RAW CURRENCY (post-nerf)"; }

        static void Setup(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.InterpolationMode = InterpolationMode.HighQualityBicubic; }
        static Font F(double px, bool bold) { return new Font("Segoe UI", (float)px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        static void Text(Graphics g, string s, double x, double y, double px, bool bold, Color c)
        {
            using (Font f = F(px, bold)) using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, (float)x, (float)y, StringFormat.GenericTypographic);
        }
        static double Width(Graphics g, string s, double px, bool bold) { using (Font f = F(px, bold)) return g.MeasureString(s, f, 9999, StringFormat.GenericTypographic).Width; }
        static void Box(Graphics g, double x, double y, double w, double h)
        {
            using (Brush b = new SolidBrush(dark)) g.FillRectangle(b, (float)x, (float)y, (float)w, (float)h);
            using (Pen p = new Pen(Color.FromArgb(200, 150, 115, 60), 1.5f)) g.DrawRectangle(p, (float)x, (float)y, (float)w, (float)h);
        }
        static void Badge(Graphics g, double x, double y, double r, string s, Color c)
        {
            using (Brush b = new SolidBrush(Color.FromArgb(245, 10, 10, 12))) g.FillEllipse(b, (float)(x - r), (float)(y - r), (float)(2 * r), (float)(2 * r));
            using (Pen p = new Pen(c, (float)(r * 0.16))) g.DrawEllipse(p, (float)(x - r), (float)(y - r), (float)(2 * r), (float)(2 * r));
            using (Font f = F(r * 1.25, true)) using (Brush b = new SolidBrush(c)) using (StringFormat sf = new StringFormat())
            { sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; g.DrawString(s, f, b, (float)x, (float)(y + r * 0.06), sf); }
        }
        static PointF[] Diamond(PointF c, double k, double size)
        {
            float w = (float)(48 * k * size), h = (float)(41 * k * size);
            return new PointF[] { new PointF(c.X, c.Y - h), new PointF(c.X + w, c.Y), new PointF(c.X, c.Y + h), new PointF(c.X - w, c.Y) };
        }

        public void Message(Graphics g, int w, int h, string title, string text)
        {
            Setup(g); double k = h / 1080.0, bw = Math.Max(Width(g, title, 22 * k, true), Width(g, text, 17 * k, false)) + 40 * k, x = (w - bw) / 2;
            Box(g, x, 60 * k, bw, 76 * k); Text(g, title, x + 20 * k, 70 * k, 22 * k, true, gold); Text(g, text, x + 20 * k, 102 * k, 17 * k, false, soft);
        }

        /// <summary>The box at the top: what to do now, then the mode and the details.</summary>
        void Status(Graphics g, int w, int h, Plan plan, string title, string text)
        {
            double k = h / 1080.0, gap = plan.Level == "" ? 21 * k : 18.5 * k, bw = Math.Max(Width(g, plan.Status, 21 * k, true), Math.Max(Width(g, title, 15 * k, true), Math.Max(Width(g, text, 15 * k, false), Width(g, plan.Level, 15 * k, false)))) + 40 * k, x = (w - bw) / 2, bh = (plan.Level == "" ? 78 : 90) * k;
            Color c = plan.State == State.Ready ? tint[2] : plan.State == State.Build ? tint[4] : soft;
            Box(g, x, 60 * k, bw, bh); using (Brush b = new SolidBrush(c)) g.FillRectangle(b, (float)x, (float)(60 * k), (float)(6 * k), (float)bh);
            Text(g, plan.Status, x + 20 * k, 64 * k, 21 * k, true, c); Text(g, title, x + 20 * k, 90 * k, 15 * k, true, gold); Text(g, text, x + 20 * k, 90 * k + gap, 15 * k, false, soft);
            if (plan.Level != "") Text(g, plan.Level, x + 20 * k, 90 * k + 2 * gap, 15 * k, false, tint[2]);
        }

        public void Advice(Graphics g, int w, int h, Reading r, Plan plan, Mode mode)
        {
            Setup(g); double k = r.K; Status(g, w, h, plan, ModeName(mode) + "   " + plan.Goal, plan.Note == "" ? "Place the cards in numbered order" : plan.Note);
            foreach (int i in plan.Route)
                using (Pen e = new Pen(gold, (float)(2.5 * k))) { e.DashStyle = DashStyle.Dash; g.DrawPolygon(e, Diamond(r.Cell(i), k, 0.86)); }
            if (plan.Target >= 0) using (Pen e = new Pen(gold, (float)(3 * k))) g.DrawPolygon(e, Diamond(r.Cell(plan.Target), k, 1.0));
            for (int n = 0; n < plan.Moves.Count; n++)
            {
                Move m = plan.Moves[n]; Card card = plan.Cards[m.Card]; Color c = tint[n % tint.Length]; PointF p = r.Cell(m.Cell);
                using (Brush b = new SolidBrush(Color.FromArgb(70, c))) g.FillPolygon(b, Diamond(p, k, 0.96));
                using (Pen e = new Pen(c, (float)(4 * k))) g.DrawPolygon(e, Diamond(p, k, 0.96));
                if (card.Room == Room.Path) // show the shape of the tile
                    using (Pen a = new Pen(c, (float)(7 * k)))
                        for (int d = 0; d < 4; d++) if ((card.Arms >> d & 1) == 1) g.DrawLine(a, p.X, p.Y, (float)(p.X + Rules.DirX[d] * 24 * k), (float)(p.Y + Rules.DirY[d] * 20 * k));
                Badge(g, p.X, p.Y, 15 * k, (n + 1).ToString(), c);
                using (Pen e = new Pen(c, (float)(4 * k))) g.DrawPolygon(e, Diamond(card.Pos, k, 1.08));
                Badge(g, card.Pos.X + 44 * k, card.Pos.Y - 28 * k, 16 * k, (n + 1).ToString(), c);
            }
            for (int i = 0; i < r.Cards.Count; i++)
            {
                if (plan.Moves.Exists(delegate(Move m) { return m.Card == i; })) continue;
                Card c = r.Cards[i]; bool pick = i == plan.Pick; string s = c.Room == Room.Empty ? "not recognised" : pick ? "click this card" : plan.Restricted ? "not now" : i == plan.Sacrifice ? "destroy room S" : "skip";
                if (pick)
                {
                    using (Pen e = new Pen(tint[2], (float)(4 * k))) g.DrawPolygon(e, Diamond(c.Pos, k, 1.08));
                    Badge(g, c.Pos.X + 44 * k, c.Pos.Y - 28 * k, 16 * k, "1", tint[2]);
                }
                 double tw = Width(g, s, 15 * k, true);
                using (Brush b = new SolidBrush(dark)) g.FillRectangle(b, (float)(c.Pos.X - tw / 2 - 6 * k), (float)(c.Pos.Y + 22 * k), (float)(tw + 12 * k), (float)(22 * k));
                Text(g, s, c.Pos.X - tw / 2, c.Pos.Y + 23 * k, 15 * k, true, pick ? tint[2] : dim);
            }
            if (plan.Victim >= 0)
            {
                PointF p = r.Cell(plan.Victim); Color c = Color.FromArgb(255, 90, 90);
                using (Pen e = new Pen(c, (float)(4 * k))) { e.DashStyle = DashStyle.Dash; g.DrawPolygon(e, Diamond(p, k, 1.0)); }
                Badge(g, p.X - 26 * k, p.Y - 20 * k, 13 * k, "S", c);
            }
            char letter = 'A';
            foreach (Medal m in r.Medals)
            {
                if (m.Tag == "") continue;
                Color c = m.Cell >= 0 || m.Tag.StartsWith("use") ? Color.White : dim; double tw = Width(g, m.Tag, 14 * k, true);
                using (Brush b = new SolidBrush(dark)) g.FillRectangle(b, (float)(m.Pos.X - tw / 2 - 5 * k), (float)(m.Pos.Y + 26 * k), (float)(tw + 10 * k), (float)(20 * k));
                Text(g, m.Tag, m.Pos.X - tw / 2, m.Pos.Y + 27 * k, 14 * k, true, c);
                if (m.Cell < 0) continue;
                PointF p = r.Cell(m.Cell); string s = (letter++).ToString(); // same letter on the medallion and on the room
                using (Pen e = new Pen(c, (float)(3 * k))) { e.DashStyle = DashStyle.Dash; g.DrawPolygon(e, Diamond(p, k, 1.0)); }
                Badge(g, p.X - 26 * k, p.Y - 20 * k, 13 * k, s, c); Badge(g, m.Pos.X - 34 * k, m.Pos.Y - 34 * k, 13 * k, s, c);
            }
            string keys = "F refresh   Alt+F hide   Alt+T switch mode   Alt+G tree and master"; double kw = Width(g, keys, 15 * k, false);
            using (Brush b = new SolidBrush(dark)) g.FillRectangle(b, (float)((w - kw) / 2 - 8 * k), (float)((plan.Level == "" ? 140 : 151) * k), (float)(kw + 16 * k), (float)(24 * k));
            Text(g, keys, (w - kw) / 2, (plan.Level == "" ? 142 : 153) * k, 15 * k, false, dim);
        }

        static PointF At(string id, double x, double y, double s)
        {
            TreePlan.Node n = TreePlan.Nodes[id]; // the picture is a crop of the in-game tree
            return new PointF((float)(x + (733 + (n.X - 3489) * 0.4403 - 200) * s), (float)(y + (794 + (n.Y + 211) * 0.4403 - 60) * s));
        }

        public void Tree(Graphics g, int w, int h, Mode mode)
        {
            Setup(g); double k = h / 1080.0, s = k, tw = tree.Width * s, th = tree.Height * s, side = 640 * k, top = 60 * k;
            double full = tw + side + 60 * k, x = (w - full) / 2, y = (h - th - top - 40 * k) / 2;
            if (full > w) { double q = w / full * 0.98; k *= q; s = k; tw *= q; th *= q; side *= q; top *= q; full *= q; x = (w - full) / 2; y = (h - th - top - 40 * k) / 2; }
            Box(g, x, y, full, th + top + 40 * k);
            Text(g, "Temple tree 36/36, mode " + ModeName(mode), x + 20 * k, y + 14 * k, 26 * k, true, gold);
            string keys = "Alt+G close   Alt+T switch mode"; Text(g, keys, x + full - 20 * k - Width(g, keys, 16 * k, false), y + 20 * k, 16 * k, false, dim);
            double ox = x + 20 * k, oy = y + top;
            g.DrawImage(tree, new RectangleF((float)ox, (float)oy, (float)tw, (float)th), new RectangleF(0, 0, tree.Width, tree.Height), GraphicsUnit.Pixel);
            using (Pen p = new Pen(gold, (float)(7 * s)))
                foreach (TreePlan.Node n in TreePlan.Nodes.Values) foreach (string t in n.Next)
                    {
                        PointF a = At(n.Id, ox, oy, s), b = At(t, ox, oy, s); double len = Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
                        double ra = (n.Big ? 31 : 17) * s / len, rb = (TreePlan.Nodes[t].Big ? 31 : 17) * s / len;
                        g.DrawLine(p, (float)(a.X + (b.X - a.X) * ra), (float)(a.Y + (b.Y - a.Y) * ra), (float)(b.X + (a.X - b.X) * rb), (float)(b.Y + (a.Y - b.Y) * rb));
                    }
            List<string> order = TreePlan.Order(mode); double lx = ox + tw + 20 * k, ly = oy; int row = 0;
            Text(g, "Point order (green first, orange last)", lx, ly, 18 * k, true, soft); ly += 30 * k;
            for (int i = 0; i < order.Count; i++)
            {
                TreePlan.Node n = TreePlan.Nodes[order[i]]; PointF a = At(n.Id, ox, oy, s); Color c = i < 8 ? tint[2] : n.Id == "32210" || n.Id == "1126" && mode == Mode.AtziriRush ? tint[4] : gold;
                using (Pen p = new Pen(c, (float)(3 * s))) { float r = (float)((n.Big ? 30 : 17) * s); g.DrawEllipse(p, a.X - r, a.Y - r, 2 * r, 2 * r); }
                if (n.Big) Badge(g, a.X + 25 * s, a.Y + 25 * s, 14 * s, (i + 1).ToString(), c); else Badge(g, a.X, a.Y, 13 * s, (i + 1).ToString(), c);
                if (!n.Big) continue;
                double yy = ly + row++ * 24.5 * k; Text(g, (i + 1).ToString(), lx, yy, 17 * k, true, c); Text(g, n.Name, lx + 30 * k, yy, 17 * k, true, soft);
                Text(g, TreePlan.Why(n.Id), lx + 250 * k, yy + 1 * k, 15 * k, n.Id == "6151", n.Id == "6151" ? tint[2] : dim);
            }
            ly += row * 24.5 * k + 8 * k;
            Text(g, "Master: " + TreePlan.Master, lx, ly, 22 * k, true, gold); ly = List(g, TreePlan.MasterNodes(mode), lx, ly + 30 * k, k);
            using (Font f = F(14 * k, false)) using (Brush b = new SolidBrush(dim)) g.DrawString(TreePlan.MasterNote, f, b, new RectangleF((float)lx, (float)(ly + 2 * k), (float)(side - 30 * k), (float)(40 * k)));
            ly += 44 * k; Text(g, "Temple level 81", lx, ly, 22 * k, true, gold); ly = List(g, TreePlan.Level, lx, ly + 30 * k, k);
            using (Font f = F(14 * k, false)) using (Brush b = new SolidBrush(dim)) g.DrawString(TreePlan.LevelNote, f, b, new RectangleF((float)lx, (float)(ly + 2 * k), (float)(side - 30 * k), (float)(40 * k)));
        }

        /// <summary>Draws "name|detail" rows and returns the y below them.</summary>
        static double List(Graphics g, string[] rows, double x, double y, double k)
        {
            foreach (string m in rows) { string[] f = m.Split('|'); Text(g, f[0], x, y, 17 * k, true, tint[2]); Text(g, f[1], x + 250 * k, y + 1 * k, 15 * k, false, dim); y += 24 * k; }
            return y;
        }
    }
}
