namespace RuneTD
{
    public readonly struct EnemyMove
    {
        public readonly string Name;
        public readonly Attack Kind;
        public readonly Element Type;
        public readonly int Power;
        public readonly bool Hateful;
        public EnemyMove(string name,Attack kind,int power,Element type=Element.Physical,bool hateful=false)
        {
            Name=name; Kind=kind; Power=power; Type=type; Hateful=hateful;
        }
    }

    // Rank two opens with a signature move. Rank three adds a second
    // technique after a basic attack. All three share the same creature art.
    public sealed class Moveset
    {
        public readonly EnemyMove Basic, Signature, Advanced;
        public Moveset(EnemyMove basic,EnemyMove signature,EnemyMove advanced)
        {
            Basic=basic; Signature=signature; Advanced=advanced;
        }
        public EnemyMove Next(int rank,int used) => rank>=3 && used==2 ? Advanced :
            rank>=2 && used==0 ? Signature : Basic;
    }

    public sealed partial class Crawler
    {
        public string MoveName => Move.Name ?? Attack.ToString();
        public int RankLevel {get; private set;}
        public Moveset Moves {get; private set;}
        public EnemyMove Move {get; private set;}
        public int AttackLimit => RankLevel>=3 ? 4 : Moves!=null && !RangedBody ? 1 : 2;
        public bool RangedBody, Elite;
        public void Arm(Moveset moves,int rank)
        {
            Moves=moves;
            RankLevel=rank;
            ReadyMove();
        }
        internal void ReadyMove()
        {
            if (Moves==null) return;
            Move=Moves.Next(RankLevel,Attacks);
            Attack=Move.Kind;
            Element=Move.Type;
            Hateful=Move.Hateful;
        }
    }

    public sealed partial class Habitat
    {
        public readonly Moveset Melee, Shooter, Leader;
        static EnemyMove Claw(string name,int n,Element type=Element.Physical,bool split=false) =>
            new EnemyMove(name,Attack.Slash,n,type,split);
        static EnemyMove Shot(string name,int n,Element type=Element.Physical,bool split=false) =>
            new EnemyMove(name,Attack.Spit,n,type,split);

        static readonly Habitat[] pools={
            new Habitat(Contract.Rescue,"Stag beetle","Amber beetle",Element.Physical,0,Contract.Spillway,
                new Moveset(Claw("Nip",3),Claw("Pincer crush",6),Claw("Horn sweep",9,split:true)),
                new Moveset(Shot("Grit",4),Shot("Stone spray",6,split:true),Shot("Amber splinters",9,split:true)),
                new Moveset(Shot("Rock toss",8),Shot("Cave-in",10,split:true),Shot("Crystal burst",14,split:true))),
            new Habitat(Contract.Hoist,"Iron rat","Cinder rat",Element.Fire,5,Contract.Foundry,
                new Moveset(Claw("Gnaw",3),Claw("Rail bite",4),Claw("Tail sweep",8,split:true)),
                new Moveset(Shot("Scrap",4),Shot("Hot coal",5,Element.Fire),Shot("Ember fan",9,Element.Fire,true)),
                new Moveset(Shot("Rivet",7),Shot("Chain lash",9,split:true),Shot("Slag rain",13,Element.Fire,true))),
            new Habitat(Contract.Sluice,"River newt","Spray newt",Element.Ice,10,Contract.Vault,
                new Moveset(Claw("Bite",4),Claw("Tail slap",6),Claw("Frost crest",9,Element.Ice,true)),
                new Moveset(Shot("Water jet",5),Shot("Sluice blast",7),Shot("Ice needles",10,Element.Ice,true)),
                new Moveset(Shot("Undertow",7),Shot("Gate surge",10,split:true),Shot("Glacial flood",13,Element.Ice,true))),
            new Habitat(Contract.Foundry,"Coal skink","Kiln snail",Element.Fire,12,Contract.Sluice,
                new Moveset(Claw("Bite",5),Claw("Hot scales",7,Element.Fire),Claw("Cinder tail",10,Element.Fire,true)),
                new Moveset(Shot("Molten spit",6,Element.Fire),Shot("Lava bubble",8,Element.Fire),Shot("Slag spray",11,Element.Fire,true)),
                new Moveset(Shot("Iron shot",8),Shot("Furnace blast",11,Element.Fire,true),Shot("Shrapnel",15,split:true))),
            new Habitat(Contract.Spillway,"Jade frog","Storm heron",Element.Lightning,15,Contract.Foundry,
                new Moveset(Claw("Snap",5),Claw("Tongue lash",7),Claw("Body slam",11,split:true)),
                new Moveset(Shot("Reed dart",6),Shot("Storm call",9,Element.Lightning),Shot("Forked bolt",12,Element.Lightning,true)),
                new Moveset(Shot("Boulder",9),Shot("Lock surge",12,split:true),Shot("Thunderhead",16,Element.Lightning,true))),
            new Habitat(Contract.Vault,"Gem spider","Veil wisp",Element.Mystic,5,Contract.Spillway,
                new Moveset(Claw("Fangs",6),Claw("Veil bite",9,Element.Mystic),Claw("Silk snare",12,split:true)),
                new Moveset(Shot("Glimmer",8,Element.Mystic),Shot("Veil rend",11,Element.Mystic),Shot("Soul split",14,Element.Mystic,true)),
                new Moveset(Shot("Shard",9),Shot("Unbinding",15,Element.Mystic,true),Shot("Vault collapse",17,split:true)))
        };
    }
}
