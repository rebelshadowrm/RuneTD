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
