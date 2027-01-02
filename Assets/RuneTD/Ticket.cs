using System;
using System.Collections.Generic;

namespace RuneTD
{
    public enum Outcome { None, Ready, Retry, Defeat, Victory }

    [Serializable]
    public sealed class TowerMark
    {
        public string id;
        public int slot, xp, mask, damage, kills, aid, taken;
        public float x,y;
        public Point Position => new Point(x,y);
    }

    [Serializable]
    public sealed class Ticket
    {
        public Outcome state;
        public Contract site;
        public Risk risks;
        public int tier, wave, seed;
        public bool spent;
        public List<TowerMark> marks=new List<TowerMark>();
        public List<CombatSlice> history=new List<CombatSlice>();
        public Survey Route => new Survey(site,tier,risks);
        public bool Active => state==Outcome.Ready || state==Outcome.Retry;
        public bool Valid(Mastery m)
        {
            if (marks==null || (uint)state>(uint)Outcome.Victory) return false;
            if (state==Outcome.None) return marks.Count==0;
            if (!Route.Valid || !m.ExpeditionsUnlocked || !m.Cleared(site) || tier>m.OpenTier ||
                wave<1 || wave>MineDefense.LastWave || state==Outcome.Retry && spent ||
                state==Outcome.Defeat && !spent || state==Outcome.Victory && (wave!=MineDefense.LastWave || m.highestTier<tier))
                return false;
            if (!Active) return marks.Count==0;
            var ids=new HashSet<string>();
            var slots=new HashSet<int>();
            var map=Zones.For(site);
            bool reverse=site==Contract.Hoist || site==Contract.Foundry || site==Contract.Vault;
            foreach(var mark in marks)
            {
                if (mark==null || !ids.Add(mark.id) || mark.slot< -1 || mark.slot>=Expedition.Capacity ||
                    mark.xp<0 || mark.xp>10000000 || mark.damage<0 ||
                    mark.kills<0 || mark.aid<0 || mark.taken<0) return false;
                var item=m.pack.FindTower(mark.id);
                if (item==null || item.Required>m.Level || (uint)mark.mask>=(1<<item.tree.nodes.Length)) return false;
                int points=Math.Min(item.tree.Budget,MineDefense.Rank(mark.xp)/2);
                for(int i=0;i<item.tree.nodes.Length;i++)
                    if ((mark.mask&(1<<i))!=0 && (--points<0 || !item.tree.Connected(mark.mask,i))) return false;
                if (mark.slot<0) continue;
                if (!slots.Add(mark.slot) || !MineDefense.Fits(map,item,mark.Position,reverse)) return false;
                foreach(var other in marks)
                    if (other!=null && other!=mark && other.slot>=0 &&
                        m.pack.FindTower(other.id)!=null && MineDefense.Overlaps(item,mark.Position,m.pack.FindTower(other.id),other.Position)) return false;
            }
            if (history!=null && (history.Count>Expedition.Capacity*(wave-1) ||
                history.Exists(row=>row==null || !row.Valid(wave) || !ids.Contains(row.id)))) return false;
            return slots.Count>0 || state==Outcome.Ready;
        }
    }

    public sealed partial class Mastery
    {
        public Ticket ticket=new Ticket();
    }

    public sealed partial class MineDefense
    {
        Ticket ticket;
        Func<bool> persist;
        public static MineDefense Resume(Builder who,Mastery m,Func<bool> save)
        {
            var t=m.ticket;
            if (save==null || !t.Active || !t.Valid(m)) return null;
            var game=new MineDefense(who,m,false,t.site) {
                Route=t.Route, Plan=SurveyPlan(t), Wave=t.wave, RetrySpent=t.spent || t.state==Outcome.Retry,
                ticket=t, persist=save
            };
            if (t.history!=null) game.History.AddRange(t.history);
            foreach(var row in t.marks)
            {
                var item=m.pack.FindTower(row.id);
                game.Line.RestoreXP(row.id,row.xp);
                game.choices[row.id]=row.mask;
                var unit=new Defender(item){Damage=row.damage,Kills=row.kills,Aid=row.aid,Taken=row.taken};
                game.records[row.id]=unit;
                if (row.slot<0) continue;
                if (item.kitSlot<=0)
                {
                    // Older tickets predate the loadout. Restore deployed items first.
                    int slot=m.EmptySlot();
                    if (slot==0)
                    {
                        var spare=m.pack.towers.Find(x=>x.kitSlot>0 && !t.marks.Exists(mark=>mark.slot>=0 && mark.id==x.id));
                        slot=spare.kitSlot;
                        spare.kitSlot=-1;
                    }
                    item.kitSlot=slot;
                }
                game.Line.Deploy(row.id,row.slot);
                game.Count++;
                game.Map.Check(row.Position,out var surface,game.Reversed);
                game.Station(item,row.Position,surface);
            }
            return game;
        }

        Ticket Snapshot(int next,Outcome state)
        {
            var t=new Ticket { seed=ticket.seed,wave=next,state=state,site=Mission,risks=Route.Risks,tier=Route.Tier,spent=RetrySpent };
            if (t.Active) t.history.AddRange(History);
            if (t.Active)
                foreach(var d in Records)
                    t.marks.Add(new TowerMark {
                        id=d.Item.id,slot=Line.SlotOf(d.Item.id),xp=Line.XP(d.Item.id),mask=Chosen(d.Item),
                        damage=d.Damage,kills=d.Kills,aid=d.Aid,taken=d.Taken,x=d.Position.X,y=d.Position.Y
                    });
            return t;
        }

        public bool SavePlan()
        {
            if (!Paid || Phase!=Phase.Plan || Mastery.ticket!=ticket || !ticket.Active) return false;
            Mastery.ticket=Snapshot(Wave,Outcome.Ready);
            if (!persist()) { Mastery.ticket=ticket; return false; }
            ticket=Mastery.ticket;
            return true;
        }

        // Save the loss before the first tick. Only a successful wave replaces it.
        // A crash or quit during combat therefore has exactly the same cost as defeat.
        bool CommitAttempt()
        {
            if (Mastery.ticket!=ticket || !ticket.Active || ticket.wave!=Wave) return false;
            Mastery.ticket=Snapshot(Wave,RetrySpent ? Outcome.Defeat : Outcome.Retry);
            if (!persist()) { Mastery.ticket=ticket; return false; }
            ticket=Mastery.ticket;
            return true;
        }
    }
}
