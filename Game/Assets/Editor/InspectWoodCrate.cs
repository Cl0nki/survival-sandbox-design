using UnityEditor;
using UnityEngine;

public static class InspectWoodCrate
{
    public static void Run()
    {
        var model = Resources.Load<GameObject>("Animpic/Survival/WoodCrate");
        if (!model)
        {
            Debug.LogError("CRATE missing WoodCrate pack");
            EditorApplication.Exit(1);
            return;
        }
        var needed = new[] { "SM_Wood_Crate" };
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (var filter in model.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            int mats = renderer ? renderer.sharedMaterials.Length : 0;
            Debug.Log($"CRATE {filter.name} mesh={(mesh ? mesh.name : "none")} sub={(mesh ? mesh.subMeshCount : 0)} mats={mats}");
            if (!mesh) continue;
            seen.Add(mesh.name);
            seen.Add(filter.name);
            var size = mesh.bounds.size;
            Debug.Log($"CRATE size {size.x:0.000} {size.y:0.000} {size.z:0.000}");
            Debug.Log($"CRATE rot {filter.transform.localEulerAngles} scale {filter.transform.localScale}");
            if (renderer)
            {
                var world = renderer.bounds.size;
                Debug.Log($"CRATE world {world.x:0.000} {world.y:0.000} {world.z:0.000}");
            }
            for (int i = 0; i < mesh.subMeshCount; i++)
                Debug.Log($"CRATE sub {i} indices={mesh.GetSubMesh(i).indexCount}");
            if (mesh.subMeshCount < 5)
            {
                Debug.LogError("CRATE missing board or iron submesh");
                EditorApplication.Exit(1);
                return;
            }
        }
        foreach (var name in needed)
        {
            if (seen.Contains(name)) continue;
            Debug.LogError("CRATE missing "+name);
            EditorApplication.Exit(1);
            return;
        }
        EditorApplication.Exit(0);
    }
}
