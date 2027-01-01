using System;
using System.Linq;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        bool meterOpen, segmentMenu;
        int segment, meterPage;
        TowerItem meterItem;
        static readonly string[] DeliveryNames={
            "Primary hit","Bounce","Splash","Chain","Ignite","Burn","Flame aura","Fateweave","Passive"
        };

        void OpenMeter()
        {
            meterItem=pinned ?? run.At(0)?.Item ?? run.Records.FirstOrDefault()?.Item;
            meterPage=segment=0;
            segmentMenu=false;
            meterOpen=true;
        }

        void MeterLine(int x,int y,int width,string name,int value,int total,Color tint)
        {
            var rect=R(x,y,width,34);
            Fill(rect,Ink);
            if (total>0) Fill(R(x,y,width*Mathf.Clamp01((float)value/total),34),Fade(tint,.22f));
            Text(R(x+8,y,width-68,34),name,17,Cream,false,-1);
            Text(R(x+width-79,y,70,34),value.ToString(),17,tint,true,1);
        }

        void Meter()
        {
            Frame(R(150,78,1300,744),Copper,Ink);
            Text(R(192,99,500,57),"Combat details",35,Cream,true,-1);
            bool live=run.Attempt;
            int latest=live || run.Finished ? run.Wave : run.Wave-1;
            string current=latest==0 ? "Current" : (live ? "Current" : "Latest")+$"   ·   Wave {latest}";
            string title=segment<0 ? "Overall" : segment==0 ? current : $"Wave {segment}";
            var items=run.Records.Select(d=>new {d.Item, stats=run.Measure(d.Item.id,segment)})
                .OrderByDescending(r=>r.stats.Total).ToArray();
            var s=run.Measure(meterItem?.id,segment);
            Text(R(669,107,393,44),$"{s.ticks*.1f:0.0} s    ·    {items.Sum(r=>r.stats.Total)} team damage",20,Muted,false,1);
            Button(R(1096,102,312,53),title+(segmentMenu ? "    −" : "    +"),()=>segmentMenu=!segmentMenu,true,19);
            Frame(R(187,178,348,522),Edge,Panel);
            Frame(R(549,178,423,522),Edge,Panel);
            Frame(R(986,178,423,522),Edge,Panel);
            Text(R(208,191,300,40),"Damage by tower",22,Gold,true,-1);
            int maximum=items.Length==0 ? 0 : items[0].stats.Total;
            for(int i=0;i<8 && i+meterPage*8<items.Length;i++)
            {
                var entry=items[i+meterPage*8];
                var rect=R(201,243+i*48,320,43);
                bool hover=Hot(rect,()=>meterItem=entry.Item);
                if (meterItem==entry.Item || hover) Frame(rect,hover ? Gold : Ice,Ink);
                MeterLine(206,(int)rect.y+4,310,Label(entry.Item),entry.stats.Total,maximum,Ice);
            }
            if (items.Length>8)
            {
                Button(R(204,638,147,44),"Previous",meterPage>0 ? ()=>meterPage-- : null,false,16);
                Button(R(360,638,147,44),"Next",(meterPage+1)*8<items.Length ? ()=>meterPage++ : null,false,16);
            }
            Text(R(569,191,380,40),meterItem==null ? "No tower" : Label(meterItem),23,Gold,true,-1);
            Text(R(569,236,380,42),$"{s.Total} damage   ·   {s.Total*10f/Math.Max(1,s.ticks):0.0} DPS",21,Ice,true,-1);
            int y=291;
            for(int i=0;i<s.damage.Length;i++)
            {
                if (s.damage[i]==0) continue;
                MeterLine(569,y,383,i==0 && meterItem.Base.counterOnly ? "Thorns" : DeliveryNames[i],s.damage[i],s.Total,i==(int)Delivery.Fateweave ? RGB(0xe5afff) : Ice);
                y+=39;
            }
            if (s.Total==0) Text(R(569,291,384,40),"No damage in this segment",18,Muted,false,-1);
            Text(R(569,647,383,38),$"Adjusted DPS   {s.Adjusted*10f/Math.Max(1,s.ticks):0.0}",19,Mint,true,-1);
            Text(R(1007,191,377,40),$"Damage taken    {s.Taken}",22,Gold,true,-1);
            MeterLine(1007,244,380,"Immediate",s.direct,s.Taken,Red);
            int innate=meterItem?.Base.stagger ?? 0;
            bool hag=builder==Builder.Hag;
            MeterLine(1007,284,380,hag ? "Fateweave  ·  delayed" : "Stagger  ·  delayed",s.delayed,s.Taken,RGB(0xe5afff));
            if (hag || innate>0)
            {
                string timing=s.interval<0 ? "Variable tick interval" : s.interval>0 ? $"Ticks every {s.interval/10f:0.#} s" : "No ticks recorded";
                Text(R(1007,330,380,61),$"{timing}   ·   {s.pending} HP pending\n{(hag ? 50+innate/2 : innate)}% of incoming damage is delayed.",17,Muted,false,-1);
            }
            Text(R(1007,396,377,42),"Support",22,Gold,true,-1);
            int aid=s.healed+s.absorbed+s.granted;
            MeterLine(1007,451,380,"Healing",s.healed,aid,Mint);
            MeterLine(1007,492,380,"Ward absorbed",s.absorbed,aid,Mint);
            MeterLine(1007,533,380,"Bonus damage given",s.granted,aid,Mint);
            MeterLine(1007,574,380,"Bonus damage received",s.received,s.Total,Ice);
            Text(R(1007,620,380,64),"Adjusted DPS credits bonus damage\nto the tower that granted it.",17,Muted,false,-1);
            bool partial=run.History.Count==0 ? run.Wave>1 : run.History[0].wave>1;
            Text(R(194,718,938,69),partial ? "Earlier waves from an older save have no detailed records." :
                live ? "Current attempt included. Retrying discards the failed attempt." :
                "Choose a wave or Overall to compare towers. DPS uses the full segment time.",18,Muted,false,-1);
            Button(R(1162,723,245,62),"Back",Back,true);
            if (!segmentMenu) return;
            Frame(R(1095,157,315,16+43*(2+latest)),Copper,Ink);
            for(int i=-1;i<=latest;i++)
            {
                int choice=i;
                Button(R(1103,165+43*(i+1),299,41),i<0 ? "Overall" : i==0 ? current : $"Wave {i}",
                    ()=>{segment=choice; meterPage=0; segmentMenu=false;},segment==i,17);
            }
        }
    }
}
