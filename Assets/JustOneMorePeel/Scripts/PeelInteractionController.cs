using System;
using System.Collections.Generic;
using UnityEngine;

namespace JustOneMorePeel
{
    internal sealed class PeelInteractionController
    {
        const float SteamRate=1.08f;
        const float SteamTurnSampleDistance=3f;
        const float SteamTurnIdleLimit=.15f;
        readonly List<PeelStrip> workingStrips=new List<PeelStrip>(12);
        readonly List<PeelPosterStack> workingStacks=new List<PeelPosterStack>(3);
        readonly List<PeelPosterStack> wholePosterVisuals=new List<PeelPosterStack>(3);
        readonly List<PeelPosterStack> nearbyStacks=new List<PeelPosterStack>();
        readonly List<PeelPosterStack> previewStacks=new List<PeelPosterStack>(5);
        Vector3 gripPoint;
        PeelStrip contactStrip;
        PeelStrip leadingEdge;
        float rollLimit;
        double gripWork;
        internal float Tension => IsPeeling && leadingEdge ? leadingEdge.Tension : 0f;
        PeelCornerGrip heldCorner;
        Vector2 contactOnSheet;
        bool liftingWithScraper;
        internal Vector3 ToolContactPoint
        {
            get
            {
                if(!contactStrip || contactStrip.IsRemoved)return gripPoint;
                if(heldCorner.Strip)return heldCorner.Contact(contactOnSheet);
                if(leadingEdge && !liftingWithScraper)
                    return contactStrip.RollContact(contactOnSheet,rollLimit);
                return contactStrip.SurfacePoint(liftingWithScraper
                    ? new Vector2(contactOnSheet.x,contactStrip.SeamY)
                    : contactOnSheet);
            }
        }
        Vector2 steamTurnSample, previousSteamDirection;
        float steamTurnDegrees, steamTurnIdleTime;
        PeelStrip target;
        PeelAudioController audio;
        PeelWallVisibility wallVisibility;
        MillionPosterField posterField;
        PeelPosterOutline Outline;
        PeelScrapPool Scraps;
        int rayLayers;
        Action<bool> setLookFrozen;
        Action<int> paperDetached;

        internal bool AwaitingRelease { get; set; }
        internal bool IsPeeling => workingStrips.Count>0;
        internal IReadOnlyList<PeelPosterStack> WorkingStacks => workingStacks;
        internal int PreviewTargetCount => previewStacks.Count;
        internal float GripProgress => workingStrips.Count>0 && workingStrips[0] ? workingStrips[0].progress : 0f;
        internal float GripCompletion
        {
            get
            {
                if(!IsPeeling)return 0f;

                float completion=1f;
                foreach(var strip in workingStrips)
                    if(strip)completion=Mathf.Min(completion,strip.progress);
                return completion;
            }
        }
        internal PeelStrip Target => target;
        internal PeelPosterStack MissedCorner { get; private set; }
#if UNITY_EDITOR
        internal bool testFastPeeling;
#endif

        internal void Initialize(PeelAudioController audio, PeelWallVisibility visibility, MillionPosterField field,
            PeelPosterOutline outline, PeelScrapPool scraps, int rayLayers, Action<bool> onLookFreeze, Action<int> onPaperDetached)
        {
            this.audio=audio;wallVisibility=visibility;posterField=field;Outline=outline;Scraps=scraps;setLookFrozen=onLookFreeze;
            this.rayLayers=rayLayers;paperDetached=onPaperDetached;
        }

        internal void StepPeeling(bool pressed,Vector2 delta,float seconds, Camera view,float reach,
            int toolLevel,int activeTool,bool steamUnlocked,bool steamExpanded,int? freePaperSlots,ref int removed)
        {
            bool canStartGrip=freePaperSlots is null or >0;
            bool collectWholeSheets=freePaperSlots.HasValue && toolLevel>0;
            bool usingSteam=toolLevel>0 && activeTool==1 && steamUnlocked;
            // Restore the final picking surface before previewing a new grip,
            // including on the very frame the button goes up.
            if(!pressed){Release();setLookFrozen(false);AwaitingRelease=false;}
            target=null;
            MissedCorner=null;
            PeelCornerGrip corner=default;
            Vector2 sheetPoint=default;
            RaycastHit hit=default;
            if(IsPeeling)
            {
                target=contactStrip;
                corner=heldCorner;
            }
            else if(Physics.Raycast(view.transform.position,view.transform.forward,out hit,reach,rayLayers))
            {
                target=hit.collider.GetComponent<PeelStrip>();
                if(pressed && !AwaitingRelease && posterField)
                    target=posterField.ResolveTarget(hit,target,view.transform.position,view.transform.forward);
                if(target && !target.IsExposed)target=null;
                if(target && target.Stack && target.Stack.GripTopCorners
                    && !PeelCornerGrip.TryPick(target,hit,out corner,out sheetPoint))
                {
                    MissedCorner=target.Stack;
                    target=null;
                }
            }
            previewStacks.Clear();
            if(IsPeeling)
            {
                foreach(var stack in workingStacks)
                    if(!collectWholeSheets || !stack.NeedsAdvance)previewStacks.Add(stack);
            }
            else if(canStartGrip && target && target.IsExposed)
            {
                if(usingSteam)
                    SelectSteamTargets(target.Stack,previewStacks,view,reach,steamExpanded,Mathf.Min(steamExpanded?5:3,freePaperSlots??5));
                else previewStacks.Add(target.Stack);
            }
            if(Outline)Outline.SetTargets(previewStacks,toolLevel>0,usingSteam,corner,toolLevel==0 ? target : null);
            if(!pressed || AwaitingRelease)return;
            if(!canStartGrip && !IsPeeling){setLookFrozen(false);return;}
            if(workingStrips.Count>0 && !GripReachable(view,reach))
            {
                target=null;setLookFrozen(false);
                CancelGrip();
                AwaitingRelease=false;
                if(Outline)Outline.SetTarget(null);
                return;
            }
            if(workingStrips.Count==0 && target && target.IsExposed)
            {
                gripPoint=hit.point;
                contactStrip=target;
                heldCorner=corner;
                contactOnSheet=corner.Strip ? sheetPoint : target.RestPoint(hit);
                liftingWithScraper=toolLevel>0 && !usingSteam && !corner.Strip;
                if(toolLevel==0)workingStrips.Add(target);
                else
                {
                    if(usingSteam)
                    {
                        foreach(var stack in previewStacks)AddPoster(stack);
                    }
                    else AddPoster(target.Stack);
                }
                if(target.Stack && !workingStacks.Contains(target.Stack))workingStacks.Add(target.Stack);
                foreach(var strip in workingStrips)strip.Begin(liftingWithScraper);
                gripWork=target.progress;
                if(!usingSteam && target.Stack && target.Stack.Adhesion!=PeelAdhesion.Ordinary)
                {
                    // The least lifted edge sets the pace for a partly peeled sheet.
                    leadingEdge=target;
                    foreach(var strip in workingStrips)
                        if(strip.progress<leadingEdge.progress)leadingEdge=strip;
                    gripWork=PeelResistance.Map(leadingEdge,leadingEdge.progress,toWork:true);
                    rollLimit=target.RollLimit(contactOnSheet);
                }
                audio.BeginPeel(target,toolLevel,activeTool,steamUnlocked);
                setLookFrozen(true);
            }
            if(workingStrips.Count==0)
            {
                // A rail may hide the next grip. Let the player step around it
                // without having to release the button first.
                if(heldCorner.Strip){heldCorner=default;setLookFrozen(false);}
                SteamTurnBonus(Vector2.zero,seconds);
                return;
            }
            float amount=PeelAmount(delta,seconds,toolLevel,usingSteam);
            if(usingSteam)amount*=1f+.8f*SteamTurnBonus(delta,seconds);
            if(toolLevel>0 && !usingSteam && workingStacks.Count==1 && workingStacks[0].PrecisionWork)
                amount*=Mathf.Lerp(1f,3f,Mathf.Clamp01(Mathf.Abs(delta.x)/(Mathf.Max(seconds,.001f)*1200f)));
#if UNITY_EDITOR
            if(testFastPeeling)amount*=10f;
#endif
            int removedBefore=removed;
            bool finished=true;
            bool completedSheet=false;
            if(collectWholeSheets)
            {
                foreach(var stack in workingStacks)
                {
                    if(stack.NeedsAdvance)continue;
                    if(stack.PullAsSheet(amount))completedSheet=true;
                    else finished=false;
                }
                if(completedSheet)
                {
                    previewStacks.RemoveAll(stack=>stack.NeedsAdvance);
                    if(Outline)Outline.SetTargets(previewStacks,true,usingSteam,heldCorner);
                }
            }
            else
            {
                // Accumulate work in double even on a linear card pull. Adding
                // fifty float steps to the saved fraction used to stop at .99999964.
                if((leadingEdge || toolLevel==0) && amount>0)
                {
                    gripWork=Math.Min(1,gripWork+amount);
                    double distance=leadingEdge ? PeelResistance.Map(leadingEdge,gripWork,toWork:false) : gripWork;
                    var edge=leadingEdge ? leadingEdge : contactStrip;
                    amount=Mathf.Max(0,(gripWork>=1-1e-7 ? 1f : (float)distance)-edge.progress);
                }
                // Keep an advanced strip attached until the same scraper stroke
                // can lift the entire remainder. Avoid rounding it up prematurely.
                bool together=(heldCorner.Strip || leadingEdge) && toolLevel>0 && !usingSteam;
                float fraction=together ? Mathf.Clamp01(amount/(1f-GripCompletion)) : 0f;
                foreach(var strip in workingStrips)
                {
                    if(strip.IsRemoved)continue;
                    float step=together ? (1f-strip.progress)*fraction : amount;
                    if(together && fraction<1f)step=Mathf.Min(step,.9999999f-strip.progress);
                    strip.Pull(step);
                    if(!strip.IsRemoved)finished=false;
                    else if(strip.Stack && strip.Stack.NeedsAdvance)completedSheet=true;
                }
                if(leadingEdge)audio.SetTension(leadingEdge.Tension,toolLevel==0);
            }
            int detached=removed-removedBefore;
            audio.PlayDetach(detached,completedSheet);
            if(detached>0)paperDetached(detached);
            if(finished)
            {
                foreach(var strip in workingStrips)strip.End();
                if(Outline)Outline.SetTarget(null);
                target=null;
                workingStrips.Clear();leadingEdge=null;audio.StopPeelSound();AdvanceStacks();
                // The same held gesture can continue on the next layer. Return mouse look on release.
            }
        }
        bool GripReachable(Camera view,float reach)
        {
            Vector3 offset=(heldCorner.Strip ? ToolContactPoint : gripPoint)-view.transform.position;
            float distance=offset.magnitude;
            if(distance>reach)return false;
            if(posterField && !heldCorner.Strip)return true;
            float clearance=heldCorner.Strip ? .001f : .01f;
            return !Physics.Raycast(view.transform.position,offset,distance-clearance,rayLayers);
        }
        void AddPoster(PeelPosterStack stack)
        {
            if(!stack)return;
            workingStacks.Add(stack);
            int intact=0;foreach(var strip in stack.CurrentStrips)if(strip.IsExposed)intact++;
            if(intact==4)wholePosterVisuals.Add(stack);
            foreach(var strip in stack.CurrentStrips)if(strip.IsExposed)workingStrips.Add(strip);
        }
        internal bool NeedsStripScrap(PeelStrip strip) { return !wholePosterVisuals.Contains(strip.Stack); }
        void SelectSteamTargets(PeelPosterStack origin,List<PeelPosterStack> result, Camera view,float reach,bool steamExpanded,int maxTargets)
        {
            result.Add(origin);
            if(maxTargets==1)return;
            float radius=steamExpanded?2.5f:1.5f;
            wallVisibility.FindNearby(origin.transform.position,radius,nearbyStacks);
            while(result.Count<maxTargets)
            {
                PeelPosterStack closest=null;float distance=radius*radius;
                foreach(var candidate in nearbyStacks)
                {
                    if(candidate.RemainingPosters==0 || result.Contains(candidate))continue;
                    float d=(candidate.transform.position-origin.transform.position).sqrMagnitude;
                    if(d>=distance || !VisiblePoster(candidate,view,reach))continue;
                    closest=candidate;distance=d;
                }
                if(!closest)break;
                result.Add(closest);
            }
        }
        bool VisiblePoster(PeelPosterStack stack,Camera view,float reach)
        {
            if(stack.GripTopCorners)
                return VisibleCorner(PeelCornerGrip.Outer(stack,false),view,reach)
                    || VisibleCorner(PeelCornerGrip.Outer(stack,true),view,reach);
            foreach(var strip in stack.CurrentStrips)
            {
                if(!strip.IsExposed)continue;
                Vector3 center=strip.progress>0f ? strip.SurfacePoint(Vector2.zero) : strip.transform.position;
                Vector3 direction=center-view.transform.position;
                if(direction.magnitude<=reach && Vector3.Dot(view.transform.forward,direction.normalized)>.65f
                    && Physics.Raycast(view.transform.position,direction.normalized,out var hit,Mathf.Min(reach,direction.magnitude+.08f),rayLayers)
                    && hit.collider.TryGetComponent<PeelStrip>(out var exposed) && exposed.Stack==stack && exposed.IsExposed)
                    return true;
            }
            return false;
        }
        bool VisibleCorner(PeelCornerGrip corner,Camera view,float reach)
        {
            if(!corner.Strip)return false;
            var direction=corner.Strip.SurfacePoint(corner.Region.center)-view.transform.position;
            return Vector3.Dot(view.transform.forward,direction.normalized)>.65f
                && Physics.Raycast(view.transform.position,direction,out var hit,reach,rayLayers)
                && hit.collider.TryGetComponent<PeelStrip>(out var strip) && strip==corner.Strip
                && PeelCornerGrip.TryPick(strip,hit,out _,out _);
        }
        internal static float PeelAmount(Vector2 delta,float seconds,int level,bool steam)
        {
            float dt=Mathf.Clamp(seconds,0,.1f);
            if(steam && level>0)return dt*SteamRate;
            float rate=level==0?.4f:.35f+Mathf.Clamp(level,1,3)*.1f;
            float horizontalSpeed=seconds>0?Mathf.Abs(delta.x)/seconds:0;
            float drag=level>0?Mathf.Clamp01(horizontalSpeed/1200f)*.8f:0;
            return dt*rate*(1+drag);
        }

        float SteamTurnBonus(Vector2 delta,float seconds)
        {
            if(seconds<=0)return 0f;
            steamTurnDegrees=Mathf.MoveTowards(steamTurnDegrees,0f,180f*seconds);
            steamTurnIdleTime+=seconds;
            if(steamTurnIdleTime>=SteamTurnIdleLimit)ResetSteamTurn();

            // Accumulate pixels before measuring heading to filter small, quantized mouse deltas.
            steamTurnSample+=delta;
            if(steamTurnSample.sqrMagnitude>=SteamTurnSampleDistance*SteamTurnSampleDistance)
            {
                var direction=steamTurnSample.normalized;
                // Positive Y is up in Input System mouse deltas, so clockwise turns have a negative cross product.
                float turn=-Vector2.SignedAngle(previousSteamDirection,direction);
                if(Mathf.Abs(turn)>120f)steamTurnDegrees=0f;
                else steamTurnDegrees=Mathf.Clamp(steamTurnDegrees+turn,0f,225f);
                previousSteamDirection=direction;
                steamTurnSample=Vector2.zero;
                steamTurnIdleTime=0f;
            }
            return delta==Vector2.zero?0f:Mathf.InverseLerp(45f,180f,steamTurnDegrees);
        }

        void ResetSteamTurn()
        {
            steamTurnSample=previousSteamDirection=Vector2.zero;
            steamTurnDegrees=steamTurnIdleTime=0f;
        }
        void AdvanceStacks()
        {
            bool changed=false;
            foreach(var stack in workingStacks)if(stack.NeedsAdvance)
            {if(wholePosterVisuals.Contains(stack))Scraps.EmitPoster(stack);stack.AdvanceIfComplete();changed=true;}
            workingStacks.Clear();wholePosterVisuals.Clear();if(changed)Physics.SyncTransforms();
        }

        internal void Release()
        {
            CancelGrip();
            AwaitingRelease=true;
        }

        void CancelGrip()
        {
            ResetSteamTurn();
            heldCorner=default;
            leadingEdge=null;
            foreach(var strip in workingStrips)if(strip)strip.End();
            workingStrips.Clear();audio?.StopPeelSound();AdvanceStacks();
        }
    }
}
