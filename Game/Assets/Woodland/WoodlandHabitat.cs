using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Client-only tree forms and forest floor. Trees and rocks feed the shared obstacle layout;
// roots reuse this scatter as harvest nodes, without adding collision.
sealed class WoodlandHabitat
{
    const int GrassGrid = 30;
    // Set to null to restore mixed trees. Ground cover still follows the local habitat.
    static readonly WoodlandStand? TreeOverride = WoodlandStand.Spruce;
    readonly WoodlandLayout layout;
    readonly TerrainData terrain;
    readonly YardGeometry art;
    readonly WoodlandFoliage foliage;
    readonly System.Func<float,float,float> ground;
    readonly Mesh grass;
    readonly Material shadeGrass, sunGrass;
    Vector2Int sliceKey;
    System.Random sliceRng;
    System.Func<int,bool> sliceGone;
    int sliceDecor, sliceJ, sliceI;
    bool sliceReady;

    public WoodlandHabitat(WoodlandLayout layout, TerrainData terrain, YardGeometry art, WoodlandFoliage foliage,
        System.Func<float,float,float> ground)
    {
        this.layout = layout;
        this.terrain = terrain;
        this.art = art;
        this.foliage = foliage;
        this.ground = ground;
        grass = GrassPatch();
        shadeGrass = art.Paint(0x405536);
        sunGrass = art.Paint(0x617a41);
        shadeGrass.SetFloat("_Smoothness", 0);
        sunGrass.SetFloat("_Smoothness", 0);
    }

    float Trail(float x, float z) => WoodlandRoots.Trail(layout,x,z);

    static float Cover(float x, float z) => WoodlandRoots.Cover(x,z);
    static float Moss(float x, float z) => PerlinNoise(x*.27f+112, z*.27f+29);

    static TerrainLayer Layer(int color, int fleckColor)
    {
        const int n = 64;
        var texture = new Texture2D(n,n,TextureFormat.RGB24,true);
        var pixels = new Color32[n*n];
        var rng = new System.Random(color);
        Color baseColor = YardGeometry.RGB(color), fleck = YardGeometry.RGB(fleckColor);
        for (int z=0; z<n; z++)
        for (int x=0; x<n; x++)
        {
            float u = x*2*PI/n, v = z*2*PI/n;
            float mottle = .15f*Sin(u*3 + 2*Cos(v*2)) + .1f*Cos(v*5 + u*2);
            float grain = (float)rng.NextDouble();
            pixels[z*n+x] = Color.Lerp(baseColor,fleck,mottle + grain*grain*.64f);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        // Unity supplies smoothness per terrain layer, overriding the material template.
        return new TerrainLayer {
            diffuseTexture = texture,
            tileSize = new Vector2(3.2f,3.2f),
            smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly,
            smoothness = 0,
            metallic = 0
        };
    }

    public TerrainLayer[] Layers() => new[] {
        Layer(0x876e4f,0x584b35), // worn earth
        Layer(0x554f36,0x393b2b), // fallen needles
        Layer(0x4a5b3d,0x354830), // dark moss from the forest reference
        Layer(0x647b43,0x475d35)  // sunlit moss
    };

    public void Sample(float px, float pz, float[] dest, int offset)
    {
        var hut = WoodlandPoi.HutCentre(layout);
        float moss = Moss(px,pz), grove = Cover(px,pz);
        float track = SmoothStep(1,0,(Trail(px,pz) + .65f*(moss-.5f) + .35f)/1.45f);
        float verge = Max(Abs(px-hut.x)-WoodlandPoi.ReserveX,Abs(pz-hut.y)-WoodlandPoi.ReserveZ);
        track = Max(track,1-SmoothStep(0,1,verge/1.4f));
        float canopy = WoodlandSurvivalMap.On ? WoodlandSurvivalMap.ForestCanopy(layout,px,pz) : layout.CanopyAt(px,pz);
        float duff = SmoothStep(0,.38f,(moss + grove*.7f - .68f)/.54f);
        float green = Lerp(.60f,.04f,canopy) + (.5f-grove)*.52f + (.5f-moss)*.24f;
        green = Clamp01(green);
        dest[offset] = track;
        dest[offset+1] = (1-track)*duff;
        dest[offset+2] = (1-track)*(1-duff)*(1-green);
        dest[offset+3] = (1-track)*(1-duff)*green;
    }

    public void Paint()
    {
        int n = layout.size > 2000 ? 2048 : 1024;
        terrain.alphamapResolution = n;
        terrain.terrainLayers = Layers();
        var weights = new float[n,n,4];
        float spacing = (float)layout.TerrainSize/n, start = spacing*.5f - layout.TerrainSize*.5f;
        var sample = new float[4];
        for (int z=0; z<n; z++)
        for (int x=0; x<n; x++)
        {
            Sample(start + x*spacing, start + z*spacing, sample, 0);
            for (int i=0; i<4; i++) weights[z,x,i] = sample[i];
        }
        terrain.SetAlphamaps(0,0,weights);
    }

    public bool Tree(float x, float y, float z, float yaw, float scale, int form)
    {
        var stand = TreeOverride ?? layout.StandAt(x,z);
        // Normalize against the actual exported heights: a full oak is 18 m wide,
        // while the short spruce is only 5 m tall. Keep the original trunk positions.
        (string mesh, float size) = (stand,form) switch {
            (WoodlandStand.Spruce,0) when !TreeOverride.HasValue && yaw < 52 => ("Snag",.95f),
            (WoodlandStand.Spruce,0 or 1) => ("Spruce",1.18f),
            (WoodlandStand.Spruce,_) => ("TallSpruce",1.04f),
            (WoodlandStand.Pine,_) => ("Pine",.67f+form*.065f),
            (WoodlandStand.Birch,0) => ("SpreadingBirch",.74f),
            (WoodlandStand.Birch,1 or 2) => ("SlenderBirch",.83f),
            (WoodlandStand.Birch,_) => ("Birch",.96f),
            _ => ("Oak",form < 2 ? .44f : .60f)
        };
        if (stand != WoodlandStand.Pine && !art.HasNatureMesh(mesh))
            mesh = stand == WoodlandStand.Birch ? "Birch" : "Spruce";
        return art.Nature(mesh,x,y-.06f,z,yaw,size*scale);
    }

    // Plant little families with a shared species and uneven ages. The anchor owns
    // all its neighbours, even when one crosses a streaming boundary.
    void Thicket(Vector2Int key, int index, float x, float z, float yaw, float height,
        System.Func<int,bool> gone)
    {
        var stand = TreeOverride ?? layout.StandAt(x,z);
        WoodlandSaplings.EachMember(layout,x,z,yaw,height,(i,px,pz,size) =>
        {
            if (gone != null && gone(WoodlandSaplings.Id(key.x,key.y,index,i))) return;
            (string mesh, float original) = stand switch {
                // The export named YoungPine is sourced from SM_Small_Spruce_02.
                WoodlandStand.Pine => ("Pine",14.86f),
                WoodlandStand.Birch => i == 0 ? ("SlenderBirch",12.2f) : ("Birch",9.74f),
                WoodlandStand.Oak => ("Oak",14.9f),
                _ => ("Spruce",5.38f)
            };
            art.Nature(mesh,px,ground(px,pz)-.04f,pz,yaw+i*103,size/original);
        });
    }

    void FernGroup(string mesh, float x, float y, float z, float yaw, float size)
    {
        // Keep the original fern and add two neighbours without shifting the cell RNG.
        art.Nature(mesh,x,y,z,yaw,size);
        for (int i=1; i<=2; i++)
        {
            float angle = (yaw+i*137.5f)*Deg2Rad;
            float radius = (.7f+.54f*i)*size;
            float px = x+Sin(angle)*radius, pz = z+Cos(angle)*radius;
            if (Trail(px,pz)<.3f)
            {
                px = x;
                pz = z + (Trail(x,z+radius)>Trail(x,z-radius) ? radius : -radius);
            }
            art.Nature(mesh,px,ground(px,pz)-.03f,pz,yaw+i*109,size*(1-i*.12f));
        }
    }

    void FernPatch(float x, float z, float yaw, float scale)
    {
        var stand = layout.StandAt(x,z);
        // Leave former wildflower patches open.
        if (stand is WoodlandStand.Birch or WoodlandStand.Oak || (Trail(x,z)<1.7f && scale>.62f)) return;
        string plant = stand == WoodlandStand.Spruce ? "BroadFern" : "Fern";
        for (int j=0; j<3; j++)
        {
            float angle = (yaw + j*137.5f)*Deg2Rad;
            float radius = Mathf.Sqrt(j)*.64f;
            float px = x+Sin(angle)*radius, pz = z+Cos(angle)*radius;
            if (Trail(px,pz)<.45f) continue;
            float size = (.86f+scale*.58f)*(1-j*.095f);
            FernGroup(plant,px,ground(px,pz)-.03f,pz,yaw+j*67,size);
        }
    }

    public void Populate(Vector2Int key, int cell, System.Collections.Generic.Dictionary<int,SiteData>.ValueCollection floors,
        System.Func<int,bool> gone = null)
    {
        bool Covered(float x, float z) => WoodlandPoi.Reserved(layout,x,z) || WoodlandRoots.Hidden(layout,x,z,floors)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Forest(layout,x,z));
        var rng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x327af42d);
        float Next() => (float)rng.NextDouble();
        const float rock = WoodlandWorld.RockScale;
        for (int i=0; i<200; i++)
        {
            float x = cell*(key.x+Next()), z = cell*(key.y+Next());
            float verge = Trail(x,z), grove = Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (Covered(x,z)) continue;
            if (verge < .3f)
            {
                if (pick < .035f) art.Nature("RockSmallB",x,ground(x,z)-.02f*rock,z,yaw,(.48f+scale*.25f)*rock);
                continue;
            }
            if (grove < .39f && verge > 2.4f && pick > .21f) continue;
            if (WoodlandSurvivalMap.On && WoodlandSurvivalMap.ForestCanopy(layout,x,z) < .28f && pick > .21f) continue;

            float surface = ground(x,z);
            float y = surface-.04f;
            if (pick < .014f && verge > 2.3f)
            {
                if (gone == null || !gone(WoodlandRoots.Id(key.x,key.y,i)))
                {
                    // Bury a tenth of the placed stump so the spreading roots sit in the soil.
                    float stump = .50f+scale*.45f;
                    art.Nature("Stump",x,surface-art.NatureHeight("Stump",stump)*.10f,z,yaw,stump);
                }
            }
            else if (pick < .031f && verge > 3.1f)
                art.Nature("Windfall",x,y-.09f,z,yaw,.47f+scale*.26f);
            else if (pick < .12f && verge > 2.25f)
                Thicket(key,i,x,z,yaw,1.55f+scale*1.68f,gone);
            else if (pick < .16f && verge > 1.2f)
                continue; // Leave former shrub sites open instead of adding more branches.
            else if (pick < .21f)
                art.Nature("Branch",x,y,z,yaw,.36f+scale*.42f);
            else if (pick < .39f)
                FernPatch(x,z,yaw,scale);
            else if (pick < .53f)
                FernGroup("Fern",x,y,z,yaw,.47f+scale*.64f);
            else if (pick < .60f)
                continue; // Collectible mushroom patches are planted by the server.
            else if (pick < .64f && verge > 1.1f)
                continue; // Collectible medium rocks are planted by the server.
            else if (pick < .74f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.50f+scale*.50f)*rock);
            else
                art.Nature(pick < .85f ? "GrassB" : "GrassShort",x,y+.02f,z,yaw,.90f+scale*.70f);
        }

        for (int j=0; j<GrassGrid; j++)
        for (int i=0; i<GrassGrid; i++)
        {
            float x = cell*(key.x+(i+Next())/GrassGrid), z = cell*(key.y+(j+Next())/GrassGrid);
            float verge = Trail(x,z), moss = Moss(x,z), gap = Next();
            if (verge < .63f || (gap > Lerp(.64f,1,moss) && verge > 2.4f)) continue;
            float width = .95f+Next()*.38f, height = .58f+Next()*.49f;
            var rotation = Quaternion.Euler(0,Next()*360,0);
            if (WoodlandPoi.Reserved(layout,x,z) || WoodlandRoots.Hidden(layout,x,z,floors)) continue;
            if (WoodlandSurvivalMap.On)
            {
                WoodlandSurvivalMap.Weights(layout,x,z,out float forestWeight,out _,out _);
                if (!WoodlandSurvivalMap.GrassFits(forestWeight,x,z)) continue;
                height *= Mathf.Lerp(.72f,1f,forestWeight);
            }
            else if (Covered(x,z)) continue;
            foliage.AddGrass(grass, moss > .51f || verge < 1.9f ? sunGrass : shadeGrass,
                Matrix4x4.TRS(new(x,ground(x,z)-.045f,z),rotation,new(width,height,width)));
        }
    }

    public void CancelSlice() => sliceReady = false;

    public void BeginSlice(Vector2Int key, System.Func<int,bool> gone = null)
    {
        sliceKey = key;
        sliceRng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x327af42d);
        sliceGone = gone;
        sliceDecor = sliceJ = sliceI = 0;
        sliceReady = true;
    }

    public bool Slice(int cell, System.Collections.Generic.Dictionary<int,SiteData>.ValueCollection floors, double budgetMs)
    {
        if (!sliceReady) BeginSlice(sliceKey,sliceGone);
        bool Covered(float x, float z) => WoodlandPoi.Reserved(layout,x,z) || WoodlandRoots.Hidden(layout,x,z,floors)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Forest(layout,x,z));
        float Next() => (float)sliceRng.NextDouble();
        const float rock = WoodlandWorld.RockScale;
        long mark = System.Diagnostics.Stopwatch.GetTimestamp();
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        bool Over() => (System.Diagnostics.Stopwatch.GetTimestamp()-mark)*ms >= budgetMs;

        while (sliceDecor < 200)
        {
            int i = sliceDecor;
            float x = cell*(sliceKey.x+Next()), z = cell*(sliceKey.y+Next());
            float verge = Trail(x,z), grove = Cover(x,z);
            float pick = Next(), scale = Next(), yaw = Next()*360;
            sliceDecor++;
            if (Covered(x,z)) { if (Over()) return false; continue; }
            if (verge < .3f)
            {
                if (pick < .035f) art.Nature("RockSmallB",x,ground(x,z)-.02f*rock,z,yaw,(.48f+scale*.25f)*rock);
                if (Over()) return false;
                continue;
            }
            if (grove < .39f && verge > 2.4f && pick > .21f) { if (Over()) return false; continue; }
            if (WoodlandSurvivalMap.On && WoodlandSurvivalMap.ForestCanopy(layout,x,z) < .28f && pick > .21f)
            {
                if (Over()) return false;
                continue;
            }

            float surface = ground(x,z);
            float y = surface-.04f;
            if (pick < .014f && verge > 2.3f)
            {
                if (sliceGone == null || !sliceGone(WoodlandRoots.Id(sliceKey.x,sliceKey.y,i)))
                {
                    // Bury a tenth of the placed stump so the spreading roots sit in the soil.
                    float stump = .50f+scale*.45f;
                    art.Nature("Stump",x,surface-art.NatureHeight("Stump",stump)*.10f,z,yaw,stump);
                }
            }
            else if (pick < .031f && verge > 3.1f)
                art.Nature("Windfall",x,y-.09f,z,yaw,.47f+scale*.26f);
            else if (pick < .12f && verge > 2.25f)
                Thicket(sliceKey,i,x,z,yaw,1.55f+scale*1.68f,sliceGone);
            else if (pick < .16f && verge > 1.2f)
            {
                if (Over()) return false;
                continue; // Leave former shrub sites open instead of adding more branches.
            }
            else if (pick < .21f)
                art.Nature("Branch",x,y,z,yaw,.36f+scale*.42f);
            else if (pick < .39f)
                FernPatch(x,z,yaw,scale);
            else if (pick < .53f)
                FernGroup("Fern",x,y,z,yaw,.47f+scale*.64f);
            else if (pick < .60f)
            {
                if (Over()) return false;
                continue; // Collectible mushroom patches are planted by the server.
            }
            else if (pick < .64f && verge > 1.1f)
            {
                if (Over()) return false;
                continue; // Collectible medium rocks are planted by the server.
            }
            else if (pick < .74f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.50f+scale*.50f)*rock);
            else
                art.Nature(pick < .85f ? "GrassB" : "GrassShort",x,y+.02f,z,yaw,.90f+scale*.70f);
            if (Over()) return false;
        }

        while (sliceJ < GrassGrid)
        {
            float x = cell*(sliceKey.x+(sliceI+Next())/GrassGrid), z = cell*(sliceKey.y+(sliceJ+Next())/GrassGrid);
            float verge = Trail(x,z), moss = Moss(x,z), gap = Next();
            if (!(verge < .63f || (gap > Lerp(.64f,1,moss) && verge > 2.4f)))
            {
                float width = .95f+Next()*.38f, height = .58f+Next()*.49f;
                var rotation = Quaternion.Euler(0,Next()*360,0);
                bool plant = !(WoodlandPoi.Reserved(layout,x,z) || WoodlandRoots.Hidden(layout,x,z,floors));
                if (plant && WoodlandSurvivalMap.On)
                {
                    WoodlandSurvivalMap.Weights(layout,x,z,out float forestWeight,out _,out _);
                    if (!WoodlandSurvivalMap.GrassFits(forestWeight,x,z)) plant = false;
                    else height *= Mathf.Lerp(.72f,1f,forestWeight);
                }
                else if (plant && Covered(x,z)) plant = false;
                if (plant)
                    foliage.AddGrass(grass, moss > .51f || verge < 1.9f ? sunGrass : shadeGrass,
                        Matrix4x4.TRS(new(x,ground(x,z)-.045f,z),rotation,new(width,height,width)));
            }
            if (++sliceI >= GrassGrid) { sliceI = 0; sliceJ++; }
            if (Over()) return false;
        }

        sliceReady = false;
        return true;
    }

    static Mesh GrassPatch()
    {
        const int blades = 30;
        var vertices = new List<Vector3>(blades*5);
        var normals = new List<Vector3>(blades*5);
        var triangles = new List<int>(blades*18);
        var rng = new System.Random(231);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<blades; i++)
        {
            float angle = Next()*2*PI;
            var lean = new Vector3(Sin(angle),0,Cos(angle));
            var side = new Vector3(lean.z,0,-lean.x)*(.016f+Next()*.025f);
            var foot = new Vector3(Next()-.5f,0,Next()-.5f)*1.75f;
            float height = .24f+Next()*.36f;
            var bend = foot+Vector3.up*(height*.55f)+lean*(height*.16f);
            int v = vertices.Count;
            vertices.Add(foot-side);
            vertices.Add(foot+side);
            vertices.Add(bend+side*.62f);
            vertices.Add(bend-side*.62f);
            vertices.Add(foot+Vector3.up*height+lean*(height*.65f));
            for (int j=0; j<5; j++) normals.Add((Vector3.up + lean*.55f).normalized);
            // Both sides use the same upward normal for soft, consistent lighting.
            Face(v,v+1,v+2);
            Face(v,v+2,v+3);
            Face(v+3,v+2,v+4);
        }
        var mesh = new Mesh { name = "Forest grass clump" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetTriangles(triangles,0);
        mesh.UploadMeshData(true);
        return mesh;

        void Face(int a, int b, int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(c); triangles.Add(b); triangles.Add(a);
        }
    }
}
