using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Instances materials so one fading find cannot tint every copy of the same paint.
sealed class WoodlandFade
{
    readonly Renderer[] renderers;
    readonly Material[][] mats;
    readonly Color[][] colors;
    readonly int[][] queues;
    bool ready;
    public float Alpha { get; private set; }

    public WoodlandFade(GameObject go, float alpha = 0)
    {
        var found = go.GetComponentsInChildren<Renderer>(true);
        renderers = found;
        mats = new Material[found.Length][];
        colors = new Color[found.Length][];
        queues = new int[found.Length][];
        for (int i = 0; i < found.Length; i++)
        {
            var source = found[i].sharedMaterials;
            mats[i] = new Material[source.Length];
            colors[i] = new Color[source.Length];
            queues[i] = new int[source.Length];
            for (int j = 0; j < source.Length; j++)
            {
                mats[i][j] = source[j] ? new Material(source[j]) : null;
                colors[i][j] = mats[i][j] ? Tint(mats[i][j]) : Color.white;
                queues[i][j] = mats[i][j] ? mats[i][j].renderQueue : 2000;
            }
            found[i].sharedMaterials = mats[i];
        }
        Set(alpha);
    }

    public void Set(float alpha)
    {
        alpha = Mathf.Clamp01(alpha);
        // Fully shown finds stay put. Rewriting every material each frame made
        // gathering hitch once the streamed item ring filled up.
        if (ready && alpha == Alpha) return;
        ready = true;
        Alpha = alpha;
        bool solid = Alpha >= .995f;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (!renderers[i]) continue;
            renderers[i].enabled = Alpha > .02f;
            for (int j = 0; j < mats[i].Length; j++)
            {
                var mat = mats[i][j];
                if (!mat) continue;
                var color = colors[i][j];
                color.a = Alpha;
                Paint(mat, color);
                if (solid) Opaque(mat, queues[i][j]);
                else Transparent(mat);
            }
        }
    }

    static Color Tint(Material mat)
    {
        if (mat.HasProperty("_BaseColor")) return mat.GetColor("_BaseColor");
        if (mat.HasProperty("_Color")) return mat.GetColor("_Color");
        return mat.color;
    }

    static void Paint(Material mat, Color color)
    {
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
    }

    static void Opaque(Material mat, int queue)
    {
        mat.SetOverrideTag("RenderType", "Opaque");
        mat.SetInt("_SrcBlend", (int)BlendMode.One);
        mat.SetInt("_DstBlend", (int)BlendMode.Zero);
        mat.SetInt("_ZWrite", 1);
        mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = queue;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0);
    }

    static void Transparent(Material mat)
    {
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1);
    }
}
