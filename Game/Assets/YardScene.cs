using UnityEngine;
using static UnityEngine.Mathf;
using static YardGeometry;

// One woodland work camp. The doorway, roof cutaway and capture share the same footprint.
internal sealed class YardScene
{
    const float CabinX = -4, CabinZ = 4, HalfWidth = 3, HalfDepth = 2;
    const int Timber = 0x75472d, EndGrain = 0xa67446, Iron = 0x354547;
    public static readonly Vector3 Door = new(CabinX, 0, CabinZ-HalfDepth);
    public static readonly Vector3 Hearth = new(-1.9f, 0, -1.55f);
    public Transform Roof { get; private set; }
    Transform front, back, left, right;
    readonly YardGeometry g;
    readonly Transform world;
    readonly System.Random rng = new(317);

    public YardScene(YardGeometry shapes, Transform parent)
    {
        g = shapes;
        world = parent;
        Ground();
        Forest();
        g.Flush(world, "Birch and spruce trail");
        Lodge();
        g.Flush(world, "Forester's lodge");
        Woodshed();
        g.Flush(world, "Timber yard");
        Firepit();
        g.Flush(world, "Fire circle");
    }

    public void ShowInterior(Vector3 player, Vector3 camera)
    {
        bool outside = Abs(player.x-CabinX) >= HalfWidth || Abs(player.z-CabinZ) >= HalfDepth;
        Roof.gameObject.SetActive(outside);
        // Only the render batches change; the wall colliders remain attached to the world.
        front.gameObject.SetActive(outside || camera.z >= CabinZ-HalfDepth);
        back.gameObject.SetActive(outside || camera.z <= CabinZ+HalfDepth);
        left.gameObject.SetActive(outside || camera.x >= CabinX-HalfWidth);
        right.gameObject.SetActive(outside || camera.x <= CabinX+HalfWidth);
    }

    float Range(float a, float b) => Lerp(a, b, (float)rng.NextDouble());

    void Solid(float x, float y, float z, float w, float h, float d)
    {
        var box = world.gameObject.AddComponent<BoxCollider>();
        box.center = new(x,y,z);
        box.size = new(w,h,d);
    }

    // Signed distance to the footpath and the two worn patches around the fire and shed.
    static float PathEdge(float x, float z)
    {
        float trail = Abs(x - 1.25f - 1.25f*Sin(.34f*z)) - .95f;
        float clearing = new Vector2((x+2)*.72f, z+.65f).magnitude - 3.3f;
        float work = new Vector2((x-4.3f)*.8f, z-3.6f).magnitude - 2.15f;
        return Min(trail, Min(clearing, work));
    }

    void Ground()
    {
        const int n = 1024;
        var texture = new Texture2D(n,n,TextureFormat.RGBA32,true) { wrapMode = TextureWrapMode.Mirror };
        var pixels = new Color32[n*n];
        for (int i=0; i<pixels.Length; i++)
        {
            float x = (i%n+.5f)*64/n-32, z = (i/n+.5f)*64/n-32;
            float grain = PerlinNoise(2.1f*x+51,2.1f*z+97) + Range(-.14f,.14f);
            float moss = PerlinNoise(x*.29f+47,z*.29f+61);
            float edge = PathEdge(x,z) + (grain-.5f)*.85f + (moss-.5f)*1.4f;
            var dirt = Color.Lerp(RGB(0x826346),RGB(0xd5ad7b),.65f*grain+.28f*moss);
            var grass = Color.Lerp(RGB(0x354e38),RGB(0x889c51),.7f*moss+.32f*grain);
            var color = Color.Lerp(dirt,grass,SmoothStep(0,1,edge+.4f));
            float ash = new Vector2(x-Hearth.x,z-Hearth.z).magnitude + grain*.33f;
            pixels[i] = Color.Lerp(RGB(0x493a32),color,SmoothStep(0,1,(ash-.75f)*2));
        }
        texture.SetPixels32(pixels);
        texture.Apply(true,true);
        var mat = new Material(g.Paint(0xffffff)) { mainTexture = texture };
        var ground = new Mesh
        {
            vertices = new Vector3[] { new(-96,0,-96), new(-96,0,96), new(96,0,96), new(96,0,-96) },
            uv = new Vector2[] { new(-1,-1), new(-1,2), new(2,2), new(2,-1) },
            triangles = new[] { 0,1,2, 2,3,0 }
        };
        ground.RecalculateNormals();
        Display(world,"Forest floor",ground,mat);
        Solid(0,-.5f,0,80,1,80);
    }

    void Forest()
    {
        // Jittered cells leave gaps between trunks. Keep the central clearing open from every angle.
        for (int ix=-14; ix<=14; ix++)
        for (int iz=-14; iz<=14; iz++)
        {
            float x = ix*3.6f + Range(-1.3f,1.3f), z = iz*3.6f + Range(-1.3f,1.3f);
            if (Abs(x)<9.5f && z>-8 && z<8 || PathEdge(x,z)<1.3f || rng.Next(6)==0) continue;
            bool far = Max(Abs(x),Abs(z))>26;
            float height = far ? Range(7,13) : Range(4.5f,8.5f);
            if (Max(Abs(x),Abs(z))<14) height *= z>7 ? 1.05f : .69f;
            if (g.HasNature)
            {
                var (tree, originalHeight) = far ? ("PineFar",14.96f) : rng.Next(6) switch
                {
                    0 or 1 => ("Birch",9.74f),
                    2 => ("SmallSpruce",6.42f),
                    3 => ("Spruce",5.38f),
                    _ => ("Pine",14.86f)
                };
                g.Nature(tree,x,0,z,Range(0,360),height/originalHeight);
            }
            else
            {
                g.Drum(x,height*.28f,z,.25f,height*.56f,Timber);
                g.Place(g.Crown,new(x,height*.25f,z),new(height*.2f,height*.75f,height*.2f),
                    g.Paint(0x356048),Quaternion.identity);
            }
            if (!far) Solid(x,1.5f,z,.3f,3,.3f);
        }
        Outcrop(-8.4f,-2.6f);
        Outcrop(6.7f,-3.8f);
        Outcrop(-2.5f,9);
        Outcrop(5.4f,10);
        if (!g.HasNature) return;
        for (int i=0; i<1650; i++)
        {
            float x=Range(-19,19), z=Range(-16,25);
            if (x>-8.4f && x<-.55f && z>-.6f && z<6.8f ||
                x>2.4f && x<8 && z>1.2f && z<6.9f) continue;
            float edge = PathEdge(x,z);
            if (edge<.3f)
            {
                if (edge>-.55f && i%4==0) g.Nature("RockSmallB",x,0,z,Range(0,360),Range(.6f,1.25f));
                continue;
            }
            string plant = (i%17) switch
            {
                0 => "Mushroom", 1 or 2 => "Fern", 3 => "GrassB", 4 => "RockSmallA", _ => "GrassA"
            };
            g.Nature(plant,x,0,z,Range(0,360),plant=="Fern" ? Range(.45f,.88f) : Range(.8f,1.65f));
        }
    }

    void Outcrop(float x, float z)
    {
        for (int i=0; i<5; i++)
        {
            float size = 1.65f - .27f*i;
            float px = x+Sin(i*2.4f)*i*.45f, pz = z+Cos(i*2.4f)*i*.4f;
            if (!g.Nature("RockLarge",px,-.15f,pz,i*67,size*.1f))
                g.Place(g.Stone,new(px,-.1f,pz),Vector3.one*size*.63f,g.Paint(0x71746c),Quaternion.identity);
        }
        Solid(x,.45f,z,1.45f,.9f,1.45f);
    }

    void Lodge()
    {
        const float x = CabinX, z = CabinZ;
        // Standing seams and a flue distinguish the main roof from the open work shelter.
        MetalRoof(x,z,6.55f,4.55f,3.12f);
        g.Drum(x-2,3.66f,z+1.15f,.3f,1.16f,Iron);
        g.Drum(x-2,4.26f,z+1.15f,.44f,.11f,0x242e2e);
        Roof = g.Flush(world,"Lodge roof");
        for (int i=-1; i<=1; i++)
        {
            float cx = x+i*2;
            for (int j=-1; j<=1; j++)
                if (!g.Survival("Construction","SM_Floor_Lvl_1",cx,0,z-1+2*j))
                    g.Box(cx,.09f,z-1+2*j,2,.18f,2,EndGrain);
        }
        g.Flush(world,"Floor and veranda");
        for (int i=-1; i<=1; i++) Wall(x+i*2,z+2,180,i==0);
        back = g.Flush(world,"Rear wall");
        Wall(x-2,z-2,0,true);
        Wall(x+2,z-2,0,true);
        if (!g.Survival("Construction","SM_Wall_With_Door_With_Step",x,0,z-2))
        {
            foreach (int sign in new[] {-1,1}) g.Box(x+sign*.75f,1.5f,z-2,.5f,3,.2f,Timber);
            g.Box(x,2.65f,z-2,1,.7f,.2f,Timber);
        }
        front = g.Flush(world,"Entrance");
        left = SideWall(-1);
        right = SideWall(1);
        foreach (int sign in new[] {-1,1})
        {
            Solid(x+3*sign,1.5f,z,.2f,3,4);
            Solid(x+1.75f*sign,1.5f,z-2,2.5f,3,.2f);
            // Low porch rails flank a clear path to the central door.
            foreach (float dx in new[] {1.2f,2.9f})
                g.Box(x+sign*dx,.64f,z-3.85f,.14f,1.05f,.14f,Timber);
            foreach (float y in new[] {.58f,1.05f})
                g.Box(x+sign*2.05f,y,z-3.85f,1.72f,.1f,.11f,EndGrain);
            Solid(x+sign*2.05f,.65f,z-3.85f,1.85f,1.1f,.14f);
        }
        Solid(x,1.5f,z+2,6,3,.2f);
        Solid(x,.09f,z-1,6,.18f,6);
        g.Survival("Construction","SM_Bed",x+1.74f,.18f,z+.45f,0,.84f);
        g.Survival("Workshop","SM_Stove",x-2,.18f,z+1.15f,180,.8f);
        g.Survival("Workshop","SM_Chair",x-1.7f,.18f,z-.45f,125);
        g.Survival("Workshop","SM_Wooden_Box_A",x+2,.18f,z-1.32f,0,.72f);
        g.Survival("Workshop","SM_Kettle",x+2,.9f,z-1.32f,15,.8f);
        if (g.HasConstruction)
        {
            Solid(x+1.74f,.54f,z+.45f,1.75f,.72f,2.26f);
            Solid(x-2,1,z+1.15f,1.08f,1.7f,.92f);
        }
        g.Survival("Construction","SM_Barrel",x-2.48f,.18f,z-2.6f,0,1.2f);
        g.Survival("Construction","SM_Barrel",x-1.77f,.18f,z-2.57f);
        g.Survival("Construction","SM_Box_02",x+2.24f,.18f,z-2.79f,0,.76f);
        g.Survival("Food","SM_Canned_Meat",x+2.13f,.95f,z-2.81f);
        g.Survival("Food","SM_Apple_Raw",x+2.4f,.95f,z-2.9f,0,1.6f);
    }

    Transform SideWall(int sign)
    {
        float x = CabinX + sign*HalfWidth;
        Wall(x,CabinZ-1,-90*sign,true);
        Wall(x,CabinZ+1,-90*sign,false);
        foreach (int side in new[] {-1,1})
            g.Box(x,1.54f,CabinZ+HalfDepth*side,.25f,3.08f,.25f,Timber);
        return g.Flush(world,sign < 0 ? "West wall" : "East wall");
    }

    void Wall(float x, float z, float yaw, bool window)
    {
        if (!g.Survival("Construction",window ? "SM_Window_Lvl_1" : "SM_Wall_Lvl_1",x,0,z,yaw))
            g.Box(x,1.5f,z,2,3,.2f,Timber,yaw);
    }

    void MetalRoof(float x, float z, float width, float depth, float y)
    {
        g.Box(x,y-.1f,z,width-.12f,.2f,depth-.12f,Timber);
        g.Box(x,y,z,width,.09f,depth,0x456560);
        for (float dx=.22f; dx<width; dx+=.44f)
            g.Box(x-width*.5f+dx,y+.06f,z,.038f,.05f,depth,0x62807a);
    }

    void Woodshed()
    {
        MetalRoof(5.3f,5,4.6f,2.7f,2.88f);
        foreach (int sign in new[] {-1,1})
        {
            float x = 5.3f+sign*2;
            foreach (int side in new[] {-1,1})
            {
                g.Box(x,1.4f,5+side,.2f,2.8f,.2f,Timber);
                Solid(x,1.4f,5+side,.2f,2.8f,.2f);
            }
            g.Survival("Construction","SM_Wooden_Fence_01",5.3f+sign,0,6,180,2f/3);
        }
        Solid(5.3f,.8f,6,4,1.6f,.22f);
        if (!g.Survival("Construction","SM_Workbench_01",4.6f,0,5.34f,180))
            g.Prop("SM_Workbench",4.6f,0,5.34f,180);
        Solid(4.6f,.85f,5.34f,2,1.7f,.9f);
        g.Survival("Workshop","SM_Wooden_Box_A",6.46f,0,5.22f,0,.93f);
        g.Survival("Tools","SM_Bucket",6.45f,.93f,5.2f);
        g.Survival("Tools","SM_Box_Warehouse",6.43f,0,4.12f);
        Solid(6.46f,.55f,4.68f,1,1.1f,2);
        for (int row=0; row<3; row++)
        for (int log=0; log<3-row; log++)
            g.Prop("SM_Log_laying",4.8f,.33f*row,1.6f+.46f*log+.23f*row,90,.75f);
        Solid(4.8f,.51f,2.06f,2,1.02f,1.35f);
        g.Nature("Stump",3,0,1.8f,35,.65f);
        g.Prop("SM_FIREWOOD_LAYING",3.35f,0,1.15f,25);
    }

    void Firepit()
    {
        float x = Hearth.x, z = Hearth.z;
        if (!g.Survival("Kit","Bonfire_01",x,0,z,0,1.4f))
            g.Prop("Bonfire_01",x,0,z,0,1.4f);
        for (int i=0; i<16; i++)
        {
            float a = i*PI/8;
            float px = x+.71f*Cos(a), pz = z+.71f*Sin(a);
            if (!g.Nature("RockSmallA",px,0,pz,i*59,1.65f))
                g.Place(g.Stone,new(px,0,pz),new(.15f,.14f,.15f),g.Paint(0x69635c),Quaternion.identity);
        }
        Solid(x,.28f,z,1.18f,.56f,1.18f);
        if (g.Survival("Construction","SM_Bench_01",x,0,z-1.95f))
        {
            Solid(x,.42f,z-1.95f,1.9f,.84f,.7f);
            g.Survival("Construction","SM_Bench_01",x-2.55f,0,z,90);
            Solid(x-2.55f,.42f,z,.7f,.84f,1.9f);
        }
        g.Prop("SM_FIREWOOD_LAYING",x-1.32f,0,z-1,75);
        g.Survival("Workshop","SM_Kettle",x+.88f,0,z-.55f,35);
    }
}
