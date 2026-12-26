using UnityEngine;

public enum WoodlandStand { Spruce, Pine, Birch, Oak }

// A stand is shared by canopy and seedlings. Its irregular edges are independent
// of the 32 m streaming grid, and selection never consumes the obstacle RNG.
public static class WoodlandGroves
{
    // 0 = open ground, 1 = closed forest. All tree sizes, terrain colours and
    // server obstacles sample the same continuous field in world coordinates.
    public static float CanopyAt(this WoodlandLayout layout, float x, float z)
    {
        float depth = z-layout.ClearingZ;
        float start = 1;
        // The spawn stands in the middle. Forest closes the glade on every side,
        // including the view toward the old southern tree line.
        if (depth*depth + x*x < 46*46)
        {
            float across = (x + 1.4f*Mathf.Sin(depth*.21f))/24;
            float along = (depth + 1.1f*Mathf.Sin(x*.18f))/27;
            float r = across*across*across*across + along*along*along*along;
            start = Mathf.SmoothStep(0,1,(r-1)*1.35f);
        }
        float interior = Mathf.SmoothStep(0,1,(layout.EdgeDistance(x,z)-8)/18);
        if (start == 0 || interior == 0) return start;

        // Warp the clearing grid before choosing a seeded centre and two radii.
        // The widest transition ends inside its site, so adjacent sites meet at 1.
        const float spacing = 108;
        float u = (.8f*x+.6f*z + 4*Mathf.Sin(z*.12f))/spacing;
        float v = (.8f*z-.6f*x + 4*Mathf.Sin(x*.15f))/spacing;
        int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
        uint site = unchecked((uint)layout.CellSeed(i,j) ^ 0x72bc513du);
        site = unchecked((site ^ (site >> 16))*0x7feb352du);
        site ^= site >> 15;
        float dx = (u-i-.36f-(site & 255)*(.28f/255)) / (.18f+((site >> 16) & 255)*(.07f/255));
        float dz = (v-j-.36f-((site >> 8) & 255)*(.28f/255)) / (.15f+(site >> 24)*(.09f/255));
        float woods = Mathf.SmoothStep(0,1,dx*dx+dz*dz-1);
        return Mathf.Min(start,Mathf.Lerp(1,woods,interior));
    }

    public static WoodlandStand StandAt(this WoodlandLayout layout, float x, float z)
    {
        const float spacing = 19;
        float depth = z - layout.ClearingZ;
        float u = (x + 1.65f*Mathf.Sin(depth*.26f))/spacing;
        float v = (depth + 1.8f*Mathf.Sin(x*.19f))/spacing;
        int a = Mathf.FloorToInt(u), b = Mathf.FloorToInt(v);
        float best = float.MaxValue;
        var stand = WoodlandStand.Spruce;
        for (int j=b-1; j<=b+1; j++)
        for (int i=a-1; i<=a+1; i++)
        {
            uint site = unchecked((uint)layout.CellSeed(i,j));
            site = unchecked((site ^ (site >> 16))*0x7feb352du);
            site ^= site >> 15;
            float dx = i + .27f + (site & 255)*(.46f/255) - u;
            float dz = j + .27f + ((site >> 8) & 255)*(.46f/255) - v;
            float d = dx*dx + dz*dz;
            if (d >= best) continue;
            best = d;
            // A distinct light and dark bank frame the trail on every starting map.
            stand = (i,j) switch {
                (-1,-1) => WoodlandStand.Spruce,
                (0,-1) => WoodlandStand.Birch,
                (-1,0) => WoodlandStand.Pine,
                (0,0) => WoodlandStand.Spruce,
                _ => ((site >> 16) % 10) switch {
                    < 4 => WoodlandStand.Spruce,
                    < 7 => WoodlandStand.Pine,
                    < 9 => WoodlandStand.Birch,
                    _ => WoodlandStand.Oak
                }
            };
        }
        return stand;
    }
}
