using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

static class WoodlandLauncher
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new LauncherForm());
    }
}

sealed class LauncherForm : Form
{
    readonly MapCard wood, range, fauna, meadow;
    readonly RadioButton onePlayer, twoPlayers, previewBuild, standardBuild;
    readonly TextBox seedBox, sizeBox;
    readonly Label seedLabel, sizeLabel, status, buildLabel;
    readonly Button start, build;
    readonly string root;
    MapCard selected;
    bool busy;

    public LauncherForm()
    {
        root = FindRoot();
        Text = "Nexus Woodland";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(560, 848);
        BackColor = Color.FromArgb(28, 31, 34);
        ForeColor = Color.FromArgb(236, 239, 243);
        Font = new Font("Segoe UI", 10f);
        DoubleBuffered = true;

        var title = LabelAt("Nexus Woodland", 28, 22, 500, 36, 20f, FontStyle.Bold, Color.FromArgb(247, 247, 245));
        var hint = LabelAt("Karte wählen, Code bauen und starten.", 28, 60, 500, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199));
        Controls.Add(title);
        Controls.Add(hint);

        wood = new MapCard("Waldwelt", "Persistente Seed-Welt mit Sammeln, Bauen und Jagd.", 28, 100);
        range = new MapCard("Schießstand", "Waffen, Magazine, Munitionskisten und Scheiben.", 28, 188);
        fauna = new MapCard("Tierweide", "Reh, Wildschwein und Hase auf offenem Gras.", 28, 276);
        meadow = new MapCard("Grasland", "Gemäßigte Wiese mit Eichen-Oasen, Teichen und hohem Gras.", 28, 364);
        wood.Click += (_, __) => SelectMap(wood);
        range.Click += (_, __) => SelectMap(range);
        fauna.Click += (_, __) => SelectMap(fauna);
        meadow.Click += (_, __) => SelectMap(meadow);
        Controls.Add(wood);
        Controls.Add(range);
        Controls.Add(fauna);
        Controls.Add(meadow);

        Controls.Add(LabelAt("Spieler", 28, 464, 80, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199)));
        var players = RadioGroup(110, 460, 280, 28);
        onePlayer = RadioAt("1 Fenster", 0, 2, true);
        twoPlayers = RadioAt("2 Fenster", 120, 2, false);
        players.Controls.Add(onePlayer);
        players.Controls.Add(twoPlayers);
        Controls.Add(players);

        seedLabel = LabelAt("Seed", 28, 504, 50, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199));
        seedBox = FieldAt("2031", 80, 500, 100);
        sizeLabel = LabelAt("Größe", 200, 504, 54, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199));
        sizeBox = FieldAt("2000", 256, 500, 80);
        Controls.Add(seedLabel);
        Controls.Add(seedBox);
        Controls.Add(sizeLabel);
        Controls.Add(sizeBox);
        Controls.Add(LabelAt("m", 342, 504, 30, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199)));

        start = new Button
        {
            Text = "Starten",
            Location = new Point(28, 548),
            Size = new Size(504, 44),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(224, 177, 90),
            ForeColor = Color.FromArgb(44, 38, 24),
            Font = new Font("Segoe UI", 12f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        start.FlatAppearance.BorderSize = 0;
        start.Click += (_, __) => BeginSession();
        Controls.Add(start);

        Controls.Add(LabelAt("Code bauen", 28, 608, 120, 24, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199)));
        var builds = RadioGroup(150, 604, 250, 28);
        previewBuild = RadioAt("Vorschau", 0, 2, true);
        standardBuild = RadioAt("Standard", 120, 2, false);
        builds.Controls.Add(previewBuild);
        builds.Controls.Add(standardBuild);
        Controls.Add(builds);

        build = new Button
        {
            Text = "Bauen",
            Location = new Point(28, 640),
            Size = new Size(504, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(58, 64, 72),
            ForeColor = Color.FromArgb(236, 239, 243),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        build.FlatAppearance.BorderSize = 0;
        build.Click += (_, __) => BeginBuild();
        Controls.Add(build);

        status = LabelAt("Bereit.", 28, 696, 504, 40, 10f, FontStyle.Regular, Color.FromArgb(183, 190, 199));
        buildLabel = LabelAt("", 28, 740, 504, 48, 9f, FontStyle.Regular, Color.FromArgb(142, 148, 158));
        Controls.Add(status);
        Controls.Add(buildLabel);

        SelectMap(wood);
        RefreshBuildLabel();
        if (root == null)
            SetStatus("Projektordner nicht gefunden. Launcher.exe im Projektstamm starten.", true);
    }

    void SelectMap(MapCard card)
    {
        selected = card;
        wood.Selected = card == wood;
        range.Selected = card == range;
        fauna.Selected = card == fauna;
        meadow.Selected = card == meadow;
        bool forest = card == wood;
        bool seeded = forest || card == meadow;
        seedLabel.Visible = seedBox.Visible = seeded;
        sizeLabel.Visible = sizeBox.Visible = forest;
        foreach (Control control in Controls)
            if (control.Text == "m") control.Visible = forest;
        wood.Invalidate();
        range.Invalidate();
        fauna.Invalidate();
        meadow.Invalidate();
    }

    void RefreshBuildLabel()
    {
        if (root == null) { buildLabel.Text = ""; return; }
        string client, server, note;
        if (!ResolveBuilds(out client, out server, out note))
            buildLabel.Text = "Kein spielbarer Bau gefunden. Zuerst Vorschau oder Standard bauen.";
        else
            buildLabel.Text = note;
    }

    void BeginSession()
    {
        if (busy) return;
        if (root == null)
        {
            SetStatus("Projektordner nicht gefunden.", true);
            return;
        }

        string client, server, note;
        if (!ResolveBuilds(out client, out server, out note))
        {
            SetStatus("Client oder Server fehlt. Zuerst Code bauen.", true);
            RefreshBuildLabel();
            return;
        }

        int seed = 2031, size = 2000;
        if (selected == wood || selected == meadow)
        {
            if (!int.TryParse(seedBox.Text.Trim(), out seed))
            {
                SetStatus("Seed muss eine ganze Zahl sein.", true);
                return;
            }
        }
        if (selected == wood)
        {
            if (!int.TryParse(sizeBox.Text.Trim(), out size) || size < 1000 || size > 4000)
            {
                SetStatus("Größe muss zwischen 1000 und 4000 m liegen.", true);
                return;
            }
        }
        else size = 1000;

        int port = selected == range ? 7788 : selected == fauna ? 7789 : selected == meadow ? 7790 : 7777;
        if (!PortFree(port))
        {
            SetStatus("Port " + port + " ist belegt. Die laufende Sitzung zuerst schließen.", true);
            return;
        }

        int clients = twoPlayers.Checked ? 2 : 1;
        string map = selected == range ? "range" : selected == fauna ? "fauna" : selected == meadow ? "meadow" : "wood";
        busy = true;
        SetBusy(true);
        SetStatus("Starte den lokalen Server …", false);
        ThreadPool.QueueUserWorkItem(_ => RunSession(client, server, map, seed, size, port, clients));
    }

    void BeginBuild()
    {
        if (busy) return;
        if (root == null)
        {
            SetStatus("Projektordner nicht gefunden.", true);
            return;
        }
        string unity = @"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe";
        if (!File.Exists(unity))
        {
            SetStatus("Unity 6000.7.1f1 fehlt. Editor installieren und erneut bauen.", true);
            return;
        }
        if (File.Exists(Path.Combine(root, "Game", "Temp", "UnityLockfile")))
        {
            SetStatus("Unity hat das Projekt geöffnet. Editor schließen und erneut bauen.", true);
            return;
        }
        if (Process.GetProcessesByName("Woodland").Length > 0 || Process.GetProcessesByName("WoodlandServer").Length > 0)
        {
            SetStatus("Eine Sitzung läuft noch. Spiel und Server schließen, dann bauen.", true);
            return;
        }

        bool preview = previewBuild.Checked;
        busy = true;
        SetBusy(true);
        SetStatus(preview ? "Baue Vorschauclient und Vorschauserver …" : "Baue Standardclient und Standardserver …", false);
        ThreadPool.QueueUserWorkItem(_ => RunBuild(preview));
    }

    void RunBuild(bool preview)
    {
        try
        {
            string script = Path.Combine(root, "tools", "woodland.ps1");
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\" " + (preview ? "-BuildPreview" : "-Build"),
                    WorkingDirectory = root,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            if (!process.Start()) throw new Exception("Der Bau konnte nicht gestartet werden.");
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                string log = preview ? "Game\\WoodlandPreviewServer.log" : "Game\\WoodlandServer.log";
                throw new Exception("Bau fehlgeschlagen. Siehe " + log + " und Game\\WoodlandPreviewClient.log bzw. Game\\WoodlandClient.log.");
            }
            Ui(() => SetStatus(preview ? "Vorschau ist gebaut und aktiv." : "Standardbau ist gebaut und aktiv.", false));
        }
        catch (Exception ex)
        {
            Ui(() => SetStatus(ex.Message, true));
        }
        finally
        {
            Ui(() =>
            {
                busy = false;
                SetBusy(false);
                RefreshBuildLabel();
            });
        }
    }

    void SetBusy(bool value)
    {
        start.Enabled = !value;
        build.Enabled = !value;
    }

    void RunSession(string client, string server, string map, int seed, int size, int port, int clients)
    {
        Process host = null;
        var games = new Process[clients];
        try
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            string run = Path.Combine(root, "Game", "Builds", "Woodland", "Runs", map + "-" + stamp);
            Directory.CreateDirectory(run);
            string save = map == "wood"
                ? Path.Combine(root, "Game", "Builds", "Woodland", "Worlds", seed + "-" + size)
                : Path.Combine(root, "Game", "Builds", "Woodland", "Worlds", map + "-" + seed);
            Directory.CreateDirectory(save);

            var args = new StringBuilder();
            args.Append("-batchmode -nographics -localSession");
            if (map == "range") args.Append(" -woodlandRange");
            if (map == "fauna") args.Append(" -woodlandFauna");
            if (map == "meadow") args.Append(" -woodlandMeadow");
            args.Append(" -woodlandSave \"").Append(save).Append("\"");
            args.Append(" -woodlandSeed ").Append(seed);
            args.Append(" -woodlandSize ").Append(size);
            args.Append(" -woodlandPort ").Append(port);
            string log = Path.Combine(run, "server.log");
            args.Append(" -logFile \"").Append(log).Append("\"");

            host = Process.Start(new ProcessStartInfo
            {
                FileName = server,
                Arguments = args.ToString(),
                WorkingDirectory = Path.GetDirectoryName(server),
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (host == null) throw new Exception("Der Server konnte nicht gestartet werden.");

            var limit = DateTime.UtcNow.AddSeconds(40);
            while (DateTime.UtcNow < limit)
            {
                if (host.HasExited) throw new Exception("Der Server ist beim Start beendet. Siehe " + log);
                if (LogReady(log)) break;
                Thread.Sleep(200);
            }
            if (!LogReady(log)) throw new Exception("Der Server ist nicht rechtzeitig bereit. Siehe " + log);

            Ui(() => SetStatus("Spiel startet …", false));
            string tokenPrefix = map == "wood" ? "local" : map;
            for (int i = 0; i < clients; i++)
            {
                string clientLog = Path.Combine(run, (i + 1) + ".log");
                games[i] = Process.Start(new ProcessStartInfo
                {
                    FileName = client,
                    Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandPort " + port +
                        " -woodlandToken " + tokenPrefix + "-" + i + " -logFile \"" + clientLog + "\"",
                    WorkingDirectory = Path.GetDirectoryName(client),
                    UseShellExecute = false
                });
                if (games[i] == null) throw new Exception("Der Client konnte nicht gestartet werden.");
            }

            Ui(() =>
            {
                SetStatus(clients == 1 ? "Sitzung läuft. Esc öffnet das Menü." : "Zwei Fenster laufen. Nur das aktive Fenster nimmt Eingaben.", false);
                WindowState = FormWindowState.Minimized;
            });

            foreach (var game in games) game.WaitForExit();
            Ui(() =>
            {
                WindowState = FormWindowState.Normal;
                SetStatus("Sitzung beendet.", false);
            });
        }
        catch (Exception ex)
        {
            foreach (var game in games)
            {
                try { if (game != null && !game.HasExited) game.Kill(); } catch { }
            }
            try { if (host != null && !host.HasExited) host.Kill(); } catch { }
            Ui(() =>
            {
                WindowState = FormWindowState.Normal;
                SetStatus(ex.Message, true);
            });
        }
        finally
        {
            Ui(() =>
            {
                busy = false;
                SetBusy(false);
                RefreshBuildLabel();
            });
        }
    }

    bool ResolveBuilds(out string client, out string server, out string note)
    {
        string baseDir = Path.Combine(root, "Game", "Builds", "Woodland");
        string clientFolder = ReadActive(Path.Combine(baseDir, "active-client.txt"), "PreviewClient", "Client");
        string serverFolder = ReadActive(Path.Combine(baseDir, "active-server.txt"), "PreviewServer", "Server");
        client = Path.Combine(baseDir, clientFolder, "Woodland.exe");
        server = Path.Combine(baseDir, serverFolder, "WoodlandServer.exe");
        bool preview = clientFolder == "PreviewClient" || serverFolder == "PreviewServer";
        note = preview
            ? "Aktiver Bau: " + serverFolder + " und " + clientFolder + "."
            : "Aktiver Bau: Standardclient und Standardserver.";
        return File.Exists(client) && File.Exists(server);
    }

    static string ReadActive(string path, string preview, string standard)
    {
        if (!File.Exists(path)) return standard;
        string value = File.ReadAllText(path).Trim();
        return value == preview ? preview : standard;
    }

    static bool PortFree(int port)
    {
        try
        {
            var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    static bool LogReady(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string text = reader.ReadToEnd();
                return text.IndexOf("LAYOUT ", StringComparison.Ordinal) >= 0
                    || text.IndexOf("LISTEN ", StringComparison.Ordinal) >= 0;
            }
        }
        catch (IOException)
        {
            return false;
        }
    }

    static string FindRoot()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        for (int i = 0; i < 5 && !string.IsNullOrEmpty(dir); i++)
        {
            if (Directory.Exists(Path.Combine(dir, "Game", "Builds", "Woodland")) ||
                Directory.Exists(Path.Combine(dir, "Game", "Assets", "Woodland")))
                return dir.TrimEnd(Path.DirectorySeparatorChar);
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }

    void SetStatus(string text, bool error)
    {
        status.Text = text;
        status.ForeColor = error ? Color.FromArgb(232, 120, 96) : Color.FromArgb(183, 190, 199);
    }

    void Ui(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired) BeginInvoke(action);
        else action();
    }

    Label LabelAt(string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, h),
            Font = new Font("Segoe UI", size, style),
            ForeColor = color,
            BackColor = Color.Transparent
        };
    }

    Panel RadioGroup(int x, int y, int w, int h)
    {
        return new Panel
        {
            Location = new Point(x, y),
            Size = new Size(w, h),
            BackColor = Color.Transparent
        };
    }

    RadioButton RadioAt(string text, int x, int y, bool check)
    {
        return new RadioButton
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(110, 24),
            Checked = check,
            ForeColor = Color.FromArgb(236, 239, 243),
            BackColor = Color.Transparent
        };
    }

    TextBox FieldAt(string text, int x, int y, int w)
    {
        return new TextBox
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, 26),
            BackColor = Color.FromArgb(35, 38, 43),
            ForeColor = Color.FromArgb(236, 239, 243),
            BorderStyle = BorderStyle.FixedSingle
        };
    }
}

sealed class MapCard : Panel
{
    readonly string title, blurb;
    public bool Selected;

    public MapCard(string title, string blurb, int x, int y)
    {
        this.title = title;
        this.blurb = blurb;
        Location = new Point(x, y);
        Size = new Size(504, 76);
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Selected ? Color.FromArgb(42, 40, 36) : Color.FromArgb(35, 38, 43));
        using (var border = new Pen(Selected ? Color.FromArgb(230, 195, 106) : Color.FromArgb(60, 65, 72), Selected ? 2f : 1f))
            g.DrawRectangle(border, 1, 1, Width - 3, Height - 3);
        using (var titleBrush = new SolidBrush(Color.FromArgb(247, 247, 245)))
        using (var blurbBrush = new SolidBrush(Color.FromArgb(183, 190, 199)))
        using (var titleFont = new Font("Segoe UI", 12f, FontStyle.Bold))
        using (var blurbFont = new Font("Segoe UI", 9.5f))
        {
            g.DrawString(title, titleFont, titleBrush, 16, 12);
            g.DrawString(blurb, blurbFont, blurbBrush, 16, 40);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        Focus();
        base.OnClick(e);
    }
}
