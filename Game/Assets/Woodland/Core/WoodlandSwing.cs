using UnityEngine;

// Melee and harvest connect when the swing volume meets a collider, not when a prompt is clicked.
public static class WoodlandSwing
{
    public const float Radius = .3f, Low = .22f, High = 1.38f;

    public static bool Cast(Vector3 player, float aim, float reach, out Collider collider, Collider ignore = null)
    {
        collider = null;
        if (reach <= 0) return false;
        var low = player+Vector3.up*Low;
        var high = player+Vector3.up*High;
        var dir = Quaternion.Euler(0,aim,0)*Vector3.forward;
        float best = float.MaxValue;
        foreach (var hit in Physics.OverlapCapsule(low,high,Radius,~0,QueryTriggerInteraction.Collide))
            Consider(hit,player,ref collider,ref best,ignore);
        foreach (var hit in Physics.CapsuleCastAll(low,high,Radius,dir,reach,~0,QueryTriggerInteraction.Collide))
        {
            if (Skip(hit.collider,ignore) || hit.distance >= best) continue;
            best = hit.distance;
            collider = hit.collider;
        }
        return collider != null;
    }

    static void Consider(Collider hit, Vector3 player, ref Collider collider, ref float best, Collider ignore)
    {
        if (Skip(hit,ignore)) return;
        var point = hit.ClosestPoint(player+Vector3.up*((Low+High)*.5f));
        float distance = Vector3.Distance(player,point);
        if (distance >= best) return;
        best = distance;
        collider = hit;
    }

    static bool Skip(Collider hit, Collider ignore) =>
        hit == null || hit == ignore || hit is CharacterController or TerrainCollider;
}
