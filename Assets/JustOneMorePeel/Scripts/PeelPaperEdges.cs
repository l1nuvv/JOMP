using System.Collections.Generic;
using UnityEngine;

namespace JustOneMorePeel
{
    // A single visual mesh for the cuts and their short contact shadows. The print
    // remains the picking surface. Update after the last held-strip deformation.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(PeelPosterStack),typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class PeelPaperEdges : MonoBehaviour
    {
        internal const float Thickness=.00095f;
        const int Rows=PeelStrip.rows, Ends=PeelFoldedCorner.Columns;
        const int Samples=4*2*(Rows+Ends+2)+64;
        readonly List<Vector3> points=new(Samples*3);
        readonly List<Color> colors=new(Samples*3);
        readonly List<int> indices=new(Samples*12);
        readonly Vector2[] previous=new Vector2[4];
        PeelPosterStack stack;
        Mesh mesh;
        bool initialized;

        void Awake()
        {
            stack=GetComponent<PeelPosterStack>();
            mesh=new Mesh {name="Paper cuts and contact"};
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh=mesh;
        }

        void LateUpdate()
        {
            var strips=stack.CurrentStrips;
            bool changed=!initialized;
            for(int i=0;i<strips.Length;i++)
            {
                var strip=strips[i];
                var state=strip.IsRemoved ? Vector2.left :
                    new Vector2(strip.progress,strip.progress>0 ? strip.RollRadius : 0);
                if(state.Equals(previous[i]))continue;
                previous[i]=state;
                changed=true;
            }
            if(!changed)return;
            initialized=true;

            points.Clear();colors.Clear();indices.Clear();
            if(stack.Adhesion==PeelAdhesion.PasteBand && stack.RemainingPosters>0)
                AddPasteBand(strips);
            foreach(var strip in strips)
            {
                if(strip.IsRemoved)continue;
                var local=transform.worldToLocalMatrix*strip.transform.localToWorldMatrix;
                for(int side=0;side<2;side++)
                {
                    int other=strip.BufferIndex+(side==0 ? -1 : 1);
                    bool joined=strip.progress>0 && other>=0 && other<strips.Length && !strips[other].IsRemoved &&
                        strip.progress==strips[other].progress && strip.LiftFromBottom==strips[other].LiftFromBottom &&
                        Mathf.Approximately(strip.EdgePoint(0,side).y,strips[other].EdgePoint(0,1-side).y);
                    var outward=side==0 ? Vector3.left : Vector3.right;
                    for(int row=0;!joined && row<=Rows;row++)
                    {
                        var p=strip.EdgePoint(row,side);
                        Add(local,p,outward,row,strip.HasFold && side==1 && row<=5);
                    }
                    int end=side*Rows;
                    outward=side==0 ? Vector3.up : Vector3.down;
                    for(int i=0;i<=Ends;i++)
                    {
                        var p=strip.EndPoint(end,i);
                        Add(local,p,outward,i,strip.HasFold && side==0);
                    }
                }
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
        }

        // The brush left a tide mark across the paper. It shows through the
        // attached part and darkens at the receding wet edge.
        void AddPasteBand(PeelStrip[] strips)
        {
            foreach(var strip in strips)
            {
                if(strip.IsRemoved)continue;
                for(int i=0;i<=8;i++)
                {
                    float u=(strip.BufferIndex+i/8f)*.25f;
                    float feather=Mathf.SmoothStep(0,1,Mathf.Min(u,1-u)*12);
                    float grain=Mathf.PerlinNoise(u*31f,3.7f);
                    float y=.59f+.025f*(u-.5f)+.014f*(grain-.5f);
                    float width=(.036f+.046f*grain)*feather;
                    float distance=strip.LiftFromBottom ? 1-y : y;
                    float wet=1-Mathf.SmoothStep(0,1,(strip.progress-distance)/.05f);
                    float alpha=wet*feather*(.14f+.19f*grain+.25f*strip.Tension);
                    var p=strip.transform.localPosition;
                    p.x+=(i/8f-.5f)*strip.width;
                    p.y+=(.5f-y)*strip.height;
                    p.z-=.0004f;
                    float h=width*strip.height;
                    int start=points.Count;
                    points.Add(p+Vector3.up*h*.6f);colors.Add(Color.clear);
                    points.Add(p+Vector3.up*h*.36f);colors.Add(new Color(.52f,.22f,.055f,alpha));
                    points.Add(p-Vector3.up*h*.28f);colors.Add(new Color(.81f,.49f,.13f,alpha*.53f));
                    points.Add(p-Vector3.up*h*.4f);colors.Add(new Color(.48f,.16f,.035f,alpha));
                    points.Add(p-Vector3.up*h*.5f);colors.Add(Color.clear);
                    if(i>0)Join(start,5);
                }
            }
        }

        void Add(Matrix4x4 local,Vector3 p,Vector3 outward,int step,bool hasFibreRim)
        {
            // The bevel ends behind the face, so an intact neighbour covers it.
            // Vary the cut in sheet coordinates, keeping the same edge after a reload.
            float tooth=Mathf.PerlinNoise(p.x*93f+17f,step*1.73f);
            var rim=p+Vector3.forward*Thickness+outward*(.0004f+.003f*tooth);
            float contact=Mathf.Clamp01(1f+p.z/.018f);
            var shade=rim+outward*(.009f+.009f*tooth);
            shade.z=Thickness;
            int index=points.Count;
            points.Add(local.MultiplyPoint3x4(p));
            points.Add(local.MultiplyPoint3x4(rim));
            points.Add(local.MultiplyPoint3x4(shade));
            colors.Add(new Color(.92f,.72f,.43f,hasFibreRim ? 0f : .95f));
            colors.Add(new Color(.12f,.055f,.018f,.50f*contact));
            colors.Add(Color.clear);
            if(step>0)Join(index,3);
        }

        void Join(int start,int stride)
        {
            for(int i=start-stride;i<start-1;i++)
            {
                indices.Add(i);indices.Add(i+1);indices.Add(i+stride);
                indices.Add(i+1);indices.Add(i+stride+1);indices.Add(i+stride);
            }
        }

        void OnDestroy() { if(mesh)Destroy(mesh); }
    }
}
