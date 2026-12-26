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
            why["63159"] = "+1 temple area level"; why["20973"] = "Sacrificial Regalia from Atziri's Vault"; why["6151"] = "choose TEMPLE CURRENCY";
            why["13222"] = "15% chance to duplicate temple currency"; why["40651"] = "extra chests or drops in restricted rooms"; why["56804"] = "2 restricted rooms after the Architect";
            why["50623"] = "35% more medallions"; why["16211"] = "beacons corrupt a rare or unique monster"; why["18154"] = "more monsters at beacons"; why["20160"] = "20% chance of a Vaal unique monster";
            why["20479"] = "essence mod on beacon uniques"; why["62606"] = "15% effect of rooms with 4 neighbours"; why["14731"] = "10% room effect"; why["2270"] = "1% effect per different room";
            why["9471"] = "rooms up to tier 4"; why["1126"] = "adds Zantipi's Medallion to the pool"; why["32210"] = "only on the way, adds clutter rooms"; why["48293"] = "15% of restricted rooms survive";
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
                "Unexpected Missions|corrupted waystones: 1 extra map modifier",
                "Partial Translations|0-40% stronger tablet modifiers",
                "Long Days|20% more chance of extra content",
                m == Mode.AtziriRush ? "Untold Histories|35% more lineage supports" : "Keen Appraisal|50% more exceptional items" };
        }
        // Temple level 81. GGG only says that the level comes from the areas where the crystals were collected; the rest is player reports.
        public const string LevelLine = "Level 81: crystals from level 80+ maps, enter from the Vaal Ruins on the Atlas. Details: Alt+G";
        public static readonly string[] Level = {
            "Crystals|only from level 80+ maps: T15 irradiated or T16",
            "Older crystals|spend them first, down to 0",
            "Entrance|Vaal Ruins on the Atlas, not a map portal or waypoint",
            "Atlas tree|Training and Preparation (point 2)" };
        public const string LevelNote = "Check the monster level once you are inside. If it shows 80, use crystals from level 81 maps (T16 irradiated). Based on player reports.";
        public const string MasterNote = "The master works on the maps that give you crystals. Its effect inside the temple is unconfirmed.";
    }
}
