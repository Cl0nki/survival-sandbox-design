using System;
using UnityEngine;

// Shared, time-based visual curves. They do not change authoritative hit timing,
// movement speed, weapon accuracy, recoil or the inventory strike interval.
public static class WoodlandEquipmentMotion
{
    public static float Damp(float from,float to,float rate,float dt) =>
        from+(to-from)*(1f-(float)Math.Exp(-Math.Max(0,rate)*Math.Max(0,dt)));
    static float Lerp(float a,float b,float t) => a+(b-a)*t;
    public static float Ease(float t) { t=Math.Clamp(t,0f,1f); return t*t*(3f-2f*t); }
    static float Unit(float a,float b,float t) => Math.Clamp((t-a)/(b-a),0f,1f);

    public readonly struct GunFrame
    {
        public readonly float Across,Ahead,Down,Elevation,Yaw,ChestYaw,ChestLean,ChestRoll;
        public GunFrame(float across,float ahead,float down,float elevation,float yaw,float chestYaw,float chestLean,float chestRoll)
        { Across=across; Ahead=ahead; Down=down; Elevation=elevation; Yaw=yaw; ChestYaw=chestYaw; ChestLean=chestLean; ChestRoll=chestRoll; }
    }

    public static GunFrame Gun(bool pistol,bool heavy,float raised,float moving,float sprint,float pitch,float stride)
    {
        raised=Ease(raised); moving=Math.Clamp(moving,0f,1f); sprint=Math.Clamp(sprint,0f,1f);
        float sway=(float)Math.Sin(stride*2*Math.PI)*moving*(1f-raised*.8f);
        float bob=(float)Math.Cos(stride*4*Math.PI)*moving*(1f-raised*.85f);
        float down=pistol ? Lerp(.70f,.16f,raised) : Lerp(heavy ? .64f : .59f,.10f,raised);
        float ahead=pistol ? Lerp(.53f,.82f,raised) : Lerp(heavy ? .49f : .42f,.51f,raised);
        // More clearance for sleeves in a fast gait, without pushing the
        // weapon far away when standing or aiming.
        ahead += (.06f*moving+.09f*sprint)*(1f-raised*.75f);
        down += .06f*sprint*(1f-raised)-.014f*bob;
        float across=(pistol ? Lerp(.16f,.06f,raised) : Lerp(.48f,.50f,raised))+.025f*sway;
        float elev=Lerp(pistol ? -33f : heavy ? -20f : -25f,Math.Clamp(pitch,-65f,58f),raised)-
            sprint*(1f-raised)*(pistol ? 6f : 10f)+bob*1.1f;
        float yaw=Lerp(pistol ? -5f : heavy ? -19f : -29f,0f,raised)-sprint*(1f-raised)*8f;
        return new GunFrame(across,ahead,down,elev,yaw,Lerp(3f,pistol ? 5f : 18f,raised),
            Lerp(3f+moving*3f+sprint*3f,pistol ? 6f : 8f,raised),sway*1.8f);
    }

    public readonly struct ToolFrame
    {
        // Lower (left) palm in shoulder widths (X) and arm lengths (Y/Z).
        // Shaft points from that grip towards the head and the right hand.
        public readonly Vector3 Palm,Shaft,Edge;
        public readonly float Yaw,Lean,Roll,Wind;
        public ToolFrame(Vector3 palm,Vector3 shaft,Vector3 edge,float yaw,float lean,float roll,float wind)
        { Palm=palm; Shaft=shaft.normalized; Edge=edge.normalized; Yaw=yaw; Lean=lean; Roll=roll; Wind=wind; }
    }

    static Vector3 Arc(Vector3 a,Vector3 b,float t)
    {
        // Spherical interpolation without Unity's native animation runtime.
        double d=Math.Clamp(Vector3.Dot(a,b),-.9999f,.9999f);
        if (d>.999f) return Vector3.Lerp(a,b,t).normalized;
        double angle=Math.Acos(d), den=Math.Sin(angle);
        return (a*(float)(Math.Sin((1-t)*angle)/den)+b*(float)(Math.Sin(t*angle)/den)).normalized;
    }
    static ToolFrame Blend(ToolFrame a,ToolFrame b,float t) => new(
        Vector3.Lerp(a.Palm,b.Palm,t),Arc(a.Shaft,b.Shaft,t),Arc(a.Edge,b.Edge,t),
        Lerp(a.Yaw,b.Yaw,t),Lerp(a.Lean,b.Lean,t),Lerp(a.Roll,b.Roll,t),Lerp(a.Wind,b.Wind,t));

    public static ToolFrame Tool(bool pick,float phase)
    {
        // Right-side carry: left hand at the handle end, right hand nearer
        // the head. All anticipation frames keep the shaft on this side.
        var carry=new ToolFrame(new(-.25f,-.72f,.62f),new(.82f,.55f,.15f),new(.08f,.18f,1f),5f,3f,0f,0f);
        var gather=pick
            ? new ToolFrame(new(-.12f,-.40f,.60f),new(.62f,.76f,-.18f),new(.04f,.25f,1f),12f,-1f,-3f,.25f)
            : new ToolFrame(new(.02f,-.45f,.52f),new(.78f,.59f,.15f),new(-.20f,.15f,1f),18f,-2f,-4f,.25f);
        // Wide wind-up beside the shoulder, not through the face or chest.
        var wind=pick
            ? new ToolFrame(new(.15f,.42f,.19f),new(.46f,.75f,-.47f),new(-.08f,.50f,.85f),34f,-13f,-6f,1f)
            : new ToolFrame(new(.26f,.19f,.17f),new(.83f,.49f,-.26f),new(-.54f,.24f,.83f),47f,-10f,-8f,1f);
        var impact=pick
            ? new ToolFrame(new(.12f,-.48f,.86f),new(-.42f,-.48f,.77f),new(-.24f,-.94f,-.22f),-22f,18f,4f,0f)
            : new ToolFrame(new(.13f,-.32f,.89f),new(-.48f,.06f,.88f),new(-1f,.07f,-.18f),-25f,12f,6f,0f);
        var follow=pick
            ? new ToolFrame(new(-.12f,-.70f,.77f),new(-.70f,-.43f,.57f),new(-.12f,-.91f,-.37f),-34f,20f,6f,0f)
            : new ToolFrame(new(-.12f,-.56f,.76f),new(-.88f,-.20f,.43f),new(-.50f,-.21f,-.84f),-37f,15f,8f,0f);
        float t=Math.Clamp(phase,0f,1f);
        const float anticipation=.15f;
        if (t<=anticipation) return Blend(carry,gather,Ease(Unit(0,anticipation,t)));
        if (t<=WoodlandToolSwing.WindupPhase) return Blend(gather,wind,Ease(Unit(anticipation,WoodlandToolSwing.WindupPhase,t)));
        if (t<=WoodlandToolSwing.ImpactPhase)
        {
            float drive=Unit(WoodlandToolSwing.WindupPhase,WoodlandToolSwing.ImpactPhase,t);
            // Accelerate INTO the hit; smoothstep here would brake before contact.
            return Blend(wind,impact,drive*drive);
        }
        if (t<=WoodlandToolSwing.FollowThroughPhase)
        {
            float settle=1f-Unit(WoodlandToolSwing.ImpactPhase,WoodlandToolSwing.FollowThroughPhase,t);
            return Blend(impact,follow,1f-settle*settle);
        }
        return Blend(follow,carry,Ease(Unit(WoodlandToolSwing.FollowThroughPhase,1f,t)));
    }

    public static Vector3 ReachCorrection(Vector3 shoulder,Vector3 wrist,float reach)
    {
        var delta=wrist-shoulder;
        float length=delta.magnitude;
        if (length<.0001f || reach<=.001f) return Vector3.zero;
        // Keep the joint away from both the locked elbow and a folded wrist.
        float comfortable=Math.Clamp(length,reach*.25f,reach*.94f);
        return delta*((comfortable-length)/length);
    }

    // Work in mesh-root space so the muzzle remains attached to the barrel
    // through every pose, weapon scale and imported model axis.
    public static Vector3 MuzzlePoint(Bounds bounds,Vector3 forward,Vector3[] points,float fallbackHeight,bool upperBarrel)
    {
        int axis=Math.Abs(forward.x)>=Math.Abs(forward.z) ? 0 : 2;
        float front=forward[axis]>=0 ? bounds.max[axis] : bounds.min[axis];
        var result=bounds.center;
        result[axis]=front;
        result.y=bounds.min.y+bounds.size.y*fallbackHeight;
        if (points==null || points.Length==0) return result;
        float band=Math.Max(.0001f,bounds.size[axis]*.015f);
        Vector3 lo=Vector3.one*float.MaxValue, hi=Vector3.one*float.MinValue;
        bool found=false;
        foreach (var p in points)
        {
            if (Math.Abs(p[axis]-front)>band) continue;
            lo=Vector3.Min(lo,p); hi=Vector3.Max(hi,p); found=true;
        }
        if (!found) return result;
        // A shotgun can have a magazine tube beneath the actual barrel.
        // Prefer the upper front cross-section if both extend to the tip.
        if (upperBarrel && hi.y-lo.y>bounds.size.y*.20f)
        {
            float split=(lo.y+hi.y)*.5f;
            var upperLo=Vector3.one*float.MaxValue;
            var upperHi=Vector3.one*float.MinValue;
            foreach (var p in points)
            {
                if (Math.Abs(p[axis]-front)>band || p.y<split) continue;
                upperLo=Vector3.Min(upperLo,p); upperHi=Vector3.Max(upperHi,p);
            }
            if (upperLo.y<=upperHi.y) { lo=upperLo; hi=upperHi; }
        }
        result=(lo+hi)*.5f;
        result[axis]=front;
        return result;
    }
}
