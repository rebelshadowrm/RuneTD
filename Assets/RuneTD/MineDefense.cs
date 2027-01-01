using System;
using System.Collections.Generic;

namespace RuneTD
{
    public readonly struct Weapon
    {
        public readonly int Hit, Interval, Radius, Splash, Burn;
        public Weapon(TowerItem item, RuneItem type, int level, bool survey)
        {
            bool cannon = item.family == TowerBase.Cannon;
            Hit = (cannon ? 7 : 4) + level - 1;
            Interval = cannon ? 16 : 8;
            Radius = (cannon ? 162 : 175) + (survey ? 25 : 0);
            Splash = (cannon ? 101 : 0) + (type?.family == RuneBase.Fireburst ? 115 : 0);
            if (item.family==TowerBase.Vanguard) { Hit=level; Radius=150+(survey ? 25 : 0); Interval=14; }
            if (item.family==TowerBase.Chime) { Hit=level; Radius=160+(survey ? 25 : 0); Interval=15; }
            Burn = type?.family == RuneBase.Ignite ? 2 : 0;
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
        public int Health, MaxHealth, Age;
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
        public int Count { get; private set; }
        public const int LastWave = 5, LevelXP = 120;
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
        public int XP(string id) => Line.XP(id) + (Record(id)?.WaveCredit(Mastery.insight) ?? 0);
        public Weapon Stats(TowerItem item, bool raw = false) =>
            new Weapon(item, raw ? null : Pack.Equipped(item.id, Socket.Type),
                       raw ? 1 : 1+Line.XP(item.id)/MineDefense.LevelXP, !raw && Builder==Builder.Oren);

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
            foreach (var d in Records) d.Restore();
        }

        void Damage(Defender d, Crawler e, int amount, bool beam)
        {
            if (e.Health<=0) return;
            amount=Math.Min(e.Health,amount);
            e.Health-=amount;
            d.WaveDamage+=amount;
            e.AddThreat(d,amount);
            if (e.Health==0) { d.WaveKills++; Kills++; }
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
            Damage(d,leader,weapon.Hit+(++d.Shots%4==0 ? Mastery.force : 0),true);
            if (weapon.Burn>0)
            {
                leader.IgnitedBy=d;
                if (leader.Ticks==0) leader.NextTick=10;
                leader.Ticks=30;
                leader.Burn=weapon.Burn;
            }
            if (weapon.Splash>0)
                foreach (var other in Enemies)
                    if (other!=leader && leader.Position.Distance(other.Position)<=weapon.Splash)
                        Damage(d,other,Math.Max(1,weapon.Hit/2),false);
        }

        void Clear()
        {
            foreach (var d in Records)
            {
                Line.Credit(d.Item.id,d.WaveCredit(Mastery.insight));
                d.Damage+=d.WaveDamage;
                d.Kills+=d.WaveKills;
                d.Taken+=d.WaveTaken;
                d.Aid+=d.WaveAid;
                d.WaveDamage=d.WaveKills=d.WaveTaken=d.WaveAid=0;
            }
            if (Drill) return;
            // First lessons only. Normal rolling drops and the ten-wave contract follow in M3.
            if (Wave==2 && !Pack.runes.Exists(r=>r.family==RuneBase.Fireburst))
            {
                Pack.Add(RuneBase.Fireburst);
                Reward="Fireburst  •  Socket this Type rune to add splash damage.";
            }
            if (Wave==3 && !Pack.towers.Exists(t=>t.family==TowerBase.Cannon))
            {
                Pack.Add(TowerBase.Cannon);
                Reward="Cannon  •  A heavier tower with built-in splash. Try it beside your Arrow.";
            }
            if (Wave==4 && !Pack.runes.Exists(r=>r.family==RuneBase.Ignite))
            {
                Pack.Add(RuneBase.Ignite);
                Reward="Ignite  •  Swap this Type rune in to burn a target over time.";
            }
        }

        // One step per tenth of a second. XP stays provisional until the cart survives.
        public void Tick()
        {
            if (Phase!=Phase.Fight) return;
            if (Spawned<Size && Clock==Spawned*(Drill ? 21 : Wave<=2 ? 22 : 11))
            {
                int hp=Drill ? 23 : Wave<=2 ? 8 : Wave==3 ? 10 : 15+3*(Wave-4);
                Enemies.Add(new Crawler { Health=hp, MaxHealth=hp, Number=Spawned+1,
                    Attack=Drill ? (Spawned%2==0 ? Attack.Slash : Attack.Spit) :
                        Wave>=4 && Spawned%3==0 ? Attack.Slash : Attack.None,
                    Hateful=Drill });
                Spawned++;
            }
            foreach (var e in Enemies)
            {
                if (e.Ticks<=0) continue;
                e.Ticks--;
                if (--e.NextTick>0) continue;
                Damage(e.IgnitedBy,e,e.Burn,false);
                e.NextTick=10;
            }
            for (int i=0;i<Expedition.Capacity;i++)
                if (At(i)!=null) Fire(At(i));
            foreach (var e in Enemies)
            {
                if (e.Health<=0) continue;
                if (Attacking(e)) continue;
                e.Progress=++e.Age/12f;
                if (e.Progress<12) continue;
                if (!Brace) Cargo--;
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
