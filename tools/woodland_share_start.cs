using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

static class WoodlandShareStart
{
    static int Main()
    {
        Console.Title = "Nexus Woodland";
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string server = Path.Combine(root, "Server", "WoodlandServer.exe");
        string client = Path.Combine(root, "Client", "Woodland.exe");
        string world = Path.Combine(root, "World");
        string log = Path.Combine(root, "server.log");
        if (!File.Exists(server) || !File.Exists(client))
        {
            Console.Error.WriteLine("Client oder Server fehlt. Den ganzen Ordner entpacken und Start.exe darin starten.");
            Pause();
            return 1;
        }

        Directory.CreateDirectory(world);
        if (File.Exists(log)) File.Delete(log);

        var host = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = server,
                Arguments = "-batchmode -nographics -localSession -woodlandSave \"" + world +
                    "\" -woodlandSeed 2031 -woodlandSize 2000 -woodlandPort 7777 -logFile \"" + log + "\"",
                WorkingDirectory = Path.GetDirectoryName(server),
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        Process game = null;
        try
        {
            Console.WriteLine("Starte die lokale Waldwelt …");
            if (!host.Start())
            {
                Console.Error.WriteLine("Der Server konnte nicht gestartet werden.");
                Pause();
                return 1;
            }

            var limit = DateTime.UtcNow.AddSeconds(40);
            while (DateTime.UtcNow < limit)
            {
                if (host.HasExited)
                {
                    Console.Error.WriteLine("Der Server ist beim Start beendet. Siehe server.log.");
                    Pause();
                    return 1;
                }
                if (LogContains(log, "LAYOUT "))
                    break;
                Thread.Sleep(200);
            }
            if (!LogContains(log, "LAYOUT "))
            {
                Console.Error.WriteLine("Der Server ist nicht rechtzeitig bereit. Siehe server.log.");
                Pause();
                return 1;
            }

            Console.WriteLine("Spiel startet. Esc schließt das Fenster.");
            game = Process.Start(new ProcessStartInfo
            {
                FileName = client,
                Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandPort 7777",
                WorkingDirectory = Path.GetDirectoryName(client),
                UseShellExecute = false
            });
            if (game == null)
            {
                Console.Error.WriteLine("Der Client konnte nicht gestartet werden.");
                Pause();
                return 1;
            }
            game.WaitForExit();
            return game.ExitCode;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Start fehlgeschlagen: " + ex.Message);
            Pause();
            return 1;
        }
        finally
        {
            try { if (game != null && !game.HasExited) game.Kill(); } catch { }
            try { if (!host.HasExited) host.Kill(); } catch { }
        }
    }

    static bool LogContains(string path, string text)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
                return reader.ReadToEnd().IndexOf(text, StringComparison.Ordinal) >= 0;
        }
        catch (IOException)
        {
            return false;
        }
    }

    static void Pause()
    {
        Console.WriteLine("Taste drücken zum Schließen.");
        try { Console.ReadKey(true); } catch { }
    }
}
