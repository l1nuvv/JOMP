using UnityEngine;

namespace JustOneMorePeel
{
    // Coordinates stay on the printed sheet even when the corner has lifted.
    internal readonly struct PeelCornerGrip
    {
        internal readonly PeelStrip Strip;
        readonly bool right;

        PeelCornerGrip(PeelStrip strip,bool right)
        {
            Strip=strip;
            this.right=right;
        }

        internal Rect Region
        {
            get
            {
                float half=Strip.width*.5f;
                float width=Mathf.Min(.15f,Strip.width*.65f);
                float seam=(.5f-Strip.progress)*Strip.height;
                // Half a turn from the glue line is the face nearest the player.
                // Hold the same patch of print until that face rolls into view.
                float top=Mathf.Min(Strip.height*.5f,seam+Mathf.PI*Strip.RollRadius+.08f);
                float bottom=Mathf.Max(-Strip.height*.5f,top-.16f);
                return new Rect(right ? half-width : -half,bottom,width,top-bottom);
            }
        }

        // After a tear the next free edge is derived from the remaining strips,
        // including when a partial sheet is restored from an older shift.
        internal static PeelCornerGrip Outer(PeelPosterStack stack,bool right)
        {
            var strips=stack.CurrentStrips;
            for(int i=0;i<strips.Length;i++)
            {
                var strip=strips[right ? strips.Length-1-i : i];
                if(!strip.IsExposed)continue;
                if(!right && strip.HasFold)break;
                return new PeelCornerGrip(strip,right);
            }
            return default;
        }

        internal static bool TryPick(PeelStrip strip,RaycastHit hit,out PeelCornerGrip corner,out Vector2 point)
        {
            var uv=hit.textureCoord;
            point=new Vector2((Mathf.InverseLerp(strip.uvLeft,strip.uvRight,uv.x)-.5f)*strip.width,
                (uv.y-.5f)*strip.height);
            corner=Outer(strip.Stack,false);
            if(corner.Strip!=strip || !corner.Contains(point))corner=Outer(strip.Stack,true);
            if(corner.Strip!=strip || !corner.Contains(point))
            {
                corner=default;
                return false;
            }
            point.y-=corner.Region.yMax;
            return true;
        }

        bool Contains(Vector2 point)
        {
            var area=Region;
            return point.x>=area.xMin && point.x<=area.xMax && point.y>=area.yMin && point.y<=area.yMax;
        }

        internal Vector3 Contact(Vector2 point)
        {
            point.y+=Region.yMax;
            return Strip.SurfacePoint(point);
        }
    }
}
