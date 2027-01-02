using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed class Ember
    {
        public Defender Source;
        public string RuneId;
        // One unit is a hundredth of a second. Keep fractional simulation steps.
        public int Damage, Remaining, Period, Progress, Radius;
        public int Potential => Damage*Remaining;
        public Ember Copy() => new Ember { Source=Source, RuneId=RuneId, Damage=Damage,
            Remaining=Remaining, Period=Period, Radius=Radius };
    }

    public readonly struct RuneEvent
    {
        public readonly int Tick, Target, Amount, Root, Index, Slot;
        public readonly string TowerId, RuneId, Kind;
        public RuneEvent(int tick,Defender source,int slot,string runeId,int target,string kind,int amount,int root,int index)
        {
            Tick=tick; TowerId=source.Item.id; Slot=slot; RuneId=runeId; Target=target;
            Kind=kind; Amount=amount; Root=root; Index=index;
        }
        public string Line => $"{Tick/10f:0.0}s    ·    Slot {Slot}    ·    {Kind}    ·    Enemy {Target}    ·    "+
            (Kind=="Arc" ? $"{Amount} damage   /   root {Root}, jump {Index}" :
             Kind=="Spread" ? $"{Amount} ticks from #{Root}" :
             Kind=="Ignite" ? $"{Amount} ticks" :
             Kind=="Shock" ? $"+{Amount}% taken" :
             Kind=="Tempo" ? $"{Amount/10f:0.0} s saved on slot {Root}" :
             Kind=="Power" || Kind=="Exposed" ? $"+{Amount} damage included in slot {Root}" :
             $"{Amount} damage");
    }

    public sealed partial class MineDefense
    {
        public readonly List<RuneEvent> RuneEvents=new List<RuneEvent>();
        void RecordRune(Defender d,string rune,Crawler target,string kind,int amount,int root=0,int index=0)
        {
            RuneEvents.Add(new RuneEvent(Clock,d,Line.SlotOf(d.Item.id)+1,rune,target.Number,kind,amount,root,index));
        }

        void ApplyPrimary(Defender d,Crawler enemy,Weapon w,int hit)
        {
            if (w.Effect==Operation.Expose)
            {
                enemy.Shock=Defenses.Round(w.Rule.Amount*(100+Mastery.Increase(Focus.Shock))/100.0);
                enemy.ShockUntil=Clock+w.Rule.Duration;
                enemy.ShockSource=d;
                RecordRune(d,w.RuneId,enemy,"Shock",enemy.Shock);
            }
            int amount=w.TickDamage(hit);
            if (amount<=0) return;
            bool ignite=w.Effect==Operation.Burn;
            SetFire(enemy,new Ember { Source=d,RuneId=ignite ? w.RuneId : null,Damage=amount,
                Period=w.BurnPeriod,Remaining=w.BurnCount,Radius=ignite ? w.Rule.Radius : 0 },0);
        }

        void SetFire(Crawler enemy,Ember next,int parent)
        {
            if (enemy.Health<=0 || next.Remaining<=0 || enemy.Fire?.Potential>=next.Potential) return;
            if (parent==0 && enemy.Fire!=null && enemy.Fire.Period==next.Period)
                next.Progress=enemy.Fire.Progress;
            enemy.Fire=next;
            RecordRune(next.Source,next.RuneId,enemy,parent==0 ? "Ignite" : "Spread",next.Remaining,parent);
        }

        readonly List<(Crawler target,Ember copy,int parent)> spreads=new List<(Crawler,Ember,int)>();

        internal void PulseRunes()
        {
            // Finish the current batch first. A new copy cannot tick on the same step.
            spreads.Clear();
            foreach(var e in Enemies)
            {
                var fire=e.Fire;
                if (fire==null || e.Health<=0) continue;
                fire.Progress+=10;
                while (fire.Progress>=fire.Period && fire.Remaining>0 && e.Health>0)
                {
                    fire.Progress-=fire.Period;
                    int before=e.Health;
                    Damage(fire.Source,e,fire.Damage,false,fire.Radius>0 ? Delivery.Ignite : Delivery.Burn);
                    RecordRune(fire.Source,fire.RuneId,e,"Burn",before-e.Health);
                    if (--fire.Remaining==0) { e.Fire=null; break; }
                    if (fire.Radius==0 || e.Health<=0) continue;
                    var other=Acquire(e.Position,fire.Radius,Target.Nearest,null,e);
                    if (other!=null) spreads.Add((other,fire.Copy(),e.Number));
                }
            }
            foreach(var spread in spreads) SetFire(spread.target,spread.copy,spread.parent);
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var d=At(i);
                if (d==null || !d.Support || d.HP==0) continue;
                var w=Stats(d.Item);
                if (w.Effect!=Operation.FlameAura) continue;
                int period=w.Rule.Period*w.Period;
                int pulses=(Clock+1)*10/period-Clock*10/period;
                for(int n=0;n<pulses;n++)
                    foreach(var enemy in Enemies)
                    {
                        if (enemy.Health<=0 || !d.Covers(enemy.Position,w)) continue;
                        int hp=enemy.Health;
                        Damage(d,enemy,w.Rule.Aura,false,Delivery.Flame);
                        RecordRune(d,w.RuneId,enemy,"Flame",hp-enemy.Health);
                    }
            }
        }

        // One source per aura kind. Gear order breaks ties. Auras follow live range
        // and never use the speed bonus when computing their own coverage.
        Defender Aura(Operation op,Point position,Defender exclude,out int strength)
        {
            strength=0;
            Defender source=null;
            for(int i=0;i<Expedition.Capacity;i++)
            {
                var d=At(i);
                if (d==null || d==exclude || d.HP<=0 || !d.Support) continue;
                var rule=Pack.Equipped(d.Item.id,Socket.Type)?.Rule;
                if (rule==null || rule.Support!=op || rule.Aura<=strength) continue;
                if (!d.Covers(position,Project(d.Item,Chosen(d.Item),null,false))) continue;
                strength=rule.Aura;
                source=d;
            }
            if (op==Operation.ShockAura && source!=null)
                strength=Defenses.Round(strength*(100+Mastery.Increase(Focus.Shock))/100.0);
            return source;
        }

        int Tempo(TowerItem item)
        {
            var d=Record(item.id);
            if (d==null || Line.SlotOf(item.id)<0) return 0;
            Aura(Operation.TempoAura,d.Position,d,out int speed);
            return speed;
        }

        void RecordTempo(Defender d,Crawler target,Weapon w)
        {
            var source=Aura(Operation.TempoAura,d.Position,d,out _);
            if (source==null) return;
            int saved=Project(d.Item,Chosen(d.Item),null,false).Interval-w.Interval;
            if (saved>0) RecordRune(source,Pack.Equipped(source.Item.id,Socket.Type).id,target,
                "Tempo",saved,Line.SlotOf(d.Item.id)+1);
        }

        int Amplify(Defender d,Crawler e,int hit)
        {
            var power=Aura(Operation.PowerAura,d.Position,d,out int bonus);
            var expose=Aura(Operation.ShockAura,e.Position,null,out int taken);
            if (e.ShockUntil>Clock && e.Shock>=taken) { expose=e.ShockSource; taken=e.Shock; }
            int amount=Math.Min(e.Health,hit);
            Apply(power,bonus,"Power",d,e,ref amount);
            Apply(expose,taken,"Exposed",d,e,ref amount);
            return amount;
        }

        void Apply(Defender source,int percent,string kind,Defender d,Crawler e,ref int amount)
        {
            if (source==null || amount==e.Health) return;
            int extra=Math.Min(e.Health-amount,(amount*percent+50)/100);
            if (extra==0) return;
            amount+=extra;
            // Bonus is a subset of the attacker's useful damage, never a second hit.
            if (source!=d)
            {
                source.WaveAid+=extra;
                source.Meter.granted+=extra;
                d.Meter.received+=extra;
            }
            RecordRune(source,Pack.Equipped(source.Item.id,Socket.Type).id,e,kind,extra,Line.SlotOf(d.Item.id)+1);
        }
    }
}
