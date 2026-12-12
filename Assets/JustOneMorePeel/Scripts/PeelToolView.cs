using UnityEngine;
namespace JustOneMorePeel
{
    public class PeelToolView : MonoBehaviour
    {
        PeelGame game;
        Transform tool;
        Transform hand;
        PeelBundleView bundle;
        Transform wrist, forearm;
        Vector3 forearmRestPosition;
        Quaternion forearmRestRotation, wristRestRotation;
        Vector3 gripInModel;
        Quaternion modelGripFrame;
        static readonly string[] DigitNames={"Index","Middle","Ring","Pinky","Thumb"};
        static string JointName(int digit,int joint) => DigitNames[digit]+"_0"+(joint+1);
        readonly Transform[,] fingers=new Transform[5,4];
        readonly Quaternion[,] fingerRest=new Quaternion[5,3];
        readonly Vector3[,] fingerFlexAxis=new Vector3[5,3];
        readonly Vector3[] fingerSpreadAxis=new Vector3[5];
        int handPose=-1;
        int shownTool=-1;
        Vector3 poseFromPosition;
        Quaternion poseFromRotation;
        float poseTime, poseDuration, pressure, doorLowering, lowerTime;
        bool wasWorking, cardAtCorner;
        GameObject card, scraper, steamer;
        ParticleSystem steam, wallSteam;
        Material steamMaterial;
        Texture2D steamTexture;
        float wallSteamBudget;
        float detachTime=float.NegativeInfinity, detachStrength;
        const float DetachRise=.035f, DetachSettle=.16f;
        public void Initialize(PeelGame owner, GameObject cardPrefab, GameObject scraperPrefab, GameObject steamerPrefab)
        {
            game=owner;
            transform.SetParent(game.view.transform,false);
            if (!cardPrefab || !scraperPrefab || !steamerPrefab)
            {
                Debug.LogError("PeelToolView: assign card, scraper and steamer prefabs on PeelGame.", this);
                enabled = false;
                return;
            }
            tool=new GameObject("Held tool pose").transform;tool.SetParent(transform,false);
            CreateHand();
            card=Instantiate(cardPrefab,tool,false);
            scraper=Instantiate(scraperPrefab,tool,false);
            steamer=Instantiate(steamerPrefab,tool,false);steamer.SetActive(false);
            var emitter=new GameObject("Steam nozzle");emitter.transform.SetParent(tool,false);
            emitter.transform.localPosition=Nozzle;
            emitter.transform.localRotation=Quaternion.Euler(-90,0,0);
            steam=emitter.AddComponent<ParticleSystem>();
            var main=steam.main;main.startLifetime=JetLifetime;main.startSpeed=JetLength/JetLifetime;main.startSize=.033f;
            main.startColor=new Color(.85f,.94f,1,.2f);main.maxParticles=40;main.playOnAwake=false;
            var emission=steam.emission;emission.rateOverTime=35;
            var shape=steam.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=8;shape.radius=.011f;
            steamMaterial=new Material(Resources.Load<Shader>("PeelSteam"));
            ConfigureSteamRenderer(steam);
            steam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            CreateWallSteam();
            game.PaperDetached+=OnPaperDetached;
        }

        void CreateHand()
        {
            var model = Resources.Load<GameObject>("FPS_Hand");
            if (!model)
            {
                Debug.LogError("PeelToolView: missing FPS_Hand model in Resources.", this);
                return;
            }

            hand = Instantiate(model, tool, false).transform;
            hand.name = "Right hand";
            hand.localScale=Vector3.one*.91f;
            Transform gripSocket = null;
            foreach (var bone in hand.GetComponentsInChildren<Transform>())
            {
                if (bone.name == "Wrist") wrist = bone;
                if (bone.name == "Forearm") forearm = bone;
                if (bone.name == "GripSocket") gripSocket = bone;
                for (int digit = 0; digit < DigitNames.Length; digit++)
                {
                    if(bone.name==DigitNames[digit]+"Tip")fingers[digit,3]=bone;
                    for(int joint=0;joint<3;joint++)
                    {
                        if(bone.name!=JointName(digit,joint))continue;
                        fingers[digit,joint]=bone;
                        fingerRest[digit,joint]=bone.localRotation;
                    }
                }
            }

            for (int digit = 0; digit < DigitNames.Length; digit++)
            {
                if(!fingers[digit,0] || !fingers[digit,1] || !fingers[digit,2] || !fingers[digit,3] || !wrist || !forearm || !gripSocket)
                {
                    Debug.LogError("PeelToolView: FPS_Hand skeleton is incomplete.", this);
                    Destroy(hand.gameObject);
                    hand = null;
                    return;
                }
            }

            forearmRestPosition=forearm.localPosition;
            forearmRestRotation=forearm.localRotation;
            wristRestRotation=wrist.localRotation;
            Vector3 forward=(fingers[1,0].position-wrist.position).normalized;
            Vector3 palm=Vector3.ProjectOnPlane(gripSocket.position-wrist.position,forward).normalized;
            Vector3 thumbOpposition=(fingers[1,0].position-fingers[4,0].position).normalized;
            gripInModel=hand.InverseTransformPoint(gripSocket.position);
            modelGripFrame=Quaternion.LookRotation(hand.InverseTransformDirection(forward),
                hand.InverseTransformDirection(palm));
            for(int digit=0;digit<DigitNames.Length;digit++)
            for(int joint=0;joint<3;joint++)
            {
                var bone=fingers[digit,joint];
                Vector3 flexToward=digit==4 ? palm+thumbOpposition*.85f : palm;
                fingerFlexAxis[digit,joint]=bone.InverseTransformDirection(
                    Vector3.Cross(fingers[digit,joint+1].position-bone.position,flexToward).normalized);
                if(joint==0)fingerSpreadAxis[digit]=bone.InverseTransformDirection(palm);
            }
            foreach (var renderer in hand.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void SetHandGrip(int pose)
        {
            if (!hand || handPose == pose) return;
            handPose = pose;
            ResetForearm();

            // The FBX already has a relaxed curl relative to the bind pose.
            // These offsets fit the skinned finger pads in prefab space.
            Vector3 forward, palm, socket;
            switch (pose)
            {
                case 0:
                    // The thumb braces the printed face. The index rests on its reverse.
                    forward = new Vector3(-.56999f, .70801f, .41694f);
                    palm = new Vector3(-.55777f, .03920f, -.82907f);
                    socket = new Vector3(.04190f, -.01078f, .01160f);
                    FlexFinger(0, new Vector3(53.30f, 34.93f, 3.88f), 12.66f);
                    FlexFinger(4, new Vector3(23.52f, 19.62f, 42.05f), 22.89f);
                    break;
                case 1:
                    // Across the 32 x 26 mm waist, thumb above the other fingers.
                    forward = new Vector3(-.94633f, .25304f, .20106f);
                    palm = new Vector3(-.20873f, -.00353f, -.97797f);
                    socket = new Vector3(.01610f, -.07354f, -.00368f);
                    FlexFinger(0, new Vector3(22.94f, 19.57f, 26.77f), 1.09f);
                    FlexFinger(1, new Vector3(31.05f, 38.61f, 33.09f), .65f);
                    FlexFinger(2, new Vector3(28.39f, 32.78f, 25.86f), .17f);
                    FlexFinger(3, new Vector3(15.02f, 24.73f, 20.10f), .82f);
                    FlexFinger(4, new Vector3(-4.88f, 26.09f, 38.22f), 15.01f);
                    break;
                default:
                    // Thumb and index flank the trigger at the top of the rear loop.
                    forward = new Vector3(-.98513f, .16600f, -.04438f);
                    palm = new Vector3(.05249f, .04480f, -.99762f);
                    socket = new Vector3(.02564f, -.06485f, .09050f);
                    FlexFinger(0, new Vector3(17.66f, 15.37f, 20.79f), 1.35f);
                    FlexFinger(1, new Vector3(27.09f, 31.58f, 29.26f), .49f);
                    FlexFinger(2, new Vector3(23.44f, 24.28f, 21.95f), -.50f);
                    FlexFinger(3, new Vector3(7.59f, 6.26f, 13.24f), 2.38f);
                    FlexFinger(4, new Vector3(-3.04f, 21.05f, 36.26f), 8.35f);
                    break;
            }
            hand.localRotation = Quaternion.LookRotation(forward, palm) * Quaternion.Inverse(modelGripFrame);
            hand.localPosition = socket - hand.localRotation * Vector3.Scale(gripInModel, hand.localScale);
        }

        void BraceCard(float pressure)
        {
            // Keep the pinch fixed. The free fingers tuck in as the glue holds.
            FlexFinger(1, new Vector3(35.21f, 47.45f, 20.43f) + Vector3.one * pressure, .08f);
            FlexFinger(2, new Vector3(42, 53, 21) + new Vector3(3, 4, 2) * pressure);
            FlexFinger(3, new Vector3(45.93f, 56.23f, 25.84f) + new Vector3(4, 5, 3) * pressure);
        }

        void FlexFinger(int digit,Vector3 angles,float spread=0f)
        {
            for(int joint=0;joint<3;joint++)
            {
                Quaternion hinge=Quaternion.AngleAxis(angles[joint],fingerFlexAxis[digit,joint]);
                if(joint==0)hinge=Quaternion.AngleAxis(spread,fingerSpreadAxis[digit])*hinge;
                fingers[digit,joint].localRotation=fingerRest[digit,joint]*hinge;
            }
        }

        void UpdateBundlePose()
        {
            if(!game)return;
            bool visible=game.PaperCollectionActive && game.CurrentScreen==PeelScreen.Playing
                && Cursor.lockState==CursorLockMode.Locked;
            if(bundle==null && visible && game.CollectedItems>0 && hand)
            {
                bundle=new PeelBundleView(transform,game.Settings);
                CreateBundleHand(bundle.Root);
            }
            bundle?.UpdatePose(visible,game.CollectedItems,game.PaperCapacity,game.IsPeeling);
        }

        void CreateBundleHand(Transform parent)
        {
            var mirror=new GameObject("Left hand mirror").transform;
            mirror.SetParent(parent,false);
            mirror.localScale=new Vector3(-1f,1f,1f);
            var left=Instantiate(hand,mirror,false);
            left.name="Left hand";
            foreach(var bone in left.GetComponentsInChildren<Transform>(true))
            {
                if(bone.name=="Forearm")bone.SetLocalPositionAndRotation(forearmRestPosition,forearmRestRotation);
                if(bone.name=="Wrist")bone.localRotation=wristRestRotation;
                for(int digit=0;digit<DigitNames.Length;digit++)
                for(int joint=0;joint<3;joint++)
                {
                    if(bone.name!=JointName(digit,joint))continue;
                    Vector3 curl=digit==4 ? new Vector3(12f,16f,8f) : new Vector3(18f,24f,16f);
                    bone.localRotation=fingerRest[digit,joint]*Quaternion.AngleAxis(curl[joint],fingerFlexAxis[digit,joint]);
                }
            }
            left.localRotation=Quaternion.LookRotation(new Vector3(-.74f,.03f,.67f),Vector3.up)*Quaternion.Inverse(modelGripFrame);
            left.localPosition=new Vector3(0,-.014f,0)-left.localRotation*Vector3.Scale(gripInModel,left.localScale);
        }

        void ResetForearm()
        {
            forearm.SetLocalPositionAndRotation(forearmRestPosition,forearmRestRotation);
            wrist.localRotation=wristRestRotation;
        }

        void AlignForearm(float pressure)
        {
            if (!hand) return;
            ResetForearm();
            Vector3 wristPoint = wrist.position;
            Quaternion wristRotation = wrist.rotation;
            Vector3 wristInView = transform.InverseTransformPoint(wristPoint);
            float pitch = Vector3.Dot(transform.forward, Vector3.up);
            Vector3 elbow = new Vector3(.46f + .045f * pressure, -.49f - .13f * pitch, .14f);
            Vector3 natural = transform.InverseTransformDirection(wristPoint - forearm.position).normalized;
            Vector3 direction = Vector3.RotateTowards(-natural, (elbow - wristInView).normalized,
                48f * Mathf.Deg2Rad, 0f);

            // Keep the entire open end of the sleeve outside the lower frustum
            // plane, even looking up at the rail. Length and radius include the
            // 0.91 scale of FPS_Hand. Slide along the plane before bending further.
            const float sleeveLength = .427f, hemRadius = .056f;
            float halfFov = game.view.fieldOfView * .5f * Mathf.Deg2Rad;
            var down = new Vector3(0f, -Mathf.Cos(halfFov), -Mathf.Sin(halfFov));
            float minimum = Mathf.Clamp01((hemRadius - Vector3.Dot(down, wristInView)) / sleeveLength);
            if (Vector3.Dot(direction, down) < minimum)
            {
                Vector3 along = Vector3.ProjectOnPlane(direction, down).normalized;
                direction = down * minimum + along * Mathf.Sqrt(1f - minimum * minimum);
            }

            forearm.rotation = Quaternion.FromToRotation(forearm.position - wristPoint,
                transform.TransformDirection(direction)) * forearm.rotation;
            forearm.position += wristPoint - wrist.position;
            wrist.rotation = wristRotation;
        }

        void CreateWallSteam()
        {
            const int size=32;
            steamTexture=new Texture2D(size,size,TextureFormat.RGBA32,false)
            { name="Soft steam particle",wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=(x+.5f)*2f/size-1f,v=(y+.5f)*2f/size-1f;
                float alpha=Mathf.Clamp01(1f-u*u-v*v);
                pixels[y*size+x]=new Color32(255,255,255,(byte)(255f*alpha*alpha));
            }
            steamTexture.SetPixels32(pixels);
            steamTexture.Apply(false,true);
            steamMaterial.SetTexture("_BaseMap",steamTexture);

            var cloud=new GameObject("Steam at poster surface");
            cloud.transform.SetParent(transform,false);
            wallSteam=cloud.AddComponent<ParticleSystem>();
            var main=wallSteam.main;
            main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=.4f;
            main.startSize=new ParticleSystem.MinMaxCurve(.13f,.23f);
            main.startColor=new Color(.87f,.95f,1f,.38f);
            main.maxParticles=96;
            var emission=wallSteam.emission;emission.enabled=false;
            var shape=wallSteam.shape;shape.enabled=false;
            var color=wallSteam.colorOverLifetime;color.enabled=true;
            var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
                new[]{new GradientAlphaKey(.6f,0f),new GradientAlphaKey(1f,.2f),new GradientAlphaKey(0f,1f)});
            color.color=fade;
            var growth=wallSteam.sizeOverLifetime;growth.enabled=true;
            growth.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0f,.65f,1f,1f));
            ConfigureSteamRenderer(wallSteam);
            wallSteam.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            wallSteam.Play();
        }

        void ConfigureSteamRenderer(ParticleSystem particles)
        {
            var renderer=particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=steamMaterial;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV
            });
        }

        void LateUpdate()
        {
            UpdateToolPose();
            UpdateBundlePose();
            if(!wallSteam || !game)return;
            if(!game.IsPeeling || game.activeTool!=1 || !game.SteamAvailable)
            {
                wallSteamBudget=0f;
                return;
            }

            wallSteamBudget+=Time.deltaTime*12f;
            int count=Mathf.Min(2,(int)wallSteamBudget);
            if(count==0)return;
            wallSteamBudget-=count;
            foreach(var stack in game.WorkingStacks)
            {
                var strips=stack.CurrentStrips;
                var strip=strips[0];
                var center=(strip.transform.position+strips[strips.Length-1].transform.position)*.5f;
                var outward=-strip.transform.forward;
                for(int i=0;i<count;i++)
                {
                    // Steam rises from the upper edge, leaving the working face readable.
                    var position=center+outward*.06f
                        +strip.transform.right*(Random.Range(-1f,1f)*strip.width)
                        +strip.transform.up*(Random.Range(.35f,.48f)*strip.height);
                    wallSteam.Emit(new ParticleSystem.EmitParams
                    {
                        position=position,
                        velocity=Vector3.up*Random.Range(.24f,.4f)+outward*.12f
                    },1);
                }
            }
        }
        void OnPaperDetached(int count)
        {
            bool useSteam=game.activeTool==1 && game.SteamAvailable;
            detachStrength=useSteam ? .32f : game.EquippedToolLevel==0 ? .65f : 1f;
            detachStrength*=Mathf.Lerp(1f,1.2f,Mathf.Clamp01((count-1)/7f));
            detachTime=Time.time;
        }

        static readonly Vector3 CardCorner = new Vector3(-.039f, .053f, 0f);
        static readonly Vector3 BladeEdge = new Vector3(0f, .198f, 0f);
        static readonly Vector3 Nozzle = new Vector3(0f, .212f, -.015f);
        const float JetLength = .126f;
        const float JetLifetime = .18f;

        void UpdateToolPose()
        {
            if (!game || !tool) return;
            bool visible = Cursor.lockState == CursorLockMode.Locked && !game.PavilionFinished;
            tool.gameObject.SetActive(visible);
            if (!visible)
            {
                shownTool = -1;
                lowerTime = 0f;
                return;
            }
            bool working = game.IsPeeling;
            bool useSteam = game.toolLevel > 0 && game.activeTool == 1 && game.SteamAvailable;
            bool useCard = game.EquippedToolLevel == 0;
            int selected = useCard ? 0 : useSteam ? 2 : 1;
            bool changed = shownTool != selected;
            // The input slot changes immediately. A fresh grip skips the outgoing motion.
            if (changed && shownTool >= 0 && !working && LowerPreviousTool()) return;
            bool interrupted = lowerTime > 0f && !changed;
            lowerTime = 0f;
            if (changed)
            {
                shownTool = selected;
                card.SetActive(useCard);
                scraper.SetActive(selected == 1);
                steamer.SetActive(useSteam);
                SetHandGrip(selected);
                detachTime = float.NegativeInfinity;
                doorLowering = 0f;
                pressure = 0f;
            }

            bool openingDoor = selected == 1 && !working && game.CanOpenMainRouteDoor;
            doorLowering = Mathf.MoveTowards(doorLowering, openingDoor ? 1f : 0f, Time.deltaTime / .16f);
            pressure = Mathf.MoveTowards(pressure, working ? game.PullTension : 0f, Time.deltaTime / .065f);
            if (useCard && hand) BraceCard(pressure);

            Vector3 rest = useCard ? new Vector3(.263f, -.205f, .51f)
                : useSteam ? new Vector3(.323f, -.255f, .63f)
                : new Vector3(.355f, -.296f, .565f) + new Vector3(.08f, -.16f, 0f) * doorLowering;
            Quaternion idle = useCard ? Quaternion.Euler(22f, 21f, 15f)
                : useSteam ? Quaternion.Euler(44f, -26f, 5f) * Quaternion.AngleAxis(128f, Vector3.up)
                : Quaternion.Euler(21f, 3f, 17f);

            if (changed || interrupted || working != wasWorking)
            {
                // A switch cannot inherit a paper contact or kick from the previous tool.
                poseFromPosition = changed ? rest + Vector3.down * .42f : tool.localPosition;
                poseFromRotation = changed ? idle : tool.localRotation;
                poseTime = 0f;
                poseDuration = working ? (useCard ? .085f : useSteam ? .12f : .10f)
                    : changed ? .15f : useSteam ? .23f : .17f;
                if (working)
                    cardAtCorner = useCard && game.WorkingStacks.Count > 0 && game.WorkingStacks[0].GripTopCorners;
                wasWorking = working;
            }
            poseTime += Time.deltaTime;
            float blend = Mathf.SmoothStep(0f, 1f, poseTime / poseDuration);
            Vector3 position = rest;
            Quaternion rotation = idle;
            if (working)
            {
                Vector3 contact = transform.InverseTransformPoint(game.ToolContactPoint);
                if (contact.z > .01f)
                    SolveContact(contact, useCard, useSteam, out position, out rotation);
            }

            float arc = 4f * blend * (1f - blend);
            position = Vector3.Lerp(poseFromPosition, position, blend) + new Vector3(.008f, -.021f, -.026f) * arc;
            rotation = Quaternion.Slerp(poseFromRotation, rotation, blend);
            if (!working)
            {
                float age = Time.time - detachTime;
                float rise = cardAtCorner ? PeelAudioController.CardSnapTime : DetachRise;
                float recoil = age < rise ? Mathf.SmoothStep(0f, 1f, age / rise)
                    : Mathf.SmoothStep(1f, 0f, (age - rise) / DetachSettle);
                recoil *= detachStrength;
                position += new Vector3(.012f, -.009f, -.031f) * recoil;
                rotation *= Quaternion.Euler(-7f * recoil, 0f, (useCard ? -5f : 4f) * recoil);
            }

            tool.SetLocalPositionAndRotation(position, rotation);
            AlignForearm(pressure);
            bool spraying = working && useSteam;
            if (spraying && !steam.isPlaying) steam.Play();
            if (!spraying && steam.isPlaying) steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        bool LowerPreviousTool()
        {
            const float duration = .11f;
            if (lowerTime == 0f)
            {
                poseFromPosition = tool.localPosition;
                if (steam.isPlaying) steam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            lowerTime += Time.deltaTime;
            if (lowerTime >= duration) return false;
            float drop = Mathf.Max(.26f, poseFromPosition.y + .7f * poseFromPosition.z + .28f);
            tool.localPosition = poseFromPosition + Vector3.down * (drop * Mathf.SmoothStep(0f, 1f, lowerTime / duration));
            AlignForearm(pressure);
            return true;
        }

        void SolveContact(Vector3 contact, bool useCard, bool useSteam,
            out Vector3 position, out Quaternion rotation)
        {
            float slope = contact.y / contact.z;
            float low = Mathf.SmoothStep(0f, 1f, -slope / .45f);
            float seat = Mathf.SmoothStep(0f, 1f, (poseTime - poseDuration * .5f) / .15f);
            Vector3 edge;
            float depth;
            if (useCard)
            {
                // Roll onto the clipped corner, away from the newly exposed drawing.
                edge = CardCorner;
                depth = .545f;
                rotation = Quaternion.Euler(33f + 11f * seat - 8f * pressure,
                    27f + 8f * pressure, 18f - 15f * seat - 9f * pressure + 17f * low);
            }
            else if (useSteam)
            {
                // A small sweep about the end of the jet keeps the tank off the group.
                float sweep = Mathf.Sin(game.GripProgress * Mathf.PI * 2f);
                edge = Nozzle + Vector3.up * JetLength;
                depth = .915f;
                rotation = Quaternion.Euler(48f + 6f * seat + 3f * sweep, -27f - 7f * sweep, 2f)
                    * Quaternion.AngleAxis(138f, Vector3.up);
            }
            else
            {
                // Lead with the flat bevel. Turn the handle out of the way at a low seam.
                edge = BladeEdge;
                depth = .79f + .10f * low;
                float pitch = 15f + 11f * seat + 9f * pressure;
                float roll = 8f + 37f * low + 5f * pressure;
                float yaw = Mathf.Atan(Mathf.Sin(pitch * Mathf.Deg2Rad)
                    * Mathf.Tan(roll * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
                rotation = Quaternion.Euler(pitch, yaw, roll);
            }

            // The first-person model stays near the camera. Change depth along the
            // sight line so the tip stays on the moving fold at either aspect ratio.
            float frameLimit = (useCard ? .48f : .68f) / Mathf.Max(.1f, .70f + slope);
            depth = Mathf.Min(depth, Mathf.Min(frameLimit, contact.z - .012f));
            position = contact * (depth / contact.z) - rotation * edge;
        }
        void OnDestroy()
        {
            if(game)game.PaperDetached-=OnPaperDetached;
            bundle?.Dispose();
            if(steamMaterial)Destroy(steamMaterial);
            if(steamTexture)Destroy(steamTexture);
        }
    }
}
