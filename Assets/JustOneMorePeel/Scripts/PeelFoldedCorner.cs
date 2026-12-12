using UnityEngine;

namespace JustOneMorePeel
{
    // Subdivide just the strip with the turned-up corner.
    internal sealed class PeelFoldedCorner
    {
        internal const int Columns=8;
        const int Stride=Columns+1, RimSegments=Columns+5;
        readonly float thickness;
        readonly int rows;
        readonly Vector3[] points;
        internal Vector3[] Points => points;
        readonly int rim;
        readonly int fringe;

        internal PeelFoldedCorner(Mesh mesh,int rows,float left,float right,bool fibres,float thickness)
        {
            this.rows=rows;
            this.thickness=thickness;
            rim=(rows+1)*Stride;
            fringe=rim+2*(RimSegments+1);
            points=new Vector3[fringe+(fibres ? 2*(RimSegments+1) : 0)];
            var uv=new Vector2[points.Length];
            var triangles=new int[(rows*Columns+RimSegments)*6];
            int next=0;
            void Quad(int a,int b,int c,int d)
            {
                triangles[next++]=a;triangles[next++]=b;triangles[next++]=c;
                triangles[next++]=b;triangles[next++]=d;triangles[next++]=c;
            }
            for(int y=0;y<=rows;y++)
            for(int x=0;x<=Columns;x++)
            {
                int i=y*Stride+x;
                uv[i]=new Vector2(Mathf.Lerp(left,right,(float)x/Columns),1f-(float)y/rows);
                if(y<rows && x<Columns)Quad(i,i+1,i+Stride,i+Stride+1);
            }
            // Separate vertices keep the cut edge sharp under the side light.
            for(int i=0;i<=RimSegments;i++)
            {
                int a=rim+i*2;
                uv[a]=uv[a+1]=uv[Perimeter(i)];
                if(i<RimSegments)Quad(a,a+1,a+2,a+3);
            }
            mesh.Clear();
            mesh.vertices=points;mesh.uv=uv;mesh.triangles=triangles;
        }

        static int Perimeter(int i) => i<=Columns ? i : Columns+(i-Columns)*Stride;

        internal void AddFibres(Mesh mesh,int[] indices)
        {
            // The lower third of the texture wraps the cut. The rest lies along
            // the tangent of the curl, with separate normals for the wisps.
            int printCount=rows*Columns*6;
            var edge=new int[RimSegments*12];
            System.Array.Copy(indices,printCount,edge,0,RimSegments*6);
            var uv=mesh.uv;
            for(int i=0;i<=RimSegments;i++)
            {
                int a=fringe+2*i,b=rim+2*i;
                float u=(float)i/RimSegments;
                uv[b+1]=new Vector2(u,0f);
                uv[b]=uv[a]=new Vector2(u,1f/3f);
                uv[a+1]=new Vector2(u,1f);
                if(i==RimSegments)break;
                int k=(RimSegments+i)*6;
                edge[k]=a;edge[k+1]=a+1;edge[k+2]=a+2;
                edge[k+3]=a+1;edge[k+4]=a+3;edge[k+5]=a+2;
            }
            mesh.uv=uv;
            mesh.subMeshCount=2;
            mesh.SetTriangles(indices,0,printCount,0);
            mesh.SetTriangles(edge,1);
            // These vertices had no faces when the resting fold was first deformed.
            mesh.RecalculateNormals();
        }

        internal void Deform(Mesh mesh,Vector3[] roll,float width,float height,float progress,PeelRoll? crease=null)
        {
            // Wrap the corner around a diagonal cylinder, preserving print length.
            float length=Mathf.Min(.16f,width*.68f);
            float radius=length/1.95f;
            float bend=1f-Mathf.SmoothStep(0f,1f,progress/.16f);
            for(int y=0;y<=rows;y++)
            for(int x=0;x<=Columns;x++)
            {
                float u=(float)x/Columns;
                var p=Vector3.Lerp(roll[2*y],roll[2*y+1],u);
                float d=length-((1f-u)*width+height*y/rows)*.707107f;
                if(crease.HasValue && progress<.21f)
                    p=crease.Value.Point((u-.5f)*width,height*.5f-height*y/rows);
                else if(d>0f && bend>0f)
                {
                    float angle=d/radius;
                    float inset=(d-radius*Mathf.Sin(angle))*.707107f*bend;
                    p-=new Vector3(inset,inset,radius*(1f-Mathf.Cos(angle))*bend);
                }
                points[y*Stride+x]=p;
            }
            for(int i=0;i<=RimSegments;i++)
            {
                int a=rim+i*2;
                int p=Perimeter(i);
                var across=i==0 ? points[1]-points[0] : points[p]-points[p-1];
                var up=points[p]-points[p+Stride];
                points[a]=points[p];
                points[a+1]=points[p]+Vector3.Cross(across,up).normalized*thickness;
                if(fringe<points.Length)
                {
                    int f=fringe+i*2;
                    var outward=i<Columns ? up : i>Columns ? across : up+across;
                    points[f]=points[p];
                    points[f+1]=points[p]+outward.normalized*.015f;
                }
            }
            mesh.vertices=points;
        }

        // Interpolate on the same triangle as the MeshCollider, including near the tip.
        internal Vector3 Sample(float u,float row)
        {
            float column=Mathf.Clamp01(u)*Columns;
            int x=Mathf.Min((int)column,Columns-1),y=Mathf.Min((int)row,rows-1);
            int a=y*Stride+x;
            float s=column-x,t=row-y;
            return s+t<=1f
                ? points[a]*(1f-s-t)+points[a+1]*s+points[a+Stride]*t
                : points[a+Stride+1]*(s+t-1f)+points[a+1]*(1f-t)+points[a+Stride]*(1f-s);
        }
    }
}
