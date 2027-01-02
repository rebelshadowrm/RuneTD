using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        int chapter;
        void Contracts()
        {
            var m=Progress;
            Button(R(55,65,328,66),m.ticket.Active ? "Stash locked on expedition" : m.crystals>0 ? $"Town   ·   {m.crystals} glowstone   [ I ]" : "Town stash    [ I ]",
                m.ticket.Active ? null : Visit,true,19);
            Text(R(0,52,1600,92),"Campaign",53,Cream,true);
            Text(R(0,147,1600,45),$"{CharacterName}   ·   {Guild.Classes[(int)builder]}   ·   Level {m.Level}    ·    {m.xp%50}/50 XP    ·    {m.pack.towers.Count} towers in inventory",22,Gold);
            if (chapter==0)
            {
                ContractCard(Contract.Rescue,44,"Glowstone Mine","I   ·   Rescue",
                    "Keep the beetles away from the cart\nwhile Pell recovers the lost glowstone.",
                    "Replay for gear   ·   First level claimed","From the west   ·   Boss on wave 10");
                ContractCard(Contract.Hoist,556,"East Hoist","II   ·   Follow the stamp",
                    "Someone cut the brake line. Guard the\nhoist while Pell gets the cage moving.",
                    "Vanguard after wave 1   ·   Fire from wave 3","From the east   ·   Bosses on 5 and 10");
                ContractCard(Contract.Sluice,1068,"Lower Sluice","III   ·   Break the seal",
                    "The stolen cargo went downriver.\nHold the gate while Pell drains the lock.",
                    "Chime, a spare Arrow and your first Mod","From the west   ·   Bosses on 5 and 10");
                if (m.CanEnter(Contract.Foundry))
                    Button(R(1100,800,404,66),"To the Foundry   ›",()=>chapter=1,true);
            }
            else
            {
                ContractCard(Contract.Foundry,44,"Ash Foundry","IV   ·   Forged orders",
                    "A forged seal sent the carts astray.\nDefend the smith while she casts a key.",
                    "Supplies after wave 1   ·   Rare Arrow by 3","From the east   ·   Bosses on 5 and 10");
                ContractCard(Contract.Spillway,556,"Jade Spillway","V   ·   The sunken ledger",
                    "The smith’s key fits the sluice gate.\nKeep the road clear as Pell dives for proof.",
                    "Every 6 s, a surge speeds up enemies","From the west   ·   Bosses on 5 and 10");
                ContractCard(Contract.Vault,1068,"Sealed Vault","VI   ·   The Collector",
                    "The ledger points to the old vault.\nStop the Collector and reclaim the cargo.",
                    "Eclipses cut ridge range by 1 m","From the east   ·   Bosses on 5 and 10");
                if (m.ExpeditionsUnlocked) Button(R(1100,800,404,66),m.ticket.Active ? "Resume contract   ›" : "Contracts   ›",OpenSurveys,true);
                Button(R(95,800,404,66),"‹   Mine chapters",()=>chapter=0);
            }
            Button(R(558,800,227,66),"Characters",Back);
            Button(R(798,800,240,66),m.Points>0 ? $"Passives  (+{m.Points})" : "Passives",OpenTraining);
            Button(R(1230,65,320,66),"Practice   ·   Threat",()=>EnterMine(true));
        }

        void ContractCard(Contract id,int x,string title,string chapter,string story,string lesson,string approach)
        {
            var record=Progress.Progress(id);
            bool rescue=id==Contract.Rescue;
            bool unlocked=Progress.CanEnter(id);
            bool cleared=rescue || (record?.runs ?? 0)>0;
            Frame(R(x,244,488,514),!unlocked || cleared ? Edge : Gold,Ink);
            var pool=Habitat.For(id);
            Monster(pool,0,R(x+15,262,98,98));
            Monster(pool,1,R(x+57,302,84,84));
            Text(R(x+148,273,320,35),chapter,19,Gold,false,-1,true);
            Text(R(x+146,309,323,55),title,31,Cream,true,-1);
            Flourish(x+244,391,412);
            Text(R(x+10,397,468,67),story,21,Cream);
            Text(R(x+10,464,468,34),pool.Summary,17,Mint);
            Text(R(x+10,501,468,35),approach,19,Muted);
            Text(R(x+10,544,468,35),lesson,19,Ice);
            string progress=(record?.paid ?? 0)>0 ? $"Restart at 1   ·   Rewards resume at {record.paid+1}" :
                "5 builder XP per wave   ·   10 on boss waves";
            Text(R(x+10,590,468,33),rescue ? "10 waves   ·   Unlimited retries" : progress,18,Gold);
            string lockText=id==Contract.Spillway ? "Clear Ash Foundry first" :
                id==Contract.Vault ? "Clear Jade Spillway first" : "Clear East Hoist first";
            Button(R(x+34,650,420,70),!unlocked ? lockText : cleared ? "Replay chapter" : "Start chapter",
                !unlocked ? null : rescue ? ()=>Show(Page.Story) : ()=>EnterMine(false,id),true,23);
        }
    }
}
