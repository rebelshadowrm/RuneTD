using System;
using System.Collections.Generic;

namespace RuneTD
{
    public sealed partial class MineDefense
    {
        sealed class Echo
        {
            public Defender Source, Ally;
            public Crawler Enemy;
            public int Delay, Period, Remaining, Damage, Heal, Ward, Debt;
            public bool Secondary;
            public string Move;
        }

        readonly List<Echo> echoes=new List<Echo>();
        internal int PendingEchoes => echoes.Count;

        void Repeat(Echo echo)
        {
            echo.Delay=echo.Period=Stats(echo.Source.Item).Period;
            echo.Remaining=20;
            echoes.Add(echo);
        }

        // Retain fractional healing between small pulses on this tower.
        int Healing(Defender source,int amount)
        {
            if (amount==0) return 0;
            int scaled=amount*(100+Mastery.Increase(Focus.Healing))+source.healingCarry;
            source.healingCarry=scaled%100;
            return scaled/100;
        }

        internal void ApplyAid(Defender source,Defender target,int heal,int ward,bool periodic=false)
        {
            if (target.HP<=0) return;
            int restored=Math.Min(Healing(source,heal),target.MaxHP-target.HP);
            target.HP+=restored;
            source.WaveAid+=restored;
            source.Meter.healed+=restored;
            if (ward>0 && (target.Ward==0 || source==target.Protector))
            {
                target.Ward=Math.Min(9,target.Ward+ward);
                target.Protector=source;
            }
            foreach (var enemy in Enemies)
                if (enemy.Position.Distance(target.Position)<250) enemy.AddThreat(source,restored);
            if (!periodic && Builder==Builder.Hag && (restored>0 || ward>0))
            {
                int amount=Mastery.Has(Discipline.Mending) ? 3 : 1;
                Repeat(new Echo { Source=source, Ally=target, Heal=restored>0 ? amount : 0, Ward=ward>0 ? amount : 0 });
            }
        }

        void Wound(Crawler e,Defender d,int amount,bool secondary,bool stagger,string move=null)
        {
            int taken=Math.Min(d.HP,amount);
            d.WaveTaken+=taken;
            if (stagger) d.Meter.delayed+=taken;
            else d.Meter.direct+=taken;
            d.HP-=taken;
            if (stagger) d.Debt-=amount;
            if (d.HP==0) d.Debt=0;
            d.LastHit=$"#{e.Number} {move ?? e.MoveName}"+(secondary ? " • hateful" : "")+(stagger ? " • delayed" : "")+$"  −{taken}";
            Log(e,(secondary ? "Hateful " : "")+(stagger ? "Delayed " : "")+Name(d)+$" −{taken} HP"+(d.HP==0 ? " destroyed" : ""),move);
            if (taken>0) Impact?.Invoke(e,d,taken,secondary);
        }

        internal void PulseEffects()
        {
            if (Builder==Builder.Cantor && Clock>0 && Clock%30==0)
                for(int i=0;i<Expedition.Capacity;i++)
                {
                    var d=At(i);
                    if (d!=null && d.HP>0) d.HP=Math.Min(d.MaxHP,d.HP+Healing(d,Mastery.Has(Discipline.Hymn) ? 5 : 2));
                }

            // Fixed-duration boons gain ticks. Stagger instead pays a fixed debt
            // in two instalments, even when the attacker has already died.
            for(int i=echoes.Count-1;i>=0;i--)
            {
                var effect=echoes[i];
                bool debt=effect.Debt>0;
                if (effect.Source.HP==0 || effect.Ally?.HP==0 ||
                    (!debt && effect.Enemy!=null && (effect.Enemy.Health<=0 || effect.Enemy.Progress>=12)))
                {
                    echoes.RemoveAt(i);
                    continue;
                }
                effect.Remaining--;
                if (--effect.Delay==0)
                {
                    effect.Delay=effect.Period;
                    if (debt)
                    {
                        int amount=(effect.Debt+1)/2;
                        if (effect.Remaining<=20-2*effect.Period) amount=effect.Debt;
                        Wound(effect.Enemy,effect.Ally,amount,effect.Secondary,true,effect.Move);
                        effect.Debt-=amount;
                        if (effect.Debt==0) effect.Remaining=0;
                    }
                    else if (effect.Enemy!=null) Damage(effect.Source,effect.Enemy,effect.Damage,false,Delivery.Fateweave);
                    else ApplyAid(effect.Source,effect.Ally,effect.Heal,effect.Ward,true);
                }
                if (effect.Remaining<=0) echoes.RemoveAt(i);
            }
        }
    }
}
