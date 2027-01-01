using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static Color GradeColor(Gear item) => item.Rarity==Quality.Rare ? Gold :
            item.Rarity==Quality.Magic ? RGB(0x9bbeff) : Cream;

        void GearCard(Gear item,int x,string caption)
        {
            Frame(R(x,182,628,524),item==null ? Edge : GradeColor(item),Panel);
            Text(R(x+26,200,572,37),caption,18,Muted,false,-1,true);
            if (item==null)
            {
                var selected=rune!=null ? (Gear)rune : candidate;
                bool full=selected.rolls.Length==Forge.Slots;
                Text(R(x+20,244,588,50),full ? "All four affixes set" : "Eligible affixes",29,Gold,true);
                int row=0;
                foreach (string line in Forge.Options(selected))
                {
                    int y=313+row*47;
                    Fill(R(x+52,y,524,42),Ink);
                    Gem(new Vector2(x+86,y+21),12,Ice);
                    Text(R(x+117,y,445,42),line,20,Cream,false,-1);
                    row++;
                }
                if (full)
                {
                    Cell(gear,3,R(x+225,327,178,178));
                    Text(R(x+22,508,584,47),"Remove the last affix to open a slot.",20,Cream);
                }
                Text(R(x+23,609,582,64),!run.Mastery.Workshop ? "The smith can improve equipment in the Foundry." :
                    full ? "2 Grit recovers 1 Starshard and keeps the first three rolls." :
                    "Chances apply before preview. Cancel keeps the same roll.",18,Muted);
                return;
            }
            var t=item as TowerItem;
            var j=item as RuneItem;
            var name=t!=null ? Label(t) : j.family+"    /    "+j.Slot;
            if (t!=null) Art(t,new Vector2(x+87,298),114);
            else Cell(gear,3,R(x+32,243,108,108));
            Text(R(x+157,237,446,54),name,29,GradeColor(item),true,-1);
            string requirement=t==null ? "" : $"    ·    Builder Lv {t.Required}";
            Text(R(x+159,294,445,30),$"{item.Rarity}    ·    iLvl {item.itemLevel}"+requirement,18,Cream,false,-1);
            Text(R(x+159,325,445,31),item.Tags.ToString(),17,Muted,false,-1);
            Flourish(x+314,373,536);
            if (t!=null)
            {
                Text(R(x+32,389,566,32),"Item         "+ShotLine(run.Stats(t,true)),19,Cream,false,-1);
                Text(R(x+32,424,566,33),(Slot(t)>0 ? "In play     " : "Projected  ")+ShotLine(run.Stats(t)),19,Ice,false,-1);
                Text(R(x+32,462,566,30),$"Sockets    {SocketName(t,Socket.Type)}   /   {SocketName(t,Socket.Augment)}   /   {SocketName(t,Socket.Modification)}",18,Muted,false,-1);
            }
            else
            {
                Text(R(x+32,389,566,32),RuneText(j),19,Cream,false,-1);
                Text(R(x+32,424,566,33),pinned!=null ? "On "+Label(pinned)+"    "+ShotLine(run.Project(pinned,run.Chosen(pinned),j)) :
                    "Choose a tower to preview.",18,Ice,false,-1);
                Text(R(x+32,462,566,30),"Owner    "+Owner(j.towerId),18,Muted,false,-1);
            }
            if (item.rolls.Length==0) Text(R(x+32,537,566,57),"No affixes",21,Muted,false,-1);
            for (int i=0;i<item.rolls.Length;i++)
            {
                int y=509+i*43;
                var a=item.rolls[i];
                Fill(R(x+23,y,582,40),Ink);
                Text(R(x+36,y,62,40),"T"+a.tier,18,GradeColor(item),false,-1,true);
                Text(R(x+107,y,485,40),a.Description,19,Cream,false,-1);
            }
        }

        MineDefense.WorkOrder order;
        string notice;

        void CloseDetails()
        {
            if (showStats) { showStats=false; return; }
            if (order!=null) { order.Cancel(); order=null; }
            else
            {
                inspecting=false;
                if (filter==Filter.Rare)
                {
                    RefreshList();
                    Gear item=rune!=null ? (Gear)rune : candidate;
                    if (!visible.Contains(item))
                    {
                        filter=Filter.All;
                        RefreshList();
                    }
                    packPage=visible.IndexOf(item)/PageSize;
                }
            }
            notice=null;
        }

        void Spend()
        {
            bool applied=order.Confirm(()=>{ Save(); return saved; });
            notice=applied ? "Saved. The item's sockets and tree are unchanged." : "Could not save. No materials spent.";
            order=null;
        }

        void Bench(Gear selected)
        {
            var m=run.Mastery;
            var step=MineDefense.NextStep(selected);
            string[] lessons={"Plain to magic","Add magic affix","Promote to rare","Add rare affix","Repair fourth affix"};
            for (int i=0;i<5;i++)
            {
                var supply=(SupplyKind)i;
                bool available=run.CannotCraft(selected,supply)==null;
                int x=154+i*211;
                Button(R(x,717,207,57),$"    {supply.Name()}   {m.stock[i]}",available ? ()=>{
                    order=run.PreviewCraft(selected,supply);
                    notice=null;
                } : null,available && supply==step && i<4,17);
                Inclusion(i+1,R(x+9,730,31,31));
                Text(R(x,776,207,32),lessons[i],16,available ? Cream : Muted);
            }
            Button(R(1220,717,221,57),"Back",Back);
            string info=step==SupplyKind.Scrap ? "Repair the fourth affix for 2 Grit. Recover 1 Starshard and keep the item rare." :
                $"Preview for free. Spend 1 {step.Name()} to add a roll. Only the fourth affix can be removed.";
            if (m.stock[(int)step]<MineDefense.Price(step)) info="Earn more "+step.Name()+" by defending the Foundry.";
            Text(R(132,87,1336,43),"Workbench",29,Gold,true);
            Text(R(132,132,1336,38),notice ?? info,21,notice==null ? Cream : saved ? Mint : Red);
        }

        void DetailsDialog()
        {
            Gear selected=rune!=null ? (Gear)rune : candidate;
            Gear other=rune==null ? (Gear)pinned : run.Pack.Equipped(pinned?.id,rune.Slot);
            if (other==selected) other=null;
            Frame(R(109,77,1382,745),Copper,Ink);
            if (showStats) { StatReport(); return; }
            if (order!=null)
            {
                var cost=order.Cost;
                string description=cost==SupplyKind.Scrap ? $"Remove fourth affix   ·   Recover 1 {MineDefense.NextStep(order.Result).Name()}" :
                    $"Add one affix   ·   {order.Result.Rarity}";
                Text(R(140,99,1320,63),"Workbench    /    "+description,29,Gold,true);
                GearCard(order.Item,152,"BEFORE");
                GearCard(order.Result,819,"AFTER");
                Text(R(154,725,676,66),$"Cost    {MineDefense.Price(cost)} {cost.Name()}    ·    You have {run.Mastery.stock[(int)cost]}",23,Cream,false,-1);
                Button(R(835,726,280,67),"Cancel",Back);
                Button(R(1122,726,319,67),"Spend and save",Spend,true);
                return;
            }
            bool unlocked=run.Mastery.Workshop && !run.Drill;
            if (unlocked) Bench(selected);
            else Text(R(140,99,1320,63),"Equipment",38,Cream,true);
            GearCard(selected,152,"INVENTORY");
            if (rune==null) Button(R(503,191,248,48),"Stat sources",()=>{ showStats=true; statPage=0; },true,18);
            GearCard(other,819,other==null ? "ROLL POOL" :
                rune==null ? "ON THE FIELD" : "IN THIS SOCKET");
            if (unlocked) return;
            Text(R(154,735,939,49),"Lower intervals fire faster. Higher tiers unlock at item levels 3 and 5.",19,Muted,false,-1);
            Button(R(1140,726,301,67),"Back",Back);
        }
    }
}
