using UnityEngine;

namespace RuneTD
{
    public sealed partial class LanternRun
    {
        TowerItem treeItem;
        int treeFocus;

        void OpenTree(TowerItem item)
        {
            treeItem=item;
            treeFocus=0;
            for (int i=0;i<item.tree.nodes.Length;i++)
                if (run.Blocked(item,i)==null) { treeFocus=i; break; }
        }

        Rect NodeRect(int i) => treeItem.tree.Rows==3 ? R(219+312*(i/3),259+102*(i%3),224,87) : R(272+405*(i/2),282+139*(i%2),246,104);
        string TreeLabel(TowerItem t) => run.Unspent(t)>0 ? "Tree +"+run.Unspent(t) : "Tree";

        void TreeDialog()
        {
            var t=treeItem;
            var tree=t.tree;
            var wild=RGB(0xd3a4ff);
            int mask=run.Chosen(t);
            Frame(R(168,87,1264,726),Copper,Ink);
            Art(t,new Vector2(283,167),112);
            Text(R(362,118,640,52),Label(t)+"    /    Tower talents",33,Cream,true,-1);
            Text(R(364,170,650,36),t.Tags+"     ·     "+(Slot(t)==0 ? "Reserve" : "Field "+Slot(t)),20,Muted,false,-1);
            Text(R(968,120,398,48),$"Level {run.Level(t)}     ·     Points {run.Unspent(t)}",25,Mint,true,1);
            Text(R(945,168,420,36),tree.Rows==3 ? "Points at levels 2, 4, 6 and 8" : "Points at levels 2, 4 and 6",19,Muted,false,1);
            Flourish(800,229,1090);
            for (int i=tree.Rows;i<tree.nodes.Length;i++)
                for (int j=0;j<i;j++)
                    if ((tree.links[i]&(1<<j))!=0)
                    {
                        var a=NodeRect(j);
                        var b=NodeRect(i);
                        Beam(new Vector2(a.xMax-5,a.center.y),new Vector2(b.x+5,b.center.y),4,
                            (mask&(1<<j))!=0 ? Mint : Edge);
                    }
            for (int i=0;i<tree.nodes.Length;i++)
            {
                int index=i;
                var r=NodeRect(i);
                bool over=Hot(r,()=>treeFocus=index);
                bool learned=(mask&(1<<i))!=0;
                var trait=tree.Info(i);
                var tint=tree.Wild(i) ? wild : trait.Depth==3 ? Mint : Gold;
                bool ready=tree.Connected(mask,i);
                Frame(r,over ? Cream : i==treeFocus ? Ice : learned ? Mint : ready ? tint : Edge,
                    learned ? RGB(0x183932) : i==treeFocus ? RGB(0x20394a) : Panel);
                Gem(new Vector2(r.x+26,r.y+28),13,tint);
                Text(R(r.x+42,r.y+8,179,34),(tree.Wild(i) ? "Wild  ·  " : "")+trait.Tag,17,tint,false,-1);
                Text(R(r.x+6,r.y+38,r.width-12,39),trait.Name,22,ready ? Cream : Muted,true);
                if (learned) Text(R(r.x,r.yMax-12,r.width,30),"Learned",16,Mint);
            }
            var node=tree.Info(treeFocus);
            string reason=run.Blocked(t,treeFocus);
            Frame(R(220,573,1160,150),Edge,Panel);
            Text(R(248,586,800,41),(node.Depth==3 ? "Capstone    ·    " : "")+node.Name+"    /    "+node.Effect,21,Cream,true,-1);
            int preview=mask|(1<<treeFocus);
            var after=run.Project(t,preview);
            var example=new Defender(t) {ExtraHP=run.ExtraHealth(t,preview)};
            Text(R(248,630,815,30),$"{example.MaxHP} HP    ·    "+ShotLine(after)+"    ·    "+FocusEffect(after),18,Ice,false,-1);
            Text(R(248,669,810,32),reason ?? "Spend one point. This choice lasts until you leave the map.",18,reason==null ? Mint : Muted,false,-1);
            Button(R(1090,609,257,73),"Learn talent",reason==null ? ()=>run.Allocate(t,treeFocus) : null,true);
            Text(R(229,742,887,43),"Wild talents can repeat. The tree stays on the item. Each map starts untrained.",19,wild,false,-1);
            Button(R(1131,735,217,57),"Back",Back);
        }
    }
}
