using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Contract { Rescue, Hoist, Sluice, Foundry, Spillway, Vault }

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
             id==Contract.Foundry && Progress(Contract.Sluice)?.runs>0 ||
             id==Contract.Spillway && Progress(Contract.Foundry)?.runs>0 ||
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
        public string Location => Drill ? "Threat practice" : Mission==Contract.Spillway ? "Jade Spillway" :
            Mission==Contract.Vault ? "Sealed Vault" : Mission==Contract.Foundry ? "Ash Foundry" : Mission==Contract.Sluice ? "Lower Sluice" : Returning ? "East Hoist" : "Glowstone Mine";
        public int BuilderXP { get; private set; }
        public Point Cart => Map.Road[Reversed ? 0 : 12];

        // Resuming starts with an empty field. Clear rewards remain tied to the
        // individual contract and cycle even if the player visits another map.
        void SettleWave()
        {
            if (Drill) return;
            var record=Mastery.Progress(Mission);
            int paid=Returning ? record?.paid ?? 0 : Mastery.paidThrough;
            int completed=Returning ? record?.runs ?? 0 : Mastery.clears;
            if (Wave<=paid || completed!=cycle)
            {
                Drops.Pending.Clear();
                Reward="Already collected on an earlier visit";
                return;
            }
            Reward=Drops.Bank(Pack,Wave);
            if (Mission==Contract.Foundry)
            {
                string supply=Mastery.Supply(Wave);
                Reward=Reward.Length>0 ? supply+"   ·   "+Reward : supply;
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

        Crawler Spawn()
        {
            bool boss=BossWave && Spawned==Size-1;
            int hp=Drill ? 23 : boss ? 86 : Wave<=2 ? 8 : Wave==3 ? 10 : 15+2*(Wave-4);
            Attack attack=Drill ? (Spawned%2==0 ? Attack.Slash : Attack.Spit) :
                boss || (Wave>=7 && Spawned%5==2) ? Attack.Spit :
                Wave>=4 && Spawned%3==0 ? Attack.Slash : Attack.None;
            bool sapper=Returning && !boss && Spawned%(Mission==Contract.Sluice ? 3 : 4)==2;
            if (Returning)
            {
                hp=boss ? (Wave==5 ? 62 : 104) : 13+Wave*2+(sapper ? 4 : 0);
                if (Mission==Contract.Sluice) hp+=boss ? 26 : 4;
                if (Mission==Contract.Foundry) hp+=boss ? 40 : 8;
                if (Mission==Contract.Spillway) hp+=boss ? 45 : 10;
                if (Mission==Contract.Vault) hp+=boss ? 62 : 13;
                attack=boss || sapper ? Attack.Spit : Spawned%3==0 ? Attack.Slash : Attack.None;
            }
            return new Crawler { Map=Map,Health=hp,MaxHealth=hp,Number=Spawned+1,Boss=boss,Reverse=Reversed,
                Sapper=sapper,Attack=attack,Hateful=Drill || Wave>=8 || sapper || boss };
        }
    }
}
