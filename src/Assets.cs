using System.Drawing;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("PoE2 Temple Overlay")]
[assembly: AssemblyProduct("PoE2 Temple Overlay")]
[assembly: AssemblyVersion("1.2.0.0")]

namespace TempleOverlay
{
    static class Assets
    {
        /// <summary>Loads an icon from a folder, or from the program itself when no folder is given.</summary>
        public static Bitmap Load(string folder, string name)
        {
            string file = name + ".png";
            if (folder != null) return new Bitmap(Path.Combine(folder, file));
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            {
                if (s == null) throw new FileNotFoundException("Missing embedded icon", file);
                using (Bitmap b = new Bitmap(s)) return new Bitmap(b);
            }
        }
    }
}
