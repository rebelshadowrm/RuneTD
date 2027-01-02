using System;

namespace RuneTD
{
    [Flags]
    public enum Risk { None=0, Reach=1, Fury=2, Migration=4 }

    public readonly struct Survey
    {
        public readonly Contract Site;
        public readonly int Tier;
        public readonly Risk Risks;
        public const int MaxTier=3;
        public static readonly string[] Names={"Glowstone Mine","East Hoist","Lower Sluice","Ash Foundry","Jade Spillway","Sealed Vault"};
        public Survey(Contract site,int tier,Risk risks) { Site=site; Tier=tier; Risks=risks; }
        public bool Valid => (uint)Site<Names.Length && Tier>=1 && Tier<=MaxTier && (uint)Risks<=7;
        public bool Has(Risk mod) => (Risks&mod)!=0;
        public int Bonus => (Has(Risk.Reach) ? 1 : 0)+(Has(Risk.Fury) ? 1 : 0)+(Has(Risk.Migration) ? 1 : 0);
        public int HealthPercent => Tier*15;
        public int Prize => Tier+1+Bonus;
        public int Experience => 25*Tier+10*Bonus;
        public int ItemLevel => 3+2*Tier+Bonus;
        public string Warning => Site==Contract.Vault ? "Eclipse reduces ridge range by 1 m." :
            Site==Contract.Spillway ? "Surges speed up enemies by 50%." :
            Site==Contract.Rescue ? "Boss on wave 10." : "Bosses on waves 5 and 10.";
    }

    public sealed partial class Mastery
    {
        public int highestTier;
        public int OpenTier => Math.Min(Survey.MaxTier,highestTier+1);
        public bool ValidSurveys() => highestTier==0 || ExpeditionsUnlocked && highestTier>=1 && highestTier<=Survey.MaxTier;
        public int Scrap => stock[(int)SupplyKind.Scrap];
        public bool Cleared(Contract id) => id==Contract.Rescue ? rescued : Progress(id)?.runs>0;

        public string Refusal(Survey route)
        {
            if (!route.Valid || !ExpeditionsUnlocked || !Cleared(route.Site)) return "Complete this contract first.";
            if (ticket.Active) return "Finish the current expedition first.";
            if (route.Tier>OpenTier) return "Clear the previous tier first.";
            if (Scrap<route.Tier) return "Earn Grit in Ash Foundry.";
            return null;
        }
    }

    public sealed partial class Crawler
    {
        public Risk Risks;
        public int ExtraReach => (Risks&Risk.Reach)!=0 ? 50 : 0;
        public int ExtraDamage => (Risks&Risk.Fury)!=0 ? 4 : 0;
    }

    public sealed partial class MineDefense
    {
        public Survey Route { get; private set; }
        public bool Paid => Route.Valid;
        public bool RetrySpent { get; private set; }
        public bool Exhausted { get; private set; }
        public bool Closed => Finished || Exhausted;
        public string Summary => Exhausted ? $"Defeat on wave {Wave}. No retries left.\nThe entry fee is spent. Your gear stays with you." :
            Cargo==0 ? "One retry left for the entire expedition.\nRetry this wave for free with your previous tower XP." :
            Finished ? Reward : $"Tier {Route.Tier}    ·    {Route.Prize} Grit and a rare Arrow on victory\n"+
                (RetrySpent ? "No retries left." : "One retry left for this expedition.");

        // Seed zero belongs to old tickets. Their wave order remains authored.
        static WavePlan SurveyPlan(Ticket t) =>
            new WavePlan(t.site,t.seed,20*t.tier,t.Route.Has(Risk.Migration));

        public static MineDefense Book(Builder who,Mastery m,Survey route,Func<bool> save)
        {
            if (m.Refusal(route)!=null || save==null) return null;
            var previous=m.ticket;
            int seed=previous.seed==int.MaxValue ? 1 : previous.seed+1;
            m.ticket=new Ticket {seed=seed,site=route.Site,tier=route.Tier,risks=route.Risks,wave=1,state=Outcome.Ready};
            var game=new MineDefense(who,m,false,route.Site) { Route=route, Plan=SurveyPlan(m.ticket), ticket=m.ticket, persist=save };
            m.stock[(int)SupplyKind.Scrap]-=route.Tier;
            if (save()) return game;
            m.ticket=previous;
            m.stock[(int)SupplyKind.Scrap]+=route.Tier;
            return null;
        }

        void SettleSurvey()
        {
            if (Mastery.ticket!=ticket) return;
            BankGold();
            bool final=Wave==LastWave;
            ticket=Mastery.ticket=Snapshot(final ? Wave : Wave+1,final ? Outcome.Victory : Outcome.Ready);
            if (!final) return;
            Mastery.GrantSupply((int)SupplyKind.Scrap,Route.Prize);
            Mastery.xp+=Route.Experience;
            Mastery.highestTier=Math.Max(Mastery.highestTier,Route.Tier);
            bool full=!Inventory.Fits(Pack.LooseTowers+1,Pack.LooseRunes+Pack.Stacks);
            var item=(full ? Mastery.sorted : Pack).Add(TowerBase.Arrow,Route.ItemLevel);
            Forge.RollDrop(item,3);
            Reward=$"Tier {Route.Tier} clear    ·    +{Route.Experience} XP    ·    +{Route.Prize} Grit    ·    Rare {item.Name}{(full ? " to stash" : "")}\n"+
                (Route.Tier<Survey.MaxTier ? $"Tier {Route.Tier+1} available at every site." : "Highest tier cleared. Every site is open.");
        }

        internal void Scale(Crawler enemy)
        {
            if (!Paid) return;
            enemy.Risks=Route.Risks;
            enemy.Health=enemy.MaxHealth=(enemy.MaxHealth*(100+Route.HealthPercent)+99)/100;
        }
    }
}
