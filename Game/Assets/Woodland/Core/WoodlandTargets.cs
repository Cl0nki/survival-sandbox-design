using System.Collections.Generic;
using UnityEngine;

// Range plates. Hits knock them down; they stand again after a short pause.
public sealed class WoodlandTargets
{
    public sealed class Mark
    {
        public int Id;
        public Vector3 Point;
        public float Radius, Height, ResetAt;
        public bool Dummy, Down;
        public int Hits;
    }

    public readonly List<Mark> All = new();
    int nextId = 1;

    public Mark Add(Vector3 point, float radius, float height, bool dummy)
    {
        var mark = new Mark { Id = nextId++, Point = point, Radius = radius, Height = height, Dummy = dummy };
        All.Add(mark);
        return mark;
    }

    public bool Hit(Vector3 from, Vector3 to, float damage)
    {
        foreach (var mark in All)
        {
            if (mark.Down) continue;
            if (!WoodlandVolley.Hits(from,to,mark.Point,mark.Radius,mark.Height)) continue;
            mark.Hits++;
            mark.Down = true;
            mark.ResetAt = Time.fixedTime + (mark.Dummy ? 5f : 3.2f);
            return true;
        }
        return false;
    }

    public int Splash(Vector3 point, float radius)
    {
        int hits = 0;
        float reach = radius*radius;
        foreach (var mark in All)
        {
            if (mark.Down) continue;
            var delta = mark.Point-point;
            delta.y = 0;
            if (delta.sqrMagnitude > reach) continue;
            mark.Hits++;
            mark.Down = true;
            mark.ResetAt = Time.fixedTime + (mark.Dummy ? 5f : 3.2f);
            hits++;
        }
        return hits;
    }

    public bool Strike(Vector3 feet, float aim, float reach)
    {
        foreach (var mark in All)
        {
            if (mark.Down) continue;
            var delta = mark.Point-feet;
            delta.y = 0;
            if (delta.sqrMagnitude > reach*reach) continue;
            if (!WoodlandMelee.Faces(feet,aim,mark.Point)) continue;
            mark.Hits++;
            mark.Down = true;
            mark.ResetAt = Time.fixedTime + (mark.Dummy ? 5f : 3.2f);
            return true;
        }
        return false;
    }

    public void Tick(float now)
    {
        foreach (var mark in All)
        {
            if (!mark.Down || now < mark.ResetAt) continue;
            mark.Down = false;
        }
    }
}
