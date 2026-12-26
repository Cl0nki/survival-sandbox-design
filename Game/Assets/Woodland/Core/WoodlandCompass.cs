using UnityEngine;

public static class WoodlandCompass
{
    static readonly string[] Points = {
        "Norden","Nordosten","Osten","Südosten","Süden","Südwesten","Westen","Nordwesten"
    };

    public static float Heading(float yaw) => Mathf.Repeat(yaw,360f);

    public static string Point(float yaw) =>
        Points[Mathf.RoundToInt(Heading(yaw)/45f) % Points.Length];
}
