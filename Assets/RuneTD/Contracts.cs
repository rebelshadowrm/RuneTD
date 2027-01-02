using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Contract { Rescue, Hoist, Sluice, Foundry, Spillway, Vault }

    // Index by contract in both free and paid play. Only an explicit migration
    // can replace native ranged slots. The host keeps its bosses and wave budget.
    public sealed partial class Habitat
    {
        public readonly Contract Site, Guest;
        public readonly string Ground, Ranged;
        public readonly Element Affinity;
        public readonly int Resistance;

        Habitat(Contract site,string ground,string ranged,Element affinity,int resistance,Contract guest,
            Moveset melee,Moveset shooter,Moveset leader)
        {
            Site=site; Ground=ground; Ranged=ranged; Affinity=affinity;
            Melee=melee; Shooter=shooter; Leader=leader; Resistance=resistance; Guest=guest;
        }

        public static Habitat For(Contract site) => pools[(int)site];
        public string Summary => Ground+" + "+Ranged+
            (Resistance==0 ? "   ·   Physical" : $"   ·   {Resistance}% {Affinity} resist");
        public string Visitors => For(Guest).Ranged+"   ·   "+For(Guest).Shooter.Signature.Type;
    }

    [Serializable]
    public sealed class ContractRecord
    {
        public Contract contract;
        public int runs, paid;
    }

    public sealed partial class Mastery
    {
        public List<ContractRecord> contracts=new List<ContractRecord>();
        public ContractRecord Progress(Contract id) => contracts.Find(p=>p!=null && p.contract==id);
        public bool CanEnter(Contract id) => id==Contract.Rescue || rescued &&
            (id==Contract.Hoist || id==Contract.Sluice && Progress(Contract.Hoist)?.runs>0 ||
             id==Contract.Foundry && Cleared(Contract.Hoist) ||
             id==Contract.Spillway && Cleared(Contract.Sluice) && Cleared(Contract.Foundry) ||
             id==Contract.Vault && Progress(Contract.Spillway)?.runs>0);

        public bool ValidContracts()
        {
            if (contracts==null) return false;
            var ids=new HashSet<Contract>();
            foreach (var p in contracts)
                if (p==null || p.contract==Contract.Rescue || !CanEnter(p.contract) || !ids.Add(p.contract) ||
                    p.runs<0 || p.paid<0 || p.paid>=MineDefense.LastWave) return false;
            return true;
        }
    }

    public sealed partial class MineDefense
    {
        public readonly Contract Mission;
        readonly int cycle;
        public bool Returning => Mission!=Contract.Rescue;
        public bool Reversed => Mission==Contract.Hoist || Mission==Contract.Foundry || Mission==Contract.Vault;
        public bool BossWave => !Drill && (Wave==LastWave || (Returning && Wave==5));
        public string BossName => Mission==Contract.Vault ? (Wave==5 ? "Key Warden" : "The Collector") :
            Mission==Contract.Spillway ? (Wave==5 ? "Mossback" : "Lockbreaker") :
            Mission==Contract.Foundry ? (Wave==5 ? "Kiln Drake" : "Slag King") :
            Mission==Contract.Sluice ? (Wave==5 ? "Flood Eater" : "Gatekeeper") : !Returning ? "Quarry King" : Wave==5 ? "Chainbreaker" : "Iron Maw";
        public string Location => Drill ? "Threat practice" : Survey.Names[(int)Mission];
        public int BuilderXP { get; private set; }
        public Point Cart => Map.Road[Reversed ? 0 : 12];

        // Resuming starts with an empty field. Clear rewards remain tied to the
        // individual contract and cycle even if the player visits another map.
        public int WaveGold { get; private set; }
        void BankGold()
        {
            WaveGold=(Kills+4)/5;
            Mastery.tradeBalance+=WaveGold;
        }

        void SettleWave()
        {
            if (Drill) return;
            if (Paid) { SettleSurvey(); return; }
            var record=Mastery.Progress(Mission);
            int paid=Returning ? record?.paid ?? 0 : Mastery.paidThrough;
            int completed=Returning ? record?.runs ?? 0 : Mastery.clears;
            if (Wave<=paid || completed!=cycle)
            {
                Drops.Pending.Clear();
                Reward="Already collected on an earlier visit";
                return;
            }
            BankGold();
            Mastery.CreditBounties(Mission,ratKills,Wave==LastWave);
            Reward=Drops.Bank(Pack,Wave);
            if (Mission==Contract.Foundry)
            {
                string supply=Mastery.Supply(Wave);
                Reward=Reward.Length>0 ? supply+"   ·   "+Reward : supply;
            }
            if (Wave==LastWave && (Returning || Mastery.rescued))
            {
                Mastery.crystals++;
                Reward="Raw glowstone   ·   "+Reward;
            }
            if (Returning)
            {
                if (record==null)
                {
                    record=new ContractRecord { contract=Mission };
                    Mastery.contracts.Add(record);
                }
                BuilderXP=BossWave ? 10 : 5;
                Mastery.xp+=BuilderXP;
                record.paid=Wave;
                if (Wave==LastWave) { record.paid=0; record.runs++; }
            }
            else
            {
                Mastery.paidThrough=Wave;
                if (Wave==LastWave) { Mastery.clears++; Mastery.paidThrough=0; }
            }
        }

        public int CreatureRank => Paid ? (Route.Tier>=2 ? 3 : 2) :
            Mission==Contract.Rescue || Mission==Contract.Hoist && Wave<=2 ? 1 :
            Mission>=Contract.Sluice && Wave>=6 ? 3 : 2;

        internal Crawler Spawn()
        {
            var role=Drill ? SpawnRole.Ground : Plan.At(Wave,Spawned);
            bool boss=role==SpawnRole.Leader;
            int hp=Drill ? 23 : boss ? 86 : Wave<=2 ? 8 : Wave==3 ? 10 : 15+2*(Wave-4);
            bool ranged=Drill ? Spawned%2==1 : boss || role==SpawnRole.Shooter || role==SpawnRole.Visitor;
            bool sapper=Returning && role==SpawnRole.Shooter;
            if (Returning)
            {
                hp=boss ? (Wave==5 ? 62 : 104) : 13+Wave*2+(sapper ? 4 : 0);
                if (Mission==Contract.Sluice) hp+=boss ? 26 : 4;
                if (Mission==Contract.Foundry)
                {
                    // A party arriving straight from the Hoist has neither the
                    // guaranteed Chime nor the Sluice's Payload support.
                    bool early=!Paid && !Mastery.Cleared(Contract.Sluice);
                    if (early && boss) hp=Wave==5 ? 48 : 90;
                    else if (!early) hp+=boss ? 40 : 8;
                }
                if (Mission==Contract.Spillway) hp+=boss ? 45 : 10;
                if (Mission==Contract.Vault) hp+=boss ? 62 : 13;
                if (role==SpawnRole.Visitor && (Mission!=Contract.Sluice || Spawned%3==2)) hp+=4;
            }
            var habitat=Habitat.For(Mission);
            if (role==SpawnRole.Visitor)
            {
                habitat=Habitat.For(habitat.Guest);
                sapper=true;
            }
            if (role==SpawnRole.Elite) hp*=2;
            var enemy=new Crawler { Map=Map, Habitat=habitat, Elite=role==SpawnRole.Elite,
                Health=hp,MaxHealth=hp,Number=Spawned+1,Boss=boss,Reverse=Reversed,
                Sapper=sapper,RangedBody=ranged,Attack=ranged ? Attack.Spit : Attack.Slash,Hateful=Drill };
            if (!Drill) enemy.Arm(boss ? habitat.Leader : ranged ? habitat.Shooter : habitat.Melee,CreatureRank);
            Scale(enemy);
            return enemy;
        }
    }
}
