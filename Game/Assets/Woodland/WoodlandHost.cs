using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// Starts the local dedicated server that belongs to this client build.
static class WoodlandHost
{
    public static int Port(string map) => map == "range" ? 7788 : map == "meadow" ? 7790 : map == "plains" ? 7791 : map == "survival" ? 7792 : 7777;

    public static string TokenPrefix(string map) => map == "wood" ? "local" : map;

    public static bool PortFree(int port)
    {
        try
        {
            using var udp = new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
            udp.ExclusiveAddressUse = true;
            udp.Bind(new IPEndPoint(IPAddress.Loopback,port));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public static bool FindServer(out string server, out string root, out string builds)
    {
        server = root = builds = null;
        string data = Application.dataPath;
        string clientDir = Directory.GetParent(data)?.FullName;
        if (string.IsNullOrEmpty(clientDir)) return false;
        string beside = Directory.GetParent(clientDir)?.FullName;
        if (!string.IsNullOrEmpty(beside) && ProjectBuilds(beside))
            return ResolveProject(beside,out server,out root,out builds);
        if (!string.IsNullOrEmpty(beside) && File.Exists(Path.Combine(beside,"Server","WoodlandServer.exe")))
        {
            root = beside;
            server = Path.Combine(beside,"Server","WoodlandServer.exe");
            return true;
        }
        string dir = clientDir;
        for (int i=0; i<6 && !string.IsNullOrEmpty(dir); i++)
        {
            string candidate = Path.Combine(dir,"Game","Builds","Woodland");
            if (ProjectBuilds(candidate) || Directory.Exists(Path.Combine(dir,"Game","Assets","Woodland")))
                return ResolveProject(candidate,out server,out root,out builds);
            dir = Directory.GetParent(dir)?.FullName;
        }
        return false;
    }

    public static string SaveFolder(string root, string builds, string map, int seed, int size)
    {
        if (!string.IsNullOrEmpty(builds))
            return map == "wood" || map == "survival"
                ? Path.Combine(builds,"Worlds",(map == "survival" ? "survival-" : "")+seed+"-"+size)
                : Path.Combine(builds,"Worlds",map+"-"+seed);
        return map == "wood" ? Path.Combine(root,"World") : map == "survival" ? Path.Combine(root,"Worlds","survival-"+seed+"-"+size) : Path.Combine(root,"Worlds",map+"-"+seed);
    }

    public static bool ResetSurvivalSave(int seed, int size, out string error)
    {
        error = null;
        if (!FindServer(out _,out var root,out var builds))
        {
            error = "Serverbau fehlt. Zuerst Client und Server bauen.";
            return false;
        }
        if (!PortFree(Port("survival")))
        {
            error = "Survival läuft noch. Zuerst die Sitzung beenden.";
            return false;
        }
        string folder = SaveFolder(root,builds,"survival",seed,size);
        try
        {
            if (!Directory.Exists(folder)) return true;
            foreach (string name in new[] { "layout.json", "world.json", "world.json.bak", "world.json.tmp" })
            {
                string path = Path.Combine(folder,name);
                if (File.Exists(path)) File.Delete(path);
            }
            return true;
        }
        catch (Exception ex)
        {
            error = "Survival-Karte konnte nicht zurückgesetzt werden: " + ex.Message;
            return false;
        }
    }

    public static string RunLog(string root, string builds, string map)
    {
        string runs = !string.IsNullOrEmpty(builds) ? Path.Combine(builds,"Runs") : Path.Combine(root,"Runs");
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        return Path.Combine(runs,map+"-"+stamp,"server.log");
    }

    public static Process Start(string server, string map, int seed, int size, int port, string save, string log)
    {
        Directory.CreateDirectory(save);
        Directory.CreateDirectory(Path.GetDirectoryName(log));
        if (File.Exists(log)) File.Delete(log);
        var args = new StringBuilder("-batchmode -nographics -localSession");
        if (map == "range") args.Append(" -woodlandRange");
        if (map == "meadow") args.Append(" -woodlandMeadow");
        if (map == "plains") args.Append(" -woodlandPlains");
        if (map == "survival") args.Append(" -woodlandSurvival");
        args.Append(" -woodlandSave \"").Append(save).Append("\"");
        args.Append(" -woodlandSeed ").Append(seed);
        args.Append(" -woodlandSize ").Append(size);
        args.Append(" -woodlandPort ").Append(port);
        args.Append(" -logFile \"").Append(log).Append("\"");
        return Process.Start(new ProcessStartInfo
        {
            FileName = server,
            Arguments = args.ToString(),
            WorkingDirectory = Path.GetDirectoryName(server),
            UseShellExecute = false,
            CreateNoWindow = true
        });
    }

    public static bool LogReady(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using var stream = new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream,Encoding.UTF8,true);
            string text = reader.ReadToEnd();
            return text.IndexOf("LAYOUT ",StringComparison.Ordinal) >= 0
                || text.IndexOf("LISTEN ",StringComparison.Ordinal) >= 0;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static string ClientExe()
    {
        string dir = Directory.GetParent(Application.dataPath)?.FullName;
        string exe = string.IsNullOrEmpty(dir) ? null : Path.Combine(dir,"Woodland.exe");
        return exe != null && File.Exists(exe) ? exe : null;
    }

    static bool ResolveProject(string buildsDir, out string server, out string root, out string builds)
    {
        builds = buildsDir;
        root = Directory.GetParent(Directory.GetParent(buildsDir)?.FullName ?? buildsDir)?.FullName ?? buildsDir;
        string folder = ReadActive(Path.Combine(buildsDir,"active-server.txt"),"PreviewServer","Server");
        server = Path.Combine(buildsDir,folder,"WoodlandServer.exe");
        return File.Exists(server);
    }

    static bool ProjectBuilds(string dir) =>
        !string.IsNullOrEmpty(dir) && (
            File.Exists(Path.Combine(dir,"active-client.txt"))
            || File.Exists(Path.Combine(dir,"active-server.txt"))
            || (string.Equals(new DirectoryInfo(dir).Name,"Woodland",StringComparison.OrdinalIgnoreCase)
                && string.Equals(new DirectoryInfo(dir).Parent?.Name,"Builds",StringComparison.OrdinalIgnoreCase)));

    static string ReadActive(string path, string preview, string standard)
    {
        if (!File.Exists(path)) return standard;
        string value = File.ReadAllText(path).Trim();
        return value == preview ? preview : standard;
    }
}
