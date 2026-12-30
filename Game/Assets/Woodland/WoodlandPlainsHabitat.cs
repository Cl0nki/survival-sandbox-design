using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Client-only plains floor, grass, birch and lakes.
sealed class WoodlandPlainsHabitat
{
    const int GrassGrid = 40;
    readonly WoodlandLayout layout;
    readonly TerrainData terrain;
    readonly YardGeometry art;
    readonly WoodlandFoliage foliage;
    readonly System.Func<float,float,float> ground;
    readonly Mesh grass;
    readonly Material shadeGrass, sunGrass;
    readonly List<GameObject> water = new();
    Vector2Int sliceKey;
    System.Random sliceRng;
    int sliceDecor, sliceJ, sliceI;
    bool sliceReady, sliceLakes;

    public WoodlandPlainsHabitat(WoodlandLayout layout, TerrainData terrain, YardGeometry art, WoodlandFoliage foliage,
        System.Func<float,float,float> ground)
    {
        this.layout = layout;
        this.terrain = terrain;
        this.art = art;
        this.foliage = foliage;
        this.ground = ground;
        grass = GrassPatch(38,.30f,.42f,1.90f);
        shadeGrass = art.Paint(0x3a6828);
        sunGrass = art.Paint(0x6aa03c);
        shadeGrass.SetFloat("_Smoothness",0);
        sunGrass.SetFloat("_Smoothness",0);
    }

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
            float mottle = .16f*Sin(u*3 + 2*Cos(v*2)) + .1f*Cos(v*5 + u*2);
            float grain = (float)rng.NextDouble();
            pixels[z*n+x] = Color.Lerp(baseColor,fleck,mottle + grain*grain*.58f);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        return new TerrainLayer {
            diffuseTexture = texture,
            tileSize = new Vector2(3.6f,3.6f),
            smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly,
            smoothness = 0,
            metallic = 0
        };
    }

    public TerrainLayer[] Layers() => new[] {
        Layer(0x4a7c30,0x3a6424),
        Layer(0x5a8c36,0x467428),
        Layer(0x6a9a3e,0x528032),
        Layer(0x3d6a28,0x2e5420),
        Layer(0x3d5a34,0x2c4430)
    };

    public void Sample(float px, float pz, float[] dest, int offset)
    {
        float plains = PerlinNoise(px*.045f+19,pz*.045f+7);
        float lush = PerlinNoise(px*.11f+41,pz*.11f+23);
        float grove = WoodlandPlains.CanopyAt(layout,px,pz);
        float lake = WoodlandPlains.LakeAt(layout,px,pz);
        float dry = SmoothStep(.48f,.86f,plains);
        float deep = SmoothStep(.28f,.04f,lush);
        dest[offset] = dry*(1-grove);
        dest[offset+1] = (1-dry)*(.45f+.55f*lush)*(1-grove);
        dest[offset+2] = (1-dry)*(1-deep)*grove*.35f + (1-dry)*lush*.25f;
        dest[offset+3] = grove*.72f + deep*.28f;
        dest[offset+4] = lake*1.4f;
        float keep = 1-lake*.84f;
        for (int i=0; i<4; i++) dest[offset+i] *= keep;
        float sum = 0;
        for (int i=0; i<5; i++) sum += dest[offset+i];
        if (sum < .001f) { dest[offset+1] = 1; return; }
        for (int i=0; i<5; i++) dest[offset+i] /= sum;
    }

    public void Paint()
    {
        int n = layout.size > 2000 ? 2048 : 1024;
        terrain.alphamapResolution = n;
        terrain.terrainLayers = Layers();
        var weights = new float[n,n,5];
        float spacing = (float)layout.TerrainSize/n, start = spacing*.5f - layout.TerrainSize*.5f;
        var sample = new float[5];
        for (int z=0; z<n; z++)
        for (int x=0; x<n; x++)
        {
            Sample(start + x*spacing, start + z*spacing, sample, 0);
            for (int i=0; i<5; i++) weights[z,x,i] = sample[i];
        }
        terrain.SetAlphamaps(0,0,weights);
    }

    public void PlaceWater(Transform root)
    {
        var mesh = LakeDisc();
        var material = WaterMaterial();
        WoodlandPlains.EachLake(layout,(cx,cz,radius,depth) =>
        {
            float surface = WaterSurface(cx,cz,radius,depth);
            var go = new GameObject("Plains lake");
            go.transform.SetParent(root,false);
            go.transform.SetPositionAndRotation(new Vector3(cx,surface,cz),Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.transform.localScale = new Vector3(radius*1.04f,1,radius*.94f);
            water.Add(go);
        });
    }

    public bool Tree(float x, float y, float z, float yaw, float scale, int form)
    {
        (string mesh, float size) = form switch
        {
            0 => ("SpreadingBirch",.74f),
            1 or 2 => ("SlenderBirch",.83f),
            _ => ("Birch",.96f)
        };
        if (!art.HasNatureMesh(mesh)) mesh = "Birch";
        return art.Nature(mesh,x,y-.06f,z,yaw,size*scale);
    }

    public void Populate(Vector2Int key, int cell, Dictionary<int,SiteData>.ValueCollection floors,
        int band = 0, int bands = 1)
    {
        bool Covered(float x, float z) => WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Plains(layout,x,z));
        var rng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x51c0aa11);
        float Next() => (float)rng.NextDouble();
        const float rock = WoodlandWorld.RockScale;
        int j0 = GrassGrid*band/bands, j1 = GrassGrid*(band+1)/bands;
        for (int i=0; i<90; i++)
        {
            float x = cell*(key.x+Next()), z = cell*(key.y+Next());
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (band != 0) continue;
            if (Covered(x,z) || WoodlandPlains.LakeAt(layout,x,z) > .12f) continue;
            if (WoodlandPlains.NearRock(layout,x,z,.4f)) continue;
            float grove = WoodlandPlains.CanopyAt(layout,x,z);
            float surface = ground(x,z);
            if (pick < .05f && grove < .2f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.42f+scale*.38f)*rock);
            else if (pick < .12f && grove > .28f)
                art.Nature(art.HasNatureMesh("Bush") ? "Bush" : "Juniper",x,surface-.03f,z,yaw,.55f+scale*.35f);
            else if (pick < .32f)
            {
                string flower = pick < .12f && art.HasNatureMesh("WildflowerPink") ? "WildflowerPink"
                    : pick < .22f && art.HasNatureMesh("Wildflower") ? "Wildflower"
                    : art.HasNatureMesh("GrassFlowers") ? "GrassFlowers"
                    : art.HasNatureMesh("GrassShort") ? "GrassShort" : "GrassB";
                art.Nature(flower,x,surface-.01f,z,yaw,.82f+scale*.46f);
            }
            else if (pick < .46f)
                art.Nature(art.HasNatureMesh("GrassShort") ? "GrassShort" : "GrassB",x,surface-.01f,z,yaw,.92f+scale*.48f);
        }

        for (int j=0; j<GrassGrid; j++)
        for (int i=0; i<GrassGrid; i++)
        {
            float x = cell*(key.x+(i+Next())/GrassGrid), z = cell*(key.y+(j+Next())/GrassGrid);
            float grove = WoodlandPlains.CanopyAt(layout,x,z);
            if (WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)) continue;
            float plainsWeight = 1f;
            if (WoodlandSurvivalMap.On)
            {
                WoodlandSurvivalMap.Weights(layout,x,z,out _,out _,out plainsWeight);
                if (!WoodlandSurvivalMap.GrassFits(plainsWeight,x,z)) continue;
            }
            else if (Covered(x,z)) continue;
            if (WoodlandPlains.LakeAt(layout,x,z) > .18f) continue;
            if (WoodlandPlains.NearRock(layout,x,z,.05f)) continue;
            float width = 1.12f+Next()*.46f, height = (.74f+Next()*.42f)*Mathf.Lerp(.76f,1f,plainsWeight);
            var rotation = Quaternion.Euler(0,Next()*360,0);
            var paint = grove > .4f || Next() > .55f ? shadeGrass : sunGrass;
            if (j < j0 || j >= j1) continue;
            foliage.AddGrass(grass, paint,
                Matrix4x4.TRS(new(x,ground(x,z)-.04f,z),rotation,new(width,height,width)));
        }

        if (band != 0) return;
        WoodlandPlains.EachLake(layout,(cx,cz,radius,depth) =>
        {
            if (cx+radius < cell*key.x || cx-radius >= cell*(key.x+1)) return;
            if (cz+radius < cell*key.y || cz-radius >= cell*(key.y+1)) return;
            float waterY = WaterSurface(cx,cz,radius,depth);
            var lakeRng = new System.Random(layout.CellSeed(Mathf.RoundToInt(cx),Mathf.RoundToInt(cz)) ^ 0x51ee77);
            float LakeNext() => (float)lakeRng.NextDouble();
            int pads = 14 + (int)(radius*.45f);
            for (int i=0; i<pads; i++)
            {
                float angle = LakeNext()*2*PI;
                float dist = radius*LakeNext()*.70f;
                float x = cx+Sin(angle)*dist, z = cz+Cos(angle)*dist*(.92f);
                if (x < cell*key.x || x >= cell*(key.x+1) || z < cell*key.y || z >= cell*(key.y+1)) continue;
                string mesh = LakeNext() < .28f && art.HasNatureMesh("WaterLilyBloom") ? "WaterLilyBloom"
                    : LakeNext() < .45f && art.HasNatureMesh("WaterLeaf") ? "WaterLeaf"
                    : LakeNext() < .6f && art.HasNatureMesh("WaterLeafB") ? "WaterLeafB"
                    : art.HasNatureMesh("WaterLilyPad") ? "WaterLilyPad" : null;
                if (mesh == null) continue;
                art.Nature(mesh,x,waterY+.01f,z,LakeNext()*360,.92f+LakeNext()*.58f);
            }
        });
    }

    public void CancelSlice() => sliceReady = false;

    public void BeginSlice(Vector2Int key)
    {
        sliceKey = key;
        sliceRng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x51c0aa11);
        sliceDecor = sliceJ = sliceI = 0;
        sliceLakes = false;
        sliceReady = true;
    }

    public bool Slice(int cell, Dictionary<int,SiteData>.ValueCollection floors, double budgetMs)
    {
        if (!sliceReady) BeginSlice(sliceKey);
        bool Covered(float x, float z) => WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Plains(layout,x,z));
        float Next() => (float)sliceRng.NextDouble();
        const float rock = WoodlandWorld.RockScale;
        long mark = System.Diagnostics.Stopwatch.GetTimestamp();
        double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        bool Over() => (System.Diagnostics.Stopwatch.GetTimestamp()-mark)*ms >= budgetMs;

        while (sliceDecor < 90)
        {
            float x = cell*(sliceKey.x+Next()), z = cell*(sliceKey.y+Next());
            float pick = Next(), scale = Next(), yaw = Next()*360;
            sliceDecor++;
            if (Covered(x,z) || WoodlandPlains.LakeAt(layout,x,z) > .12f) continue;
            if (WoodlandPlains.NearRock(layout,x,z,.4f)) continue;
            float grove = WoodlandPlains.CanopyAt(layout,x,z);
            float surface = ground(x,z);
            if (pick < .05f && grove < .2f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.42f+scale*.38f)*rock);
            else if (pick < .12f && grove > .28f)
                art.Nature(art.HasNatureMesh("Bush") ? "Bush" : "Juniper",x,surface-.03f,z,yaw,.55f+scale*.35f);
            else if (pick < .32f)
            {
                string flower = pick < .12f && art.HasNatureMesh("WildflowerPink") ? "WildflowerPink"
                    : pick < .22f && art.HasNatureMesh("Wildflower") ? "Wildflower"
                    : art.HasNatureMesh("GrassFlowers") ? "GrassFlowers"
                    : art.HasNatureMesh("GrassShort") ? "GrassShort" : "GrassB";
                art.Nature(flower,x,surface-.01f,z,yaw,.82f+scale*.46f);
            }
            else if (pick < .46f)
                art.Nature(art.HasNatureMesh("GrassShort") ? "GrassShort" : "GrassB",x,surface-.01f,z,yaw,.92f+scale*.48f);
            if (Over()) return false;
        }

        while (sliceJ < GrassGrid)
        {
            float x = cell*(sliceKey.x+(sliceI+Next())/GrassGrid), z = cell*(sliceKey.y+(sliceJ+Next())/GrassGrid);
            float grove = WoodlandPlains.CanopyAt(layout,x,z);
            bool plant = !(WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z));
            float plainsWeight = 1f;
            if (plant && WoodlandSurvivalMap.On)
            {
                WoodlandSurvivalMap.Weights(layout,x,z,out _,out _,out plainsWeight);
                if (!WoodlandSurvivalMap.GrassFits(plainsWeight,x,z)) plant = false;
            }
            else if (plant && Covered(x,z)) plant = false;
            if (plant && (WoodlandPlains.LakeAt(layout,x,z) > .18f || WoodlandPlains.NearRock(layout,x,z,.05f)))
                plant = false;
            if (plant)
            {
                float width = 1.12f+Next()*.46f, height = (.74f+Next()*.42f)*Mathf.Lerp(.76f,1f,plainsWeight);
                var rotation = Quaternion.Euler(0,Next()*360,0);
                var paint = grove > .4f || Next() > .55f ? shadeGrass : sunGrass;
                foliage.AddGrass(grass, paint,
                    Matrix4x4.TRS(new(x,ground(x,z)-.04f,z),rotation,new(width,height,width)));
            }
            if (++sliceI >= GrassGrid) { sliceI = 0; sliceJ++; }
            if (Over()) return false;
        }

        if (!sliceLakes)
        {
            sliceLakes = true;
            if (Over()) return false;
        }
        PopulateLakes(sliceKey,cell);
        sliceReady = false;
        return true;
    }

    void PopulateLakes(Vector2Int key, int cell)
    {
        WoodlandPlains.EachLake(layout,(cx,cz,radius,depth) =>
        {
            if (cx+radius < cell*key.x || cx-radius >= cell*(key.x+1)) return;
            if (cz+radius < cell*key.y || cz-radius >= cell*(key.y+1)) return;
            float waterY = WaterSurface(cx,cz,radius,depth);
            var lakeRng = new System.Random(layout.CellSeed(Mathf.RoundToInt(cx),Mathf.RoundToInt(cz)) ^ 0x51ee77);
            float LakeNext() => (float)lakeRng.NextDouble();
            int pads = 14 + (int)(radius*.45f);
            for (int i=0; i<pads; i++)
            {
                float angle = LakeNext()*2*PI;
                float dist = radius*LakeNext()*.70f;
                float x = cx+Sin(angle)*dist, z = cz+Cos(angle)*dist*(.92f);
                if (x < cell*key.x || x >= cell*(key.x+1) || z < cell*key.y || z >= cell*(key.y+1)) continue;
                string mesh = LakeNext() < .28f && art.HasNatureMesh("WaterLilyBloom") ? "WaterLilyBloom"
                    : LakeNext() < .45f && art.HasNatureMesh("WaterLeaf") ? "WaterLeaf"
                    : LakeNext() < .6f && art.HasNatureMesh("WaterLeafB") ? "WaterLeafB"
                    : art.HasNatureMesh("WaterLilyPad") ? "WaterLilyPad" : null;
                if (mesh == null) continue;
                art.Nature(mesh,x,waterY+.01f,z,LakeNext()*360,.92f+LakeNext()*.58f);
            }
        });
    }

    float WaterSurface(float cx, float cz, float radius, float depth)
    {
        float bed = ground(cx,cz);
        float rim = 0;
        for (int i=0; i<8; i++)
        {
            float angle = i*PI/4;
            rim += ground(cx+Cos(angle)*radius, cz+Sin(angle)*radius*.90f);
        }
        rim /= 8;
        float filled = bed + depth*.72f;
        return Mathf.Clamp(Mathf.Max(rim-.18f, filled), bed+.55f, Mathf.Max(bed+.55f, rim-.08f));
    }

    static Material WaterMaterial()
    {
        var surface = Resources.Load<Material>("YardSurface");
        var material = new Material(surface)
        {
            color = new Color(.08f,.30f,.38f,.92f)
        };
        material.SetColor("_BaseColor", material.color);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", 0);
        material.SetFloat("_Smoothness", .90f);
        material.SetFloat("_Metallic", .02f);
        material.SetFloat("_Cull", 0);
        material.SetOverrideTag("RenderType","Transparent");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        var normal = Resources.Load<Texture2D>("Animpic/Nature/WaterNormal");
        if (normal) YardGeometry.ApplyBump(material, normal, .78f);
        return material;
    }

    static Mesh LakeDisc()
    {
        const int sides = 48;
        const int rings = 5;
        int verts = 1 + rings*sides;
        var vertices = new Vector3[verts];
        var normals = new Vector3[verts];
        var uv = new Vector2[verts];
        var triangles = new int[(sides*3 + (rings-1)*sides*6)*2];
        vertices[0] = Vector3.zero;
        normals[0] = Vector3.up;
        uv[0] = new Vector2(.5f,.5f);
        for (int ring=1; ring<=rings; ring++)
        {
            float reach = ring/(float)rings;
            for (int i=0; i<sides; i++)
            {
                float angle = i*2*PI/sides;
                float wobble = reach*(.95f + .05f*Sin(angle*3 + ring*.4f));
                int v = 1 + (ring-1)*sides + i;
                vertices[v] = new Vector3(Cos(angle)*wobble,0,Sin(angle)*wobble);
                normals[v] = Vector3.up;
                uv[v] = new Vector2(Cos(angle)*wobble*2.2f, Sin(angle)*wobble*2.2f);
            }
        }
        int t = 0;
        for (int i=0; i<sides; i++)
        {
            int next = i+1 == sides ? 0 : i+1;
            triangles[t++] = 0;
            triangles[t++] = 1+next;
            triangles[t++] = 1+i;
        }
        for (int ring=1; ring<rings; ring++)
        {
            int inner = 1 + (ring-1)*sides;
            int outer = 1 + ring*sides;
            for (int i=0; i<sides; i++)
            {
                int next = i+1 == sides ? 0 : i+1;
                triangles[t++] = inner+i;
                triangles[t++] = inner+next;
                triangles[t++] = outer+i;
                triangles[t++] = inner+next;
                triangles[t++] = outer+next;
                triangles[t++] = outer+i;
            }
        }
        int faces = t;
        for (int i=0; i<faces; i+=3)
        {
            triangles[t++] = triangles[i];
            triangles[t++] = triangles[i+2];
            triangles[t++] = triangles[i+1];
        }
        var mesh = new Mesh { name = "Plains lake" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        mesh.UploadMeshData(false);
        return mesh;
    }

    static Mesh GrassPatch(int blades, float minHeight, float extraHeight, float spread)
    {
        var vertices = new List<Vector3>(blades*5);
        var normals = new List<Vector3>(blades*5);
        var triangles = new List<int>(blades*18);
        var rng = new System.Random(419 + blades);
        float Next() => (float)rng.NextDouble();
        for (int i=0; i<blades; i++)
        {
            float angle = Next()*2*PI;
            var lean = new Vector3(Sin(angle),0,Cos(angle));
            var side = new Vector3(lean.z,0,-lean.x)*(.016f+Next()*.026f);
            var foot = new Vector3(Next()-.5f,0,Next()-.5f)*spread;
            float height = minHeight+Next()*extraHeight;
            var bend = foot+Vector3.up*(height*.55f)+lean*(height*.18f);
            int v = vertices.Count;
            vertices.Add(foot-side);
            vertices.Add(foot+side);
            vertices.Add(bend+side*.62f);
            vertices.Add(bend-side*.62f);
            vertices.Add(foot+Vector3.up*height+lean*(height*.68f));
            for (int j=0; j<5; j++) normals.Add((Vector3.up + lean*.55f).normalized);
            Face(v,v+1,v+2);
            Face(v,v+2,v+3);
            Face(v+3,v+2,v+4);
        }
        var mesh = new Mesh { name = "Plains grass clump" };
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
