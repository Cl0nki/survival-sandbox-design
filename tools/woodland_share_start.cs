using System;
using System.Diagnostics;
using System.IO;

static class WoodlandShareStart
{
    static int Main()
    {
        Console.Title = "Nexus Woodland";
        string root = AppDomain.CurrentDomain.BaseDirectory;
        string server = Path.Combine(root, "Server", "WoodlandServer.exe");
        string client = Path.Combine(root, "Client", "Woodland.exe");
        if (!File.Exists(server) || !File.Exists(client))
        {
            Console.Error.WriteLine("Client oder Server fehlt. Den ganzen Ordner entpacken und Start.exe darin starten.");
            Pause();
            return 1;
        }

        try
        {
            var game = Process.Start(new ProcessStartInfo
            {
                FileName = client,
                Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720",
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
    }

    static void Pause()
    {
        Console.WriteLine("Taste drücken zum Schließen.");
        try { Console.ReadKey(true); } catch { }
    }
}
