using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// Both ends are built together for Windows x64. No transform or client time in Intent.
public static class WoodlandWire
{
    public struct Welcome : INetworkSerializeByMemcpy
    {
        public int Version, Seed, Size, Slot;
        public uint Signature;
        public byte Range; // 0 woodland, 1 shooting range, 3 meadow, 4 plains, 5 survival
    }

    public struct Ready : INetworkSerializeByMemcpy { public uint Signature; }
    public struct Hello : INetworkSerializeByMemcpy { public ulong TokenA, TokenB; }
    public struct Viewport : INetworkSerializeByMemcpy { public float Aspect; }
    public struct Clock : INetworkSerializeByMemcpy { public float Seconds; }
    public struct ClockSkip : INetworkSerializeByMemcpy { public byte Night; }
    public struct BuildCharge : INetworkSerializeByMemcpy { public byte Charge, Local; }
    public struct DebugMovement : INetworkSerializeByMemcpy { public byte InfiniteStam, Speed; }

    public struct SiteRequest : INetworkSerializeByMemcpy
    {
        public SiteAction Action;
        public SiteKind Kind;
        public Vector2 Point;
        public int Id;
        public byte Rotation;
    }

    public struct SiteUpdate : INetworkSerializeByMemcpy
    {
        public SiteData Data;
        public byte Mine;
    }

    public struct SiteReply : INetworkSerializeByMemcpy { public SiteResult Result; }

    public struct Intent : INetworkSerializeByMemcpy
    {
        public Vector2 Move;
        public float Aim, Pitch, Lean;
        public Vector3 Mark;
        public byte Crouch, Sprint, Aiming, Aimed, Fire;

        public bool Valid => float.IsFinite(Aim) && Mathf.Abs(Aim) <= 360 &&
            float.IsFinite(Pitch) && Mathf.Abs(Pitch) <= 80 &&
            Mathf.Abs(Lean) <= 1 && Move.sqrMagnitude <= 1.001f &&
            Crouch <= 1 && Sprint <= 1 && Aiming <= 1 && Aimed <= 1 && Fire <= 1 &&
            float.IsFinite(Mark.x) && float.IsFinite(Mark.y) && float.IsFinite(Mark.z);
    }

    public struct Pose : INetworkSerializeByMemcpy
    {
        public int Slot;
        public Vector3 Position;
        public float Aim, Pitch, Lean;
        public byte Crouch, Swing, Draw, Nocked, Dead, Loaded, Gore;
        public Item Equipped, Accessory;
        public Vector3 LaserMark;
        public byte HasLaserMark;
        public WoodlandReloadState Reload;

        // Draw is only a bow charge for bows. For firearms the same visual
        // byte carries the raised/lowered state without changing the packet layout.
        public bool FirearmAiming => WoodlandArms.Firearm(Equipped) && Draw >= 128;
    }

    public struct BagRequest : INetworkSerializeByMemcpy
    {
        public BagAction Action;
        public int Index, Hotkey, Chest;
        public ItemStack Expected;
    }

    public struct BagState : INetworkSerializeByMemcpy
    {
        public FixedList512Bytes<ItemStack> Slots;
        // Only the current viewer receives slots 41–60 after the cursor.
        public int Selected, Chest, Bed;
        public BagResult Result;
        public ItemStack Received, Extra;
        public Item Crafting;
        public float SecondsLeft, FuelLeft, CookLeft;
        public float LootCastDuration, LootCastLeft;
        public SiteKind Station;
        public byte Lit;
    }

    public struct Vitals : INetworkSerializeByMemcpy
    {
        public byte Health, Food, Stamina;
    }

    public struct LootMarker : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 Position;
        public byte Removed;
    }

    public struct DeerState : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 Position;
        public float Yaw;
        public byte Health, Gone, Fleeing, Kind, Charging;
    }

    public struct ArrowState : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 Position;
        public float Yaw, Pitch;
        public byte Gone, Kind, Hit, Impact;
    }

    public struct ShotState : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 From, To;
        // Reuse the previously unused Hit byte without changing the wire layout.
        // Shooter is player slot + 1; zero denotes a legacy/unknown shooter.
        public byte Shooter, Kind, Mode;
    }

    public struct TargetState : INetworkSerializeByMemcpy
    {
        public int Id, Hits;
        public byte Down, Dummy;
    }

    public struct BlastState : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 Point;
        public byte Kind;
    }

    public struct HazardState : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector3 Point;
        public Item Kind;
        public byte Gone;
    }

    public struct ResourceNode : INetworkSerializeByMemcpy
    {
        public const float Reach = 2.5f;
        public int Id;
        public Vector3 Position;
        public ItemStack Yield;
        public Item Tool;
        public byte Dropped, Loot;
    }

    public struct ClearedObstacle : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector2Int Cell;
    }

    public struct RestoredObstacle : INetworkSerializeByMemcpy
    {
        public int Id;
        public Vector2Int Cell;
    }

    public struct Probe : INetworkSerializeByMemcpy
    {
        public int Revision;
        public Vector3 Position;
    }

    public static void Send<T>(NetworkManager net, ulong to, T value,
        NetworkDelivery delivery = NetworkDelivery.ReliableSequenced) where T : unmanaged, INetworkSerializeByMemcpy
    {
        using var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize<T>(), Allocator.Temp);
        writer.WriteValueSafe(value);
        net.CustomMessagingManager.SendNamedMessage(typeof(T).Name, to, writer, delivery);
    }

    public static void Listen<T>(NetworkManager net, System.Action<ulong,T> receive)
        where T : unmanaged, INetworkSerializeByMemcpy
    {
        net.CustomMessagingManager.RegisterNamedMessageHandler(typeof(T).Name, (from, buffer) =>
        {
            if (buffer.Length - buffer.Position != FastBufferWriter.GetWriteSize<T>()) return;
            buffer.ReadValueSafe(out T message);
            receive(from, message);
        });
    }
}
