using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        Contract site;
        int tier;
        Risk risks;

        void OpenSurveys()
        {
            site=Contract.Rescue;
            tier=roster.For(builder).OpenTier;
            risks=Risk.None;
            Show(Page.Surveys);
        }

        void Buy(Survey offer)
        {
            var booked=MineDefense.Book(builder,roster.For(builder),offer,()=>{ Save(); return saved; });
            if (booked!=null) EnterMine(false,offer.Site,booked);
        }

        void SurveyBoard()
        {
            var m=roster.For(builder);
            var route=new Survey(site,tier,risks);
            Frame(R(54,41,1492,820),Copper,Ink);
            Emblem(builder,R(103,70,100,100));
            Text(R(230,66,820,65),"Pell’s expeditions",43,Cream,true,-1);
            Text(R(232,132,1030,40),"Glowstone dust draws fresh swarms. Hold the cart for ten waves.",21,Muted,false,-1);
            Text(R(1166,81,315,62),$"{m.Scrap} Scrap",31,Gold,true,1);
            Flourish(800,196,1370);
            Text(R(109,221,450,52),"Destination",28,Gold,true,-1);
            for(int i=0;i<Survey.Names.Length;i++)
            {
                var id=(Contract)i;
                Button(R(105,285+i*78,392,63),Survey.Names[i],m.Cleared(id) ? ()=>site=id : null,site==id,22);
            }
            Frame(R(547,225,942,485),Edge,Panel);
            Text(R(582,249,420,50),"Threat level",27,Cream,true,-1);
            for(int i=1;i<=Survey.MaxTier;i++)
            {
                int level=i;
                Button(R(873+(i-1)*194,248,181,57),$"Tier {i}",()=>tier=level,tier==i,20);
            }
            Text(R(583,320,858,39),$"+{route.HealthPercent}% enemy health    ·    {route.Warning}",21,Ice,false,-1);
            Text(R(582,371,860,41),"Each optional risk adds 1 Scrap, 10 XP and 1 item level.",19,Muted,false,-1);
            Button(R(582,426,418,61),route.Has(Risk.Reach) ? "Reach   ·   On" : "Reach   ·   Off",
                ()=>risks^=Risk.Reach,route.Has(Risk.Reach),21);
            Button(R(1020,426,425,61),route.Has(Risk.Fury) ? "Fury   ·   On" : "Fury   ·   Off",
                ()=>risks^=Risk.Fury,route.Has(Risk.Fury),21);
            Text(R(582,491,418,45),"Enemy attacks reach 1 m farther.",19,Muted);
            Text(R(1020,491,425,45),"Each enemy hit deals 4 more damage.",19,Muted);
            Text(R(584,555,868,42),$"Victory    ·    {route.Prize} Scrap    ·    {route.Experience} XP    ·    Rare Arrow base, item level {route.ItemLevel}",22,Gold,false,-1,true);
            Text(R(584,608,862,78),"One free wave retry shared across all ten waves.\nDefeat or leaving costs the entry fee. No loot before victory.",21,Cream,false,-1);
            Button(R(105,760,392,63),"‹   Free contracts",Back);
            var error=m.Refusal(route);
            Text(R(550,737,556,101),error ?? "Earn more Scrap in Ash Foundry.\nEntry is charged immediately.",19,error==null ? Muted : Red,false,-1);
            Button(R(1114,751,375,77),$"Enter for {tier} Scrap",error==null ? ()=>Buy(route) : null,true,23);
        }
    }
}
