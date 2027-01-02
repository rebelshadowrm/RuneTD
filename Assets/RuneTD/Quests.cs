using System;

namespace RuneTD
{
    public enum Discipline
    {
        None, Stonework, Shatter, Watch, Crossfire, Bulwark, Rally, FirstFlight, Fork,
        Blight, Mending, Hymn, Chorus
    }

    public static class Quests
    {
        public static Discipline Path(Builder who,int side) => (Discipline)(1+(int)who*2+side);

        public static string Title(Discipline path) => path==Discipline.FirstFlight ? "First flight" : path.ToString();

        public static string Lesson(Discipline path)
        {
            switch (path)
            {
                case Discipline.Stonework: return "All towers gain 16 health.";
                case Discipline.Shatter: return "Cannon gains 1.2 m of splash radius.";
                case Discipline.Watch: return "All towers gain another 0.6 m of range.";
                case Discipline.Crossfire: return "Every fourth shot deals 8 more damage.";
                case Discipline.Bulwark: return "All towers gain 8 armor against physical hits.";
                case Discipline.Rally: return "Vanguard pulses twice as often and gains 30 health.";
                case Discipline.FirstFlight: return "The first shot of each wave deals 15 more damage.";
                case Discipline.Fork: return "Every Arrow gains one primary bounce.";
                case Discipline.Blight: return "Hag damage echoes deal 2 more per tick.";
                case Discipline.Mending: return "Hag healing and shield echoes triple in strength.";
                case Discipline.Hymn: return "Restore 5 health per chime instead of 2.";
                case Discipline.Chorus: return "Chime adds 5 ward to an unwarded ally.";
                default: return "";
            }
        }
    }

    public sealed partial class Mastery
    {
        public enum Job { Unclaimed, Accepted, Ready, Paid }
        public const int RatGoal=15;
        public Job hunt, salvage;
        public int rats, trackedQuest;

        // Only called when a campaign wave banks its rewards for the first time.
        internal void CreditBounties(Contract site,int kills,bool final)
        {
            if (site==Contract.Hoist && hunt==Job.Accepted)
            {
                rats=Math.Min(RatGoal,rats+kills);
                if (rats==RatGoal) hunt=Job.Ready;
            }
            if (final && site==Contract.Foundry && salvage==Job.Accepted) salvage=Job.Ready;
        }

        public bool TakeJob(bool iron,Func<bool> save)
        {
            if (!rescued || ticket.Active || save==null) return false;
            ref Job job=ref (iron ? ref hunt : ref salvage);
            var prior=job;
            if (prior==Job.Unclaimed) job=Job.Accepted;
            else if (prior==Job.Ready)
            {
                job=Job.Paid;
                if (iron) crystals++;
                else xp+=50;
            }
            else return false;
            bool saved=false;
            try { return saved=save(); }
            finally
            {
                if (!saved)
                {
                    job=prior;
                    if (prior==Job.Ready)
                    {
                        if (iron) crystals--;
                        else xp-=50;
                    }
                }
            }
        }

        public Discipline discipline;
        public bool returnedCargo, readLedger;
        public int ascent;
        public int AscentPoints
        {
            get
            {
                int free=ExpeditionsUnlocked ? 2 : 0;
                for(int bits=ascent;bits!=0;bits&=bits-1) free--;
                return free;
            }
        }

        // Two class vows. Each vow opens a pair of trails.
        public static readonly int[] Parent={-1,0,0,1,2,3,4};
        static readonly Focus[] vows={Focus.Life,Focus.Area,Focus.Range,Focus.Volley,Focus.Armor,Focus.Guard,
            Focus.Speed,Focus.Arrows,Focus.Periodic,Focus.Healing,Focus.Healing,Focus.Chime};
        public static Focus AscStat(Discipline path,int rank)
        {
            if (rank==2 || rank==4) return path==Discipline.Stonework ? Focus.Armor : Focus.Life;
            if (rank==6) return Focus.Evasion;
            if (rank==5) return Focus.Damage;
            return vows[(int)path-1];
        }

        public static int AscAmount(Focus stat,int rank)
        {
            if (stat==Focus.Volley) return 4;
            if (stat==Focus.Range) return 10;
            return rank>2 ? 30 : 18;
        }

        public bool AscKnown(int id) => (uint)id<14 && (ascent & 1<<id)!=0;
        public bool AscOpen(int id)
        {
            if ((uint)id>=14 || AscKnown(id) || !ExpeditionsUnlocked) return false;
            int parent=Parent[id%7];
            return parent<0 ? discipline==Discipline.None : AscKnown(id/7*7+parent);
        }

        public void MigrateVows(Builder role)
        {
            if (discipline==Discipline.None) return;
            if (discipline!=Quests.Path(role,0) && discipline!=Quests.Path(role,1)) return;
            readLedger=true;
            if (!returnedCargo) discipline=Discipline.None;
            else ascent=discipline==Quests.Path(role,0) ? 1 : 128;
        }

        public string Ascend(Builder who,int id,Func<bool> save)
        {
            if ((uint)who>=Guild.Classes.Length || ticket.Active || (uint)id>=14 || !ExpeditionsUnlocked) return "Unavailable";
            bool refund=AscKnown(id);
            if (refund && Coins<RefundPrice) return "Not enough gold";
            if (!refund && (!AscOpen(id) || AscentPoints<1)) return "Unavailable";
            var old=discipline;
            int before=ascent, balance=tradeBalance;
            if (refund) tradeBalance-=RefundPrice;
            ascent^=1<<id;
            if (id%7==0) discipline=refund ? Discipline.None : Quests.Path(who,id/7);
            bool saved=false;
            try
            {
                if (!ValidQuests(who)) return "Other passives depend on this path";
                saved=save();
                return saved ? null : "Could not save";
            }
            finally
            {
                if (!saved) { discipline=old; ascent=before; tradeBalance=balance; }
            }
        }

        public bool HasLedger => Progress(Contract.Spillway)?.runs>0;
        public bool DefeatedCollector => Progress(Contract.Vault)?.runs>0;
        public bool NeedsTraining => HasLedger && !readLedger && !DefeatedCollector;
        public bool NeedsEnding => DefeatedCollector && !returnedCargo;
        public bool ExpeditionsUnlocked => returnedCargo && DefeatedCollector;
        public bool Has(Discipline path) => discipline==path;

        public bool ValidQuests(Builder who)
        {
            if ((uint)hunt>(uint)Job.Paid || (uint)salvage>(uint)Job.Paid ||
                !rescued && (hunt!=0 || salvage!=0) || (uint)rats>RatGoal ||
                hunt==0 && rats!=0 || (hunt>=Job.Ready)!=(rats==RatGoal) ||
                salvage>=Job.Ready && !Cleared(Contract.Foundry)) return false;
            if (returnedCargo && !DefeatedCollector || readLedger && !HasLedger ||
                (uint)ascent>=16384 || AscentPoints<0) return false;
            if (ascent==0) return discipline==Discipline.None;
            if (!HasLedger || AscKnown(0)==AscKnown(7) || discipline!=Quests.Path(who,AscKnown(0) ? 0 : 1)) return false;
            for(int i=0;i<14;i++)
                if (i%7!=0 && AscKnown(i) && !AscKnown(i/7*7+Parent[i%7])) return false;
            return true;
        }

        public bool Specialize(Builder who,int side) => (uint)side<2 && discipline==Discipline.None && Ascend(who,side*7,()=>true)==null;

        public bool ReturnCargo()
        {
            if (NeedsTraining || !NeedsEnding) return false;
            returnedCargo=true;
            return true;
        }
    }
}
