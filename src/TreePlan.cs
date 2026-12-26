using System;
using System.Collections.Generic;

namespace TempleOverlay
{
    /// <summary>The 36 points of the Temple atlas tree (poe2db, version 1.0) and the order to take them in.</summary>
    static class TreePlan
    {
        public class Node { public string Id, Name; public int X, Y; public bool Big; public string[] Next; }

        public static readonly Dictionary<string, Node> Nodes = new Dictionary<string, Node>();
        // id | name | x | y | connected ids; small nodes have no name (1% reduced Temple Destabilisation)
        static readonly string[] data = {
            "14255|Start|3489|-211|62361 28832 29154 24536", "1126|The Lost Architect|4063|-1207|", "2270|Xipocado's Machinations|3343|-1701|",
            "6151|Atziri's Assets|3851|-1471|", "9471|Transcendent Progress|3089|-1471|", "9667||3069|-966|14731", "13222|Riches of the Empire|3628|-1700|",
            "14166||3922|-963|1126", "14731|Power Relays|2827|-966|", "16211|Offerings to the Queen|4265|-214|60900 56570", "16576||3628|-1471|13222",
            "18154|Military Reinforcements|4001|-690|57669", "18741||3343|-963|62606", "20160|Patrolling Legions|4429|-464|57669", "20479|Loyal Gatekeepers|4141|-963|",
            "20973|Bloodrite Vestments|3628|-1207|57157 16576", "24536||3837|-214|16211", "28832||3343|-464|63159", "29154||3635|-464|50623",
            "32210|Secrets of the Ancients|3084|-461|62081", "40651|Protected Treasures|2752|-211|59707", "46849||3628|-963|20973", "48293|Royal Prerogative|2673|-690|",
            "50279||2816|-461|32210", "50623|Stolen Authority|3765|-690|14166", "56570||4121|-464|18154", "56804|Expanded Designs|2548|-461|50279", "57157||3850|-1207|6151",
            "57669||4296|-690|20479", "59707||2404|-211|56804", "60900||4573|-214|20160", "62081||2941|-690|48293", "62361||3140|-211|40651",
            "62606|Efficient Arteries|3343|-1207|64039 65378", "63159|Training and Preparation|3343|-692|9667 18741 46849", "64039||3343|-1471|2270", "65378||3089|-1207|9471" };

        // order of the notables; the small node on the way is added in front of each
        static readonly string[] rush = { "63159", "20973", "6151", "13222", "40651", "56804", "50623", "16211", "18154", "20160", "20479", "62606", "14731", "2270", "9471", "1126", "32210", "48293" };
        static readonly string[] raw = { "63159", "62606", "2270", "14731", "50623", "1126", "20973", "6151", "13222", "9471", "40651", "56804", "16211", "18154", "20160", "20479", "32210", "48293" };

        static readonly Dictionary<string, string> why = new Dictionary<string, string>();

        static TreePlan()
        {
            foreach (string s in data)
            {
                string[] f = s.Split('|'); Node n = new Node(); n.Id = f[0]; n.Name = f[1]; n.X = int.Parse(f[2]); n.Y = int.Parse(f[3]);
                n.Big = f[1] != ""; n.Next = f[4].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); Nodes[n.Id] = n;
            }
            why["63159"] = "+1 poziom temple"; why["20973"] = "Sacrificial Regalia ze skarbca Atziri"; why["6151"] = "wybierz TEMPLE CURRENCY";
            why["13222"] = "15% szans na podwojenie waluty z temple"; why["40651"] = "więcej skrzyń i dropu w pokojach specjalnych"; why["56804"] = "2 pokoje specjalne po Architekcie";
            why["50623"] = "35% więcej medalionów"; why["16211"] = "beacon korumpuje rzadkiego lub unikalnego potwora"; why["18154"] = "więcej potworów przy beaconach"; why["20160"] = "20% szans na unikalnego Vaala";
            why["20479"] = "esencja na unikalnych z beaconów"; why["62606"] = "15% efektu pokoi z 4 sąsiadami"; why["14731"] = "10% efektu pokoi"; why["2270"] = "1% efektu za każdy typ pokoju";
            why["9471"] = "pokoje do tieru 4"; why["1126"] = "medalion Zantipi do puli"; why["32210"] = "tylko po drodze, dokłada zbędne pokoje"; why["48293"] = "15% pokoi specjalnych nie znika";
        }

        public static string Why(string id) { return why[id]; }

        public static bool Linked(string a, string b) { return Array.IndexOf(Nodes[a].Next, b) >= 0 || Array.IndexOf(Nodes[b].Next, a) >= 0; }

        /// <summary>All 36 node ids in the order to click them.</summary>
        public static List<string> Order(Mode m)
        {
            List<string> done = new List<string>(); done.Add("14255");
            foreach (string big in m == Mode.AtziriRush ? rush : raw)
            {
                if (!Touches(done, big))
                    foreach (string s in Nodes.Keys)
                        if (!Nodes[s].Big && !done.Contains(s) && Linked(s, big) && Touches(done, s)) { done.Add(s); break; }
                if (!Touches(done, big)) throw new InvalidOperationException("Tree order is broken at " + big);
                done.Add(big);
            }
            foreach (string s in Nodes.Keys) if (!done.Contains(s) && Touches(done, s)) done.Add(s);
            done.RemoveAt(0); return done;
        }
        static bool Touches(List<string> done, string id) { foreach (string d in done) if (Linked(d, id)) return true; return false; }

        // Atlas master: 4 of 12 nodes, poe2db 1.0
        public const string Master = "JADO";
        public static string[] MasterNodes(Mode m)
        {
            return new string[] {
                "Unexpected Missions|skorumpowana mapa ma 1 dodatkowy mod",
                "Partial Translations|0-40% mocniejsze mody tabletów",
                "Long Days|20% więcej szans na dodatkową mechanikę",
                m == Mode.AtziriRush ? "Untold Histories|35% więcej lineage supportów" : "Keen Appraisal|50% więcej przedmiotów Exceptional" };
        }
        public const string MasterNote = "Master działa na mapy, z których masz kryształy. Wpływ na samo temple jest niepotwierdzony.";
    }
}
