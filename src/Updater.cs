using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace TempleOverlay
{
    /// <summary>Downloads a new version from GitHub. It runs only when the user clicks "Check for updates".</summary>
    static class Updater
    {
        const string Base = "https://raw.githubusercontent.com/Klosiek/poe2-temple-overlay/main/";
        const string Title = "Temple Overlay update";
        static bool busy;

        class Release { public Version Version; public string Hash; public string Notes; }

        public static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }
        static string Exe { get { return Application.ExecutablePath; } }

        /// <summary>Asks before it downloads. Calls exit when the new version has been started.</summary>
        public static void Check(Control ui, Action exit)
        {
            if (busy) return;
            busy = true;
            Run(ui, delegate { return Parse(Text(Download("update.txt"))); }, delegate(object o)
            {
                Release r = (Release)o;
                if (r.Version <= Current) { busy = false; Say("You have the latest version (" + Current.ToString(3) + ").", MessageBoxIcon.Information); return; }
                string ask = "Version " + r.Version.ToString(3) + " is available. You have " + Current.ToString(3) + ".\n\n" + r.Notes + "\n\nDownload it and restart the overlay?";
                if (MessageBox.Show(ask, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1, Top) != DialogResult.Yes) { busy = false; return; }
                Run(ui, delegate { Install(r); return null; }, delegate { exit(); });
            });
        }

        const MessageBoxOptions Top = (MessageBoxOptions)0x40000; // topmost, so the game does not cover it

        static void Say(string text, MessageBoxIcon icon) { MessageBox.Show(text, Title, MessageBoxButtons.OK, icon, MessageBoxDefaultButton.Button1, Top); }

        static void Run(Control ui, Func<object> work, Action<object> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                object result = null; string error = null;
                try { result = work(); }
                catch (WebException x) { error = "Could not reach GitHub: " + x.Message; }
                catch (Exception x) { error = x.Message; }
                try
                {
                    ui.BeginInvoke((MethodInvoker)delegate
                    {
                        if (error == null) { done(result); return; }
                        busy = false; Say("The update failed. Your current version still works.\n\n" + error, MessageBoxIcon.Warning);
                    });
                }
                catch (InvalidOperationException) { } // window already closed
            });
        }

        static byte[] Download(string file)
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2, not the default in .NET Framework 4
            using (WebClient c = new WebClient()) return c.DownloadData(Base + file);
        }

        static string Text(byte[] data) { return System.Text.Encoding.UTF8.GetString(data); }

        /// <summary>update.txt: line 1 = version, line 2 = SHA-256 of the exe, the rest = what is new.</summary>
        static Release Parse(string text)
        {
            string[] l = text.Replace("\r", "").Split(new char[] { '\n' }, 3); Release r = new Release();
            if (l.Length < 2 || !Version.TryParse(l[0].Trim(), out r.Version) || l[1].Trim().Length != 64) throw new InvalidDataException("The version file is not valid.");
            r.Version = new Version(r.Version.Major, r.Version.Minor, Math.Max(0, r.Version.Build), 0);
            r.Hash = l[1].Trim(); r.Notes = l.Length > 2 ? l[2].Trim() : ""; return r;
        }

        static void Install(Release r)
        {
            byte[] data = Download("Poe2TempleOverlay.exe"); string hash;
            using (SHA256 s = SHA256.Create()) hash = BitConverter.ToString(s.ComputeHash(data)).Replace("-", "");
            if (!hash.Equals(r.Hash, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The downloaded file does not match the published version. Try again in 10 minutes.");
            string fresh = Exe + ".new", old = Exe + ".old";
            File.WriteAllBytes(fresh, data);
            if (File.Exists(old)) File.Delete(old);
            File.Move(Exe, old); // Windows lets a running program be renamed, not overwritten
            try { File.Move(fresh, Exe); Process.Start(Exe, "--updated"); }
            catch { if (File.Exists(Exe)) File.Delete(Exe); File.Move(old, Exe); throw; }
        }

        /// <summary>Removes the previous version once its process has ended.</summary>
        public static void CleanUp()
        {
            string old = Exe + ".old";
            ThreadPool.QueueUserWorkItem(delegate
            {
                for (int i = 0; i < 20 && File.Exists(old); i++)
                {
                    try { File.Delete(old); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                    Thread.Sleep(500);
                }
            });
        }
    }
}
