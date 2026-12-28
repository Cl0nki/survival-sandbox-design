using System;
using UnityEngine;

// Open local yard for watching deer, boar and rabbit idle, walk and flee.
static class WoodlandFaunaYard
{
    public const float ViewYaw = 154f;

    public static Vector3 Spawn(int slot) => new(slot == 0 ? -1.4f : 1.4f,.08f,-10f);

    public static void Plant(WoodlandHerd herd, WoodlandSounder sounder, WoodlandWarren warren,
        Func<float,float,float> ground)
    {
        PlaceDeer(herd,ground,22,-13);
        PlaceDeer(herd,ground,18,-10);
        PlaceDeer(herd,ground,26,-16);
        PlaceBoar(sounder,ground,22,0);
        PlaceBoar(sounder,ground,18,-2);
        PlaceBoar(sounder,ground,26,2);
        PlaceBunny(warren,ground,20,12);
        PlaceBunny(warren,ground,17,10);
        PlaceBunny(warren,ground,24,15);
    }

    static Vector3 Ahead(float along, float side)
    {
        var basis = Quaternion.Euler(0,ViewYaw,0);
        var origin = Spawn(0);
        return origin+basis*Vector3.forward*along+basis*Vector3.right*side;
    }

    static float Face(Vector3 point)
    {
        var delta = Spawn(0)-point;
        return Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
    }

    static void PlaceDeer(WoodlandHerd herd, Func<float,float,float> ground, float along, float side)
    {
        var point = Ahead(along,side);
        herd.Plant(new Vector3(point.x,ground(point.x,point.z),point.z),Face(point));
    }

    static void PlaceBoar(WoodlandSounder sounder, Func<float,float,float> ground, float along, float side)
    {
        var point = Ahead(along,side);
        sounder.Plant(new Vector3(point.x,ground(point.x,point.z),point.z),Face(point));
    }

    static void PlaceBunny(WoodlandWarren warren, Func<float,float,float> ground, float along, float side)
    {
        var point = Ahead(along,side);
        warren.Plant(new Vector3(point.x,ground(point.x,point.z),point.z),Face(point));
    }
}
