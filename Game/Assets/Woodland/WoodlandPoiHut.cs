using System.Collections.Generic;
using UnityEngine;

// A permanent world building, not a player-owned Site. Collision is always
// present on both peers; only the client builds and cuts away its artwork.
public sealed class WoodlandPoiHut
{
    readonly Transform root;
    readonly List<BoxCollider> sight = new();
    readonly Dictionary<Collider,int> cutawayParts = new();
    readonly Transform[] walls = new Transform[4];
    readonly Transform[] loot = new Transform[WoodlandPoi.LootSlotCount];
    Transform roof;
    public Vector3 Position => root.position;
    public int Id => WoodlandPoi.HutId;
    public Vector3 LootSlot(int index) => loot[index].position;
    public IReadOnlyList<Transform> LootMarkers => loot;

    public WoodlandPoiHut(Transform parent,Vector3 position,bool visual)
    {
        root = new GameObject("POI 01 - Verlassene Waldhuette").transform;
        root.SetParent(parent,false);
        root.position = position;
        for (int i=0;i<loot.Length;i++)
        {
            loot[i] = new GameObject($"LootSlot_{i+1:00}").transform;
            loot[i].SetParent(root,false);
            loot[i].localPosition = WoodlandPoi.LootSlot(i);
        }
        foreach (var part in WoodlandPoi.Solids())
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = part.Centre;
            box.size = part.Size;
            if (part.Sight)
            {
                sight.Add(box);
                int group = part.Centre.y > WoodlandPoi.Floor+WoodlandPoi.WallHeight ? 4 :
                    part.Size.x < part.Size.z ? (part.Centre.x < 0 ? 2 : 3) : (part.Centre.z < 0 ? 0 : 1);
                cutawayParts[box] = group;
            }
        }
        if (visual) CreateArt();
    }

    public bool OnFloor(float x,float z) => WoodlandPoi.OnFloor(new Vector3(x-Position.x,0,z-Position.z));
    // Ignore a hidden roof/wall for screen-space aiming only. Real physics
    // and server visibility still see it, including from the other side.
    public bool CameraHidden(Collider hit)
    {
        if (!roof || !cutawayParts.TryGetValue(hit,out int group)) return false;
        var art = group == 4 ? roof : walls[group];
        return art && !art.gameObject.activeSelf;
    }
    public bool OpenView(Vector3 eye,Vector3 target)
    {
        var delta = target-eye;
        float length = delta.magnitude;
        if (length < .08f) return true;
        var ray = new Ray(eye,delta/length);
        foreach (var box in sight)
            if (box.Raycast(ray,out _,length-.065f)) return false;
        return true;
    }

    public void Cutaway(Vector3 player,Vector3 camera)
    {
        if (!roof) return;
        var p = player-Position;
        bool inside = WoodlandPoi.Interior(p,.03f) && p.y < WoodlandPoi.Floor+WoodlandPoi.WallHeight;
        roof.gameObject.SetActive(!inside);
        var view = camera-Position;
        walls[0].gameObject.SetActive(!inside || view.z >= 0); // south / entrance
        walls[1].gameObject.SetActive(!inside || view.z <= 0); // north
        walls[2].gameObject.SetActive(!inside || view.x >= 0); // west
        walls[3].gameObject.SetActive(!inside || view.x <= 0); // east
    }

    void CreateArt()
    {
        const float w = WoodlandPoi.HalfWidth, d = WoodlandPoi.HalfDepth;
        const float floor = WoodlandPoi.Floor, h = WoodlandPoi.WallHeight;
        const int beam = 0x684a32, edge = 0x98633c, floorColor = 0xa87549;
        var g = new YardGeometry(natureOnly:true) { UseTimber = true };
        int[] boards = {0x876044,0x956b4b,0x895f40,0x9e754e,0x805a3b};
        int Board(int i) => boards[Mathf.Abs(i)%boards.Length];
        void B(float x,float y,float z,float a,float b,float c,int color) => g.Box(x,y,z,a,b,c,color);
        // Plank floor and low open veranda. Board seams are visible, with a
        // continuous simple physics slab so feet never snag between boards.
        for (int i=0; i<16; i++)
        {
            float x = -w+(i+.5f)*w*2/16;
            B(x,floor*.47f,0,w*2/16-.012f,floor*.94f,d*2,Board(i));
        }
        for (int i=0;i<9;i++)
            B(-1.35f+(i+.5f)*.3f,floor*.47f,-d-.55f,.286f,floor*.94f,1.10f,Board(i+2));
        B(0,.045f,-d-1.20f,2.7f,.09f,.20f,beam);
        g.Flush(root,"Plank floor and veranda");

        // Wall boards are individually tinted; corner posts and wood frames
        // give the hut a worn, handmade silhouette rather than a solid box.
        void Horizontal(float x,float z,float length,float y0,float y1,bool alongX)
        {
            const float plank = .205f;
            for (float y=y0; y<y1-.004f; y+=plank)
            {
                float height = Mathf.Min(plank,y1-y);
                float mid = y+height*.5f;
                if (alongX) B(x,mid,z,length,height-.007f,.15f,Board(Mathf.RoundToInt(y*19+x*3)));
                else B(x,mid,z,.15f,height-.007f,length,Board(Mathf.RoundToInt(y*19+z*3)));
            }
        }
        float top = floor+h, door = WoodlandPoi.DoorWidth, header = floor+WoodlandPoi.DoorHeight;
        float flank = w-door*.5f;
        Horizontal(-(w-flank*.5f),-d,flank,floor,top,true);
        Horizontal(w-flank*.5f,-d,flank,floor,top,true);
        Horizontal(0,-d,door,header,top,true);
        foreach (int sign in new[] {-1,1})
        {
            B(sign*(door*.5f+.045f),floor+WoodlandPoi.DoorHeight*.5f,-d,.12f,WoodlandPoi.DoorHeight,.23f,edge);
            B(sign*w,floor+h*.5f,-d,.21f,h,.21f,beam);
        }
        B(0,header+.04f,-d,door+.24f,.13f,.24f,edge);
        // A little porch canopy remains attached to the roof group.
        walls[0] = g.Flush(root,"Entrance wall");
        Horizontal(0,d,w*2,floor,top,true);
        foreach (int sign in new[] {-1,1}) B(sign*w,floor+h*.5f,d,.21f,h,.21f,beam);
        walls[1] = g.Flush(root,"Back wall");
        for (int i=0;i<2;i++)
        {
            int sign = i==0 ? -1 : 1;
            float x = sign*w;
            Horizontal(x,-1.275f,1.45f,floor,top,false);
            Horizontal(x,1.275f,1.45f,floor,top,false);
            Horizontal(x,0,1.10f,floor,floor+1.10f,false);
            Horizontal(x,0,1.10f,floor+2f,top,false);
            foreach (int end in new[] {-1,1}) B(x,floor+1.55f,end*.57f,.23f,.94f,.10f,edge);
            B(x,floor+1.10f,0,.32f,.11f,1.26f,edge);
            B(x,floor+2f,0,.23f,.10f,1.26f,edge);
            // Open shutters outside the opening; no invisible window barrier.
            B(x+sign*.09f,floor+1.55f,-.87f,.11f,.86f,.42f,beam);
            B(x+sign*.09f,floor+1.55f,.87f,.11f,.86f,.42f,beam);
            walls[2+i] = g.Flush(root,sign<0 ? "West window wall" : "East window wall");
        }

        // Pitched corrugated roof with ridge cap, gables and standing seams.
        const float angle = 20f;
        float radians = angle*Mathf.Deg2Rad, run = w+.27f, rise = run*Mathf.Tan(radians);
        float ridge = top+rise+.09f, sheet = run/Mathf.Cos(radians), roofDepth = 2*d+.52f;
        int iron = 0x4d635c, seam = 0x708179;
        foreach (int sign in new[] {-1,1})
        {
            var rotation = Quaternion.Euler(0,0,-sign*angle);
            float midX = sign*run*.5f, midY = ridge-rise*.5f;
            g.Place(g.Cube,new Vector3(midX,midY,0),new Vector3(sheet,.105f,roofDepth),g.Paint(iron),rotation);
            for (float z=-roofDepth*.5f+.16f; z<roofDepth*.5f; z+=.36f)
                g.Place(g.Cube,new Vector3(midX,midY+.065f,z),new Vector3(sheet,.045f,.035f),g.Paint(seam),rotation);
            g.Place(g.Cube,new Vector3(midX,midY-.13f,d+.22f),new Vector3(sheet,.18f,.12f),g.Paint(beam),rotation);
            g.Place(g.Cube,new Vector3(midX,midY-.13f,-d-.22f),new Vector3(sheet,.18f,.12f),g.Paint(beam),rotation);
        }
        B(0,ridge+.07f,0,.21f,.09f,roofDepth+.04f,seam);
        for (float x=-w+.13f;x<w;x+=.26f)
        {
            float height = (w-Mathf.Abs(x))*Mathf.Tan(radians);
            if (height>.04f) foreach (int sign in new[] {-1,1})
                B(x,top+height*.5f,sign*d,.25f,height,.14f,Board(Mathf.RoundToInt(x*17)));
        }
        B(0,top+.035f,0,4.96f,.07f,4.16f,beam);
        roof = g.Flush(root,"Roof and gables");
    }
}

// Small permanent wilderness camp. The wrecks themselves are server-owned sites.
public sealed class WoodlandPoiCamp
{
    readonly Transform root;
    readonly List<BoxCollider> sight = new();
    public Vector3 Position => root.position;
    public Vector3 LootSlot(int index) => Position+WoodlandPoi.CampLootSlot(index);
    public Vector3 GuardSlot(int index) => Position+WoodlandPoi.CampGuardSlot(index);

    public WoodlandPoiCamp(Transform parent,Vector3 position,bool visual)
    {
        root = new GameObject("POI 02 - Verlassenes Überlebendenlager").transform;
        root.SetParent(parent,false); root.position = position;
        YardGeometry art = visual ? new YardGeometry(natureOnly:true) : null;
        void Panel(Vector3 point,Vector3 size,Quaternion rotation,int colour,bool solid=true)
        {
            if (solid)
            {
                var part = new GameObject("Camp collision").transform;
                part.SetParent(root,false); part.localPosition=point; part.localRotation=rotation;
                var box=part.gameObject.AddComponent<BoxCollider>(); box.size=size; sight.Add(box);
            }
            if (art != null) art.Place(art.Cube,point,size,art.Paint(colour),rotation);
        }
        int canvas=0x6a7050, frame=0x57534a, wood=0x735336;
        foreach (int side in new[] {-1,1})
        {
            float x=side*6.3f, z=5.1f;
            // A-frame shelters with an open front and usable interior.
            foreach (int slope in new[] {-1,1})
            {
                var rot=Quaternion.Euler(0,0,-slope*51f);
                Panel(new(x+slope*.86f,1.08f,z),new(2.77f,.085f,3.55f),rot,side<0 ? canvas : 0x77705a);
                Panel(new(x+slope*1.72f,.08f,z),new(.13f,.16f,3.6f),Quaternion.identity,frame);
                Panel(new(x+slope*.86f,1.08f,z-1.78f),new(2.77f,.10f,.12f),rot,frame);
                Panel(new(x+slope*.86f,1.08f,z+1.78f),new(2.77f,.10f,.12f),rot,frame);
            }
            Panel(new(x,2.18f,z),new(.12f,.10f,3.7f),Quaternion.identity,frame);
            // Bedroll and scattered cargo (non-interactive dressing).
            Panel(new(x,.10f,z+.50f),new(.78f,.18f,1.55f),Quaternion.identity,0x927c60,false);
            Panel(new(x,.22f,z+1.13f),new(.72f,.20f,.30f),Quaternion.identity,0xb5a180,false);
            Panel(new(side*8.15f,.47f,-1.7f),new(.23f,.94f,.23f),Quaternion.identity,wood);
            Panel(new(side*8.15f,.47f,1.6f),new(.23f,.94f,.23f),Quaternion.identity,wood);
            for(int i=0;i<2;i++) Panel(new(side*8.15f,.35f+i*.32f,-.05f),new(.16f,.22f,3.48f),Quaternion.identity,wood);
        }
        // Cold campfire; the center of the camp stays walkable.
        if (art != null)
        {
            art.Drum(0,.035f,.1f,.72f,.07f,0x373532);
            for (int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                art.Place(art.Stone,new(.84f*Mathf.Cos(a),.12f,.1f+.84f*Mathf.Sin(a)),new(.29f,.22f,.33f),art.Paint(0x85827b),Quaternion.Euler(0,i*51,0));
            }
            art.Box(0,.11f,.1f,1.03f,.12f,.18f,0x463d34,35);
            art.Box(0,.15f,.1f,1.03f,.12f,.18f,0x53463a,-35);
            art.Flush(root,"Tents, barricades and cold campfire");
        }
    }

    public bool OpenView(Vector3 eye,Vector3 target)
    {
        var delta=target-eye; float length=delta.magnitude;
        if (length<.08f) return true;
        var ray=new Ray(eye,delta/length);
        foreach(var box in sight) if(box.Raycast(ray,out _,length-.065f)) return false;
        return true;
    }

    // Original low-poly wreck: low chassis, exposed service bay, four bent legs,
    // detached armor panel and a broken sensor head. No purchased mesh required.
    public static GameObject WreckTemplate(Transform parent,YardGeometry g)
    {
        void B(float x,float y,float z,float w,float h,float d,int colour,float yaw=0) => g.Box(x,y,z,w,h,d,colour,yaw);
        B(0,.27f,0,.91f,.38f,1.2f,0x484f55);
        B(0,.42f,-.37f,.87f,.21f,.45f,0x687078);
        B(-.31f,.43f,.10f,.23f,.20f,.62f,0x737b80);
        B(.31f,.43f,.10f,.23f,.20f,.62f,0x737b80);
        B(0,.44f,.13f,.42f,.06f,.55f,0x242a2e);
        for(int i=0;i<3;i++) B(-.12f+i*.12f,.48f,.13f,.065f,.09f,.35f,i==1?0x9a7043:0x555d5d);
        // Open, bent-up maintenance hatch.
        g.Place(g.Cube,new Vector3(.02f,.56f,-.09f),new Vector3(.49f,.07f,.52f),g.Paint(0x707980),Quaternion.Euler(-64,0,9));
        foreach(int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1})
        {
            float z=sz*.40f;
            B(sx*.48f,.26f,z,.30f,.24f,.27f,0x626971);
            g.Place(g.Cube,new Vector3(sx*.59f,.16f,z+sz*.12f),new Vector3(.17f,.17f,.49f),g.Paint(0x353d43),Quaternion.Euler(sz*20,sx*32,0));
            B(sx*.66f,.075f,z+sz*.25f,.28f,.12f,.27f,0x565c60,sx*20);
        }
        B(0,.20f,.66f,.42f,.26f,.26f,0x555c60,14);
        B(-.06f,.22f,.80f,.17f,.09f,.06f,0x55382d,14);
        B(.70f,.06f,-.12f,.23f,.08f,.48f,0x899093,-24);
        var go=g.Flush(parent,"Roboterwrack").gameObject; go.SetActive(false); return go;
    }
}
