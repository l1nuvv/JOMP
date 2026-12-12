using UnityEngine;
using Unity.Profiling;
namespace JustOneMorePeel
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider))]
    public class PeelStrip : MonoBehaviour
    {
        public PeelGame game;
        public PeelStrip covering;
        public float width=.3f, height=1.1f;
        public float uvLeft, uvRight=1;
        public float progress;
        public int SoundSample { get; set; }
        public PeelPosterStack Stack { get; internal set; }
        public int BufferIndex { get; internal set; }
        public bool IsRemoved { get; private set; }
        public bool IsExposed { get { return !IsRemoved && (Stack ? Stack.IsCurrent(this) : (!covering || covering.IsRemoved)); } }
        Mesh mesh;
        Vector3[] vertices;
        Vector2[] uv;
        int[] triangles;
        MeshRenderer paperRenderer;
        internal MeshRenderer PaperRenderer => paperRenderer;
        internal Mesh PaperMesh => mesh;
        internal Vector3[] PaperPoints => fold!=null ? fold.Points : vertices;
        BoxCollider paperCollider;
        MeshCollider edgeCollider;
        Mesh pickingMesh;
        PeelFoldedCorner fold;
        internal bool HasFold => fold!=null && !covering;
        internal float RollRadius { get; private set; }
        internal const int rows=24;
        internal const int OutlineSize=2*(rows+1);
        internal const int FoldedOutlineSize=OutlineSize+PeelFoldedCorner.Columns-1;
        bool pulling;
        internal bool LiftFromBottom { get; private set; }
        internal float Tension { get; private set; }
        internal float SeamY => (LiftFromBottom ? progress-.5f : .5f-progress)*height;
        int lastDeformFrame=-1;
        static readonly ProfilerMarker DeformMarker=new ProfilerMarker("Poster.Deform");
        public void Prepare()
        {
            paperRenderer=GetComponent<MeshRenderer>();paperCollider=GetComponent<BoxCollider>();
            if(mesh)DestroyImmediate(mesh);
            mesh=new Mesh {name="Flexible paper strip"}; mesh.MarkDynamic();
            vertices=new Vector3[(rows+1)*2]; uv=new Vector2[vertices.Length];
            triangles=new int[rows*6];
            for(int i=0;i<=rows;i++)
            {
                uv[i*2]=new Vector2(uvLeft,1f-(float)i/rows);
                uv[i*2+1]=new Vector2(uvRight,1f-(float)i/rows);
                if(i==rows) continue;
                int k=i*6, a=i*2;
                triangles[k]=a;triangles[k+1]=a+1;triangles[k+2]=a+2;
                triangles[k+3]=a+1;triangles[k+4]=a+3;triangles[k+5]=a+2;
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            GetComponent<MeshFilter>().sharedMesh=mesh;
            // Match the resting sheet: a thick box can intercept rays meant for
            // another poster when the sheets overlap or are viewed at an angle.
            paperCollider.center=Vector3.zero;
            paperCollider.size=new Vector3(width,height,.00002f);
            Deform();
        }
        void Awake() { if(mesh==null) Prepare(); enabled=false; }
        public void Begin(bool fromBottom=false)
        {
            if(!IsExposed)return;
            // Changing tools must not flip a partly rolled strip to the opposite end.
            if(progress==0f)LiftFromBottom=fromBottom;
            // The grip owns this strip until release. Keep only obstructions in the ray.
            paperCollider.enabled=false;
            if(edgeCollider)edgeCollider.sharedMesh=null;
            pulling=true;enabled=true;
        }
        public void End()
        {
            pulling=false;enabled=false;
            if(!IsRemoved)SyncPickingSurface();
        }
        public void ResetForPoster(PeelGame owner,float w,float h,Vector3 localPosition,Material material,bool visible)
        {
            if(mesh==null)Prepare();
            game=owner;width=w;height=h;progress=0;SoundSample=0;IsRemoved=!visible;pulling=false;LiftFromBottom=false;enabled=false;
            transform.localPosition=localPosition;
            paperCollider.center=Vector3.zero;
            paperCollider.size=new Vector3(width,height,.00002f);
            if(visible && !covering && Stack && Stack.GripTopCorners && BufferIndex==3 && fold==null)
                fold=new PeelFoldedCorner(mesh,rows,uvLeft,uvRight,game.Settings.FoldedPaperEdge,
                    Stack.GlassMount ? PeelPaperEdges.Thickness : .006f);
            paperRenderer.sharedMaterial=material;paperRenderer.enabled=visible;Deform();
            SyncPickingSurface();
        }
        void PreparePickingMesh()
        {
            edgeCollider=gameObject.AddComponent<MeshCollider>();
            edgeCollider.sharedMesh=null;
            // The print is double-sided. Keep both windings so rays hit the
            // outside of a roll, without changing global backface queries.
            edgeCollider.cookingOptions=MeshColliderCookingOptions.None;
            var face=fold!=null ? mesh.triangles : triangles;
            var both=new int[face.Length*2];
            for(int i=0;i<face.Length;i++)both[i]=both[both.Length-1-i]=face[i];
            pickingMesh=new Mesh {name="Double-sided paper grip"};
            pickingMesh.vertices=fold!=null ? fold.Points : vertices;
            pickingMesh.uv=fold!=null ? mesh.uv : uv;
            pickingMesh.triangles=both;
            // Preserve the print UVs for corner picking. Loose fibres are visual only.
            if(fold!=null && game.Settings.FoldedPaperEdge)
            {
                fold.AddFibres(mesh,face);
                paperRenderer.sharedMaterials=new[]{paperRenderer.sharedMaterial,game.Settings.FoldedPaperEdge};
            }
        }
        void SyncPickingSurface()
        {
            // Back buffers still block the ray, but cannot be picked until the
            // entire front is gone. A recycled flat strip must drop its old roll.
            bool shaped=!IsRemoved && !covering && (progress>0f || (Stack && Stack.GripTopCorners));
            if(edgeCollider)edgeCollider.sharedMesh=null;
            paperCollider.enabled=!IsRemoved && !shaped;
            if(!shaped)return;
            if(!edgeCollider)PreparePickingMesh();
            else pickingMesh.vertices=fold!=null ? fold.Points : vertices;
            edgeCollider.sharedMesh=pickingMesh;
        }
        internal Vector2 RestPoint(RaycastHit hit)
        {
            if(hit.collider!=edgeCollider)return transform.InverseTransformPoint(hit.point);
            // World height on a roll does not identify the material under the tool.
            var print=hit.textureCoord;
            return new Vector2((Mathf.InverseLerp(uvLeft,uvRight,print.x)-.5f)*width,
                (print.y-.5f)*height);
        }
        internal Vector3 EdgePoint(int row,int side) => HasFold
            ? fold.Points[row*(PeelFoldedCorner.Columns+1)+side*PeelFoldedCorner.Columns]
            : vertices[2*row+side];

        internal Vector3 EndPoint(int row,int column) => HasFold
            ? fold.Points[row*(PeelFoldedCorner.Columns+1)+column]
            : Vector3.Lerp(vertices[2*row],vertices[2*row+1],(float)column/PeelFoldedCorner.Columns);

        internal void CopyOutlineTo(Vector3[] points)
        {
            // Follow both cut edges in opposite directions. The folded top also
            // has intermediate vertices between the two sides.
            var surface=HasFold ? fold.Points : vertices;
            int columns=HasFold ? PeelFoldedCorner.Columns : 1;
            var matrix=transform.localToWorldMatrix;
            var offset=transform.forward*-(Stack ? Stack.OutlineOffset : .003f);
            for(int row=0;row<=rows;row++)
            {
                int left=row*(columns+1);
                points[row]=matrix.MultiplyPoint3x4(surface[left])+offset;
                points[OutlineSize-1-row]=matrix.MultiplyPoint3x4(surface[left+columns])+offset;
            }
            for(int i=1;i<columns;i++)
                points[OutlineSize-1+i]=matrix.MultiplyPoint3x4(surface[columns-i])+offset;
        }
        internal float RollLimit(Vector2 point)
        {
            // If the ray already hit beyond the apex, keep that exact angle
            // on pickup instead of snapping the tip back to a half turn.
            float travel=(point.y-SeamY)*(LiftFromBottom ? -1f : 1f);
            return Mathf.Max(Mathf.PI,travel/RollRadius);
        }
        internal Vector3 RollContact(Vector2 point,float limit)
        {
            // Keep the tip on the visible turn instead of following the print
            // all the way around the back of the roll.
            float travel=limit*RollRadius;
            point.y=LiftFromBottom ? Mathf.Max(point.y,SeamY-travel) : Mathf.Min(point.y,SeamY+travel);
            return SurfacePoint(point);
        }
        internal Vector3 SurfacePoint(Vector2 restPoint)
        {
            float row = Mathf.Clamp01(.5f - restPoint.y / height) * rows;
            if(HasFold)return transform.TransformPoint(fold.Sample(restPoint.x/width+.5f,row));
            int top = Mathf.Min(Mathf.FloorToInt(row), rows - 1);
            int a=2*top;
            float s=Mathf.Clamp01(restPoint.x/width+.5f),t=row-top;
            return transform.TransformPoint(s+t<=1f
                ? vertices[a]*(1f-s-t)+vertices[a+1]*s+vertices[a+2]*t
                : vertices[a+3]*(s+t-1f)+vertices[a+1]*(1f-t)+vertices[a+2]*(1f-s));
        }
        public void Pull(float amount) => Pull(amount,false);
        internal void Pull(float amount,bool deferDetach)
        {
            if(!IsExposed || amount<=0 || (game && !game.CanPeelPaper)) return;
            bool wasFlat=progress==0;
            progress=Mathf.Clamp01(progress+amount);
            Deform();
            if(progress>=1 && !deferDetach)Detach(false);
            if(wasFlat && Stack)Stack.RefreshFlatFront();
        }
        internal void RestoreProgress(float value, bool removed, bool fromBottom)
        {
            LiftFromBottom=fromBottom;
            progress=value;IsRemoved=removed;pulling=false;enabled=false;
            paperRenderer.enabled=!removed;
            Deform();
            SyncPickingSurface();
        }
        void Deform()
        {
            if(mesh==null) return;
            using var sample=DeformMarker.Auto();
            lastDeformFrame=Time.frameCount;
            float direction=LiftFromBottom?-1f:1f;
            float looseLength=height*progress;
            float seam=height*.5f-looseLength;
            // Start at the attached seam. Each row advances by its original
            // length while the free edge winds into a progressively tighter roll.
            float radius=Mathf.Max(.001f,Mathf.Min(height*.19f,.105f));
            // Keep the first lift soft and build tension as the last of the glue gives.
            radius *= 1f - .22f * progress * progress;
            if(Stack && Stack.Adhesion!=PeelAdhesion.Ordinary && !covering)
            {
                Tension=PeelResistance.Tension(Stack.Adhesion,progress,LiftFromBottom);
                RollRadius=radius*(1.10f-.30f*Tension);
                var roll=new PeelRoll(this);
                for(int i=0;i<=rows;i++)
                {
                    float y=height*.5f-height*i/rows;
                    vertices[2*i]=roll.Point(-width*.5f,y);
                    vertices[2*i+1]=roll.Point(width*.5f,y);
                }
                if(HasFold)fold.Deform(mesh,vertices,width,height,progress,roll);
                else mesh.vertices=vertices;
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                return;
            }
            Tension=0;
            radius*=1f+.025f*Mathf.Sin(Time.time*8f);
            RollRadius=radius;
            float previousLoose=0f, offset=0f, depth=0f;
            for(int row=0;row<=rows;row++)
            {
                int i=LiftFromBottom?row:rows-row;
                float y=height*.5f-height*i/rows;
                float loose=Mathf.Max(0,direction*y-seam);
                if(loose>0f)
                {
                    float step=loose-previousLoose;
                    float travel=(previousLoose+step*.5f)/radius;
                    float angle=travel*(1f+.012f*travel);
                    offset+=Mathf.Cos(angle)*step;
                    depth-=Mathf.Sin(angle)*step;
                    previousLoose=loose;
                    y=direction*(seam+offset);
                }
                for(int s=0;s<2;s++)
                {
                    float x=(s==0 ? -.5f : .5f)*width;
                    vertices[i*2+s]=new Vector3(x,y,depth);
                }
            }
            if(fold!=null)fold.Deform(mesh,vertices,width,height,HasFold ? progress : 1f);
            else mesh.vertices=vertices;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        internal void DetachFromSheet() => Detach(true);
        void Detach(bool partOfSheet)
        {
            if(IsRemoved) return;
            IsRemoved=true;pulling=false;enabled=false;
            paperCollider.enabled=false;
            if(edgeCollider)edgeCollider.sharedMesh=null;
            if(game)game.RecordStripDetached(partOfSheet);
            paperRenderer.enabled=false;
            if(Stack)Stack.RecordRemoval(BufferIndex);
            if(game && game.NeedsStripScrap(this) && game.Scraps)game.Scraps.Emit(this);
        }
        void LateUpdate()
        {
            // Pull already updates geometry synchronously. Retain idle held flutter
            // after gameplay Update, regardless of component execution order.
            if(pulling && lastDeformFrame!=Time.frameCount) Deform();
        }
        void OnDestroy()
        {
            if(mesh)Destroy(mesh);
            if(pickingMesh)Destroy(pickingMesh);
        }
    }
}
