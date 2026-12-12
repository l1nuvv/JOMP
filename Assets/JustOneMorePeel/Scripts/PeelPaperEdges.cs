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
        const int Samples=4*2*(Rows+Ends+2);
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
            foreach(var strip in strips)
            {
                if(strip.IsRemoved)continue;
                var local=transform.worldToLocalMatrix*strip.transform.localToWorldMatrix;
                for(int side=0;side<2;side++)
                {
                    var outward=side==0 ? Vector3.left : Vector3.right;
                    for(int row=0;row<=Rows;row++)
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
            if(step==0)return;
            for(int i=index-3;i<index-1;i++)
            {
                indices.Add(i);indices.Add(i+1);indices.Add(i+3);
                indices.Add(i+1);indices.Add(i+4);indices.Add(i+3);
            }
        }

        void OnDestroy() { if(mesh)Destroy(mesh); }
    }
}
