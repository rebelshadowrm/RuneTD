using System;
using System.Collections.Generic;
using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        readonly List<(Rect area,Action act)> rightActions=new List<(Rect,Action)>();
        readonly List<(Rect area,Gear item)> craftTargets=new List<(Rect,Gear)>();
        SupplyKind? held;
        bool fromVault;
        string currencyHint,tradeNote;
        static readonly string[] uses={"Add the first magic modifier","Add a second magic modifier",
            "Promote to rare with a third modifier","Add a fourth rare modifier","Pay 2 to undo the fourth roll and recover 1 Starshard"};

        bool RightAt(Vector2 pos)
        {
            pointer=pos;
            if (held.HasValue) { CancelCurrency(); return true; }
            foreach (var entry in rightActions)
                if (entry.area.Contains(pos)) { InvokeAction(entry.act); return true; }
            return false;
        }

        void CancelCurrency()
        {
            held=null;
            tradeNote=null;
            ResetFocus();
        }

        bool SaveTrade() { Save(); return saved; }

        void ApplyCurrency(Vector2 pos)
        {
            foreach (var entry in craftTargets)
            {
                if (!entry.area.Contains(pos)) continue;
                var mat=held.Value;
                string reason=run.CannotCraft(entry.item,mat,fromVault);
                if (reason!=null) { tradeNote=reason; return; }
                var draft=run.PreviewCraft(entry.item,mat,fromVault);
                bool ok=draft!=null && draft.Confirm(SaveTrade);
                CancelCurrency();
                if (ok && page==Page.Field) ChooseGear(entry.item);
                tradeNote=ok ? ItemName(entry.item)+"   ·   "+(mat==SupplyKind.Scrap ? "Recovered one Starshard" :
                    entry.item.rolls[entry.item.rolls.Length-1].Description) : "Save failed. No currency spent.";
                return;
            }
            CancelCurrency();
        }

        void CraftTarget(Rect box,Gear item)
        {
            if (modal || !held.HasValue) return;
            craftTargets.Add((box,item));
            if (run.CannotCraft(item,held.Value,fromVault)!=null) return;
            float glow=.5f+.5f*Mathf.Sin(Time.unscaledTime*6);
            Color c=Color.Lerp(Gold,Mint,glow);
            Fill(box,Fade(c,.08f+glow*.08f));
            Fill(R(box.x,box.y,box.width,3),c);
            Fill(R(box.x,box.yMax-3,box.width,3),c);
            Fill(R(box.x,box.y,3,box.height),c);
            Fill(R(box.xMax-3,box.y,3,box.height),c);
        }

        void StockCell(int i,Rect box,bool bank,bool compact=false)
        {
            var m=run.Mastery;
            var kind=(SupplyKind)i;
            int count=(bank ? m.vault : m.stock)[i];
            bool can=count>=MineDefense.Price(kind);
            bool active=held==kind && bank==fromVault;
            bool over=box.Contains(pointer) && !modal;
            Frame(box,active ? Mint : over ? Cream : count==0 ? Edge : Copper,active ? RGB(0x224042) : Ink);
            GUI.color=count>0 ? Color.white : Fade(Color.white,.32f);
            Inclusion(i+1,Square(box.center+Vector2.up*(compact ? 0 : 8),compact ? 48 : 54));
            GUI.color=Color.white;
            Text(R(box.x+5,box.y+2,box.width-12,26),count.ToString(),18,count>0 ? Cream : Muted,false,1,true);
            if (!compact) Text(R(box.x,box.yMax-29,box.width,26),kind.Name(),16,Gold,false,0,true);
            if (modal) return;
            Action arm=()=>{
                if (!can) { tradeNote="Need "+MineDefense.Price(kind)+" "+kind.Name(); return; }
                held=kind;
                fromVault=bank;
                tradeNote=null;
            };
            rightActions.Add((box,arm));
            if (page==Page.Town && view==View.Stash)
                Hot(box,()=>{
                    if (!m.MoveStack(kind,!bank,SaveTrade)) { tradeNote="No stack moved."; return; }
                    tab=Shelf.Currency;
                    tradeNote=kind.Name()+(bank ? " withdrawn." : " stored.");
                });
            else Hot(box,arm);
            if (over) currencyHint=kind.Name()+"   ·   "+uses[i];
        }

        void CurrencyCursor()
        {
            if (!held.HasValue) return;
            var pos=pointer+new Vector2(pointer.x>1540 ? -26 : 26,pointer.y>840 ? -25 : 25);
            Inclusion((int)held.Value+1,Square(pos,46));
        }

        int SupplyCount
        {
            get
            {
                var m=run.Mastery;
                if (m.Progress(Contract.Foundry)!=null) return 5;
                for(int i=2;i<5;i++) if (m.stock[i]+m.vault[i]>0) return 5;
                return 2;
            }
        }

        string Instruction => currencyHint ?? tradeNote ?? (held.HasValue ?
            held.Value.Name()+"   ·   Click a glowing item    /    Esc cancels" : null);

        void FieldCurrency()
        {
            if (run.Drill || !run.Mastery.Workshop || run.Phase==Phase.Report || placing!=null) return;
            var area=R(450,81,484,135);
            Hot(area,()=>{});
            Frame(area,Edge,Panel);
            int count=SupplyCount;
            for(int i=0;i<count;i++) StockCell(i,R(462+465/count*i,92,465/count-3,70),false,true);
            Text(R(457,164,470,46),Instruction ?? "Right-click currency, then click an item.",15, Cream);
        }
    }
}
