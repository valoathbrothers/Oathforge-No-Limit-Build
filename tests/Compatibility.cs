using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using OathforgeNoLimitBuild;
using UnityEngine;

internal static partial class CheckSupport
{
    private static bool OtherSupport(ref bool __result) { __result = false; return false; }
    private static bool OtherColor(ref float __result) { __result = 0.375f; return false; }
    private static void FinalSupport(ref bool __result) { __result = false; }
    private static void FinalColor(ref float __result) { __result = 0.75f; }
    private static int cleanup;
    private static void OtherCleanup() { ++cleanup; }
    private static void WatchColor(WearNTear __instance)
    {
        // Like a highlight overlay, read the finished color from another patch.
        Expect(Read<float>(__instance, "GetSupportColorValue") == -1f, "Overlay did not see blue");
    }

    private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(CheckSupport), name);

    private static void CheckOtherPatches(Plugin plugin, WearNTear part)
    {
        var other = new Harmony("test.other.support.mod");
        var support = typeof(WearNTear).GetMethod("HaveSupport", Instance);
        var color = typeof(WearNTear).GetMethod("GetSupportColorValue", Instance);
        var remove = typeof(WearNTear).GetMethod("OnDestroy", Instance);
        part.m_noSupportWear = false;
        Expect(!Read<bool>(part, "HaveSupport"), "Opted-out piece gained support");
        Expect(Read<float>(part, "GetSupportColorValue") == 0f, "Opted-out color changed");
        part.m_noSupportWear = true;

        foreach (bool otherFirst in new[] { false, true })
        {
            if (otherFirst) Load(plugin, false);
            other.Patch(support, prefix: Hook(nameof(OtherSupport)));
            other.Patch(color, prefix: Hook(nameof(OtherColor)));
            if (otherFirst) Load(plugin, true);
            Expect(!Read<bool>(part, "HaveSupport"), "Overrode a replacement support decision");
            Expect(Read<float>(part, "GetSupportColorValue") == 0.375f, "Overrode a replacement color");
            other.UnpatchSelf();

            if (otherFirst) Load(plugin, false);
            other.Patch(support, postfix: Hook(nameof(FinalSupport)));
            other.Patch(color, postfix: Hook(nameof(FinalColor)));
            other.Patch(remove, postfix: Hook(nameof(OtherCleanup)));
            if (otherFirst) Load(plugin, true);
            Expect(!Read<bool>(part, "HaveSupport"), "Blocked a normal-priority support postfix");
            Expect(Read<float>(part, "GetSupportColorValue") == 0.75f, "Blocked a normal-priority color postfix");
            cleanup = 0;
            remove.Invoke(NewPart(), null);
            Expect(cleanup == 1, "Shared destruction callback missed");
            Load(plugin, false);
            remove.Invoke(NewPart(), null);
            Expect(cleanup == 2, "Removed another owner's cleanup");
            Expect(Read<float>(part, "GetSupportColorValue") == 0.75f, "Other color lost on unload");
            other.UnpatchSelf();
            Load(plugin, true);
            other.Patch(support, postfix: Hook(nameof(WatchColor)));
            Expect(Read<bool>(part, "HaveSupport"), "Shared support lost");
            other.UnpatchSelf();
        }
        System.Console.WriteLine("PASS: competing support, color, cleanup and isolated unload in both patch orders");
    }

    private static readonly HashSet<Component> Hosted = new HashSet<Component>();
    private static Type hostMarker;

    private static Component FindHost(Component target, Type marker, bool includeInactive)
    {
        if (marker != hostMarker || !includeInactive) throw new Exception("Unexpected vehicle marker query");
        return Hosted.Contains(target) ? target : null;
    }

    private static IEnumerable<CodeInstruction> VehicleCalls(IEnumerable<CodeInstruction> code)
    {
        foreach (var i in code)
        {
            if (i.operand is MethodInfo m && m.Name == "GetComponentInParent" &&
                m.DeclaringType == typeof(Component) && !m.IsGenericMethod)
            {
                i.opcode = OpCodes.Call;
                i.operand = AccessTools.Method(typeof(CheckSupport), nameof(FindHost));
            }
            yield return i;
        }
    }

    private static void CheckVehicles(Harmony fixture, Plugin plugin, WearNTear part)
    {
        // No external plugin is loaded. Model only RAFT's host interface and
        // the result of the Unity parent lookup for selected objects.
        Load(plugin, false);
        var asm = AppDomain.CurrentDomain.DefineDynamicAssembly(
            new AssemblyName("ValheimVehicles"), AssemblyBuilderAccess.Run);
        var module = asm.DefineDynamicModule("TestVehicleTypes");
        Load(plugin, true);
        CheckWear(part, 5f, 5f);
        Load(plugin, false);
        hostMarker = module.DefineType("ValheimVehicles.Interfaces.IPieceActivatorHost",
            TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.Interface).CreateType();
        var vehicle = typeof(Plugin).Assembly.GetType("OathforgeNoLimitBuild.VehicleSupport", true);
        fixture.Patch(AccessTools.Method(vehicle, "Manages"), transpiler: Hook(nameof(VehicleCalls)));
        Load(plugin, true);
        CheckWear(part, 5f, 5f);
        Hosted.Add(part);
        Expect(!Read<bool>(part, "HaveSupport"), "Ship gained support from a cached land path");
        Expect(Read<float>(part, "GetSupportColorValue") == 0f, "Ship color overridden");
        Set(part, "m_support", 1500f);
        Expect(Read<bool>(part, "HaveSupport"), "Native ship support lost");
        Expect(Read<float>(part, "GetSupport") == 1500f, "Ship support value changed");
        Set(part, "m_support", 0f);
        Hosted.Clear();
        clock += 1f;
        Hosted.Add(rock);
        CheckWear(part, 0f, 100f);
        Hosted.Clear();
        var near = Touches[Shapes[part]];
        near.Clear();
        var deck = NewPart();
        Link(part, deck);
        Touches[Shapes[deck]].Add(rock);
        Hosted.Add(deck);
        deck.OnPlaced();
        CheckWear(part, 0f, 100f);
        Hosted.Clear();
        deck.OnPlaced();
        CheckWear(part, 5f, 5f);
        System.Console.WriteLine("PASS: optional vehicle marker, ship color, ship support and land-to-ship isolation");
    }
}
