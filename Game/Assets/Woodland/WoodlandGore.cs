using UnityEngine;

// Blood pools, meat chunks and a collapsed arm. Pack meshes dress the gore when they load.
static class WoodlandGore
{
    public const int Blood = 0x6a1010, Wet = 0x8a1814, Dark = 0x3a0c0c;

    public static void Pool(YardGeometry art, Transform parent, float radius)
    {
        art.Drum(0,.015f,0,radius,.03f,Dark);
        art.Drum(.08f,.02f,.05f,radius*.62f,.025f,Blood);
        art.Box(-.12f,.02f,.1f,radius*.45f,.02f,radius*.28f,Wet,28);
        art.Flush(parent,"Blood");
    }

    public static void Splash(YardGeometry art, Transform parent)
    {
        art.Box(0,.04f,0,.18f,.03f,.14f,Blood,18);
        art.Box(.1f,.05f,-.06f,.1f,.025f,.08f,Wet,-22);
        art.Flush(parent,"Splash");
    }

    public static GameObject Chunk(YardGeometry art, Transform parent, string mesh, Vector3 local, float yaw)
    {
        var go = art.ShowSurvival(parent,"Kit",mesh);
        if (!go)
        {
            art.Box(local.x,local.y,local.z,.22f,.08f,.16f,Blood,yaw);
            art.Flush(parent,"Chunk");
            return null;
        }
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(78,yaw,12);
        go.transform.localScale = Vector3.one*.85f;
        return go;
    }

    public static void CollapseArm(Transform model, bool gone)
    {
        if (!model) return;
        foreach (var joint in model.GetComponentsInChildren<Transform>(true))
        {
            if (joint.name != "CC_Base_R_Upperarm") continue;
            joint.localScale = gone ? new Vector3(.02f,.02f,.02f) : Vector3.one;
            return;
        }
    }

    public static GameObject SeveredArm(YardGeometry art, Transform parent)
    {
        var root = new GameObject("Severed arm").transform;
        root.SetParent(parent,false);
        var meat = art.ShowSurvival(root,"Kit","Meat_02") ?? art.ShowSurvival(root,"Melee","SM_Survival_Knife");
        if (meat)
        {
            meat.transform.localRotation = Quaternion.Euler(12,40,80);
            meat.transform.localScale = Vector3.one*1.15f;
        }
        else
        {
            art.Box(0,.06f,0,.12f,.12f,.42f,0xc49672,20);
            art.Flush(root,"Arm");
        }
        Pool(art,root,.55f);
        return root.gameObject;
    }
}
