using System;

namespace RuneTD
{
    public static class Guild
    {
        public static readonly Builder[] Order={Builder.Mara,Builder.Warden,Builder.Oren,Builder.Fletch,Builder.Hag,Builder.Cantor};
        // Region IDs keep the original three gift masks in their original order.
        public static readonly Builder[] Origins={Builder.Mara,Builder.Oren,Builder.Hag,Builder.Warden,Builder.Fletch,Builder.Cantor};
        public static readonly int[] Angles={90,-30,-90,150,30,210};
        public static readonly string[] Regions={"Command + Precision","Precision + Attunement","Attunement","Command","Precision","Command + Attunement"};
        public static int Region(Builder b) => Array.IndexOf(Origins,b);
        public static readonly string[] Classes={"Mason","Surveyor","Warden","Fletcher","Hag","Cantor"};
        public static readonly string[] Titles={"Mara the Mason","Oren the Surveyor","Warden","Fletch","The Hag","Cantor"};
        public static readonly string[] Perks={
            "Block the first breach of each wave.",
            "Give all towers 0.5 m more reach.",
            "Give every tower 10 extra health.",
            "First shot each wave deals +4 damage.",
            "Fateweave repeats hits, heals and wards.\nTake half of incoming damage later.",
            "Every 3 seconds, restore 2 health\nto each surviving tower."
        };
        public static readonly string[] Replies={
            "I set those stones myself. That tunnel was sealed.\nWe should check the hoist.",
            "That stamp belongs to the upper survey crew.\nTheir shaft was empty last spring.",
            "Someone got through the night watch.\nI'll cover you to the next station.",
            "I know a shortcut past the old sluice.\nTake the cart. I'll go ahead.",
            "Hear that? A second heartbeat in the stone.\nFollow it back to the hoist.",
            "That note is coming from the upper galleries.\nThere's another seam up there."
        };
    }

    // The original twelve gift effects retain their save bits.
    public enum Gift { Hearth, Salve, Plate, Bastion, Reach, Volley, Draw, Powder, Kindle, Rhythm, Study, Inscription }

    public static class Grid
    {
        public static readonly string[] Names={"Hearth","Salve","Plate","Bastion","Far sight","Volley","Quick draw",
            "Powder","Kindle","Restoration","Study","Inscription"};
        public static readonly string[] Effects={"+6 tower health","+2 healing from Chime","+2 tower armor",
            "+10 Vanguard health and +1 hit for all towers","+0.24 m tower range","+2 damage on every fourth shot",
            "Fire 0.1 seconds sooner","+1 hit damage","25% increased damage over time",
            "25% increased healing","+1 XP per unit of useful contribution",
            "+2 hit damage with a Type rune"};
        public static bool Linked(int a,int b)
        {
            if (a>b) return Linked(b,a);
            if (a/4!=b/4) return false;
            return b==a+2;
        }

        public static bool Open(Builder who,int mask,int node)
        {
            if (node<0 || node>=Names.Length || (mask&(1<<node))!=0) return false;
            if (node/4==Guild.Region(who) && node%4<2) return true;
            for(int i=0;i<Names.Length;i++)
                if ((mask&(1<<i))!=0 && Linked(node,i)) return true;
            return false;
        }

        public static bool Connected(Builder who,int mask)
        {
            int reached=0, old;
            do
            {
                old=reached;
                for(int i=0;i<Names.Length;i++)
                    if ((mask&(1<<i))!=0 && Open(who,reached,i)) reached|=1<<i;
            } while (old!=reached);
            return reached==mask;
        }
    }

    public sealed partial class Mastery
    {
        public bool rescued;
        public int passives;
        public bool AwaitingPell => clears>0 && !rescued;
        public bool ClaimRescue(System.Func<bool> persist=null)
        {
            if (!AwaitingPell) return false;
            // The first recovered crystal is part of the one-time rescue reward.
            stock[(int)SupplyKind.Ink]++;
            stock[(int)SupplyKind.Pin]++;
            rescued=true;
            xp+=50;
            if (persist==null || persist()) return true;
            xp-=50;
            rescued=false;
            stock[(int)SupplyKind.Ink]--;
            stock[(int)SupplyKind.Pin]--;
            return false;
        }
        public int Spent
        {
            get
            {
                int count=0;
                for(int i=0;i<Grid.Names.Length;i++) if ((passives&(1<<i))!=0) count++;
                return count+(learned?.Length ?? 0);
            }
        }
        public bool Has(Gift gift) => (passives&(1<<(int)gift))!=0;
        public int Bonus(Gift gift,int amount=1) => Has(gift) ? amount : 0;
        public int Insight => insight+Bonus(Gift.Study);
        public int Fourth => force+Bonus(Gift.Volley,2);
        public bool Learn(Builder who,int node,Func<bool> save=null,Aptitude choice=Aptitude.Command)
        {
            if (ticket.Active || Points<=0 || !Available(who,node)) return false;
            bool road=Atlas.Nodes[node].Stat==Focus.Travel;
            if (road && (uint)choice>2) return false;
            int previous=passives;
            var previousRoads=roads;
            if (road)
            {
                Array.Resize(ref roads,(roads?.Length ?? 0)+1);
                roads[roads.Length-1]=choice;
            }
            int[] old=learned;
            if (node<12) passives|=1<<node;
            else
            {
                Array.Resize(ref learned,(learned?.Length ?? 0)+1);
                learned[learned.Length-1]=node;
            }
            bool ok=false;
            try { return ok=save==null || save(); }
            finally
            {
                if (!ok) { passives=previous; learned=old; roads=previousRoads; }
            }
        }
    }
}
