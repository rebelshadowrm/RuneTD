using UnityEngine;
using UnityEngine.InputSystem;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        Gear hovered;
        Inventory hoverOwner;
        bool replayAlt;
        bool Advanced => replaying ? replayAlt : Keyboard.current?.altKey.isPressed==true;

        void Hover(Rect cell,Gear item,Inventory owner)
        {
            if (modal || !cell.Contains(pointer)) return;
            hovered=item;
            hoverOwner=owner;
        }

        static string ItemName(Gear item) => item is TowerItem t ? t.Name : ((RuneItem)item).family.ToString();

        static string Flavor(Gear item)
        {
            if (item is RuneItem rune) return rune.Rule.Describe(TowerBase.Arrow);
            switch (((TowerItem)item).family)
            {
                case TowerBase.Cannon: return "A heavy shell bursts over clustered enemies.";
                case TowerBase.Vanguard: return "Draws nearby attackers to the front line.";
                case TowerBase.Bounce: return "A single shot ricochets through the pack.";
                case TowerBase.Chime: return "The bell restores wounded allies.";
                default: return "Picks off one target at a time.";
            }
        }

        void ItemTip()
        {
            var item=hovered;
            var tower=item as TowerItem;
            var jewel=item as RuneItem;
            bool alt=Advanced;
            Color trim=GradeColor(item);
            int extra=alt ? 26 : 0;
            int h=(tower!=null ? 245 : 215)+extra+item.rolls.Length*(32+extra);
            float x=pointer.x<1050 ? pointer.x+29 : pointer.x-523;
            if (page==Page.Town && view==View.Vendor && Shift(leftPane,leftShift).Contains(pointer))
            {
                var pane=Shift(leftPane,leftShift);
                x=pane.xMax<=1090 ? pane.xMax+12 : pane.x-506;
            }
            float y=Mathf.Clamp(pointer.y-h*.42f,9,(page==Page.Town ? 812 : 891)-h);
            var card=R(x,y,494,h);
            Fill(R(x+5,y+6,494,h),Fade(Color.black,.58f));
            Frame(card,trim,Ink);
            Fill(R(x+6,y+6,482,60),Color.Lerp(Panel,trim,.13f));
            Text(R(x+10,y+6,474,36),ItemName(item),25,trim,true);
            string kind=tower!=null ? "Requires "+tower.Requirements : jewel.Slot+" rune";
            Text(R(x+12,y+39,470,24),item.Rarity+"    ·    "+kind,16,tower!=null && !run.Mastery.CanUse(builder,tower) ? RGB(0xff8369) : Cream);
            float row=y+70;
            if (alt)
            {
                Text(R(x+8,row,478,25),$"Item level {item.itemLevel}    ·    {item.Tags}",16,Gold);
                row+=26;
            }
            if (tower!=null)
            {
                var w=new Weapon(tower,null,1,false);
                Text(R(x+8,row,478,28),Flavor(item),17,Gold);
                row+=30;
                Text(R(x+8,row,478,30),ShotLine(w),19,Cream);
                Text(R(x+8,row+31,478,26),$"{w.Health} HP    ·    {w.Armor} armor    ·    {w.Evasion} evasion",17,Muted);
                string SlotLine(Socket slot) => hoverOwner.Equipped(tower.id,slot)?.family.ToString() ?? "—";
                Text(R(x+8,row+60,478,28),$"Sockets    {SlotLine(Socket.Type)}   /   {SlotLine(Socket.Augment)}   /   {SlotLine(Socket.Modification)}",17,Ice);
            }
            else
            {
                var host=hoverOwner.FindTower(jewel.towerId);
                Text(R(x+8,row,478,29),jewel.Rule.Describe(host?.family ?? TowerBase.Arrow),17,Ice);
                Text(R(x+8,row+31,478,26),host!=null ? "Socketed in "+host.Name : "Unsocketed    ·    Arrow preview",17,Muted);
                Text(R(x+8,row+60,478,28),jewel.Tags.ToString(),16,Cream);
            }
            row+=94;
            Fill(R(x+30,row,434,1),Edge);
            foreach(var roll in item.rolls)
            {
                if (alt) { Text(R(x+5,row+3,484,25),Forge.Detail(roll),16,Muted); row+=26; }
                Text(R(x+8,row+1,478,31),roll.Description,19,RGB(0xa9c8ff),false,0,true);
                row+=32;
            }
            Text(R(x+8,row+7,478,30),alt ? "" : "Alt   ·   Item level and rolls",14,Muted);
        }
    }
}
