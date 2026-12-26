using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace TempleOverlay
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct XY { public int X, Y; public XY(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct Blend { public byte Op, Flags, Alpha, Format; }
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr w, int id, uint mod, uint key);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr w, int id);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr w, out Rect r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr w, ref XY p);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr w);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr w, uint a);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr w, IntPtr dst, ref XY pos, ref XY size, IntPtr src, ref XY from, int key, ref Blend b, int flags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr w);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr w, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    }

    /// <summary>Click-through window over the game. It reads the screen and draws; it never sends input to the game.</summary>
    class Overlay : Form
    {
        enum View { None, Advice, Tree }
        const int Advice = 1, Tree = 2, Switch = 3;

        readonly string home; readonly Painter painter; readonly Vision vision; readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        Mode mode; View view; Rectangle area; bool busy, hidden; string shown = ""; int misses, ticket, moving; Reading last;
        byte[] clean, before; bool[] mine; // samples of the game picture, and which of them our drawing covers

        public Overlay(string folder)
        {
            home = folder; painter = new Painter(null); vision = new Vision(null);
            try { if (File.ReadAllText(ModeFile).StartsWith("2")) mode = Mode.RawCurrency; } catch (IOException) { }
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "Temple Overlay";
            timer.Tick += delegate { if (hidden) Scan(); else Watch(); };
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Console advice (Alt+F)", null, delegate { Toggle(View.Advice); });
            menu.Items.Add("Tree and master (Alt+G)", null, delegate { Toggle(View.Tree); });
            menu.Items.Add("Switch mode (Alt+T)", null, delegate { SwitchMode(); });
            menu.Items.Add("Check for updates (" + Updater.Current.ToString(3) + ")", null, delegate { Updater.Check(this, Close); });
            menu.Items.Add("Exit", null, delegate { Close(); });
            tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Information; tray.Text = "Temple Overlay"; tray.ContextMenuStrip = menu; tray.Visible = true;
        }

        string ModeFile { get { return Path.Combine(home, "mode.txt"); } }

        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8; return p; } // layered, click-through, tool window, no focus, topmost
        }
        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            hidden = Native.SetWindowDisplayAffinity(Handle, 0x11); // keep our own drawing out of the captured picture (Windows 10 2004+)
            string taken = "";
            if (!Native.RegisterHotKey(Handle, Advice, 0x4001, (uint)Keys.F)) taken += " Alt+F";
            if (!Native.RegisterHotKey(Handle, Tree, 0x4001, (uint)Keys.G)) taken += " Alt+G";
            if (!Native.RegisterHotKey(Handle, Switch, 0x4001, (uint)Keys.T)) taken += " Alt+T";
            Clear();
            if (!hidden) hidden = Native.SetWindowDisplayAffinity(Handle, 0x11);
            timer.Interval = hidden ? 1500 : 400;
            if (taken != "") tray.ShowBalloonTip(8000, "Temple Overlay", "Hotkey taken by another program:" + taken + ". Use this icon's menu.", ToolTipIcon.Warning);
            else tray.ShowBalloonTip(5000, "Temple Overlay is running", "Alt+F advice, Alt+G tree, Alt+T mode", ToolTipIcon.Info);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop(); for (int i = 1; i <= 3; i++) Native.UnregisterHotKey(Handle, i);
            tray.Visible = false; tray.Dispose(); base.OnFormClosed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312)
            {
                int id = m.WParam.ToInt32();
                if (id == Advice) Toggle(View.Advice); else if (id == Tree) Toggle(View.Tree); else if (id == Switch) SwitchMode();
            }
            base.WndProc(ref m);
        }

        void Toggle(View v)
        {
            ticket++; busy = false; timer.Stop(); shown = ""; misses = 0;
            if (view == v) { view = View.None; Clear(); return; }
            view = v; area = GameArea();
            if (v == View.Tree) { DrawTree(); return; }
            last = null; Clear(); Scan(); timer.Start();
        }

        void SwitchMode()
        {
            mode = mode == Mode.AtziriRush ? Mode.RawCurrency : Mode.AtziriRush; shown = "";
            Save();
            if (view == View.Tree) DrawTree();
            else if (view == View.Advice) { if (last != null) DrawAdvice(last); }
            else { area = GameArea(); Flash("Mode " + Painter.ModeName(mode), "Alt+F advice, Alt+G tree and master"); }
        }

        void Save()
        {
            try { Directory.CreateDirectory(home); File.WriteAllText(ModeFile, mode == Mode.AtziriRush ? "1" : "2"); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        static Rectangle GameArea()
        {
            IntPtr w = Native.FindWindow(null, "Path of Exile 2"); Native.Rect r; Native.XY p = new Native.XY(0, 0);
            if (w != IntPtr.Zero && !Native.IsIconic(w) && Native.GetClientRect(w, out r) && r.R > 600 && r.B > 400 && Native.ClientToScreen(w, ref p)) return new Rectangle(p.X, p.Y, r.R, r.B);
            return Screen.PrimaryScreen.Bounds;
        }

        // ---- refresh when Windows cannot keep our drawing out of the captured picture ----
        const int Grid = 4;

        /// <summary>Brightness of every 4th pixel in the rows with the cards, the board and the medallions.</summary>
        static byte[] Sample(Bitmap b, int height, bool alpha)
        {
            BitmapData d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, b.PixelFormat);
            try
            {
                int nx = b.Width / Grid, top = b.Height == height ? height / 5 : 0, ny = height / 2 / Grid; byte[] s = new byte[nx * ny], row = new byte[b.Width * 4];
                for (int y = 0; y < ny; y++)
                {
                    Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)(top + y * Grid) * d.Stride), row, 0, row.Length);
                    for (int x = 0; x < nx; x++) { int p = x * Grid * 4; s[y * nx + x] = alpha ? row[p + 3] : (byte)((row[p] + 2 * row[p + 1] + row[p + 2]) / 4); }
                }
                return s;
            }
            finally { b.UnlockBits(d); }
        }

        bool Differs(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return true;
            int n = 0; for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i] - b[i]) > 12 && (mine == null || mine.Length != a.Length || !mine[i])) n++;
            return n > a.Length / 2500; // the outlines of a few green tiles are enough
        }

        /// <summary>Looks for changes around our drawing. When the console has changed and settled, hides the drawing for a moment and reads again.</summary>
        void Watch()
        {
            if (busy || view != View.Advice || clean == null) return;
            if (GameArea() != area) { Rescan(80); return; }
            byte[] now;
            using (Bitmap b = new Bitmap(area.Width, area.Height / 2 + Grid, PixelFormat.Format32bppArgb))
            {
                try { using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(new Point(area.X, area.Y + area.Height / 5), Point.Empty, b.Size); }
                catch (Win32Exception) { return; }
                now = Sample(b, area.Height, false);
            }
            if (!Differs(now, clean)) { moving = 0; before = null; return; }
            moving++; bool settled = before != null && !Differs(now, before); before = now;
            if (settled || moving >= 6) Rescan(80);
        }

        void Rescan(int wait)
        {
            busy = true; moving = 0; before = null; shown = ""; Clear();
            int mark = ticket; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = wait; // give Windows time to remove the drawing
            t.Tick += delegate { t.Dispose(); if (mark != ticket) return; busy = false; Scan(); }; t.Start();
        }

        void Scan()
        {
            if (busy || view != View.Advice) return;
            busy = true; Rectangle now = GameArea(); if (now != area) { area = now; shown = ""; }
            Bitmap shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
            try { using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(area.Location, Point.Empty, area.Size); }
            catch (Win32Exception) { shot.Dispose(); busy = false; return; } // locked screen or a UAC prompt
            if (!hidden) clean = Sample(shot, shot.Height, false);
            int mark = ticket;
            ThreadPool.QueueUserWorkItem(delegate
            {
                Reading r = null; string error = null;
                try { lock (vision) r = vision.Read(shot); } catch (Exception x) { error = x.Message; }
                shot.Dispose();
                try { BeginInvoke((MethodInvoker)delegate { Done(mark, r, error); }); } catch (InvalidOperationException) { } // window already closed
            });
        }

        void Done(int mark, Reading r, string error)
        {
            if (mark != ticket || view != View.Advice) return;
            busy = false;
            if (r != null && r.Found) { misses = 0; last = r; DrawAdvice(r); return; }
            misses++;
            if (last != null && misses < 2) { if (!hidden) Rescan(500); return; } // one bad picture while the console animates
            bool wasOpen = last != null; view = View.None; timer.Stop(); last = null; shown = "";
            if (wasOpen) Clear();
            else Flash(error == null ? "Temple Console not found" : "Screen reading failed", error == null ? "Open the Temple Console and press Alt+F. Run the game in borderless windowed mode" : error);
        }

        void DrawAdvice(Reading r)
        {
            Plan plan = Planner.Make(r, mode); StringBuilder key = new StringBuilder(mode + plan.Status + plan.Goal + plan.Note + r.Anchor);
            foreach (Card c in r.Cards) key.Append(c.Room).Append(c.Arms).Append(';');
            foreach (Move m in plan.Moves) key.Append(m.Card).Append('>').Append(m.Cell).Append(' ');
            foreach (Medal m in r.Medals) key.Append(m.Kind).Append(m.Tag).Append(m.Cell);
            if (key.ToString() == shown) return;
            shown = key.ToString(); Draw(delegate(Graphics g) { painter.Advice(g, area.Width, area.Height, r, plan, mode); });
        }
        void DrawTree() { Draw(delegate(Graphics g) { painter.Tree(g, area.Width, area.Height, mode); }); }
        void Clear() { Draw(delegate(Graphics g) { }); }

        void Flash(string title, string text)
        {
            Draw(delegate(Graphics g) { painter.Message(g, area.Width, area.Height, title, text); });
            int mark = ++ticket; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); t.Interval = 3500;
            t.Tick += delegate { t.Dispose(); if (mark == ticket && view == View.None) Clear(); }; t.Start();
        }

        void Draw(Action<Graphics> paint)
        {
            if (area.Width == 0) area = GameArea();
            using (Bitmap b = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(b)) paint(g);
                if (!hidden) mine = Array.ConvertAll(Sample(b, b.Height, true), delegate(byte a) { return a != 0; });
                IntPtr screen = Native.GetDC(IntPtr.Zero), dc = Native.CreateCompatibleDC(screen), bits = b.GetHbitmap(Color.FromArgb(0)), old = Native.SelectObject(dc, bits);
                try
                {
                    Native.XY pos = new Native.XY(area.X, area.Y), size = new Native.XY(area.Width, area.Height), from = new Native.XY(0, 0);
                    Native.Blend blend = new Native.Blend(); blend.Alpha = 255; blend.Format = 1;
                    Native.UpdateLayeredWindow(Handle, screen, ref pos, ref size, dc, ref from, 0, ref blend, 2); Native.SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x13); // topmost, no move, no resize, no focus
                }
                finally { Native.SelectObject(dc, old); Native.DeleteObject(bits); Native.DeleteDC(dc); Native.ReleaseDC(IntPtr.Zero, screen); }
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (Mutex one = new Mutex(true, "TempleOverlay.Single", out first))
            {
                if (!first && Array.IndexOf(args, "--updated") >= 0) // the previous version is still closing
                    try { first = one.WaitOne(15000); } catch (AbandonedMutexException) { first = true; }
                if (!first) { MessageBox.Show("Temple Overlay is already running. Its icon is in the system tray.", "Temple Overlay"); return; }
                Updater.CleanUp(); Native.SetProcessDPIAware(); Application.EnableVisualStyles();
                Application.Run(new Overlay(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Poe2TempleOverlay")));
            }
        }
    }
}
