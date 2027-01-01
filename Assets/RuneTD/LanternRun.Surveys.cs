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
            var m=roster.For(builder);
            site=m.ticket.Active ? m.ticket.site : Contract.Rescue;
            tier=m.ticket.Active ? m.ticket.tier : m.OpenTier;
            risks=m.ticket.Active ? m.ticket.risks : Risk.None;
            Show(Page.Surveys);
        }

        bool SaveSurvey() { Save(); return saved; }

        void LeaveField()
        {
            if (run.Paid && run.Phase==Phase.Plan && !run.SavePlan()) return;
            if (run.Paid && !saved && !SaveSurvey()) return;
            Show(Page.Title);
        }

        void ContinueSurvey()
        {
            var game=MineDefense.Resume(builder,roster.For(builder),SaveSurvey);
            if (game!=null) EnterMine(false,game.Mission,game);
        }

        void Buy(Survey offer)
        {
            var booked=MineDefense.Book(builder,roster.For(builder),offer,SaveSurvey);
            if (booked!=null) EnterMine(false,offer.Site,booked);
        }

        void SurveyBoard()
        {
            var m=roster.For(builder);
            var ticket=m.ticket;
            bool active=ticket.Active;
            var route=new Survey(site,tier,risks);
            Frame(R(54,41,1492,820),Copper,Ink);
            Emblem(builder,R(103,70,100,100));
            Text(R(230,66,820,65),"Pell’s expeditions",43,Cream,true,-1);
            var native=Habitat.For(site);
            var shooter=native.Shooter;
            string attacks=shooter.Signature.Name+(tier>=2 ? " + "+shooter.Advanced.Name : "");
            Text(R(232,132,930,40),native.Summary+"    ·    "+attacks,20,Mint,false,-1);
            Text(R(1166,81,315,62),$"{m.Scrap} Grit",31,Gold,true,1);
            Flourish(800,196,1370);
            Text(R(109,221,450,52),"Destination",28,Gold,true,-1);
            for(int i=0;i<Survey.Names.Length;i++)
            {
                var id=(Contract)i;
                Button(R(105,285+i*78,392,63),(active && site==id ? "›   " : "")+Survey.Names[i],!active && m.Cleared(id) ? ()=>site=id : null,site==id,22);
            }
            Frame(R(547,225,942,485),Edge,Panel);
            Text(R(582,249,420,50),"Threat level",27,Cream,true,-1);
            for(int i=1;i<=Survey.MaxTier;i++)
            {
                int level=i;
                Button(R(873+(i-1)*194,248,181,57),(active && tier==i ? "›   " : "")+$"Tier {i}",active ? null : ()=>tier=level,tier==i,20);
            }
            Text(R(583,320,858,39),$"+{route.HealthPercent}% enemy health    ·    {route.Warning}",21,Ice,false,-1);
            Text(R(582,371,860,41),"Each optional risk adds 1 Grit, 10 XP and 1 item level.",19,Muted,false,-1);
            Button(R(582,426,263,61),route.Has(Risk.Reach) ? "Reach   ·   On" : "Reach   ·   Off",
                active ? null : ()=>risks^=Risk.Reach,route.Has(Risk.Reach),21);
            Button(R(1134,426,310,61),route.Has(Risk.Fury) ? "Fury   ·   On" : "Fury   ·   Off",
                active ? null : ()=>risks^=Risk.Fury,route.Has(Risk.Fury),21);
            Text(R(582,491,263,45),"+1 m attack range",19,Muted);
            Text(R(1134,491,310,45),"+4 damage per hit",19,Muted);
            Button(R(855,426,269,61),route.Has(Risk.Migration) ? "Migration   ·   On" : "Migration   ·   Off",
                active ? null : ()=>risks^=Risk.Migration,route.Has(Risk.Migration),20);
            Text(R(850,491,280,45),native.Visitors,18,route.Has(Risk.Migration) ? Mint : Muted);
            Text(R(584,555,868,42),$"Victory    ·    {route.Prize} Grit    ·    {route.Experience} XP    ·    Rare Arrow base, item level {route.ItemLevel}",22,Gold,false,-1,true);
            Text(R(584,608,862,78),active ? $"Wave {ticket.wave}    ·    "+(ticket.spent || ticket.state==Outcome.Retry ? "Last attempt" : "One free retry left")+
                "\nLeaving during combat counts as a loss. No loot before victory." :
                "One free retry per expedition. Quitting mid-wave counts as a loss.\nOn defeat you lose the entry fee. Loot is paid only on victory.",21,Cream,false,-1);
            Button(R(105,760,392,63),"‹   Free contracts",Back);
            if (active)
            {
                Text(R(550,737,556,101),$"{Survey.Names[(int)site]}    ·    Tier {tier}    ·    Paid\n"+
                    (ticket.state==Outcome.Retry ? "Move towers before your last try." : "Your formation and tower XP are saved."),19,Ice,false,-1);
                Button(R(1114,751,375,77),(ticket.state==Outcome.Retry ? "Retry wave " : "Resume wave ")+ticket.wave,ContinueSurvey,true,23);
                return;
            }
            var error=m.Refusal(route);
            Text(R(550,737,556,101),error ?? (ticket.state==Outcome.None ? "Earn more Grit in Ash Foundry." :
                $"Last trip    ·    Tier {ticket.tier}    ·    {ticket.state} on wave {ticket.wave}")+"\nEntry is charged immediately.",19,error==null ? Muted : Red,false,-1);
            Button(R(1114,751,375,77),$"Enter for {tier} Grit",error==null ? ()=>Buy(route) : null,true,23);
        }
    }
}
