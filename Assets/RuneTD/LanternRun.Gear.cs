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
                Text(R(x+23,609,582,64),!run.Mastery.Workshop ? "Pell will teach you to crack glowstone." :
                    full ? "2 Grit recovers 1 Starshard and keeps the first three rolls." :
                    "Right-click a currency stack in your inventory.",18,Muted);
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
            Text(R(x+159,325,445,31),t==null ? item.Tags.ToString() : "Requires "+t.Requirements,17,t==null || run.Mastery.CanUse(builder,t) ? Muted : RGB(0xff8369),false,-1);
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
                Text(R(x+32,424,566,33),SocketHost!=null ? "On "+Label(SocketHost)+"    "+ShotLine(run.Project(SocketHost,run.Chosen(SocketHost),j)) :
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

        void CloseDetails()
        {
            if (showStats) { showStats=false; return; }
            inspecting=false;
        }

        void DetailsDialog()
        {
            Gear selected=rune!=null ? (Gear)rune : candidate;
            Gear other=rune==null ? (Gear)pinned : run.Pack.Equipped(SocketHost?.id,rune.Slot);
            if (other==selected) other=null;
            Frame(R(109,77,1382,745),Copper,Ink);
            if (showStats) { StatReport(); return; }
            Text(R(140,99,1320,63),"Equipment",38,Cream,true);
            GearCard(selected,152,"INVENTORY");
            if (rune==null) Button(R(503,191,248,48),"Stat sources",()=>{ showStats=true; statPage=0; },true,18);
            GearCard(other,819,other==null ? "ROLL POOL" :
                rune==null ? "ON THE FIELD" : "IN THIS SOCKET");
            Text(R(154,735,939,49),"Lower intervals fire faster. Higher tiers unlock at item levels 3 and 5.",19,Muted,false,-1);
            Button(R(1140,726,301,67),"Back",Back);
        }
    }
}
