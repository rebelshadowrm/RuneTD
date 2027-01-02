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
        public int ArcRadius => TowerCatalog.Action("Chain").radius;
        public int BurnPeriod => (Effect==Operation.Burn ? Rule.Period : 10)*Period;
        public readonly int BurnCount;
        public int TickDamage(int hit) => Burn+(Effect==Operation.Burn ? Math.Max(1,hit*Rule.Amount/100) : 0);
        public readonly int Health, Armor, Evasion, FireRes, LightningRes, IceRes, MysticRes, Speed, Threat;
        public int Resistance(Element element) => element==Element.Fire ? FireRes :
            element==Element.Ice ? IceRes : element==Element.Lightning ? LightningRes :
            element==Element.Mystic ? MysticRes : 0;

        public Weapon(TowerItem item, RuneItem type, int level, bool survey, Mastery skills=null, int talents=0, RuneItem aug=null, RuneItem mod=null,int rangeAdjustment=0,int tempo=0,bool warden=false,List<string> trace=null,Builder? role=null)
        {
            Rule=type?.Rule;
            RuneId=type?.id;
            Effect=Rule?.On(item.family) ?? Operation.None;
            bool cadence=aug?.Rule.On(item.family)==Operation.IntervalRate;
            var pool=new StatPool(trace);
            pool.Collect(item,level,skills,talents,type,aug,mod,survey,rangeAdjustment,warden,role);
            Hit=Math.Max(1,pool[Axis.Hit]);
            Interval=pool[Axis.Interval];
            Radius=Math.Max(0,pool[Axis.Range]);
            Splash=Math.Max(0,pool[Axis.Area]);
            Bounces=Math.Min(32,Math.Max(0,pool[Axis.Bounces]));
            Chains=Math.Min(32,Math.Max(0,pool[Axis.Chains]));
            Burn=Math.Max(0,pool[Axis.Burn]);
            Fourth=pool[Axis.Fourth];
            Period=10;
            Health=Math.Max(1,pool[Axis.Health]);
            Armor=Math.Max(0,pool[Axis.Armor]);
            Evasion=Math.Max(0,pool[Axis.Evasion]);
            FireRes=pool[Axis.Fire];
            LightningRes=pool[Axis.Lightning];
            IceRes=pool[Axis.Ice];
            MysticRes=pool[Axis.Mystic];
            Speed=Effect==Operation.Arc ? 0 : Math.Max(0,pool[Axis.ProjectileSpeed]);
            Threat=Math.Max(0,pool[Axis.Threat]);
            if (Speed==0 && Effect==Operation.Arc) trace?.Add("Chain    Instant impact");
            if (talents!=0)
            {
                if (item.tree.Value(talents,Knack.Precision)>0)
                {
                    Hit=Defenses.Round(Hit*1.3);
                    trace?.Add("Precision    30% more hit damage");
                }
                if (item.tree.Value(talents,Knack.Fortitude)>0)
                {
                    Health=Defenses.Round(Health*1.3);
                    trace?.Add("Fortitude    30% more health");
                }
            }
            if (aug?.Rule.Attack==Operation.FasterShots)
            {
                trace?.Add($"{aug.family}    Attack interval -{aug.Rule.Amount}%");
                Interval=Interval*(100-aug.Rule.Amount)/100;
            }
            Interval=Math.Max(2,Interval);
            if (cadence)
            {
                trace?.Add($"{aug.family}    Tick rate x{aug.Rule.Amount}");
                Period=Math.Max(1,Period/aug.Rule.Amount);
            }
            int ticks=(Effect==Operation.Burn ? Rule.Duration : 30)*10/((Effect==Operation.Burn ? Rule.Period : 10)*Period);
            BurnCount=Defenses.Round(ticks*(100+(skills?.Increase(Focus.BurnTime) ?? 0))/100.0);
            if (mod?.Rule.Attack==Operation.HeavyHit)
            {
                trace?.Add($"{mod.family}    Hit +{mod.Rule.Amount}%, interval +{mod.Rule.Slower}%");
                Hit+=Hit*mod.Rule.Amount/100;
                Interval+=(Interval*mod.Rule.Slower+99)/100;
            }
            if (tempo>0) trace?.Add($"Tempo aura    Attack speed +{tempo}%");
            if (tempo>0) Interval=Math.Max(2,(Interval*100+50)/(100+tempo));
        }
    }

    public sealed partial class Defender
    {
        internal int healingCarry;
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
        int ratKills;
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
        public WavePlan Plan { get; private set; }
        public int Size => Drill ? 6 : Plan.Count(Wave);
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
            // Keep the first campaign clear and the rescue tutorial authored.
            int seed=Returning && cycle>0 ? cycle : 0;
            Plan=new WavePlan(mission,seed,1+(int)mission);
            Drops=new Loot(Pack.towers[0].id,cycle,Mission,Mastery);
            if (Drill)
            {
                Pack.Add(TowerBase.Vanguard);
                Pack.Add(TowerBase.Chime);
                Pack.Add(TowerBase.Cannon);
                Pack.Add(RuneBase.Fireburst);
            }
            Mastery.PrepareKit(builder);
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

        public Weapon Project(TowerItem item,int mask,RuneItem incoming=null,bool withAura=true,List<string> trace=null)
        {
            var type=incoming?.Slot==Socket.Type ? incoming : Pack.Equipped(item.id,Socket.Type);
            var aug=incoming?.Slot==Socket.Augment ? incoming : Pack.Equipped(item.id,Socket.Augment);
            var mod=incoming?.Slot==Socket.Modification ? incoming : Pack.Equipped(item.id,Socket.Modification);
            return new Weapon(item,type,Level(item),Builder==Builder.Oren,
                Mastery,mask,aug,mod,RangeAdjustment(item),withAura ? Tempo(item) : 0,Builder==Builder.Warden,trace,Builder);
        }

        public string CheckPlacement(TowerItem item, Point p, out Surface surface)
        {
            string error = Map.Check(p, out surface, Reversed);
            if (Phase!=Phase.Plan || item==null || Pack.FindTower(item.id)!=item) return "Select an owned tower";
            if (!Mastery.CanUse(Builder,item)) return "Requires "+item.Requirements;
            if (error != null) return error;
            if (Count==Expedition.Capacity && Line.SlotOf(item.id)<0)
                return $"{Expedition.Capacity} of {Expedition.Capacity} deployed. Withdraw or replace a tower.";
            if (item.kitSlot<=0 && Mastery.EmptySlot()==0)
                return $"All {Mastery.Slots} tower slots occupied. Replace a reserve.";
            return SpaceFor(item,p,item);
        }

        internal static bool Overlaps(TowerItem a,Point p,TowerItem b,Point q)
        {
            float dx=Math.Max(0,Math.Abs(p.X-q.X)-a.Base.span-b.Base.span);
            float dy=p.Y-q.Y, gap=MineMap.Footprint*2+10;
            return dx*dx+dy*dy<gap*gap;
        }

        internal static bool Fits(Battlefield map,TowerItem item,Point p,bool reversed)
        {
            int span=item.Base.span;
            if (map.Check(p,out var height,reversed)!=null) return false;
            for(int i=-span;i<=span && span>0;i++)
                if (map.Check(new Point(p.X+i,p.Y),out var h,reversed)!=null || h!=height) return false;
            return true;
        }

        string SpaceFor(TowerItem item,Point p,TowerItem replacing)
        {
            if (!Fits(Map,item,p,Reversed)) return "Place the full wall on one level";
            for (int i=0;i<Expedition.Capacity;i++)
            {
                var other=At(i);
                if (other!=null && other.Item!=replacing && Overlaps(item,p,other.Item,other.Position))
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
                if (item.kitSlot<=0) item.kitSlot=Mastery.EmptySlot();
                Count++;
            }
            Station(item,p,surface);
            return true;
        }

        public bool Swap(TowerItem outgoing,TowerItem reserve)
        {
            if (Phase!=Phase.Plan || outgoing==null || reserve==null || !Mastery.CanUse(Builder,reserve) ||
                Pack.FindTower(outgoing.id)!=outgoing || Pack.FindTower(reserve.id)!=reserve ||
                Line.SlotOf(outgoing.id)<0 || SpaceFor(reserve,Record(outgoing.id).Position,outgoing)!=null ||
                !Line.Replace(outgoing.id,reserve.id)) return false;
            if (reserve.kitSlot<=0)
            {
                reserve.kitSlot=outgoing.kitSlot;
                outgoing.kitSlot=-1;
            }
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
            if (Phase!=Phase.Plan || Count==0 || Paid && !CommitAttempt()) return;
            RefreshHealth();
            StartMeters();
            Phase=Phase.Fight;
        }

        public void RefreshHealth()
        {
            if (Phase!=Phase.Plan) return;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var d=At(i);
                if (d==null) continue;
                int extra=ExtraHealth(d.Item,Chosen(d.Item));
                if (extra==d.ExtraHP) continue;
                d.ExtraHP=extra;
                d.HP=d.MaxHP;
            }
        }

        public void Prepare()
        {
            if (Phase!=Phase.Report || Closed) return;
            if (Paid && Cargo==0) RetrySpent=true;
            if (Cargo>0) Wave++;
            else foreach (var d in Records) d.Meter=new CombatSlice();
            Phase=Phase.Plan;
            Cargo=3;
            Brace=Builder==Builder.Mara;
            WaveGold=Clock=Spawned=Kills=ratKills=0;
            Enemies.Clear();
            Reward="";
            BuilderXP=0;
            Trace.Clear();
            echoes.Clear();
            Drops.Reset();
            Contacts.Clear();
            RuneEvents.Clear();
            Flights.Clear();
            foreach (var d in Records) d.Restore();
        }

        void Damage(Defender d, Crawler e, int amount, bool beam, Delivery delivery=Delivery.Hit)
        {
            if (e.Health<=0) return;
            // Fateweave repeats a portion of already mitigated damage. A fresh
            // burn, by contrast, rolls against the recipient's own resistance.
            bool periodic=delivery==Delivery.Ignite || delivery==Delivery.Burn ||
                delivery==Delivery.Flame || delivery==Delivery.Fateweave;
            int boost=periodic ? Mastery.Increase(Focus.Periodic) : 0;
            if (delivery!=Delivery.Fateweave && delivery!=Delivery.Passive)
            {
                string element=periodic ? "Fire" : Pack.Equipped(d.Item.id,Socket.Type)?.Rule.Element;
                Element type=element=="Fire" ? Element.Fire : element=="Lightning" ? Element.Lightning :
                    element=="Ice" ? Element.Ice : element=="Mystic" ? Element.Mystic : Element.Physical;
                int resistance=e.Habitat==null ? 0 : e.Resistance(type), pen=0;
                if (type==Element.Fire || type==Element.Lightning || type==Element.Ice)
                    boost+=Mastery.Increase(Focus.Elemental);
                if (type==Element.Fire)
                {
                    boost+=Mastery.Increase(Focus.Flame)+Mastery.Increase(periodic ? Focus.Ignite : Focus.FireHit);
                    if (!periodic) pen=Mastery.Increase(Focus.FirePierce);
                }
                if (type==Element.Lightning)
                {
                    boost+=Mastery.Increase(Focus.StormHit);
                    pen=Mastery.Increase(Focus.StormPierce);
                }
                double raw=amount*(100+boost)/100.0;
                double exact=Defenses.Taken(raw,type,0,resistance,!periodic,pen)+e.damageRemainder;
                amount=Defenses.Round(exact);
                e.damageRemainder=exact-amount;
                if (amount==0) return;
            }
            else if (periodic)
            {
                double exact=amount*(100+boost)/100.0+e.damageRemainder;
                amount=Defenses.Round(exact);
                e.damageRemainder=exact-amount;
            }
            amount=Amplify(d,e,amount);
            e.Health-=amount;
            d.WaveDamage+=amount;
            d.Meter.damage[(int)delivery]+=amount;
            e.AddThreat(d,amount*Stats(d.Item).Threat/100);
            if (e.Health==0)
            {
                d.WaveKills++;
                if (Mission==Contract.Hoist && !e.Boss && !e.RangedBody) ratKills++;
                Kills++;
                if (!Drill && !Paid) Drops.Roll(Wave,e.Number,e.Boss);
            }
            if (Builder==Builder.Hag && e.Health>0 && !periodic)
                Repeat(new Echo { Source=d, Enemy=e, Damage=Math.Max(1,amount/5)+(Mastery.Has(Discipline.Blight) ? 2 : 0) });
            Hit?.Invoke(d,e.Position,amount,beam);
        }

        public int PulseTicks => Frequency(TowerCatalog.Action("Challenge"));

        void Fire(Defender d)
        {
            if (d.HP==0) return;
            if (d.TauntCooldown>0) d.TauntCooldown--;
            RunPassives(d,Trigger.Pulse,null,0);
            if (d.Cooldown>0 && --d.Cooldown>0) return;
            if (d.Item.Base.counterOnly) return;
            var weapon=Stats(d.Item);
            var leader=Acquire(d.Position,weapon.Radius,d.Item.Base.Aim);
            if (leader==null) return;
            RecordTempo(d,leader,weapon);
            d.Cooldown=weapon.Interval;
            Shoot(d,leader,weapon);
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
            BankMeters();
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
            AdvanceFlights();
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
