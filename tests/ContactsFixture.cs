using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using OathforgeNoLimitBuild;
using UnityEngine;

internal static partial class CheckSupport
{
    // Substitute engine queries in this process only. The actual contact filters,
    // overlap sizing, graph, cache, support and color code all run in the DLL.
    private const int Mask = 353;
    private static float clock;
    private static int queries;
    private static readonly Dictionary<WearNTear, Collider> Shapes = new Dictionary<WearNTear, Collider>();
    private static readonly Dictionary<Collider, WearNTear> Owners = new Dictionary<Collider, WearNTear>();
    private static readonly Dictionary<Collider, List<Collider>> Touches = new Dictionary<Collider, List<Collider>>();
    private static Collider current, rock, moving;
    private static Rigidbody body;
    private static WearNTear outside;

    private static void CreateScene(Harmony fixture, WearNTear part)
    {
        var assembly = typeof(Plugin).Assembly;
        var contacts = assembly.GetType("OathforgeNoLimitBuild.Contacts", true);
        var paths = assembly.GetType("OathforgeNoLimitBuild.Connections", true);
        var fake = new HarmonyMethod(typeof(CheckSupport), nameof(EngineCalls));
        fixture.Patch(AccessTools.Method(contacts, "Overlaps"), transpiler: fake);
        fixture.Patch(AccessTools.Method(contacts, "Scan"), transpiler: fake);
        fixture.Patch(AccessTools.Method(contacts, "OutsideArea"),
            prefix: new HarmonyMethod(typeof(CheckSupport), nameof(OutsideArea)));
        fixture.Patch(AccessTools.Method(paths, "Anchored"), transpiler: fake);
        AccessTools.Field(typeof(WearNTear), "s_rayMask").SetValue(null, Mask);
        rock = Blank<BoxCollider>();
        moving = Blank<BoxCollider>();
        body = Blank<Rigidbody>();
        SetLive(rock, true);
        SetLive(moving, true);
        SetLive(body, true);
        AddShape(part);
    }

    private static bool OutsideArea(WearNTear part, ref bool __result)
    {
        __result = ReferenceEquals(part, outside);
        return false;
    }

    private static IEnumerable<CodeInstruction> EngineCalls(IEnumerable<CodeInstruction> code)
    {
        foreach (var i in code)
        {
            if (i.operand is MethodInfo m && m.DeclaringType.Namespace == "UnityEngine" &&
                !m.DeclaringType.IsValueType)
            {
                var replacement = typeof(CheckSupport).GetMethod("Fake_" + m.Name,
                    BindingFlags.Static | BindingFlags.NonPublic);
                if (replacement != null)
                {
                    i.opcode = OpCodes.Call;
                    i.operand = replacement;
                }
            }
            yield return i;
        }
    }

    private static float Fake_get_time() => clock;
    private static void Fake_GetComponentsInChildren(Component item, bool inactive, List<Collider> list)
    {
        list.Clear();
        list.Add(Shapes[(WearNTear)item]);
    }

    private static bool Fake_get_enabled(Collider shape) => true;
    private static bool Fake_get_isTrigger(Collider shape) => false;
    private static Rigidbody Fake_get_attachedRigidbody(Collider shape) => shape == moving ? body : null;
    private static WearNTear Fake_GetComponentInParent(Component shape) =>
        Owners.TryGetValue((Collider)shape, out var other) ? other : null;

    private static Transform Fake_get_transform(Component shape) => null;
    private static Vector3 Fake_get_center(BoxCollider shape)
    {
        current = shape;
        return new Vector3(1, 2, 3);
    }

    private static Vector3 Fake_TransformPoint(Transform transform, Vector3 center) => center;
    private static Quaternion Fake_get_rotation(Transform transform) => new Quaternion(0, 0, 0.6f, 0.8f);
    private static Vector3 Fake_get_lossyScale(Transform transform) => new Vector3(1, -2, 1);
    private static Vector3 Fake_get_size(BoxCollider shape) => new Vector3(2, 1, 4);
    private static int Fake_OverlapBoxNonAlloc(Vector3 center, Vector3 half, Collider[] output,
        Quaternion rotation, int mask, QueryTriggerInteraction triggers)
    {
        if (center.y != 2f || half.x != 1.15f || half.y != 1.15f || half.z != 2.15f ||
            rotation.z != 0.6f || mask != Mask || triggers != QueryTriggerInteraction.Ignore)
            throw new Exception("Incorrect overlap geometry or mask");
        ++queries;
        var nearby = Touches[current];
        int n = Math.Min(output.Length, nearby.Count);
        nearby.CopyTo(0, output, 0, n);
        return n;
    }

    private static void AddShape(WearNTear part)
    {
        var shape = Blank<BoxCollider>();
        SetLive(shape, true);
        Shapes.Add(part, shape);
        Owners.Add(shape, part);
        Touches.Add(shape, new List<Collider> { shape });
        part.m_supports = true;
    }

    private static WearNTear NewPart()
    {
        var part = Blank<WearNTear>();
        SetLive(part, true);
        Set(part, "m_myIndex", -1);
        AddShape(part);
        return part;
    }

    private static void Link(WearNTear a, WearNTear b)
    {
        Touches[Shapes[a]].Add(Shapes[b]);
        Touches[Shapes[b]].Add(Shapes[a]);
    }

    private static void CheckConnections(WearNTear start)
    {
        var nearby = Touches[Shapes[start]];
        nearby.Add(moving);
        outside = start;
        CheckWear(start, 0f, 100f);
        Expect(Read<float>(start, "GetSupportColorValue") == 0f, "A lone piece became blue");
        outside = null;
        var a = NewPart();
        var b = NewPart();
        Link(start, a);
        Link(a, b);
        Link(b, start);
        a.OnPlaced();
        CheckWear(start, 5f, 100f);
        Expect(Read<float>(start, "GetSupportColorValue") == 0f, "An unanchored ring became blue");
        outside = b;
        clock += 1f;
        CheckWear(start, 0f, 0f);
        outside = null;
        clock += 1f;
        CheckWear(start, 0f, 100f);

        var post = NewPart();
        Link(b, post);
        Touches[Shapes[post]].Add(rock);
        post.m_supports = false;
        post.OnPlaced();
        CheckWear(start, 0f, 100f);
        post.m_supports = true;
        post.OnPlaced();
        CheckWear(start, 5f, 5f);
        Expect(Read<float>(start, "GetSupportColorValue") == -1f, "Weak anchored loop not blue");
        var backup = NewPart();
        Link(a, backup);
        Touches[Shapes[backup]].Add(rock);
        backup.OnPlaced();
        Touches[Shapes[b]].Remove(Shapes[post]);
        typeof(WearNTear).GetMethod("OnDestroy", Instance).Invoke(post, null);
        CheckWear(start, 5f, 5f);
        Touches[Shapes[a]].Remove(Shapes[backup]);
        typeof(WearNTear).GetMethod("OnDestroy", Instance).Invoke(backup, null);
        CheckWear(start, 5f, 100f);
        Expect(Read<float>(start, "GetSupportColorValue") == 0f, "Cut ring still blue");

        nearby.Clear();
        nearby.Add(Shapes[start]);
        for (int i = 0; i < 150; ++i) nearby.Add(moving);
        nearby.Add(rock);
        start.OnPlaced();
        CheckWear(start, 0f, 0f);
        nearby.Remove(rock);
        clock += 1f;
        CheckWear(start, 0f, 100f);

        nearby.Clear();
        nearby.Add(Shapes[start]);
        var tip = start;
        const int length = 4096;
        for (int i = 1; i < length; ++i)
        {
            var next = NewPart();
            Link(tip, next);
            tip = next;
        }
        var farEnd = Touches[Shapes[tip]];
        farEnd.Add(rock);
        tip.OnPlaced();
        queries = 0;
        CheckWear(start, 5f, 5f);
        Expect(queries == length, "Long connection was not followed to its end");
        Expect(Read<float>(start, "GetSupportColorValue") == -1f && queries == length,
            "Highlight did not reuse the connected path");
        farEnd.Remove(rock);
        clock += 1f;
        CheckWear(start, 0f, 100f);
        Expect(queries == 2 * length, "Detached chain search did not terminate linearly");
        nearby.Clear();
        nearby.Add(rock);
        start.OnPlaced();
        CheckWear(start, 0f, 0f);
        System.Console.WriteLine("PASS: single, ring, support removal, reconnection, terrain, dense contacts and 4096-piece chain");
    }
}
