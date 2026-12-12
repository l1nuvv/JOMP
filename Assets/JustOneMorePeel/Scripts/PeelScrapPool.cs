using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace JustOneMorePeel
{
    /// <summary>Fixed-size visual-only pool. Logical poster depth does not allocate falling objects.</summary>
    public sealed class PeelScrapPool : MonoBehaviour
    {
        public const int Capacity=32;
        sealed class Scrap
        {
            public GameObject go;
            public Mesh mesh;
            public MeshRenderer renderer;
            public Vector3 origin;
            public Vector3 pivotOffset;
            public Quaternion initialRotation;
            public float age;
            public float opacity;
            public Color color;
            public MaterialPropertyBlock properties;
        }
        readonly Scrap[] scraps=new Scrap[Capacity];
        readonly Dictionary<Material,Material> fallingMaterials=new Dictionary<Material,Material>();
        // A folded corner can have a second submesh for its fibrous rim.
        // Scratch space is shared across emissions, never across live scraps.
        readonly List<Vector3> positions=new(440);
        readonly List<Vector2> printUV=new(440);
        readonly List<int> faces=new(1600),fibres=new(160);
        readonly List<Vector2> stripUV=new(282);
        readonly List<int> indices=new(1240);
        readonly List<Material> surfaces=new(2);
        Camera view;
        CharacterController player;
        int cursor;
        public int TotalEmissions { get; private set; }
        void Awake() { EnsurePool(); }
        void OnEnable() { EnsurePool(); }
        public void Initialize(Camera camera,GameObject playerObject)
        { view=camera;player=playerObject?playerObject.GetComponent<CharacterController>():null; }
        void EnsurePool()
        {
            for(int i=0;i<Capacity;i++)
            {
                if(scraps[i]!=null && scraps[i].go && scraps[i].mesh && scraps[i].renderer)continue;
                var child=transform.Find("Falling paper "+i);
                var go=child ? child.gameObject : new GameObject("Falling paper "+i);
                if(!child)go.transform.SetParent(transform,false);
                var filter=go.GetComponent<MeshFilter>();if(!filter)filter=go.AddComponent<MeshFilter>();
                var mesh=filter.sharedMesh;
                if(!mesh){mesh=new Mesh {name="Pooled paper scrap"};mesh.MarkDynamic();filter.sharedMesh=mesh;}
                var renderer=go.GetComponent<MeshRenderer>();if(!renderer)renderer=go.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                go.SetActive(false);scraps[i]=new Scrap {go=go,mesh=mesh,renderer=renderer,properties=new MaterialPropertyBlock()};
            }
        }
        Material FallingMaterial(Material source)
        {
            if(!source)return null;
            if(fallingMaterials.TryGetValue(source,out var cached))return cached;
            var material=new Material(source) { name=source.name+" (falling)" };
            if(source.shader.name=="JustOneMorePeel/BasementBlackout")
            {
                var shader=Resources.Load<Shader>("BasementFallingPaper");
                if(shader)material.shader=shader;
                else Debug.LogError("Missing basement falling paper shader",this);
            }
            else if(source.shader.name=="Universal Render Pipeline/Lit")
            {
                material.SetFloat("_Surface",1);
                material.SetFloat("_Blend",0);
                material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);
                material.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite",0);
                material.SetFloat("_AlphaToMask",0);
                if(!material.IsKeywordEnabled("_ALPHATEST_ON"))material.SetFloat("_Cutoff",.01f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.SetOverrideTag("RenderType","Transparent");
                material.SetShaderPassEnabled("DepthOnly",false);
                material.renderQueue=(int)RenderQueue.Transparent;
            }
            fallingMaterials.Add(source,material);return material;
        }
        void SetMaterial(Scrap scrap,Material source,Material rim)
        {
            var falling=FallingMaterial(source);
            if(source && falling && source.HasProperty("_DoorOpen") && falling.HasProperty("_DoorOpen"))
                falling.SetFloat("_DoorOpen",source.GetFloat("_DoorOpen"));
            surfaces.Clear();
            surfaces.Add(falling);
            if(rim)surfaces.Add(FallingMaterial(rim));
            scrap.renderer.SetSharedMaterials(surfaces);
            scrap.color=source && source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):Color.white;
            scrap.opacity=1f;
            ApplyOpacity(scrap);
        }
        static void ApplyOpacity(Scrap scrap)
        {
            var color=scrap.color;color.a*=scrap.opacity;
            scrap.renderer.GetPropertyBlock(scrap.properties);
            scrap.properties.SetColor("_BaseColor",color);
            scrap.renderer.SetPropertyBlock(scrap.properties);
        }
        void AppendStrip(PeelStrip strip,Vector3 offset)
        {
            var mesh=strip.PaperMesh;
            int first=positions.Count;
            mesh.GetUVs(0,stripUV);
            printUV.AddRange(stripUV);
            foreach(var point in strip.PaperPoints)positions.Add(point+offset);
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                mesh.GetTriangles(indices,sub);
                var destination=sub==0 ? faces : fibres;
                foreach(int i in indices)destination.Add(first+i);
            }
        }

        void CopyPoster(PeelStrip[] strips)
        {
            var left=strips[0];
            var right=strips[strips.Length-1];
            foreach(var part in strips)
            {
                if(part.LiftFromBottom==left.LiftFromBottom)continue;
                // After changing tools some strips can leave opposite ends.
                foreach(var piece in strips)AppendStrip(piece,piece.transform.localPosition);
                return;
            }

            // At release the roll is straight across the sheet. Use a single
            // span to avoid four separate highlights along the internal cuts.
            for(int row=0;row<=PeelStrip.rows;row++)
            {
                float v=1f-(float)row/PeelStrip.rows;
                positions.Add(left.EdgePoint(row,0)+left.transform.localPosition);
                positions.Add(right.EdgePoint(row,1)+right.transform.localPosition);
                printUV.Add(new Vector2(0,v));printUV.Add(new Vector2(1,v));
            }
            left.PaperMesh.GetTriangles(faces,0);
            if(right.PaperMesh.subMeshCount<2)return;
            int rim=(PeelStrip.rows+1)*(PeelFoldedCorner.Columns+1);
            int shift=positions.Count-rim;
            right.PaperMesh.GetUVs(0,stripUV);
            for(int i=rim;i<stripUV.Count;i++)
            {
                positions.Add(right.PaperPoints[i]+right.transform.localPosition);
                printUV.Add(stripUV[i]);
            }
            right.PaperMesh.GetTriangles(indices,1);
            foreach(int i in indices)fibres.Add(shift+i);
        }

        public void Emit(PeelStrip strip) => Emit(strip,null);
        public void EmitPoster(PeelPosterStack stack) => Emit(stack.CurrentStrips[0],stack);

        void Emit(PeelStrip strip,PeelPosterStack whole)
        {
            if(scraps[cursor]==null || !scraps[cursor].go || !scraps[cursor].mesh || !scraps[cursor].renderer)EnsurePool();
            var scrap=scraps[cursor];cursor=(cursor+1)%Capacity;TotalEmissions++;
            positions.Clear();printUV.Clear();faces.Clear();fibres.Clear();
            // Only a grip that started with all four strips emits a whole sheet.
            if(whole)CopyPoster(whole.CurrentStrips);
            else AppendStrip(strip,Vector3.zero);
            var mesh=scrap.mesh;
            mesh.Clear();
            mesh.SetVertices(positions);mesh.SetUVs(0,printUV);
            mesh.subMeshCount=fibres.Count>0 ? 2 : 1;
            mesh.SetTriangles(faces,0);
            if(fibres.Count>0)mesh.SetTriangles(fibres,1);
            mesh.RecalculateNormals();
            SetMaterial(scrap,strip.PaperRenderer.sharedMaterial,fibres.Count>0 ? strip.game.Settings.FoldedPaperEdge : null);
            var origin=whole ? whole.transform : strip.transform;
            PlaceScrap(scrap,origin.position,origin.rotation,origin.lossyScale);
        }
        static void PlaceScrap(Scrap scrap,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            scrap.pivotOffset=Vector3.Scale(scrap.mesh.bounds.center,scale);
            scrap.origin=position+rotation*scrap.pivotOffset;
            scrap.age=0;
            scrap.initialRotation=rotation;
            scrap.go.transform.SetPositionAndRotation(position,rotation);
            scrap.go.transform.localScale=scale;scrap.go.SetActive(true);
        }
        void Update()
        {
            foreach(var scrap in scraps)
            {
                if(scrap==null || !scrap.go || !scrap.go.activeSelf)continue;
                scrap.age+=Time.deltaTime;
                // Fall beside the wall and tumble around the paper's own centre.
                float drift=(1f-Mathf.Cos(scrap.age*4f))*.024f;
                float clearance=.042f*(1f-Mathf.Exp(-scrap.age*6f));
                Vector3 localMotion=new Vector3(drift,0,-clearance);
                Vector3 center=scrap.origin+scrap.initialRotation*localMotion+Vector3.down*(scrap.age*scrap.age*1.8f);
                Quaternion rotation=scrap.initialRotation*Quaternion.Euler(12f*Mathf.Sin(scrap.age*4f),
                    8f*Mathf.Sin(scrap.age*3f),32f*scrap.age);
                scrap.go.transform.SetPositionAndRotation(center-rotation*scrap.pivotOffset,rotation);
                if(scrap.age>2.2f)scrap.go.SetActive(false);
            }
            foreach(var scrap in scraps)
            {
                if(scrap==null || !scrap.go || !scrap.go.activeSelf)continue;
                var bounds=scrap.renderer.bounds;
                bool nearPlayer=(view && bounds.SqrDistance(view.transform.position)<.16f)
                    || (player && player.enabled && bounds.Intersects(player.bounds));
                bool overlapping=false;
                foreach(var other in scraps)
                {
                    if(other==null || other==scrap || !other.go || !other.go.activeSelf)continue;
                    if(bounds.Intersects(other.renderer.bounds)){overlapping=true;break;}
                }
                float target=nearPlayer?.18f:overlapping?.5f:1f;
                scrap.opacity=Mathf.MoveTowards(scrap.opacity,target,Time.deltaTime*5f);
                ApplyOpacity(scrap);
            }
        }
        void OnDestroy()
        {
            foreach(var scrap in scraps)if(scrap!=null && scrap.mesh)Destroy(scrap.mesh);
            foreach(var material in fallingMaterials.Values)if(material)Destroy(material);
        }
    }
}
