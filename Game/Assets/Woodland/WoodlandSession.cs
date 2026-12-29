using System;
using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;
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
    Intent intent;
    float sentAspect;
    Label status;
    bool smoke, disconnected, gotCharge;
    BuildCharge pendingCharge;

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
        var network = new GameObject("Local transport");
        network.SetActive(false);
        var transport = network.AddComponent<UnityTransport>();
        transport.SetConnectionData("127.0.0.1",ushort.Parse(Option("-woodlandPort","7777")),"127.0.0.1");
        net = network.AddComponent<NetworkManager>();
        net.NetworkConfig = new NetworkConfig {
            NetworkTransport = transport, EnableSceneManagement = false,
            ProtocolVersion = 18, TickRate = 30
        };
        network.SetActive(true);
#if UNITY_SERVER
        bool range = Array.IndexOf(args,"-woodlandRange") >= 0;
        bool fauna = Array.IndexOf(args,"-woodlandFauna") >= 0;
        bool meadow = Array.IndexOf(args,"-woodlandMeadow") >= 0;
        bool trial = range || fauna || meadow;
        string folder = Option("-woodlandSave", Path.Combine(Application.persistentDataPath,range ? "WoodlandRange" : fauna ? "WoodlandFauna" : meadow ? "WoodlandMeadow" : "WoodlandTest"));
        string file = Path.Combine(folder,"layout.json");
        bool reload = File.Exists(file);
        var layout = WoodlandLayout.Open(file,int.Parse(Option("-woodlandSeed","2031")),int.Parse(Option("-woodlandSize",trial ? "1000" : "2000")));
        server = new WoodlandServer(net,layout,smoke,Array.IndexOf(args,"-localSession") >= 0,trial ? null : folder,range,fauna,meadow);
        Debug.Log(reload ? "LAYOUT loaded" : "LAYOUT created");
        if (Array.IndexOf(args,"-restartCheck") >= 0) Application.Quit(reload && server.Restored ? 0 : 1);
#else
        if (Array.IndexOf(args,"-woodlandStreamCheck") >= 0)
        {
            StartCoroutine(WoodlandStreamCheck.Run());
            return;
        }
        WoodlandBuildCatalog.ChargeMaterials = true;
        StartClient();
#endif
    }

    string PlayerToken()
    {
        string named = Option("-woodlandToken");
        if (!string.IsNullOrEmpty(named)) return named;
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

    void StartClient()
    {
        var ui = new GameObject("Connection");
        ui.SetActive(false);
        var doc = ui.AddComponent<UIDocument>();
        doc.panelSettings = Resources.Load<PanelSettings>("WoodlandPanel");
        doc.panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
        ui.SetActive(true);
        status = new Label("Connecting to local woodland…");
        status.style.unityFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        status.style.color = Color.white;
        status.style.fontSize = 18;
        status.style.marginTop = 24;
        status.style.marginLeft = 24;
        doc.rootVisualElement.Add(status);
        if (!smoke)
        {
            menu = new WoodlandMenuUI(doc,Application.Quit);
            start = new WoodlandStartUI(doc,() => menu.OpenSettings(),Application.Quit);
            status.style.display = DisplayStyle.None;
        }
        net.OnClientDisconnectCallback += _ =>
        {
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
            var world = new WoodlandWorld(new WoodlandLayout(msg.Seed,msg.Size),false,msg.Range == 1,msg.Range == 2,msg.Range == 3);
            if (world.Signature != msg.Signature) throw new InvalidDataException("Terrain mismatch");
            clientWorld = world;
            gathering = new WoodlandGathering();
            fauna = new WoodlandFauna();
            bag = new WoodlandBagUI(doc,request => Send(net,NetworkManager.ServerClientId,request),
                world,request => Send(net,NetworkManager.ServerClientId,request),
                night => Send(net,NetworkManager.ServerClientId,new ClockSkip { Night = night }),
                charge => Send(net,NetworkManager.ServerClientId,new BuildCharge { Charge = charge }));
            if (gotCharge) bag.Overlay.Accept(pendingCharge.Charge,pendingCharge.Local);
            view = new WoodlandView(world,msg.Slot,overview: smoke && msg.Slot == 1);
            _ = new WoodlandAudio();
            menu?.Attach(bag);
            if (smoke) check = new WoodlandCheck(msg.Slot,world,view,Option("-woodlandShot"));
            if (start != null)
            {
                start.BringToFront();
                menu?.BringToFront();
                start.SetReady(true);
                bag.Cover(true);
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
                fauna?.Accept(msg);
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
        else if (view != null && !disconnected && net.IsConnectedClient)
            Send(net,NetworkManager.ServerClientId,intent,NetworkDelivery.UnreliableSequenced);
    }

    void Update()
    {
        if (server != null) return;
        WoodlandSettings.Tick();
        ToggleFullscreen();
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
    }

    void OnDisable()
    {
        view?.Drag.End();
#if !UNITY_SERVER
        UnityEngine.Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
#endif
    }
}
