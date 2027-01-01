namespace RuneTD
{
    public static class Zones
    {
        // Coordinates match the 1280 x 640 painting below the 64 px mission strip.
        public static readonly Battlefield Spillway=new Battlefield("Spillway",new[] {
            new Point(58,370),new Point(160,410),new Point(255,460),new Point(360,487),
            new Point(460,479),new Point(550,448),new Point(640,394),new Point(728,342),
            new Point(821,294),new Point(917,275),new Point(1013,291),new Point(1114,328),new Point(1218,355)
        },new[] {
            new[] {new Point(211,291),new Point(278,249),new Point(430,239),new Point(496,283),
                new Point(470,381),new Point(327,401),new Point(231,364)},
            new[] {new Point(734,451),new Point(813,391),new Point(982,382),new Point(1048,449),
                new Point(1011,506),new Point(845,538),new Point(751,512)}
        },Hazard.Surge);

        public static readonly Battlefield Vault=new Battlefield("Vault",new[] {
            new Point(58,315),new Point(149,370),new Point(241,431),new Point(334,474),
            new Point(433,503),new Point(535,516),new Point(640,522),new Point(745,516),
            new Point(847,503),new Point(946,474),new Point(1039,431),new Point(1131,370),new Point(1222,315)
        },new[] {
            new[] {new Point(264,270),new Point(312,241),new Point(467,251),new Point(530,316),
                new Point(501,416),new Point(376,404),new Point(279,345)},
            new[] {new Point(750,316),new Point(813,251),new Point(968,241),new Point(1016,270),
                new Point(1001,345),new Point(904,404),new Point(779,416)}
        },Hazard.Eclipse);

        public static Battlefield For(Contract id) => id==Contract.Spillway ? Spillway :
            id==Contract.Vault ? Vault : MineMap.Layout;
    }

    public sealed partial class MineDefense
    {
        public readonly Battlefield Map;
        public int CycleTicks => Map.Danger==Hazard.Surge ? 60 : 80;
        public int CalmTicks => Map.Danger==Hazard.Surge ? 40 : 50;
        public bool HazardActive => Map.Danger!=Hazard.None && Phase==Phase.Fight && Clock%CycleTicks>=CalmTicks;
        public int UntilChange => (HazardActive ? CycleTicks : CalmTicks)-Clock%CycleTicks;
        public bool Surging => HazardActive && Map.Danger==Hazard.Surge;
        public bool Eclipsed => HazardActive && Map.Danger==Hazard.Eclipse;

        int RangeAdjustment(TowerItem t) => Eclipsed && Line.SlotOf(t.id)>=0 &&
            Record(t.id).Surface==Surface.Ridge ? -50 : 0;
    }
}
