using UnityEngine;

namespace JustOneMorePeel
{
    // Subdivide just the strip with the turned-up corner. The ordinary two-column
    // strip still supplies the roll and the UVs used by the falling scrap.
    internal sealed class PeelFoldedCorner
    {
        const int Columns=8, Stride=Columns+1, RimSegments=Columns+5;
        const float Thickness=.006f;
        readonly int rows;
        readonly Vector3[] points;
        internal Vector3[] Points => points;
        readonly int rim;

        internal PeelFoldedCorner(Mesh mesh,int rows,float left,float right)
        {
            this.rows=rows;
            rim=(rows+1)*Stride;
            points=new Vector3[rim+2*(RimSegments+1)];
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

        internal void Deform(Mesh mesh,Vector3[] roll,float width,float height,float progress)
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
                if(d>0f && bend>0f)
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
                points[a+1]=points[p]+Vector3.Cross(across,up).normalized*Thickness;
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
