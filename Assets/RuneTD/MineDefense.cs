using System;
using System.Collections.Generic;

namespace RuneTD
{
    public readonly struct Weapon
    {
        public readonly int Hit, Interval, Radius, Splash, Burn, Bounces, Chains, Period, Fourth;
        public readonly Operation Effect;
        public readonly RuneRule Rule;
        public readonly string RuneId;
        public int ArcRadius => Effect==Operation.Arc ? Rule.Radius : 180;
        public int BurnPeriod => (Effect==Operation.Burn ? Rule.Period : 10)*Period;
        public int BurnCount => (Effect==Operation.Burn ? Rule.Duration : 30)*10/BurnPeriod;
        public int TickDamage(int hit) => Burn+(Effect==Operation.Burn ? Math.Max(1,hit*Rule.Amount/100) : 0);
        static int Sum(Stat stat,TowerItem item,RuneItem type,RuneItem aug,RuneItem mod) =>
            item.Bonus(stat)+(type?.Bonus(stat) ?? 0)+(aug?.Bonus(stat) ?? 0)+(mod?.Bonus(stat) ?? 0);

        public Weapon(TowerItem item, RuneItem type, int level, bool survey, Mastery skills=null, int talents=0, RuneItem aug=null, RuneItem mod=null,int rangeAdjustment=0,int tempo=0)
        {
            Rule=type?.Rule;
            RuneId=type?.id;
            Effect=Rule?.On(item.family) ?? Operation.None;
            bool cadence=aug?.Rule.On(item.family)==Operation.IntervalRate;
            bool cannon = item.family == TowerBase.Cannon;
            Hit = (cannon ? 7 : 4) + level - 1;
            Interval = cannon ? 16 : 8;
            if (item.frame==FrameKind.Longbow) { Hit+=4; Interval=13; }
            if (item.frame==FrameKind.Repeater) { Hit--; Interval=5; }
            Radius = (cannon ? 162 : 175) + (survey ? 25 : 0);
            Splash = (cannon ? 101 : 0) + (Effect==Operation.Splash ? Rule.Radius : 0);
            if (item.family==TowerBase.Vanguard) { Hit=level; Radius=150+(survey ? 25 : 0); Interval=14; }
            if (item.family==TowerBase.Chime) { Hit=level; Radius=160+(survey ? 25 : 0); Interval=15; }
            Bounces=item.family==TowerBase.Bounce ? 2 : 0;
            Chains=Effect==Operation.Arc ? Rule.Amount : 0;
            Period=10;
            if (Bounces>0) { Hit=level+2; Interval=12; }
            if (Effect==Operation.Arc) { Radius+=Rule.Reach; Interval-=Rule.Faster; }
            Burn=0;
            Hit+=Sum(Stat.Impact,item,type,aug,mod);
            Radius+=Sum(Stat.Reach,item,type,aug,mod)+(item.frame==FrameKind.Longbow ? 45 : item.frame==FrameKind.Repeater ? -15 : 0);
            Radius+=rangeAdjustment;
            Interval-=Sum(Stat.Speed,item,type,aug,mod);
            Fourth=Sum(Stat.Volley,item,type,aug,mod)+(skills?.Fourth ?? 0);
            Splash+=Sum(Stat.Blast,item,type,aug,mod);
            Burn+=Sum(Stat.Cinders,item,type,aug,mod);
            Chains+=Sum(Stat.Arc,item,type,aug,mod);
            if (aug?.Rule.Attack==Operation.FasterShots) Interval=Math.Max(1,Interval*(100-aug.Rule.Amount)/100);
            if (skills!=null)
            {
                Hit+=skills.Bonus(Gift.Powder)+skills.Bonus(Gift.Bastion)+(type!=null ? skills.Bonus(Gift.Inscription,2) : 0);
                Radius+=skills.Bonus(Gift.Reach,12);
                Interval-=skills.Bonus(Gift.Draw);
                if (Burn>0 || Effect==Operation.Burn) Burn+=skills.Bonus(Gift.Kindle);
                if (skills.Has(Discipline.Shatter) && cannon) Splash+=60;
                if (skills.Has(Discipline.Watch)) Radius+=30;
                if (skills.Has(Discipline.Crossfire)) Fourth+=8;
                if (skills.Has(Discipline.Fork) && item.family==TowerBase.Arrow) Bounces++;
                if (skills.Has(Gift.Rhythm)) Period=6;
            }
            if (talents!=0)
            {
                var tree=item.tree;
                Hit+=2*tree.Value(talents,Knack.Punch)+5*tree.Value(talents,Knack.Volley);
                Interval=Math.Max(2,Interval-tree.Value(talents,Knack.Spring)-2*tree.Value(talents,Knack.Overdrive));
                Radius+=25*tree.Value(talents,Knack.Sights);
                Splash+=70*tree.Value(talents,Knack.Shell);
                Burn+=tree.Value(talents,Knack.Flint)+3*tree.Value(talents,Knack.Furnace);
                Bounces+=tree.Value(talents,Knack.Skip);
                Chains+=tree.Value(talents,Knack.Spark);
            }
            Interval=Math.Max(2,Interval);
            if (cadence) Period=Math.Max(1,Period/aug.Rule.Amount);
            if (mod?.Rule.Attack==Operation.HeavyHit)
            {
                Hit+=Hit*mod.Rule.Amount/100;
                Interval+=(Interval*mod.Rule.Slower+99)/100;
            }
            if (tempo>0) Interval=Math.Max(2,(Interval*100+50)/(100+tempo));
        }
    }

    public sealed partial class Defender
    {
        public readonly TowerItem Item;
        public Point Position;
        public Surface Surface;
        public int Damage, Kills, Cooldown, Shots, WaveDamage, WaveKills;
        public Defender(TowerItem item) { Item = item; }
        public bool Covers(Point point, Weapon weapon) => Position.Distance(point) <= weapon.Radius;
    }

    public sealed partial class Crawler
    {
        public bool Boss, Reverse, Sapper;
        public int Health, MaxHealth, Age;
        public float Progress;
        public Battlefield Map=MineMap.Layout;
        public int BoostTicks;
        public Point Position => Map.Trail(Reverse ? Math.Max(0,12-Progress) : Progress);
        public Ember Fire;
        public Defender ShockSource;
        public int Shock, ShockUntil;
    }

    public sealed partial class MineDefense
    {
        public readonly Mastery Mastery;
        public readonly Builder Builder;
        public readonly Deployment Line;
        public readonly List<Crawler> Enemies = new List<Crawler>();
        readonly Dictionary<string,Defender> records = new Dictionary<string,Defender>();
        public Inventory Pack => Mastery.pack;
        public IEnumerable<Defender> Records => records.Values;
        public Phase Phase { get; private set; }
        public int Wave { get; private set; } = 1;
        public int Clock, Cargo = 3, Spawned, Kills;
        public bool Brace;
        public string Reward = "";
        public readonly Loot Drops;
        public int Count { get; private set; }
        public const int LastWave = 10, LevelXP = 120;
        public int Level(TowerItem t) => Rank(Line.XP(t.id));
        internal static int Rank(int xp)
        {
            int level=1;
            while (xp>=Cost(level)) { xp-=Cost(level); level++; }
            return level;
        }

        public static int Cost(int level) => LevelXP+Math.Max(0,level-3)*75;
        public int ProgressXP(TowerItem t)
        {
            int xp=Line.XP(t.id), level=Level(t);
            for (int i=1;i<level;i++) xp-=Cost(i);
            return xp;
        }

        public bool Finished => (Drill || Wave == LastWave) && Cargo > 0 && Phase == Phase.Report;
        public int Size => Drill ? 6 : 4 + Wave;
        public event Action<Defender, Point, int, bool> Hit;
        public event Action<bool> Breach;

        public MineDefense(Builder builder, Mastery mastery, bool drill=false, Contract mission=Contract.Rescue)
        {
            if (!mastery.CanEnter(mission) || (drill && mission!=Contract.Rescue))
                throw new InvalidOperationException("Contract locked");
            Mission=mission;
            Map=Zones.For(mission);
            Drill=drill;
            Mastery=drill ? new Mastery() : mastery;
            Builder = builder;
            Line = new Deployment(Pack);
            Brace = builder == Builder.Mara;
            if (Pack.towers.Count==0) Pack.Add(TowerBase.Arrow);
            cycle=Returning ? Mastery.Progress(Mission)?.runs ?? 0 : Mastery.clears;
            Drops=new Loot(Pack.towers[0].id,cycle,Mission);
            if (Drill)
            {
                Pack.Add(TowerBase.Vanguard);
                Pack.Add(TowerBase.Chime);
                Pack.Add(TowerBase.Cannon);
                Pack.Add(RuneBase.Fireburst);
            }
        }

        public Defender At(int slot)
        {
            string id = Line.At(slot);
            return id == null ? null : records[id];
        }

        public Defender Record(string id) => id != null && records.TryGetValue(id, out var d) ? d : null;
        public int XP(string id) => Line.XP(id) + (Record(id)?.WaveCredit(Mastery.Insight) ?? 0);
        public Weapon Stats(TowerItem item,bool raw=false) => raw
            ? new Weapon(item,null,1,false)
            : Project(item,Chosen(item));

        public Weapon Project(TowerItem item,int mask,RuneItem incoming=null,bool withAura=true)
        {
            var type=incoming?.Slot==Socket.Type ? incoming : Pack.Equipped(item.id,Socket.Type);
            var aug=incoming?.Slot==Socket.Augment ? incoming : Pack.Equipped(item.id,Socket.Augment);
            var mod=incoming?.Slot==Socket.Modification ? incoming : Pack.Equipped(item.id,Socket.Modification);
            return new Weapon(item,type,Level(item),Builder==Builder.Oren,
                Mastery,mask,aug,mod,RangeAdjustment(item),withAura ? Tempo(item) : 0);
        }

        public string CheckPlacement(TowerItem item, Point p, out Surface surface)
        {
            string error = Map.Check(p, out surface, Reversed);
            if (Phase!=Phase.Plan || item==null || Pack.FindTower(item.id)!=item) return "Select an owned tower";
            if (Mastery.Level<item.Required) return "Requires builder level "+item.Required;
            if (error != null) return error;
            if (Count==Expedition.Capacity && Line.SlotOf(item.id)<0) return "All five slots occupied";
            for (int i=0;i<Expedition.Capacity;i++)
            {
                var other=At(i);
                if (other!=null && other.Item!=item && other.Position.Distance(p)<MineMap.Footprint*2+10)
                    return "Too close to another tower";
            }
            return null;
        }

        public bool Place(TowerItem item, Point p)
        {
            if (CheckPlacement(item,p,out var surface)!=null) return false;
            if (Line.SlotOf(item.id)<0)
            {
                int i=0;
                while (Line.At(i)!=null) i++;
                if (!Line.Deploy(item.id,i)) return false;
                Count++;
            }
            Station(item,p,surface);
            return true;
        }

        public bool Swap(TowerItem outgoing,TowerItem reserve)
        {
            if (Phase!=Phase.Plan || outgoing==null || reserve==null || Mastery.Level<reserve.Required ||
                Pack.FindTower(outgoing.id)!=outgoing || Pack.FindTower(reserve.id)!=reserve ||
                !Line.Replace(outgoing.id,reserve.id)) return false;
            var prior=Record(outgoing.id);
            Station(reserve,prior.Position,prior.Surface);
            return true;
        }

        void Station(TowerItem item,Point p,Surface surface)
        {
            var unit=Record(item.id) ?? new Defender(item);
            records[item.id]=unit;
            unit.ExtraHP=ExtraHealth(item,Chosen(item));
            unit.Restore();
            unit.Position=p;
            unit.Surface=surface;
        }

        public bool Recall(string id)
        {
            if (Phase!=Phase.Plan || !Line.Recall(id)) return false;
            Count--;
            return true;
        }

        public void Start()
        {
            if (Phase==Phase.Plan && Count>0 && (!Paid || CommitAttempt())) Phase=Phase.Fight;
        }

        public void Prepare()
        {
            if (Phase!=Phase.Report || Closed) return;
            if (Paid && Cargo==0) RetrySpent=true;
            if (Cargo>0) Wave++;
            Phase=Phase.Plan;
            Cargo=3;
            Brace=Builder==Builder.Mara;
            Clock=Spawned=Kills=0;
            Enemies.Clear();
            Reward="";
            BuilderXP=0;
            Trace.Clear();
            echoes.Clear();
            Drops.Reset();
            Contacts.Clear();
            RuneEvents.Clear();
            foreach (var d in Records) d.Restore();
        }

        void Damage(Defender d, Crawler e, int amount, bool beam, bool periodic=false)
        {
            if (e.Health<=0) return;
            amount=Amplify(d,e,amount);
            e.Health-=amount;
            d.WaveDamage+=amount;
            e.AddThreat(d,amount);
            if (e.Health==0)
            {
                d.WaveKills++;
                Kills++;
                if (!Drill && !Paid) Drops.Roll(Wave,e.Number,e.Boss);
            }
            if (!periodic && Builder==Builder.Hag && e.Health>0)
                Repeat(new Echo { Source=d, Enemy=e, Damage=Math.Max(1,amount/5)+Mastery.Bonus(Gift.Kindle)+(Mastery.Has(Discipline.Blight) ? 2 : 0) });
            Hit?.Invoke(d,e.Position,amount,beam);
        }

        public int PulseTicks => Mastery.Has(Discipline.Rally) ? 4 : 8;

        void Fire(Defender d)
        {
            if (d.HP==0) return;
            if (d.TauntCooldown>0) d.TauntCooldown--;
            if (d.Tank && Clock%PulseTicks==0)
                foreach(var e in Enemies) e.AddThreat(d,Crawler.Pulse(d.Position.Distance(e.Position)));
            if (d.Support && Clock%16==0) Assist(d);
            if (d.Cooldown>0 && --d.Cooldown>0) return;
            var weapon=Stats(d.Item);
            Crawler leader=null;
            foreach (var e in Enemies)
                if (e.Health>0 && d.Covers(e.Position,weapon) && (leader==null || e.Progress>leader.Progress))
                    leader=e;
            if (leader==null) return;
            RecordTempo(d,leader,weapon);
            d.Cooldown=weapon.Interval;
            Resolve(d,leader,weapon);
        }

        void Clear()
        {
            foreach (var d in Records)
            {
                Line.Credit(d.Item.id,d.WaveCredit(Mastery.Insight));
                d.Damage+=d.WaveDamage;
                d.Kills+=d.WaveKills;
                d.Taken+=d.WaveTaken;
                d.Aid+=d.WaveAid;
                d.WaveDamage=d.WaveKills=d.WaveTaken=d.WaveAid=0;
            }
            SettleWave();
        }

        // One step per tenth of a second. XP stays provisional until the cart survives.
        public void Tick()
        {
            if (Phase!=Phase.Fight) return;
            if (Spawned<Size && Clock==Spawned*(Drill ? 21 : Wave<=2 ? 22 : 11))
            {
                Enemies.Add(Spawn());
                Spawned++;
            }
            PulseEffects();
            PulseRunes();
            for (int i=0;i<Expedition.Capacity;i++)
                if (At(i)!=null) Fire(At(i));
            foreach (var e in Enemies)
            {
                if (e.Health<=0) continue;
                if (Attacking(e)) continue;
                if (Surging && !e.Boss) e.BoostTicks++;
                e.Progress=(++e.Age+e.BoostTicks*.5f)/(e.Boss ? 18f : e.Sapper ? 10f : 12f);
                if (e.Progress<12) continue;
                if (e.Boss) { Cargo=0; Brace=false; }
                else if (!Brace) Cargo--;
                Breach?.Invoke(Brace);
                Brace=false;
                if (Cargo==0) break;
            }
            Enemies.RemoveAll(e=>e.Health<=0 || e.Progress>=12);
            Clock++;
            if (Cargo>0 && (Spawned<Size || Enemies.Count>0)) return;
            Phase=Phase.Report;
            if (Cargo>0) Clear();
            else if (Paid && RetrySpent) Exhausted=true;
        }
    }
}
