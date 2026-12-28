using System;
using System.Collections;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

// Offline camera traversal: include the real terrain, vegetation, mesh uploads and rendering,
// but no network jitter, input, stamina or character collisions. Positions repeat across runs.
static class WoodlandStreamCheck
{
    public static IEnumerator Run()
    {
        var world = new WoodlandWorld(new WoodlandLayout(2031,2000),false);
        var view = new WoodlandView(world,0);
        string[] args = Environment.GetCommandLineArgs();
        int lights = Array.IndexOf(args,"-woodlandLightShots");
        if (lights >= 0 && lights+1 < args.Length)
        {
            // Compare the same patch at a low sun angle and with the real equipped torch.
            string folder = args[lights+1];
            System.IO.Directory.CreateDirectory(folder);
            var gathering = new WoodlandGathering();
            var pose = new WoodlandWire.Pose { Position = world.Spawn(0) };
            view.SetOrbit(257,WoodlandSight.MinZoom);
            foreach (bool night in new[] { false, true })
            {
                pose.Equipped = night ? Item.Torch : Item.None;
                view.Accept(new WoodlandWire.Clock { Seconds = night ? WoodlandClock.DaySeconds : WoodlandClock.StartSeconds });
                for (int i=0; i<50; i++)
                {
                    yield return null;
                    view.Accept(pose);
                    view.AnimateActors(gathering);
                    view.Follow(pose.Position);
                }
                yield return new WaitForEndOfFrame();
                SaveShot(folder,night ? "torch.png" : "sun.png");
            }
            Application.Quit();
            yield break;
        }
        for (int i=0; i<90; i++)
        {
            view.Follow(world.Spawn(0));
            yield return null;
        }
        const int frames = 640;
        var cpu = new double[frames];
        var elapsed = new double[frames];
        int slow = 0;
        long previous = Stopwatch.GetTimestamp();
        double ms = 1000.0 / Stopwatch.Frequency;
        for (int i=0; i<frames; i++)
        {
            // Move along the dense southern edge, then cross cell corners and retrace the path.
            float d = Mathf.Min(i,frames-1-i);
            float x = d - 1.5f;
            float z = Mathf.Max(-988,x-1024);
            var pos = new Vector3(x,world.Ground(x,z),z);
            long start = Stopwatch.GetTimestamp();
            view.Follow(pos);
            cpu[i] = (Stopwatch.GetTimestamp()-start)*ms;
            yield return null;
            long now = Stopwatch.GetTimestamp();
            elapsed[i] = (now-previous)*ms;
            if (elapsed[i] > 33.33) slow++;
            previous = now;
        }
        Array.Sort(cpu);
        Array.Sort(elapsed);
        int p99 = frames*99/100;
        Debug.Log(FormattableString.Invariant($"STREAM frames={frames} followP99Ms={cpu[p99]:F2} followMaxMs={cpu[^1]:F2} frameP99Ms={elapsed[p99]:F2} frameMaxMs={elapsed[^1]:F2} over33ms={slow}"));

        // Optional repeatable views of the stands away from spawn. Keep readback
        // and camera settling entirely outside the timed traversal.
        int shots = Array.IndexOf(args,"-woodlandGroveShots");
        if (shots >= 0 && shots+1 < args.Length)
        {
            string folder = args[shots+1];
            System.IO.Directory.CreateDirectory(folder);
            foreach (var point in new Vector2[] { new(-8,-984), new(9,-984), new(40,-948), new(64,-932), new(91,-904) })
            {
                var pos = new Vector3(point.x,world.Ground(point.x,point.y),point.y);
                // Instanced draws last one frame: capture the same frame as the final Follow.
                for (int i=0; i<50; i++)
                {
                    yield return null;
                    view.Follow(pos);
                }
                yield return new WaitForEndOfFrame();
                SaveShot(folder,$"grove-{point.x}.png");
            }
        }
        Application.Quit();
    }

    static void SaveShot(string folder, string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture();
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name),shot.EncodeToPNG());
        UnityEngine.Object.Destroy(shot);
    }
}
