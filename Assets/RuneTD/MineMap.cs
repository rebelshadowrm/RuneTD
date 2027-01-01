using System;

namespace RuneTD
{
    // Map coordinates are independent of display resolution. One metre is 50 map units.
    public readonly struct Point
    {
        public readonly float X, Y;
        public Point(float x, float y) { X = x; Y = y; }
        public float Distance(Point p) => (float)Math.Sqrt((X-p.X)*(X-p.X)+(Y-p.Y)*(Y-p.Y));
        public Point Between(Point p, float t) => new Point(X+(p.X-X)*t,Y+(p.Y-Y)*t);
        public float ToSegment(Point a, Point b)
        {
            float dx=b.X-a.X, dy=b.Y-a.Y;
            float t=((X-a.X)*dx+(Y-a.Y)*dy)/(dx*dx+dy*dy);
            return Distance(a.Between(b,Math.Max(0,Math.Min(1,t))));
        }
    }

    public enum Surface { Floor, Ridge }

    public static class MineMap
    {
        public const float Footprint = 35;
        public static readonly Point[] Road = {
            new Point(61,420),new Point(161,402),new Point(247,331),new Point(356,290),
            new Point(460,309),new Point(545,363),new Point(628,434),new Point(731,474),
            new Point(826,473),new Point(904,447),new Point(988,396),new Point(1081,367),new Point(1191,363)
        };
        // Convex ledges in clockwise screen order. Rendering and footprint validation share the vertices.
        public static readonly Point[][] Ledges = {
            new[] {new Point(234,451), new Point(298,395), new Point(421,389), new Point(505,441),
                   new Point(525,503), new Point(471,543), new Point(312,549), new Point(235,509)},
            new[] {new Point(633,234), new Point(699,192), new Point(877,182), new Point(956,235),
                   new Point(923,299), new Point(849,341), new Point(707,346), new Point(637,302)}
        };

        public static readonly Battlefield Layout=new Battlefield("Mine",Road,Ledges,Hazard.None);
        public static Point Trail(float progress) => Layout.Trail(progress);
    }

    public enum Hazard { None, Surge, Eclipse }

    public sealed class Battlefield
    {
        public readonly Point[] Road;
        public readonly Point[][] Ledges;
        public readonly Hazard Danger;
        public readonly string Art;
        public Battlefield(string art,Point[] road,Point[][] ledges,Hazard danger)
        {
            if (road.Length!=13) throw new ArgumentException("Expected twelve trail segments");
            Art=art;
            Road=road;
            Ledges=ledges;
            Danger=danger;
        }

        public Point Trail(float progress)
        {
            progress=Math.Max(0,Math.Min(12,progress));
            int step = Math.Min((int)progress,Road.Length-2);
            return Road[step].Between(Road[step+1],progress-step);
        }

        public string Check(Point p, out Surface surface, bool reversed=false)
        {
            surface = Surface.Floor;
            if (!(p.X>=92 && p.X<=1180 && p.Y>=192 && p.Y<=612) ||
                (p.Y>551 && (p.X<254 || p.X>1030))) return "Outside the buildable area";
            if (Danger==Hazard.Eclipse && (p.Y<237 || p.Y>578)) return "Leave the vault walls clear";
            if (Danger==Hazard.Surge && (p.Y<211 || p.Y>557)) return "Keep clear of the water";
            if (p.Distance(Road[reversed ? 0 : 12]) < 110) return "Leave room for the cart";
            for (int i=1;i<Road.Length;i++)
                if (p.ToSegment(Road[i-1],Road[i]) < 78) return "Keep the trail clear";
            foreach (var ledge in Ledges)
            {
                bool inside = true;
                for (int i=0;i<ledge.Length;i++)
                {
                    Point a=ledge[i], b=ledge[(i+1)%ledge.Length];
                    if (p.ToSegment(a,b) < MineMap.Footprint) return "Move away from the cliff edge";
                    if ((b.X-a.X)*(p.Y-a.Y) < (b.Y-a.Y)*(p.X-a.X)) inside=false;
                }
                if (inside) surface=Surface.Ridge;
            }
            return null;
        }
    }
}
