using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace JustOneMorePeel
{
    public sealed class PeelPosterOutline : MonoBehaviour
    {
        public PeelPosterStack Selected { get; private set; }
        LineRenderer line,cornerStripLine;
        readonly List<LineRenderer> lines=new List<LineRenderer>();
        readonly List<PeelPosterStack> targets=new List<PeelPosterStack>();
        Material material, precisionMaterial, steamMaterial, cornerMaterial;
        const float OutlineWidth=.009f, SteamOutlineWidth=.013f;
        readonly Vector3[] corners=new Vector3[4];
        readonly Vector3[] edgePoints=new Vector3[16];
        readonly Vector3[] stripPoints=new Vector3[PeelStrip.OutlineSize];
        readonly Vector3[] foldedPoints=new Vector3[PeelStrip.FoldedOutlineSize];
        PeelStrip cardStrip;
        PeelCornerGrip corner;
        void Awake()
        {
            line=gameObject.AddComponent<LineRenderer>();
            material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetColor("_BaseColor",new Color(.96f,.79f,.43f));line.sharedMaterial=material;
            precisionMaterial=new Material(material);
            precisionMaterial.SetColor("_BaseColor",new Color(.58f,.88f,.74f));
            steamMaterial=new Material(material);
            steamMaterial.SetColor("_BaseColor",new Color(.24f,.79f,1f));
            cornerMaterial=new Material(material);
            cornerMaterial.SetColor("_BaseColor",new Color(.97f,.51f,.12f));
            line.useWorldSpace=true;line.loop=true;line.positionCount=4;
            line.numCornerVertices=3;line.numCapVertices=2;
            line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
            lines.Add(line);
        }
        public void SetTarget(PeelPosterStack stack)
        { corner=default;cardStrip=null;targets.Clear();if(stack)targets.Add(stack);RefreshLines(); }
        public void SetTargets(List<PeelPosterStack> stacks,bool showPrecision=false,bool steam=false)
            => SetTargets(stacks,showPrecision,steam,default);
        internal void SetTargets(List<PeelPosterStack> stacks,bool showPrecision,bool steam,PeelCornerGrip grip,PeelStrip card=null)
        { corner=grip;cardStrip=card;targets.Clear();targets.AddRange(stacks);RefreshLines(showPrecision,steam); }
        LineRenderer CreateLine()
        {
            var child=new GameObject("Additional poster outline");child.transform.SetParent(transform,false);
            var extra=child.AddComponent<LineRenderer>();extra.sharedMaterial=material;extra.useWorldSpace=true;extra.loop=true;
            extra.positionCount=4;extra.numCornerVertices=3;extra.numCapVertices=2;
            extra.shadowCastingMode=ShadowCastingMode.Off;extra.receiveShadows=false;
            extra.widthMultiplier=OutlineWidth;
            return extra;
        }
        void RefreshLines(bool showPrecision=false, bool steam=false)
        {
            Selected=targets.Count>0?targets[0]:null;
            while(lines.Count<targets.Count)lines.Add(CreateLine());
            // Keep the orange grip cue as well as the card's cut edges.
            bool showBoth=Selected && cardStrip && corner.Strip;
            if(showBoth && !cornerStripLine)cornerStripLine=CreateLine();
            if(cornerStripLine)cornerStripLine.enabled=showBoth;
            for(int i=0;i<lines.Count;i++)
            {
                var current=lines[i];
                current.enabled=i<targets.Count && targets[i] && targets[i].RemainingPosters>0;
                if(!current.enabled)continue;
                var outlineMaterial=steam ? steamMaterial : material;
                if(!steam && corner.Strip && targets[i]==corner.Strip.Stack)outlineMaterial=cornerMaterial;
                if(showPrecision && targets[i].PrecisionWork)outlineMaterial=precisionMaterial;
                if(current.sharedMaterial!=outlineMaterial)current.sharedMaterial=outlineMaterial;
                current.widthMultiplier=steam ? SteamOutlineWidth : OutlineWidth;
            }
            UpdateCorners();
        }
        void LateUpdate() { UpdateCorners(); }
        void UpdateCorners()
        {
            for(int i=0;i<targets.Count;i++)
            {
                var selected=targets[i];var current=lines[i];
                if(!selected || selected.RemainingPosters==0){current.enabled=false;continue;}
                // A camera-facing ribbon can cut through the next sheet at grazing
                // angles. Keep flat outlines in the pane and let rolls face the eye.
                bool flat=selected.GlassMount && !selected.GripTopCorners &&
                    (!cardStrip || cardStrip.Stack!=selected || cardStrip.progress==0f);
                var alignment=flat ? LineAlignment.TransformZ : LineAlignment.View;
                if(current.alignment!=alignment)current.alignment=alignment;
                if(corner.Strip && selected==corner.Strip.Stack)
                {
                    DrawCorner(current);
                    if(cardStrip)DrawStrip(cornerStripLine,cardStrip);
                    continue;
                }
                if(cardStrip && selected==cardStrip.Stack)
                {
                    DrawStrip(current,cardStrip);
                    continue;
                }
                if(current.positionCount!=corners.Length)current.positionCount=corners.Length;
                var strip=selected.CurrentStrips[0];float w=strip.width*2,h=strip.height*.5f;
                float x=strip.transform.localPosition.x+strip.width*1.5f;
                float z=strip.transform.localPosition.z-selected.OutlineOffset;
                corners[0]=selected.transform.TransformPoint(new Vector3(x-w,-h,z));
                corners[1]=selected.transform.TransformPoint(new Vector3(x-w,h,z));
                corners[2]=selected.transform.TransformPoint(new Vector3(x+w,h,z));
                corners[3]=selected.transform.TransformPoint(new Vector3(x+w,-h,z));current.SetPositions(corners);
            }
        }
        void DrawStrip(LineRenderer current,PeelStrip strip)
        {
            var points=strip.HasFold ? foldedPoints : stripPoints;
            strip.CopyOutlineTo(points);
            if(current.positionCount!=points.Length)current.positionCount=points.Length;
            current.SetPositions(points);
        }
        void DrawCorner(LineRenderer current)
        {
            var area=corner.Region;
            var strip=corner.Strip;
            var offset=strip.transform.forward*-.005f;
            // Sample each edge so the line follows the bend instead of cutting through it.
            for(int i=0;i<4;i++)
            {
                float u=i*.25f;
                edgePoints[i]=strip.SurfacePoint(new Vector2(area.xMin,area.yMin+area.height*u))+offset;
                edgePoints[i+4]=strip.SurfacePoint(new Vector2(area.xMin+area.width*u,area.yMax))+offset;
                edgePoints[i+8]=strip.SurfacePoint(new Vector2(area.xMax,area.yMax-area.height*u))+offset;
                edgePoints[i+12]=strip.SurfacePoint(new Vector2(area.xMax-area.width*u,area.yMin))+offset;
            }
            if(current.positionCount!=edgePoints.Length)current.positionCount=edgePoints.Length;
            current.SetPositions(edgePoints);
        }
        void OnDestroy()
        {
            if(material)Destroy(material);
            if(precisionMaterial)Destroy(precisionMaterial);
            if(steamMaterial)Destroy(steamMaterial);
            if(cornerMaterial)Destroy(cornerMaterial);
        }
    }
}
