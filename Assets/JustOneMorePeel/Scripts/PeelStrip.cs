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
        static readonly Vector3[] wholeVertices=new Vector3[(rows+1)*2];
        static readonly Vector2[] wholeUv=new Vector2[(rows+1)*2];
        MeshRenderer paperRenderer;
        internal MeshRenderer PaperRenderer => paperRenderer;
        BoxCollider paperCollider;
        MeshCollider edgeCollider;
        Mesh pickingMesh;
        PeelFoldedCorner fold;
        internal bool HasFold => fold!=null && !covering;
        internal float RollRadius { get; private set; }
        const int rows=24;
        bool pulling;
        bool liftFromBottom;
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
            liftFromBottom=fromBottom;
            // While held we trace to the moving tool contact. Only cook a new
            // picking surface when the player lets go, not on every pull.
            if(edgeCollider)edgeCollider.sharedMesh=null;
            pulling=true;enabled=true;
        }
        public void End()
        {
            pulling=false;enabled=false;
            if(edgeCollider && !IsRemoved)SyncPickingSurface();
        }
        public void ResetForPoster(PeelGame owner,float w,float h,Vector3 localPosition,Material material,bool visible)
        {
            if(mesh==null)Prepare();
            game=owner;width=w;height=h;progress=0;SoundSample=0;IsRemoved=!visible;pulling=false;liftFromBottom=false;enabled=false;
            transform.localPosition=localPosition;
            paperCollider.center=Vector3.zero;
            paperCollider.size=new Vector3(width,height,.00002f);
            bool prepareCorners=visible && !covering && Stack && Stack.GripTopCorners && !edgeCollider;
            if(prepareCorners && BufferIndex==3)
                fold=new PeelFoldedCorner(mesh,rows,uvLeft,uvRight,game.Settings.FoldedPaperEdge);
            paperRenderer.sharedMaterial=material;paperRenderer.enabled=visible;Deform();
            // AddComponent initially cooks the MeshFilter, so populate the fold first.
            if(prepareCorners)PrepareCornerPicking();
            SyncPickingSurface();
        }
        void PrepareCornerPicking()
        {
            edgeCollider=gameObject.AddComponent<MeshCollider>();
            edgeCollider.sharedMesh=null;
            // The print is double-sided. Keep both windings so rays hit the
            // outside of a roll, without changing global backface queries.
            edgeCollider.cookingOptions=MeshColliderCookingOptions.None;
            var face=mesh.triangles;
            var both=new int[face.Length*2];
            for(int i=0;i<face.Length;i++)both[i]=both[both.Length-1-i]=face[i];
            pickingMesh=new Mesh {name="Double-sided paper grip"};
            pickingMesh.vertices=mesh.vertices;pickingMesh.uv=mesh.uv;pickingMesh.triangles=both;
            // Preserve the print UVs for corner picking. Loose fibres are visual only.
            if(fold!=null && game.Settings.FoldedPaperEdge)
            {
                fold.AddFibres(mesh,face);
                paperRenderer.sharedMaterials=new[]{paperRenderer.sharedMaterial,game.Settings.FoldedPaperEdge};
            }
        }
        void SyncPickingSurface()
        {
            paperCollider.enabled=!IsRemoved && (!edgeCollider || covering);
            if(!edgeCollider)return;
            edgeCollider.sharedMesh=null;
            if(IsRemoved || covering)return;
            pickingMesh.vertices=fold!=null ? fold.Points : vertices;
            edgeCollider.sharedMesh=pickingMesh;
        }
        public void CopyMeshTo(Mesh destination)
        {
            destination.Clear();destination.vertices=vertices;destination.uv=uv;destination.triangles=triangles;
            destination.RecalculateNormals();destination.RecalculateBounds();
        }
        internal Vector3 SurfacePoint(Vector2 restPoint)
        {
            float row = Mathf.Clamp01(.5f - restPoint.y / height) * rows;
            if(HasFold)return transform.TransformPoint(fold.Sample(restPoint.x/width+.5f,row));
            int top = Mathf.Min(Mathf.FloorToInt(row), rows - 1);
            Vector3 point = Vector3.Lerp(vertices[2 * top], vertices[2 * (top + 1)], row - top);
            point.x = Mathf.Clamp(restPoint.x, -width * .5f, width * .5f);
            return transform.TransformPoint(point);
        }
        public void CopyWholePosterTo(Mesh destination)
        {
            for(int i=0;i<vertices.Length;i++)
            {wholeVertices[i]=new Vector3(vertices[i].x*4,vertices[i].y,vertices[i].z);wholeUv[i]=new Vector2(i%2,uv[i].y);}
            destination.Clear();destination.vertices=wholeVertices;destination.uv=wholeUv;destination.triangles=triangles;
            destination.RecalculateNormals();destination.RecalculateBounds();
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
        internal void RestoreProgress(float value, bool removed)
        {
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
            float direction=liftFromBottom?-1f:1f;
            float looseLength=height*progress;
            float seam=height*.5f-looseLength;
            // Start at the attached seam. Each row advances by its original
            // length while the free edge winds into a progressively tighter roll.
            float radius=Mathf.Max(.001f,Mathf.Min(height*.19f,.105f));
            // Keep the first lift soft and build tension as the last of the glue gives.
            radius *= 1f - .22f * progress * progress;
            radius*=1f+.025f*Mathf.Sin(Time.time*8f);
            RollRadius=radius;
            float previousLoose=0f, offset=0f, depth=0f;
            for(int row=0;row<=rows;row++)
            {
                int i=liftFromBottom?row:rows-row;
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
