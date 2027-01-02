using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        static readonly Rect leftPane=R(36,52,497,720), rightPane=R(949,94,616,678);
        static readonly Rect bagArea=R(BagX,BagY,BagUnit*12,BagUnit*6);
        Vector2 leftShift,rightShift,press,origin;
        bool leftFront,dragging;
        enum Grab { None, Left, Right, Item }
        Grab grab;
        BagLayout layout;
        BagLayout.Entry picked;
        TowerItem worn;
        Vector2 grip;

        static Rect Shift(Rect r,Vector2 by) { r.position+=by; return r; }
        static Rect SlotBox(int i) => R(976+i%2*82+i/4*404,213+i%4/2*116,76,110);
        bool HasLeft => view!=View.Bag || centerpiece!=null;
        static Rect EntryRect(BagLayout.Entry e,int x=BagX,int y=BagY,int unit=BagUnit) =>
            R(x+e.Cell%12*unit,y+(e.Cell%72/12)*unit,e.W*unit-1,e.H*unit-1);

        void BagGrid(int x,int y,int unit,bool inTown)
        {
            var packed=new BagLayout(run.Pack);
            if (inTown)
            {
                layout=packed;
                bagPage=Mathf.Clamp(bagPage,0,packed.Pages-1);
                if (packed.Pages>1) Pager(1172,408,bagPage,packed.Pages,n=>bagPage=n);
            }
            for(int i=0;i<72;i++)
                Frame(R(x+i%12*unit,y+i/12*unit,unit-1,unit-1),RGB(0x303548),Ink);
            foreach(var e in packed.Items)
            {
                if (e.Page!=(inTown ? bagPage : 0)) continue;
                var box=EntryRect(e,x,y,unit);
                if (e.Supply>=0) StockCell(e.Supply,box,false,true);
                else Tile(e.Item,run.Pack,box,()=>{ if(inTown) SelectItem(e.Item); else ChooseGear(e.Item); });
            }
        }

        // Use the same transform for drawing, pointer tests and deferred input.
        void Pane(bool left,Action contents)
        {
            var box=left ? leftPane : rightPane;
            var by=left ? leftShift : rightShift;
            var old=GUI.matrix;
            int a=actions.Count,b=rightActions.Count,c=craftTargets.Count;
            GUI.matrix=old*Matrix4x4.Translate(by);
            pointer-=by;
            if (box.Contains(pointer))
            {
                hovered=null;
                currencyHint=null;
                rightActions.RemoveAll(pair=>pair.area.Contains(pointer+by));
                craftTargets.RemoveAll(pair=>pair.area.Contains(pointer+by));
                b=rightActions.Count;
                c=craftTargets.Count;
            }
            Hot(box,()=>{});
            Fill(Shift(box,new Vector2(5,7)),Fade(Color.black,.48f));
            Frame(box,Copper,Panel);
            var gripBar=R(box.x+6,box.y+6,box.width-12,47);
            Fill(gripBar,gripBar.Contains(pointer) ? RGB(0x382e2d) : RGB(0x201f29));
            Flourish((int)box.center.x,(int)box.y+55,(int)box.width-66);
            contents();
            pointer+=by;
            GUI.matrix=old;
            for(int i=a;i<actions.Count;i++) actions[i]=(Shift(actions[i].Area,by),actions[i].Do);
            for(int i=b;i<rightActions.Count;i++) rightActions[i]=(Shift(rightActions[i].area,by),rightActions[i].act);
            for(int i=c;i<craftTargets.Count;i++) craftTargets[i]=(Shift(craftTargets[i].area,by),craftTargets[i].item);
        }

        bool BeginGrab(Vector2 p)
        {
            bool l=HasLeft && leftPane.Contains(p-leftShift),r=rightPane.Contains(p-rightShift);
            if (!l && !r) return false;
            leftFront=l && (!r || leftFront);
            press=p;
            dragging=false;
            origin=leftFront ? leftShift : rightShift;
            var local=p-origin;
            if (local.y<(leftFront ? leftPane : rightPane).y+55)
                grab=leftFront ? Grab.Left : Grab.Right;
            else if (!leftFront && layout!=null)
            {
                worn=null;
                picked=layout.Items.FirstOrDefault(e=>e.Page==bagPage && EntryRect(e).Contains(local));
                if (picked!=null) grip=local-EntryRect(picked).position;
                else for(int i=0;i<8;i++)
                    if (SlotBox(i).Contains(local))
                    {
                        worn=Progress.InSlot(i+1);
                        grip=local-SlotBox(i).position;
                    }
                if (picked!=null || worn!=null) grab=Grab.Item;
            }
            return grab!=Grab.None;
        }

        void MoveGrab(Vector2 p,bool release)
        {
            var delta=p-press;
            dragging|=delta.sqrMagnitude>25;
            if (dragging && grab!=Grab.Item)
            {
                var bounds=grab==Grab.Left ? leftPane : rightPane;
                var shift=origin+delta;
                shift.x=Mathf.Clamp(shift.x,6-bounds.x,1594-bounds.xMax);
                shift.y=Mathf.Clamp(shift.y,6-bounds.y,814-bounds.yMax);
                if (grab==Grab.Left) leftShift=shift; else rightShift=shift;
            }
            if (!release) return;
            var what=grab;
            grab=Grab.None;
            if (!dragging) { ClickAt(press); return; }
            dragging=false;
            if (what!=Grab.Item) return;
            var local=p-rightShift;
            var t=worn ?? picked.Item as TowerItem;
            if (t!=null)
                for(int i=0;i<8;i++)
                    if (SlotBox(i).Contains(local))
                    {
                        if (t.kitSlot!=i+1) Assign(t,i+1);
                        return;
                    }
            if (bagArea.Contains(local))
            {
                int x=Mathf.RoundToInt((local.x-grip.x-BagX)/BagUnit);
                int y=Mathf.RoundToInt((local.y-grip.y-BagY)/BagUnit);
                if (x<0 || x>=12 || y<0 || y>=6) return;
                if (worn!=null)
                {
                    if (x>=11 || y>=4 || layout.Items.Any(e=>e.Page==0 && EntryRect(e).Overlaps(
                        R(BagX+x*BagUnit,BagY+y*BagUnit,BagUnit*2-1,BagUnit*3-1)))) return;
                    int old=worn.bagCell;
                    worn.bagCell=y*12+x+1;
                    Assign(worn,worn.kitSlot);
                    if (worn.kitSlot>0) worn.bagCell=old;
                }
                else if (!layout.Move(picked,y*12+x,SaveTrade)) tradeNote="That item won’t fit there.";
                return;
            }
            if (view!=View.Stash || !leftPane.Contains(p-leftShift)) return;
            if (t!=null || picked.Item!=null)
            {
                Gear item=t!=null ? (Gear)t : picked.Item;
                if (tab==Shelf.Currency && R(219,481,130,139).Contains(p-leftShift)) centerpiece=item;
                else Deposit(item,tab==Shelf.General);
            }
            else if (Progress.MoveStack((SupplyKind)picked.Supply,true,SaveTrade)) tab=Shelf.Currency;
        }

        void Town()
        {
            if (!squareArt) squareArt=Resources.Load<Texture2D>("Square");
            GUI.DrawTexture(Full,squareArt);
            Fill(Full,Fade(Ink,.35f));
            Hot(R(0,0,1600,818),Back);
            if (HasLeft && !leftFront) Pane(true,LeftContent);
            Pane(false,Carry);
            if (HasLeft && leftFront) Pane(true,LeftContent);
            if (dragging)
            {
                hovered=null;
                if (grab==Grab.Item)
                {
                    var at=pointer-grip;
                    if (worn!=null || picked.Item is TowerItem)
                        Art(worn ?? (TowerItem)picked.Item,at+new Vector2(48,72),88);
                    else if (picked.Supply>=0) Inclusion(picked.Supply+1,Square(pointer,43));
                    else Cell(gear,3,Square(pointer,43));
                }
            }
            var message=Instruction;
            if (message!=null)
            {
                Frame(R(375,773,850,44),Edge,Ink);
                Text(R(381,774,838,42),message,17,Ice);
            }
        }
    }
}
