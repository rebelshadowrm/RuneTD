using System;
using System.Collections.Generic;

namespace RuneTD
{
    public readonly struct Weapon
    {
        public readonly int Hit, Interval, Radius, Splash, Burn, Bounces, Chains, Period;
        public Weapon(TowerItem item, RuneItem type, int level, bool survey, bool cadence=false, Mastery skills=null)
        {
            bool cannon = item.family == TowerBase.Cannon;
            Hit = (cannon ? 7 : 4) + level - 1;
            Interval = cannon ? 16 : 8;
            Radius = (cannon ? 162 : 175) + (survey ? 25 : 0);
            Splash = (cannon ? 101 : 0) + (type?.family == RuneBase.Fireburst ? 115 : 0);
            if (item.family==TowerBase.Vanguard) { Hit=level; Radius=150+(survey ? 25 : 0); Interval=14; }
            if (item.family==TowerBase.Chime) { Hit=level; Radius=160+(survey ? 25 : 0); Interval=15; }
            Bounces=item.family==TowerBase.Bounce ? 2 : 0;
            Chains=type?.family==RuneBase.Chain ? 2 : 0;
            Period=cadence ? 5 : 10;
            if (Bounces>0) { Hit=level+2; Interval=12; }
            Burn = type?.family == RuneBase.Ignite ? 2 : 0;
            if (skills!=null)
            {
                Hit+=skills.Bonus(Gift.Powder)+skills.Bonus(Gift.Bastion)+(type!=null ? skills.Bonus(Gift.Inscription,2) : 0);
                Radius+=skills.Bonus(Gift.Reach,12);
                Interval-=skills.Bonus(Gift.Draw);
                if (Burn>0) Burn+=skills.Bonus(Gift.Kindle);
                if (skills.Has(Gift.Rhythm)) Period=cadence ? 3 : 6;
            }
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
        public bool Boss;
        public int Health, MaxHealth, Age, Period;
        public float Progress;
        public Point Position => MineMap.Trail(Progress);
        public Defender IgnitedBy;
        public int Ticks, Burn, NextTick;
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
        public int Level(TowerItem t)
        {
            int xp=Line.XP(t.id), level=1;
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

        public MineDefense(Builder builder, Mastery mastery, bool drill=false)
        {
            Drill=drill;
            Mastery=drill ? new Mastery() : mastery;
            Builder = builder;
            Line = new Deployment(Pack);
            Brace = builder == Builder.Mara;
            if (Pack.towers.Count==0) Pack.Add(TowerBase.Arrow);
            Drops=new Loot(Pack.towers[0].id,Mastery.clears);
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
        public Weapon Stats(TowerItem item, bool raw = false) =>
            new Weapon(item, raw ? null : Pack.Equipped(item.id, Socket.Type),
                       raw ? 1 : Level(item), !raw && Builder==Builder.Oren,
                       !raw && Pack.Equipped(item.id,Socket.Augment)?.family==RuneBase.Cadence,raw ? null : Mastery);

        public string CheckPlacement(TowerItem item, Point p, out Surface surface)
        {
            string error = MineMap.Check(p, out surface);
            if (Phase!=Phase.Plan || item==null || Pack.FindTower(item.id)!=item) return "Select an owned tower";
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
            var unit=Record(item.id) ?? new Defender(item);
            records[item.id]=unit;
            unit.ExtraHP=(Builder==Builder.Warden ? 10 : 0)+Mastery.Bonus(Gift.Hearth,6)+(unit.Tank ? Mastery.Bonus(Gift.Bastion,10) : 0);
            unit.Restore();
            unit.Position=p;
            unit.Surface=surface;
            return true;
        }

        public bool Recall(string id)
        {
            if (Phase!=Phase.Plan || !Line.Recall(id)) return false;
            Count--;
            return true;
        }

        public void Start()
        {
            if (Phase==Phase.Plan && Count>0) Phase=Phase.Fight;
        }

        public void Prepare()
        {
            if (Phase!=Phase.Report || Finished) return;
            if (Cargo>0) Wave++;
            Phase=Phase.Plan;
            Cargo=3;
            Brace=Builder==Builder.Mara;
            Clock=Spawned=Kills=0;
            Enemies.Clear();
            Reward="";
            Trace.Clear();
            echoes.Clear();
            Drops.Reset();
            Contacts.Clear();
            foreach (var d in Records) d.Restore();
        }

        void Damage(Defender d, Crawler e, int amount, bool beam, bool periodic=false)
        {
            if (e.Health<=0) return;
            amount=Math.Min(e.Health,amount);
            e.Health-=amount;
            d.WaveDamage+=amount;
            e.AddThreat(d,amount);
            if (e.Health==0)
            {
                d.WaveKills++;
                Kills++;
                if (!Drill) Drops.Roll(Wave,e.Number,e.Boss);
            }
            if (!periodic && Builder==Builder.Hag && e.Health>0)
                Repeat(new Echo { Source=d, Enemy=e, Damage=Math.Max(1,amount/5)+Mastery.Bonus(Gift.Kindle) });
            Hit?.Invoke(d,e.Position,amount,beam);
        }

        void Fire(Defender d)
        {
            if (d.HP==0) return;
            if (d.TauntCooldown>0) d.TauntCooldown--;
            if (d.Tank && Clock%8==0)
                foreach(var e in Enemies) e.AddThreat(d,Crawler.Pulse(d.Position.Distance(e.Position)));
            if (d.Support && Clock%16==0) Assist(d);
            if (d.Cooldown>0 && --d.Cooldown>0) return;
            var weapon=Stats(d.Item);
            Crawler leader=null;
            foreach (var e in Enemies)
                if (e.Health>0 && d.Covers(e.Position,weapon) && (leader==null || e.Progress>leader.Progress))
                    leader=e;
            if (leader==null) return;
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
            if (Drill) return;
            // Escapes still leave the clear chest available for missing lessons.
            if (Wave<=Mastery.paidThrough)
            {
                Drops.Pending.Clear();
                Reward="Already collected on an earlier visit";
                return;
            }
            Reward=Drops.Bank(Pack,Wave);
            Mastery.paidThrough=Wave;
            if (Wave==LastWave)
            {
                Mastery.clears++;
                Mastery.paidThrough=0;
            }
        }

        // One step per tenth of a second. XP stays provisional until the cart survives.
        public void Tick()
        {
            if (Phase!=Phase.Fight) return;
            if (Spawned<Size && Clock==Spawned*(Drill ? 21 : Wave<=2 ? 22 : 11))
            {
                bool boss=!Drill && Wave==LastWave && Spawned==Size-1;
                int hp=Drill ? 23 : boss ? 86 : Wave<=2 ? 8 : Wave==3 ? 10 : 15+2*(Wave-4);
                Enemies.Add(new Crawler { Health=hp, MaxHealth=hp, Number=Spawned+1, Boss=boss,
                    Attack=Drill ? (Spawned%2==0 ? Attack.Slash : Attack.Spit) :
                        boss || (Wave>=7 && Spawned%5==2) ? Attack.Spit :
                        Wave>=4 && Spawned%3==0 ? Attack.Slash : Attack.None,
                    Hateful=Drill || Wave>=8 });
                Spawned++;
            }
            PulseEffects();
            foreach (var e in Enemies)
            {
                if (e.Ticks<=0) continue;
                e.Ticks--;
                if (--e.NextTick>0) continue;
                Damage(e.IgnitedBy,e,e.Burn,false,true);
                e.NextTick=e.Period;
            }
            for (int i=0;i<Expedition.Capacity;i++)
                if (At(i)!=null) Fire(At(i));
            foreach (var e in Enemies)
            {
                if (e.Health<=0) continue;
                if (Attacking(e)) continue;
                e.Progress=++e.Age/(e.Boss ? 18f : 12f);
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
        }
    }
}
