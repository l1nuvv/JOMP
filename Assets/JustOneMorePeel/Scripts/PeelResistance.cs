using UnityEngine;

namespace JustOneMorePeel
{
    internal enum PeelAdhesion { Ordinary, DryCorner, PasteBand }

    // Bend about one tilted line in sheet coordinates. The distance from it
    // is arc length, so changing the radius doesn't scale the printed artwork.
    internal readonly struct PeelRoll
    {
        readonly Vector2 normal;
        readonly float offset,radius,taper;

        internal PeelRoll(PeelStrip strip)
        {
            float p=strip.progress;
            float slope=(.032f+.064f*strip.Tension)*Mathf.SmoothStep(0,1,p/.2f)
                *Mathf.SmoothStep(0,1,(1-p)/.13f);
            normal=new Vector2(slope,strip.LiftFromBottom ? -1 : 1).normalized;
            offset=normal.x*strip.transform.localPosition.x-normal.y*strip.SeamY;
            radius=strip.RollRadius;
            taper=.022f;
            if(!strip.HasFold || p>=.21f)return;

            // Straighten the diagonal into the advancing crease, keeping a
            // single bend through the transition instead of adding two curls.
            float length=Mathf.Min(.16f,strip.width*.68f);
            float blend=Mathf.SmoothStep(0,1,p/.21f);
            var diagonal=new Vector2(.707107f,.707107f);
            var axis=Vector2.Lerp(diagonal,normal,blend);
            normal=axis.normalized;
            offset=Mathf.Lerp(length-(strip.width+strip.height)*.5f*diagonal.x,offset,blend)/axis.magnitude;
            radius=Mathf.Lerp(length/1.95f,radius,blend);
            taper*=blend;
        }

        internal Vector3 Point(float x,float y)
        {
            float d=x*normal.x+y*normal.y+offset;
            if(d<=0)return new Vector3(x,y,0);
            // Integrate the tangent of a spiral with radius r(s)=radius-taper*s.
            float r=radius-taper*d;
            float angle=taper<.0001f ? d/radius : Mathf.Log(radius/r)/taper;
            float sin=Mathf.Sin(angle),cos=Mathf.Cos(angle);
            float along=(r*sin+taper*(radius-r*cos))/(1+taper*taper);
            float depth=radius-r*cos-taper*along;
            return new Vector3(x+normal.x*(along-d),y+normal.y*(along-d),-depth);
        }
    }

    internal static class PeelResistance
    {
        // Normalized tool work -> distance along the print. Both axes are strictly
        // increasing. Crossing a knot uses only the work left after reaching it.
        static readonly Vector2[] Dry =
        {
            new(0,0), new(.12f,.21f), new(.78f,.81f), new(.94f,.91f), new(1,1)
        };
        static readonly Vector2[] Pasted =
        {
            new(0,0), new(.36f,.45f), new(.46f,.55f), new(.60f,.60f),
            new(.68f,.625f), new(.77f,.79f), new(.94f,.91f), new(1,1)
        };

        // A scraper approaches the same patch from below. Invert the mapping
        // once on pickup, including when resuming a saved fraction of a strip.
        internal static double Map(PeelStrip strip,double value,bool toWork)
        {
            var curve=strip.Stack.Adhesion==PeelAdhesion.DryCorner ? Dry : Pasted;
            bool reverse=strip.LiftFromBottom;
            if(reverse)value=1-value;
            int x=toWork ? 1 : 0, y=1-x;
            for(int i=1;i<curve.Length;i++)
            {
                var a=curve[i-1];
                var b=curve[i];
                if(value>b[x])continue;
                double t=(value-a[x])/((double)b[x]-a[x]);
                double mapped=a[y]+t*((double)b[y]-a[y]);
                return reverse ? 1-mapped : mapped;
            }
            return reverse ? 0 : 1;
        }

        static float Ramp(float from,float to,float value) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,value));

        internal static float Tension(PeelAdhesion adhesion,float progress,bool bottom)
        {
            float end=Ramp(.79f,.91f,progress)*(1-Ramp(.91f,1f,progress));
            if(adhesion==PeelAdhesion.DryCorner)return .65f*end;
            float y=bottom ? 1-progress : progress;
            float paste=Ramp(.45f,.59f,y)*(1-Ramp(.625f,.71f,y));
            return Mathf.Max(end,paste);
        }
    }
}
