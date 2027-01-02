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
        public bool returnedCargo;
        public bool HasLedger => Progress(Contract.Spillway)?.runs>0;
        public bool DefeatedCollector => Progress(Contract.Vault)?.runs>0;
        public bool NeedsTraining => HasLedger && discipline==Discipline.None;
        public bool NeedsEnding => DefeatedCollector && !returnedCargo;
        public bool ExpeditionsUnlocked => returnedCargo && DefeatedCollector;
        public bool Has(Discipline path) => discipline==path;

        public bool ValidQuests(Builder who)
        {
            if ((uint)hunt>(uint)Job.Paid || (uint)salvage>(uint)Job.Paid ||
                !rescued && (hunt!=0 || salvage!=0) || (uint)rats>RatGoal ||
                hunt==0 && rats!=0 || (hunt>=Job.Ready)!=(rats==RatGoal) ||
                salvage>=Job.Ready && !Cleared(Contract.Foundry)) return false;
            if (discipline!=Discipline.None && (!HasLedger ||
                discipline!=Quests.Path(who,0) && discipline!=Quests.Path(who,1))) return false;
            return !returnedCargo || DefeatedCollector && !NeedsTraining;
        }

        public bool Specialize(Builder who,int side)
        {
            if (!NeedsTraining || (uint)side>=2 || !Enum.IsDefined(typeof(Builder),who)) return false;
            discipline=Quests.Path(who,side);
            return true;
        }

        public bool ReturnCargo()
        {
            if (NeedsTraining || !NeedsEnding) return false;
            returnedCargo=true;
            return true;
        }
    }
}
