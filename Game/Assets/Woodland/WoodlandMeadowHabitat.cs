using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Client-only meadow floor, tall grass, ponds and the oak trees.
sealed class WoodlandMeadowHabitat
{
    const int GrassGrid = 34;
    readonly WoodlandLayout layout;
    readonly TerrainData terrain;
    readonly YardGeometry art;
    readonly WoodlandFoliage foliage;
    readonly System.Func<float,float,float> ground;
    readonly Mesh grass, tallGrass;
    readonly Material shadeGrass, sunGrass, dryGrass;
    readonly List<GameObject> water = new();
    Vector2Int sliceKey;
    System.Random sliceRng;
    int sliceDecor, sliceJ, sliceI;
    bool sliceReady, slicePonds;

    public WoodlandMeadowHabitat(WoodlandLayout layout, TerrainData terrain, YardGeometry art, WoodlandFoliage foliage,
        System.Func<float,float,float> ground)
    {
        this.layout = layout;
        this.terrain = terrain;
        this.art = art;
        this.foliage = foliage;
        this.ground = ground;
        grass = GrassPatch(34,.30f,.42f,1.85f);
        tallGrass = GrassPatch(28,.62f,.78f,2.15f);
        shadeGrass = art.Paint(0x4a5c2c);
        sunGrass = art.Paint(0x7a8840);
        dryGrass = art.Paint(0x9aa050);
        shadeGrass.SetFloat("_Smoothness",0);
        sunGrass.SetFloat("_Smoothness",0);
        dryGrass.SetFloat("_Smoothness",0);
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
        Layer(0x6a7840,0x526030),
        Layer(0x7c8a48,0x5e6c36),
        Layer(0x8c9850,0x6a763a),
        Layer(0x4a5830,0x384424),
        Layer(0x6a5a3c,0x4a3e2a)
    };

    public void Sample(float px, float pz, float[] dest, int offset)
    {
        float meadow = PerlinNoise(px*.045f+19,pz*.045f+7);
        float lush = PerlinNoise(px*.11f+41,pz*.11f+23);
        float grove = WoodlandMeadow.CanopyAt(layout,px,pz);
        float pond = WoodlandMeadow.PondAt(layout,px,pz);
        float dry = SmoothStep(.48f,.86f,meadow);
        float deep = SmoothStep(.28f,.04f,lush);
        dest[offset] = dry*(1-grove);
        dest[offset+1] = (1-dry)*(.45f+.55f*lush)*(1-grove);
        dest[offset+2] = (1-dry)*(1-deep)*grove*.35f + (1-dry)*lush*.25f;
        dest[offset+3] = grove*.72f + deep*.28f;
        dest[offset+4] = pond*1.35f;
        float keep = 1-pond*.82f;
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
        var mesh = PondDisc();
        var material = WaterMaterial();
        WoodlandMeadow.EachPond(layout,(cx,cz,radius,depth) =>
        {
            float surface = WaterSurface(cx,cz,radius,depth);
            var go = new GameObject("Meadow pond");
            go.transform.SetParent(root,false);
            go.transform.SetPositionAndRotation(new Vector3(cx,surface,cz),Quaternion.identity);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.transform.localScale = new Vector3(radius*1.06f,1,radius*.94f);
            water.Add(go);
        });
    }

    public bool Tree(float x, float y, float z, float yaw, float scale, int form, bool oak)
    {
        float size = form < 2 ? .54f : .66f;
        return art.Nature("Oak",x,y-.06f,z,yaw,size*scale);
    }

    public void Populate(Vector2Int key, int cell, System.Collections.Generic.Dictionary<int,SiteData>.ValueCollection floors)
    {
        bool Covered(float x, float z) => WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Meadow(layout,x,z));
        var rng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x51c0ffee);
        float Next() => (float)rng.NextDouble();
        const float rock = WoodlandWorld.RockScale;
        for (int i=0; i<90; i++)
        {
            float x = cell*(key.x+Next()), z = cell*(key.y+Next());
            float pick = Next(), scale = Next(), yaw = Next()*360;
            if (Covered(x,z) || WoodlandMeadow.PondAt(layout,x,z) > .12f) continue;
            if (WoodlandMeadow.NearRock(layout,x,z,.4f)) continue;
            float grove = WoodlandMeadow.CanopyAt(layout,x,z);
            float surface = ground(x,z);
            if (pick < .045f && grove < .2f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.42f+scale*.38f)*rock);
            else if (pick < .11f && grove > .28f)
                art.Nature(art.HasNatureMesh("Bush") ? "Bush" : "Juniper",x,surface-.03f,z,yaw,.55f+scale*.35f);
            else if (pick < .48f)
                art.Nature(pick < .34f ? "GrassB" : "GrassShort",x,surface-.01f,z,yaw,1.05f+scale*.75f);
        }

        for (int j=0; j<GrassGrid; j++)
        for (int i=0; i<GrassGrid; i++)
        {
            float x = cell*(key.x+(i+Next())/GrassGrid), z = cell*(key.y+(j+Next())/GrassGrid);
            float grove = WoodlandMeadow.CanopyAt(layout,x,z);
            float tall = WoodlandMeadow.TallGrassAt(layout,x,z);
            float gap = Next();
            if (gap > Lerp(.92f,.70f,grove) && tall < .35f) continue;
            if (WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)) continue;
            float meadowWeight = 1f;
            if (WoodlandSurvivalMap.On)
            {
                WoodlandSurvivalMap.Weights(layout,x,z,out _,out meadowWeight,out _);
                if (!WoodlandSurvivalMap.GrassFits(meadowWeight,x,z)) continue;
            }
            else if (Covered(x,z)) continue;
            if (WoodlandMeadow.PondAt(layout,x,z) > .10f) continue;
            if (WoodlandMeadow.NearRock(layout,x,z,.35f)) continue;
            bool high = tall > .4f && meadowWeight > .52f;
            float width = 1.05f+Next()*.42f, height = high ? 1.35f+Next()*.55f : .70f+Next()*.52f;
            height *= Mathf.Lerp(.74f,1f,meadowWeight);
            var rotation = Quaternion.Euler(0,Next()*360,0);
            var patch = high ? tallGrass : grass;
            var paint = high && tall > .45f ? dryGrass : grove > .4f || Next() > .55f ? shadeGrass : sunGrass;
            foliage.AddGrass(patch, paint,
                Matrix4x4.TRS(new(x,ground(x,z)-.04f,z),rotation,new(width,height,width)));
        }

        PopulatePonds(key,cell,floors);
    }

    public void CancelSlice() => sliceReady = false;

    public void BeginSlice(Vector2Int key)
    {
        sliceKey = key;
        sliceRng = new System.Random(layout.CellSeed(key.x,key.y) ^ 0x51c0ffee);
        sliceDecor = sliceJ = sliceI = 0;
        slicePonds = false;
        sliceReady = true;
    }

    public bool Slice(int cell, System.Collections.Generic.Dictionary<int,SiteData>.ValueCollection floors, double budgetMs)
    {
        if (!sliceReady) BeginSlice(sliceKey);
        bool Covered(float x, float z) => WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Meadow(layout,x,z));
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
            if (Covered(x,z) || WoodlandMeadow.PondAt(layout,x,z) > .12f) { if (Over()) return false; continue; }
            if (WoodlandMeadow.NearRock(layout,x,z,.4f)) { if (Over()) return false; continue; }
            float grove = WoodlandMeadow.CanopyAt(layout,x,z);
            float surface = ground(x,z);
            if (pick < .045f && grove < .2f)
                art.Nature("RockSmallA",x,surface-.04f*rock,z,yaw,(.42f+scale*.38f)*rock);
            else if (pick < .11f && grove > .28f)
                art.Nature(art.HasNatureMesh("Bush") ? "Bush" : "Juniper",x,surface-.03f,z,yaw,.55f+scale*.35f);
            else if (pick < .48f)
                art.Nature(pick < .34f ? "GrassB" : "GrassShort",x,surface-.01f,z,yaw,1.05f+scale*.75f);
            if (Over()) return false;
        }

        while (sliceJ < GrassGrid)
        {
            float x = cell*(sliceKey.x+(sliceI+Next())/GrassGrid), z = cell*(sliceKey.y+(sliceJ+Next())/GrassGrid);
            float grove = WoodlandMeadow.CanopyAt(layout,x,z);
            float tall = WoodlandMeadow.TallGrassAt(layout,x,z);
            float gap = Next();
            if (!(gap > Lerp(.92f,.70f,grove) && tall < .35f)
                && !(WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)))
            {
                float meadowWeight = 1f;
                bool plant = true;
                if (WoodlandSurvivalMap.On)
                {
                    WoodlandSurvivalMap.Weights(layout,x,z,out _,out meadowWeight,out _);
                    if (!WoodlandSurvivalMap.GrassFits(meadowWeight,x,z)) plant = false;
                }
                else if (Covered(x,z)) plant = false;
                if (plant && (WoodlandMeadow.PondAt(layout,x,z) > .10f || WoodlandMeadow.NearRock(layout,x,z,.35f)))
                    plant = false;
                if (plant)
                {
                    bool high = tall > .4f && meadowWeight > .52f;
                    float width = 1.05f+Next()*.42f, height = high ? 1.35f+Next()*.55f : .70f+Next()*.52f;
                    height *= Mathf.Lerp(.74f,1f,meadowWeight);
                    var rotation = Quaternion.Euler(0,Next()*360,0);
                    var patch = high ? tallGrass : grass;
                    var paint = high && tall > .45f ? dryGrass : grove > .4f || Next() > .55f ? shadeGrass : sunGrass;
                    foliage.AddGrass(patch, paint,
                        Matrix4x4.TRS(new(x,ground(x,z)-.04f,z),rotation,new(width,height,width)));
                }
            }
            if (++sliceI >= GrassGrid) { sliceI = 0; sliceJ++; }
            if (Over()) return false;
        }

        if (!slicePonds)
        {
            slicePonds = true;
            if (Over()) return false;
        }
        PopulatePonds(sliceKey,cell,floors);
        sliceReady = false;
        return true;
    }

    void PopulatePonds(Vector2Int key, int cell, System.Collections.Generic.Dictionary<int,SiteData>.ValueCollection floors)
    {
        bool Covered(float x, float z) => WoodlandRoots.Hidden(layout,x,z,floors) || WoodlandPoi.Reserved(layout,x,z)
            || (WoodlandSurvivalMap.On && !WoodlandSurvivalMap.Meadow(layout,x,z));
        WoodlandMeadow.EachPond(layout,(cx,cz,radius,depth) =>
        {
            float waterY = WaterSurface(cx,cz,radius,depth);
            int reeds = 18 + (int)(radius*1.6f);
            var pondRng = new System.Random(layout.CellSeed(Mathf.RoundToInt(cx),Mathf.RoundToInt(cz)) ^ 0x51ee);
            float PondNext() => (float)pondRng.NextDouble();
            for (int i=0; i<reeds; i++)
            {
                float angle = PondNext()*2*PI;
                float dist = radius*(.62f+PondNext()*.42f);
                float x = cx+Sin(angle)*dist, z = cz+Cos(angle)*dist*(.9f);
                if (x < cell*key.x || x >= cell*(key.x+1) || z < cell*key.y || z >= cell*(key.y+1)) continue;
                if (Covered(x,z)) continue;
                string mesh = PondNext() < .34f && art.HasNatureMesh("ReedTall")
                    ? (PondNext() < .5f || !art.HasNatureMesh("ReedTallB") ? "ReedTall" : "ReedTallB")
                    : PondNext() < .55f && art.HasNatureMesh("LakeReeds") ? "LakeReeds"
                    : art.HasNatureMesh("Reeds") ? "Reeds" : "GrassB";
                float scale = mesh is "ReedTall" or "ReedTallB" ? .85f+PondNext()*.35f : 1.05f+PondNext()*.45f;
                art.Nature(mesh,x,ground(x,z)-.03f,z,PondNext()*360,scale);
            }
            int pads = 7 + (int)radius;
            for (int i=0; i<pads; i++)
            {
                float angle = PondNext()*2*PI;
                float dist = radius*PondNext()*.62f;
                float x = cx+Sin(angle)*dist, z = cz+Cos(angle)*dist*(.9f);
                if (x < cell*key.x || x >= cell*(key.x+1) || z < cell*key.y || z >= cell*(key.y+1)) continue;
                string mesh = PondNext() < .45f && art.HasNatureMesh("WaterLeaf") ? "WaterLeaf"
                    : PondNext() < .6f && art.HasNatureMesh("WaterLeafB") ? "WaterLeafB"
                    : art.HasNatureMesh("WaterLilyPad") ? "WaterLilyPad" : null;
                if (mesh == null) continue;
                art.Nature(mesh,x,waterY+.01f,z,PondNext()*360,.9f+PondNext()*.55f);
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
            rim += ground(cx+Cos(angle)*radius, cz+Sin(angle)*radius*.88f);
        }
        rim /= 8;
        float filled = bed + depth*.62f;
        return Mathf.Clamp(Mathf.Max(rim-.10f, filled), bed+.22f, Mathf.Max(bed+.22f, rim-.05f));
    }

    static Material WaterMaterial()
    {
        var surface = Resources.Load<Material>("YardSurface");
        var material = new Material(surface)
        {
            color = new Color(.10f,.34f,.40f,.90f)
        };
        material.SetColor("_BaseColor", material.color);
        material.SetFloat("_Surface", 1);
        material.SetFloat("_Blend", 0);
        material.SetFloat("_Smoothness", .88f);
        material.SetFloat("_Metallic", .02f);
        material.SetFloat("_Cull", 0);
        material.SetOverrideTag("RenderType","Transparent");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        var normal = Resources.Load<Texture2D>("Animpic/Nature/WaterNormal");
        if (normal) YardGeometry.ApplyBump(material, normal, .72f);
        return material;
    }

    static Mesh PondDisc()
    {
        const int sides = 36;
        const int rings = 4;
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
                float wobble = reach*(.94f + .06f*Sin(angle*3 + ring*.4f));
                int v = 1 + (ring-1)*sides + i;
                vertices[v] = new Vector3(Cos(angle)*wobble,0,Sin(angle)*wobble);
                normals[v] = Vector3.up;
                uv[v] = new Vector2(Cos(angle)*wobble*1.8f, Sin(angle)*wobble*1.8f);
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
        var mesh = new Mesh { name = "Meadow pond" };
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
        var mesh = new Mesh { name = "Meadow grass clump" };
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
