using System;
using System.Collections;
using System.IO;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using static WoodlandWire;

public sealed class WoodlandSession : MonoBehaviour
{
    readonly string[] args = Environment.GetCommandLineArgs();
    NetworkManager net;
    WoodlandServer server;
    WoodlandView view;
    WoodlandCheck check;
    WoodlandGathering gathering;
    WoodlandFauna fauna;
    WoodlandBagUI bag;
    WoodlandMenuUI menu;
    WoodlandStartUI start;
    WoodlandWorld clientWorld;
    UIDocument clientDoc;
    Intent intent;
    float sentAspect;
    Label status;
    bool smoke, disconnected, gotCharge, lobby, bound, joinFailed;
    string hostedToken;
    Process hosted;
    BuildCharge pendingCharge;
    WoodlandStartUI.Choice lastChoice;

    string Option(string name, string fallback = null)
    {
        int i = Array.IndexOf(args,name);
        return i < 0 ? fallback : args[i+1];
    }

    void Start()
    {
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        Time.fixedDeltaTime = 1f / 30;
        smoke = Array.IndexOf(args,"-woodlandCheck") >= 0;
#if !UNITY_SERVER
        if (!smoke) WoodlandSettings.Load(Array.IndexOf(args,"-woodlandStreamCheck") < 0);
#endif
        if (smoke) Application.logMessageReceived += (_,__,type) =>
        {
            if (type == LogType.Exception) Application.Quit(1);
        };
#if UNITY_SERVER
        CreateNetwork(ushort.Parse(Option("-woodlandPort","7777")));
        bool range = Array.IndexOf(args,"-woodlandRange") >= 0;
        bool meadow = Array.IndexOf(args,"-woodlandMeadow") >= 0;
        bool plains = Array.IndexOf(args,"-woodlandPlains") >= 0;
        bool survival = Array.IndexOf(args,"-woodlandSurvival") >= 0;
        bool trial = range || meadow || plains;
        string folder = Option("-woodlandSave", Path.Combine(Application.persistentDataPath,range ? "WoodlandRange" : meadow ? "WoodlandMeadow" : plains ? "WoodlandPlains" : survival ? "WoodlandSurvival" : "WoodlandTest"));
        string file = Path.Combine(folder,"layout.json");
        bool reload = File.Exists(file);
        var layout = WoodlandLayout.Open(file,int.Parse(Option("-woodlandSeed","2031")),int.Parse(Option("-woodlandSize",trial ? "1000" : "2000")));
        server = new WoodlandServer(net,layout,smoke,Array.IndexOf(args,"-localSession") >= 0,trial ? null : folder,range,meadow,plains,survival);
        Debug.Log(reload ? "LAYOUT loaded" : "LAYOUT created");
        if (Array.IndexOf(args,"-restartCheck") >= 0) Application.Quit(reload && server.Restored ? 0 : 1);
#else
        if (Array.IndexOf(args,"-woodlandStreamCheck") >= 0)
        {
            StartCoroutine(WoodlandStreamCheck.Run());
            return;
        }
        WoodlandBuildCatalog.ChargeMaterials = true;
        OpenClient();
#endif
    }

    void CreateNetwork(ushort port)
    {
        var network = new GameObject("Local transport");
        network.SetActive(false);
        var transport = network.AddComponent<UnityTransport>();
        transport.SetConnectionData("127.0.0.1",port,"127.0.0.1");
        net = network.AddComponent<NetworkManager>();
        net.NetworkConfig = new NetworkConfig {
            NetworkTransport = transport, EnableSceneManagement = false,
            ProtocolVersion = 27, TickRate = 30 // Take-all cast timing in BagState.
        };
        network.SetActive(true);
    }

    bool Has(string name) => Array.IndexOf(args,name) >= 0;

    string PlayerToken()
    {
        string named = Option("-woodlandToken");
        if (!string.IsNullOrEmpty(named)) return named;
        if (!string.IsNullOrEmpty(hostedToken)) return hostedToken;
        string file = Path.Combine(Application.persistentDataPath,"woodland-id.txt");
        if (File.Exists(file))
        {
            string saved = File.ReadAllText(file).Trim();
            if (saved.Length > 0) return saved;
        }
        string created = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file,created);
        return created;
    }

    void OpenClient()
    {
        var ui = new GameObject("Connection");
        ui.SetActive(false);
        clientDoc = ui.AddComponent<UIDocument>();
        clientDoc.panelSettings = Resources.Load<PanelSettings>("WoodlandPanel");
        clientDoc.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        ui.SetActive(true);
        status = new Label("Connecting to local woodland…");
        status.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        status.style.color = Color.white;
        status.style.fontSize = 18;
        status.style.marginTop = 24;
        status.style.marginLeft = 24;
        clientDoc.rootVisualElement.Add(status);
        lobby = !smoke && !Has("-woodlandPort") && !Has("-woodlandJoin");
        if (!smoke)
        {
            menu = new WoodlandMenuUI(clientDoc,Application.Quit,() => StartCoroutine(ResetSurvival()));
            start = new WoodlandStartUI(clientDoc,() => menu.OpenSettings(),Application.Quit,lobby,
                choice => StartCoroutine(HostAndJoin(choice)),ResetSurvivalSave);
            status.style.display = DisplayStyle.None;
        }
        if (!lobby) Connect(ushort.Parse(Option("-woodlandPort","7777")));
    }

    void Connect(ushort port)
    {
        if (bound) return;
        CreateNetwork(port);
        bound = true;
        var doc = clientDoc;
        net.OnClientDisconnectCallback += _ =>
        {
            if (lobby && view == null)
            {
                joinFailed = true;
                DropClient();
                start?.Fail("Verbindung fehlgeschlagen");
                return;
            }
            disconnected = true;
            if (start != null) start.SetDisconnected();
            else
            {
                status.text = "Disconnected  ·  Check the local server and restart the client.  Esc to exit.";
                status.style.display = DisplayStyle.Flex;
            }
        };
        net.OnClientConnectedCallback += _ =>
        {
            WoodlandSave.Token(PlayerToken(),out var a,out var b);
            Send(net,NetworkManager.ServerClientId,new Hello { TokenA = a, TokenB = b });
        };
        if (!net.StartClient()) throw new Exception("Could not start client.");
        Listen<Welcome>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId || view != null) return;
            if (msg.Version != WoodlandLayout.Version) throw new InvalidDataException("Generator mismatch");
            var world = new WoodlandWorld(new WoodlandLayout(msg.Seed,msg.Size),false,msg.Range == 1,msg.Range == 3,msg.Range == 4,msg.Range == 5);
            if (world.Signature != msg.Signature) throw new InvalidDataException("Terrain mismatch");
            clientWorld = world;
            gathering = new WoodlandGathering();
            fauna = new WoodlandFauna();
            bag = new WoodlandBagUI(doc,request => Send(net,NetworkManager.ServerClientId,request),
                world,request => Send(net,NetworkManager.ServerClientId,request),
                night => Send(net,NetworkManager.ServerClientId,new ClockSkip { Night = night }),
                charge => Send(net,NetworkManager.ServerClientId,new BuildCharge { Charge = charge }),
                (infinite,speed) => Send(net,NetworkManager.ServerClientId,new DebugMovement { InfiniteStam = infinite, Speed = speed }));
            if (gotCharge)
            {
                bag.Overlay.Accept(pendingCharge.Charge,pendingCharge.Local);
                bag.RefreshCraft();
            }
            view = new WoodlandView(world,msg.Slot,overview: smoke && msg.Slot == 1);
            _ = new WoodlandAudio();
            menu?.Attach(bag);
            if (smoke) check = new WoodlandCheck(msg.Slot,world,view,Option("-woodlandShot"));
            if (start != null)
            {
                start.BringToFront();
                menu?.BringToFront();
                start.SetWorld(world.Range ? "Schießstand" : world.Meadow ? "Grasland" : world.Plains ? "Ebene" : world.Survival ? "Survival" : "Waldwelt");
                menu?.SetSurvivalReset(lobby && world.Survival);
                start.SetReady(true);
                bag.Cover(start.Open);
            }
            Debug.Log($"JOIN slot={msg.Slot} seed={msg.Seed} size={msg.Size} terrain={world.Signature}");
            SyncViewport();
            Send(net,from,new Ready { Signature = world.Signature });
            status.style.display = DisplayStyle.None;
        });
        Listen<WoodlandWire.Pose>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId || view == null) return;
            view.Accept(msg);
            check?.Observe(msg);
        });
        Listen<Clock>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId || view == null) return;
            view.Accept(msg);
            bag?.Hud.SetPhase(WoodlandClock.Phase(msg.Seconds));
        });
        Listen<BuildCharge>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId) return;
            pendingCharge = msg;
            gotCharge = true;
            bag?.Overlay.Accept(msg.Charge,msg.Local);
            bag?.RefreshCraft();
        });
        Listen<DebugMovement>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId) return;
            bag?.Overlay.AcceptMovement(msg.InfiniteStam,msg.Speed);
        });
        Listen<Probe>(net, (_,msg) => check?.ProbeReceived(msg));
        Listen<BagState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                WoodlandAudio.Current?.HearBag(msg);
                bag?.Accept(msg);
            }
        });
        Listen<SiteUpdate>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId) bag?.Build.Accept(msg);
        });
        Listen<SiteReply>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                bag?.Build.Accept(msg);
                if (msg.Result == SiteResult.ChestOpened && clientWorld?.Range == true)
                    WoodlandAudio.Current?.Play("AmmoCrateOpen");
                else
                    WoodlandAudio.Current?.HearBuild(msg.Result);
            }
        });
        Listen<Vitals>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                bag?.Hud.Accept(msg);
                WoodlandAudio.Current?.HearVitals(msg);
            }
        });
        Listen<LootMarker>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId) bag?.Hud.Accept(msg);
        });
        Listen<ResourceNode>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId) return;
            gathering?.Accept(msg);
        });
        Listen<DeerState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                fauna?.Accept(msg);
                WoodlandAudio.Current?.HearAnimal(msg);
            }
        });
        Listen<ArrowState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                fauna?.Accept(msg);
                WoodlandAudio.Current?.HearArrow(msg,view != null ? view.Position : msg.Position);
            }
        });
        Listen<ShotState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                view?.QueueShot(msg);
                WoodlandAudio.Current?.HearShot(msg,view != null ? view.Position : msg.From);
            }
        });
        Listen<BlastState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId)
            {
                fauna?.Accept(msg);
                WoodlandAudio.Current?.HearBlast(msg);
            }
        });
        Listen<HazardState>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId) fauna?.Accept(msg);
        });
        Listen<TargetState>(net, (from,msg) =>
        {
            if (from != NetworkManager.ServerClientId || clientWorld?.Yard == null) return;
            foreach (var mark in clientWorld.Yard.Targets.All)
            {
                if (mark.Id != msg.Id) continue;
                mark.Hits = msg.Hits;
                mark.Down = msg.Down != 0;
                mark.Dummy = msg.Dummy != 0;
                clientWorld.Yard.Apply(mark);
                break;
            }
        });
        Listen<ClearedObstacle>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId) clientWorld?.ClearObstacle(msg);
        });
        Listen<RestoredObstacle>(net, (from,msg) =>
        {
            if (from == NetworkManager.ServerClientId) clientWorld?.RestoreObstacle(msg);
        });
    }

    void ResetSurvivalSave(WoodlandStartUI.Choice choice)
    {
        if (choice == null || choice.Map != "survival") return;
        if (!WoodlandHost.ResetSurvivalSave(choice.Seed,choice.Size,out var error))
        {
            start.Fail(error);
            return;
        }
        start.SetNotice("Survival-Karte zurückgesetzt");
    }

    IEnumerator ResetSurvival()
    {
        if (!lobby || lastChoice == null || lastChoice.Map != "survival") yield break;
        menu?.SetOpen(false);
        start.SetBusy("Setze die Survival-Karte zurück…");
        DropClient();
        var process = hosted;
        DropHost();
        float limit = Time.realtimeSinceStartup + 8f;
        while (process != null && !process.HasExited && Time.realtimeSinceStartup < limit)
            yield return null;
        view = null;
        clientWorld = null;
        bag = null;
        gathering = null;
        fauna = null;
        check = null;
        disconnected = false;
        joinFailed = false;
        if (!WoodlandHost.PortFree(WoodlandHost.Port("survival")))
        {
            start.Fail("Survival läuft noch. Zuerst die Sitzung beenden.");
            yield break;
        }
        if (!WoodlandHost.ResetSurvivalSave(lastChoice.Seed,lastChoice.Size,out var error))
        {
            start.Fail(error);
            yield break;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    IEnumerator HostAndJoin(WoodlandStartUI.Choice choice)
    {
        lastChoice = choice;
        start.SetBusy("Starte die lokale Sitzung…");
        int port = WoodlandHost.Port(choice.Map);
        hostedToken = WoodlandHost.TokenPrefix(choice.Map) + "-0";
        if (choice.Clients == 2 && WoodlandHost.ClientExe() == null)
        {
            start.Fail("Zwei Fenster brauchen den gebauten Client.");
            yield break;
        }
        if (!WoodlandHost.PortFree(port))
            start.SetBusy("Verbinde mit der laufenden Sitzung…");
        else
        {
            if (!WoodlandHost.FindServer(out var serverExe,out var root,out var builds))
            {
                start.Fail("Serverbau fehlt. Zuerst Client und Server bauen.");
                yield break;
            }
            string save = WoodlandHost.SaveFolder(root,builds,choice.Map,choice.Seed,choice.Size);
            string log = WoodlandHost.RunLog(root,builds,choice.Map);
            try { hosted = WoodlandHost.Start(serverExe,choice.Map,choice.Seed,choice.Size,port,save,log); }
            catch (Exception ex)
            {
                start.Fail("Der Server konnte nicht gestartet werden: " + ex.Message);
                yield break;
            }
            if (hosted == null)
            {
                start.Fail("Der Server konnte nicht gestartet werden.");
                yield break;
            }
            float limit = Time.realtimeSinceStartup + 40f;
            while (Time.realtimeSinceStartup < limit)
            {
                if (hosted.HasExited)
                {
                    start.Fail("Der Server ist beim Start beendet. Siehe " + log);
                    yield break;
                }
                if (WoodlandHost.LogReady(log)) break;
                yield return null;
            }
            if (!WoodlandHost.LogReady(log))
            {
                try { if (!hosted.HasExited) hosted.Kill(); } catch { }
                hosted = null;
                start.Fail("Der Server ist nicht rechtzeitig bereit. Siehe " + log);
                yield break;
            }
        }
        start.SetBusy("Verbinde mit der Welt…");
        joinFailed = false;
        try { Connect((ushort)port); }
        catch (Exception ex)
        {
            DropClient();
            DropHost();
            start.Fail("Verbindung fehlgeschlagen: " + ex.Message);
            yield break;
        }
        float joinLimit = Time.realtimeSinceStartup + 40f;
        while (view == null && !joinFailed && Time.realtimeSinceStartup < joinLimit)
        {
            if (hosted != null && hosted.HasExited)
            {
                DropClient();
                start.Fail("Der Server ist während der Verbindung beendet.");
                yield break;
            }
            yield return null;
        }
        if (joinFailed) yield break;
        if (view == null)
        {
            DropClient();
            DropHost();
            start.Fail("Die Welt ist nicht rechtzeitig bereit.");
            yield break;
        }
        if (choice.Clients != 2) yield break;
        try
        {
            string exe = WoodlandHost.ClientExe();
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -woodlandJoin -woodlandPort " + port +
                    " -woodlandToken " + WoodlandHost.TokenPrefix(choice.Map) + "-1",
                WorkingDirectory = Path.GetDirectoryName(exe),
                UseShellExecute = false
            });
        }
        catch (Exception ex)
        {
            start.Fail("Das zweite Fenster konnte nicht starten: " + ex.Message);
        }
    }

    void DropClient()
    {
        if (net != null)
        {
            try { net.Shutdown(); } catch { }
            var go = net.gameObject;
            net = null;
            if (go != null) Destroy(go);
        }
        bound = false;
    }

    void DropHost()
    {
        if (hosted == null) return;
        try { if (!hosted.HasExited) hosted.Kill(); } catch { }
        hosted = null;
    }

    void SyncViewport()
    {
        if (Screen.height <= 0 || Screen.width <= 0) return;
        float aspect = (float)Screen.width/Screen.height;
        if (Mathf.Approximately(sentAspect,aspect)) return;
        Send(net,NetworkManager.ServerClientId,new Viewport { Aspect = aspect });
        sentAspect = aspect;
    }

    void FixedUpdate()
    {
        if (server != null) server.Tick();
        else if (view != null && !disconnected && net != null && net.IsConnectedClient)
            Send(net,NetworkManager.ServerClientId,intent,NetworkDelivery.UnreliableSequenced);
    }

    void Update()
    {
        if (server != null) return;
        WoodlandSettings.Tick();
        ToggleFullscreen();
        if (net == null)
        {
            menu?.Tick(true,false);
            start?.Tick(menu?.Open != true);
            start?.SetCovered(menu?.Open == true);
            MenuCursor();
            return;
        }
        if (disconnected)
        {
            start?.Tick(true);
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Application.Quit();
            MenuCursor();
            return;
        }
        if (start?.Open == true)
        {
            menu?.Tick(true,false);
            start.Tick(menu?.Open != true);
            start.SetCovered(menu?.Open == true);
            MenuCursor();
            if (view == null) return;
            SyncViewport();
            clientWorld.Stream(view.Position);
            bag.Cover(start.Open);
            bag.Overlay.Refresh(view.Position,view.Seconds,view.Yaw);
            bag.Overlay.Tick(false);
            intent = view.Update(bag,gathering,fauna,false);
            WoodlandAudio.Current?.Tick(view,bag);
            bag.Hud.SetPhase(WoodlandClock.Phase(view.Seconds));
            MenuCursor();
            return;
        }
        if (view == null) return;
        menu?.Tick(check == null);
        SyncViewport();
        clientWorld.Stream(view.Position);
        bool play = check == null && menu?.Open != true;
        if (play && Application.isFocused && WoodlandBinds.Pressed(WoodlandAction.Debug))
            bag.Overlay.Toggle();
        bag.Overlay.Refresh(view.Position,view.Seconds,view.Yaw);
        bag.Overlay.Tick(play);
        intent = view.Update(bag,gathering,fauna,play);
        WoodlandAudio.Current?.Tick(view,bag);
        bag.Hud.SetPhase(WoodlandClock.Phase(view.Seconds));
        if (play && Application.isFocused && WoodlandBinds.Pressed(WoodlandAction.Cheat))
            bag.Request(BagAction.Cheat);
        if (check != null)
        {
            intent = check.Drive(this,bag,gathering,fauna);
            if (check.NeedNightSkip)
            {
                Send(net,NetworkManager.ServerClientId,new ClockSkip { Night = 1 });
                check.NeedNightSkip = false;
            }
        }
        if (menu?.Open == true) MenuCursor();
    }

    static void MenuCursor()
    {
        UnityEngine.Cursor.visible = true;
        UnityEngine.Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
    }

    void ToggleFullscreen()
    {
        var key = Keyboard.current;
        if (key == null || !Application.isFocused || WoodlandBinds.Listening) return;
        bool altEnter = (key.leftAltKey.isPressed || key.rightAltKey.isPressed) &&
            (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame);
        if (!WoodlandBinds.Pressed(WoodlandAction.Fullscreen) && !altEnter) return;
        WoodlandSettings.ToggleFullscreen();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused) view?.Drag.End();
    }

    void OnEnable()
    {
#if !UNITY_SERVER
        MenuCursor();
#endif
    }

    void OnApplicationQuit()
    {
        if (!smoke) PlayerPrefs.Save();
        server?.Persist();
        if (hosted != null && view == null)
        {
            try { if (!hosted.HasExited) hosted.Kill(); } catch { }
        }
    }

    void OnDisable()
    {
        view?.Drag.End();
#if !UNITY_SERVER
        UnityEngine.Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
#endif
    }
}
