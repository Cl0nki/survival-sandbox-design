using UnityEngine;

// Overview pixels for the F1 world map. One sample per pixel keeps the first
// open well below half a second, including the survival mix of three biomes.
public static class WoodlandDebugMap
{
    public const int Pixels = 384;

    public static void Fill(WoodlandLayout layout, bool meadow, bool plains, bool survival,
        bool hasPois, bool range, Color32[] pixels)
    {
        int n = Pixels;
        float span = layout.TerrainSize, origin = -span*.5f, step = span/n;
        var open = new Color(.72f,.74f,.38f);
        var woods = new Color(.12f,.22f,.11f);
        var rimOpen = new Color(.30f,.34f,.18f);
        var rimWoods = new Color(.07f,.10f,.07f);
        var border = new Color(.93f,.86f,.62f);
        var spawn = new Color(.92f,.76f,.34f);
        var start = plains ? WoodlandPlains.Spawn(0) : meadow ? WoodlandMeadow.Spawn(0) : default;
        if (survival)
        {
            WoodlandSurvivalMap.Weights(layout,0,layout.ClearingZ,out _,out _,out _);
            WoodlandMeadow.CanopyAt(layout,0,layout.ClearingZ);
            WoodlandPlains.CanopyAt(layout,0,layout.ClearingZ);
        }
        else if (plains) WoodlandPlains.CanopyAt(layout,0,0);
        else if (meadow) WoodlandMeadow.CanopyAt(layout,0,0);
        System.Threading.Tasks.Parallel.For(0,n,y =>
        {
            for (int x=0; x<n; x++)
            {
                float wx = origin+(x+.5f)*step, wz = origin+(y+.5f)*step;
                float canopy, fw = 1f, mw = 0f, pw = 0f;
                if (survival)
                {
                    WoodlandSurvivalMap.Weights(layout,wx,wz,out fw,out mw,out pw);
                    canopy = 0f;
                    if (fw > .02f)
                        canopy += fw*layout.CanopyAt(wx,wz)*Mathf.SmoothStep(.18f,.80f,fw);
                    if (mw > .02f) canopy += mw*WoodlandMeadow.CanopyAt(layout,wx,wz);
                    if (pw > .02f) canopy += pw*WoodlandPlains.CanopyAt(layout,wx,wz);
                }
                else canopy = plains
                    ? WoodlandPlains.CanopyAt(layout,wx,wz)
                    : meadow
                    ? WoodlandMeadow.CanopyAt(layout,wx,wz)
                    : layout.CanopyAt(wx,wz);
                float edge = layout.EdgeDistance(wx,wz);
                Color color;
                if (survival)
                {
                    Color forestCol = edge >= 0
                        ? Color.Lerp(open, woods, canopy)
                        : Color.Lerp(rimOpen, rimWoods, canopy);
                    Color meadowCol = edge >= 0
                        ? Color.Lerp(new Color(.50f,.70f,.30f), woods, canopy)
                        : Color.Lerp(new Color(.42f,.62f,.28f), woods, canopy);
                    Color plainsCol = Color.Lerp(
                        edge >= 0 ? new Color(.42f,.62f,.28f) : new Color(.36f,.54f,.24f),
                        edge >= 0 ? new Color(.28f,.46f,.20f) : new Color(.22f,.38f,.16f), canopy);
                    color = forestCol*fw + meadowCol*mw + plainsCol*pw;
                }
                else
                {
                    bool openGrass = meadow || plains;
                    color = edge >= 0
                        ? Color.Lerp(openGrass ? new Color(.50f,.70f,.30f) : open, woods, canopy)
                        : Color.Lerp(openGrass ? new Color(.42f,.62f,.28f) : rimOpen, openGrass ? woods : rimWoods, canopy);
                }
                if ((plains || survival && pw > .2f) && WoodlandPlains.LakeAt(layout,wx,wz) > .35f) color = new Color(.18f,.38f,.46f);
                if ((meadow || survival && mw > .2f) && WoodlandMeadow.PondAt(layout,wx,wz) > .35f) color = new Color(.18f,.38f,.46f);
                if (Mathf.Abs(edge) < step*1.2f) color = border;
                float dx = wx, dz = meadow || plains ? wz-start.z : wz-layout.ClearingZ;
                float sx = meadow || plains ? wx-start.x : wx;
                if (sx*sx+dz*dz < 18*18) color = spawn;
                pixels[y*n+x] = color;
            }
        });
        if (!hasPois) return;
        Dot(layout,pixels,range ? WoodlandPoi.RangeHutCentre : WoodlandPoi.HutCentre(layout),new Color32(88,191,255,255));
        Dot(layout,pixels,range ? WoodlandPoi.RangeCampCentre : WoodlandPoi.CampCentre(layout),new Color32(255,132,52,255));
    }

    static void Dot(WoodlandLayout layout, Color32[] pixels, Vector2 point, Color32 color)
    {
        var uv = layout.MapUv(point.x,point.y);
        int px = Mathf.RoundToInt(uv.x*(Pixels-1)), py = Mathf.RoundToInt(uv.y*(Pixels-1));
        for (int y=-2; y<=2; y++)
        for (int x=-2; x<=2; x++)
            if (Mathf.Abs(x)+Mathf.Abs(y) <= 3)
                pixels[Mathf.Clamp(py+y,0,Pixels-1)*Pixels+Mathf.Clamp(px+x,0,Pixels-1)] = color;
    }
}
