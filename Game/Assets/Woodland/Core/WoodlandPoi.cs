using System.Collections.Generic;
using UnityEngine;

// Public, immutable geography. Only the positions of future loot slots are
// deterministic; their contents and respawn timers belong to the server.
public static class WoodlandPoi
{
    public const int HutId = 1;
    public const float HalfWidth = 2.4f, HalfDepth = 2.0f;
    public const float Floor = .14f, WallHeight = 2.55f;
    public const float DoorWidth = 1.55f, DoorHeight = 2.18f;
    public const float ReserveX = 4.1f, ReserveZ = 4.6f;
    public static Vector2 HutCentre(WoodlandLayout layout) => new(32f, layout.ClearingZ+20f);

    public static bool Reserved(WoodlandLayout layout,float x,float z,float pad = 0f)
    {
        var centre = HutCentre(layout);
        return Mathf.Abs(x-centre.x) < ReserveX+pad && Mathf.Abs(z-centre.y) < ReserveZ+pad;
    }

    public static bool Interior(Vector3 local,float pad = 0f) =>
        Mathf.Abs(local.x) < HalfWidth+pad && Mathf.Abs(local.z) < HalfDepth+pad;

    public static bool OnFloor(Vector3 local) => Interior(local) ||
        Mathf.Abs(local.x) < 1.35f && local.z >= -HalfDepth-1.10f && local.z < -HalfDepth;

    // Locations are against the back/side walls; keep the central aisle open.
    public const int LootSlotCount = 3;
    public static Vector3 LootSlot(int index) => index switch
    {
        0 => new Vector3(-1.48f,Floor,1.10f),
        1 => new Vector3(1.48f,Floor,1.12f),
        2 => new Vector3(1.48f,Floor,-.65f),
        _ => throw new System.ArgumentOutOfRangeException(nameof(index))
    };

    // Shared collider definition used by both peers. Windows are actual open
    // gaps in the wall, and the south entrance has no blocking door panel.
    public readonly struct Part
    {
        public readonly Vector3 Centre, Size;
        public readonly bool Sight;
        public Part(Vector3 centre,Vector3 size,bool sight = true)
        { Centre=centre; Size=size; Sight=sight; }
    }
    public static IEnumerable<Part> Solids()
    {
        float y = Floor+WallHeight*.5f;
        const float thickness = .16f;
        yield return new Part(new(0,Floor*.5f,0),new(HalfWidth*2,Floor,HalfDepth*2),false);
        yield return new Part(new(0,Floor*.5f,-HalfDepth-.55f),new(2.7f,Floor,1.10f),false);
        yield return new Part(new(0,y,HalfDepth),new(HalfWidth*2,WallHeight,thickness));
        float flank = HalfWidth-DoorWidth*.5f;
        foreach (int side in new[] {-1,1})
        {
            yield return new Part(new(side*(DoorWidth*.5f+flank*.5f),y,-HalfDepth),new(flank,WallHeight,thickness));
            // Side window: 1.10 m wide; low sill and opening above it.
            float x = side*HalfWidth;
            yield return new Part(new(x,y,-1.275f),new(thickness,WallHeight,1.45f));
            yield return new Part(new(x,y,1.275f),new(thickness,WallHeight,1.45f));
            yield return new Part(new(x,Floor+.55f,0),new(thickness,1.10f,1.10f));
            yield return new Part(new(x,Floor+2.275f,0),new(thickness,.55f,1.10f));
        }
        float lintel = WallHeight-DoorHeight;
        yield return new Part(new(0,Floor+DoorHeight+lintel*.5f,-HalfDepth),new(DoorWidth,lintel,thickness));
        // A flat collision/sight ceiling below the decorative pitched roof.
        yield return new Part(new(0,Floor+WallHeight+.035f,0),new(4.96f,.07f,4.16f));
    }
}
