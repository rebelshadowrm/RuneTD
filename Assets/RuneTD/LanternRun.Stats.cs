using System.Collections.Generic;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        bool showStats;
        int statPage;
        readonly List<string> sources=new List<string>();

        void StatReport()
        {
            var t=candidate;
            sources.Clear();
            var w=run.Project(t,run.Chosen(t),null,true,sources);
            Text(R(159,98,942,62),Label(t)+"    /    Stat sources",34,Cream,true,-1);
            Text(R(1050,106,382,46),Slot(t)>0 ? "Deployed" : "Reserve preview",21,Ice,false,1);
            Frame(R(152,182,618,511),Edge,Panel);
            Frame(R(789,182,656,511),Edge,Panel);
            Text(R(181,200,553,52),"Effective stats",26,Gold,true,-1);
            Text(R(182,268,552,39),ShotLine(w),22,Cream,false,-1);
            Text(R(182,311,552,40),$"Splash radius   {w.Splash/50f:0.##} m    ·    "+
                (w.Speed>0 ? $"Projectile   {w.Speed/50f:0.##} m/s" : "Instant impact"),19,Ice,false,-1);
            Text(R(182,359,552,39),$"{w.Health} HP    ·    {w.Armor} armor    ·    {(10000-Defenses.HitChanceBP(w.Evasion))/100f:0.#}% evasion",20,Cream,false,-1);
            int strip=run.Phase==Phase.Fight && Slot(t)>0 ? run.Record(t.id).Stripped(run.Clock) : 0;
            Text(R(182,403,552,39),$"Fire {Defenses.Effective(w.FireRes)}%    ·    Cold {Defenses.Effective(w.IceRes)}%    ·    "+
                $"Lightning {Defenses.Effective(w.LightningRes)}%    ·    Mystic {Defenses.Effective(w.MysticRes,strip:strip)}%",18,Muted,false,-1);
            string aim=t.Base.counterOnly ? "Attacker" : t.Base.Aim==Target.FurthestAlong ? "Furthest along" :
                t.Base.Aim==Target.HighestHealth ? "Highest HP" : t.Base.Aim==Target.LowestHealth ? "Lowest HP" : "Nearest";
            Text(R(182,449,552,39),$"Damage threat    {w.Threat}%    ·    Aim    {aim}",19,Cream,false,-1);
            if (w.Armor>0) Text(R(182,490,552,36),
                $"Physical hits    4 → {Defenses.Armoured(4,w.Armor):0.#} HP    ·    16 → {Defenses.Armoured(16,w.Armor):0.#} HP",18,Ice,false,-1);
            else Flourish(460,512,528);
            int y=536;
            foreach(var k in run.Passives(t))
            {
                string amount=k.amount>0 ? k.amount.ToString() : "";
                if (k.percent>0) amount+=(k.amount>0 ? " + " : "")+k.percent+"%";
                string timing=k.When==Trigger.Hurt ? "when hurt" : k.When==Trigger.PrimaryDamage ? "on hit" : $"every {k.period/10f:0.#} s";
                string detail=k.Action==Payload.Threat ? $"Threat every {run.Frequency(k)/10f:0.#} s" :
                    k.Action==Payload.Aid ? "Healing and ward" : $"{amount} damage {timing}";
                Text(R(182,y,550,37),$"{k.key}    ·    {detail}    ·    {k.radius/50f:0.##} m",18,Gold,false,-1);
                y+=40;
            }
            if (t.Base.counterOnly) Text(R(182,y,550,37),$"Thorns only   ·   One return hit per {w.Interval/10f:0.#} s",18,Gold,false,-1);
            if (t.Base.block>0) Text(R(182,y,550,37),$"Block   ·   {Mathf.Min(t.Base.block,50)}% after evasion",18,Gold,false,-1);
            if (t.Base.stagger>0) Text(R(182,y,550,37),$"Stagger   ·   Delay {t.Base.stagger}% of incoming damage",18,Gold,false,-1);
            if (y==536) Text(R(182,y,550,37),FocusEffect(w),19,Gold,false,-1);
            Text(R(818,200,594,52),"Contributions",26,Gold,true,-1);
            const int rows=10;
            for(int i=0;i<rows;i++)
            {
                int n=i+statPage*rows;
                if (n>=sources.Count) break;
                int top=261+i*41;
                if (i%2==0) Fill(R(813,top,605,39),Ink);
                Text(R(833,top,565,39),sources[n],19,Cream,false,-1);
            }
            Text(R(157,712,600,74),"Area increases splash radius. Armor reduces physical hits.\nResistance mitigates up to 75%. Gain uses the full stat.",18,Muted,false,-1);
            Button(R(790,723,190,60),"Previous",statPage>0 ? ()=>statPage-- : null);
            Button(R(991,723,190,60),"Next",(statPage+1)*rows<sources.Count ? ()=>statPage++ : null);
            Button(R(1194,723,251,60),"Back",Back,true);
        }
    }
}
