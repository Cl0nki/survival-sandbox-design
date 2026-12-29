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
