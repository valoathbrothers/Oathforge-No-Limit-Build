using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using OathforgeNoLimitBuild;

// Exercise the compiled DLL and the installed managed game methods in memory.
// No Unity scene, networking, characters or world data are loaded.
internal static partial class CheckSupport
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static int checks;
    private static float wearPercent;

    private static T Blank<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    private static void Set(object instance, string field, object value) =>
        instance.GetType().GetField(field, Instance).SetValue(instance, value);

    private static void SetLive(UnityEngine.Object value, bool live) =>
        typeof(UnityEngine.Object).GetField("m_CachedPtr", Instance)
            .SetValue(value, live ? new IntPtr(1) : IntPtr.Zero);

    private static T Read<T>(WearNTear piece, string method) =>
        (T)typeof(WearNTear).GetMethod(method, Instance).Invoke(piece, null);

    private static void Expect(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
    }

    // Run the actual collapse branch without a scene. This test-only transpiler
    // substitutes supplied support for physics and captures damage before it is
    // applied. Compiling the caller first also tests load order on Mono.
    private static IEnumerable<CodeInstruction> IsolateWear(IEnumerable<CodeInstruction> instructions)
    {
        var code = instructions.ToList();
        int start = code.FindIndex(i => (i.operand as FieldInfo)?.Name == "m_noSupportWear") - 1;
        int end = code.FindIndex(i => (i.operand as FieldInfo)?.Name == "m_requiredPersistentEvent") - 1;
        Expect(start > 0 && end > start && code[start].opcode == OpCodes.Ldarg_0, "Wear layout changed");
        var branch = code.GetRange(start, end - start);
        Expect(branch.Count(i => (i.operand as MethodInfo)?.Name == "HaveSupport") == 1, "Support decision changed");
        Expect(branch.Count(i => (i.operand as MethodInfo)?.Name == "UpdateSupport") == 1, "Physics call changed");
        yield return new CodeInstruction(OpCodes.Ldarg_1);
        yield return new CodeInstruction(OpCodes.Stloc_1);
        foreach (var i in branch)
            yield return (i.operand as MethodInfo)?.Name == "UpdateSupport" ? new CodeInstruction(OpCodes.Pop) : i;
        yield return new CodeInstruction(OpCodes.Ldloc_1) { labels = code[end].labels };
        yield return new CodeInstruction(OpCodes.Stsfld, AccessTools.Field(typeof(CheckSupport), "wearPercent"));
        yield return new CodeInstruction(OpCodes.Ret);
    }

    private static void CheckWear(WearNTear part, float damage, float expected)
    {
        wearPercent = float.NaN;
        part.UpdateWear(damage);
        Expect(wearPercent == expected, "Expected wear " + expected + ", got " + wearPercent);
    }

    private static void CheckHighlight()
    {
        var code = PatchProcessor.GetOriginalInstructions(typeof(WearNTear).GetMethod("Highlight"));
        int branch = code.FindIndex(i => i.opcode == OpCodes.Blt_Un || i.opcode == OpCodes.Blt_Un_S);
        Expect(branch > 0 && (code[1].operand as MethodInfo)?.Name == "GetSupportColorValue" &&
            code[branch - 1].LoadsConstant(0f), "Hammer no longer checks for negative support color");
        Expect(code.Take(branch - 1).Where(i => i.opcode == OpCodes.Ldc_R4)
            .Select(i => (float)i.operand).SequenceEqual(new[] { 0.6f, 0.8f, 1f }),
            "Default foundation blue changed");
        Expect(code.Any(i => i.labels.Contains((Label)code[branch].operand) &&
            (i.operand as MethodInfo)?.DeclaringType == typeof(MaterialMan)), "Highlight branch changed");
    }

    private static void Load(Plugin plugin, bool enabled)
    {
        typeof(Plugin).GetMethod(enabled ? "Awake" : "OnDestroy", Instance).Invoke(plugin, null);
        if (enabled) typeof(Plugin).GetMethod("Start", Instance).Invoke(plugin, null);
        var targets = new Harmony(Plugin.Id).GetPatchedMethods().ToArray();
        Expect(targets.Length == (enabled ? 4 : 0), "Wrong number of patched methods");
        foreach (var method in targets)
        {
            Expect(method.DeclaringType == typeof(WearNTear) &&
                (method.Name == "HaveSupport" || method.Name == "GetSupportColorValue" ||
                 method.Name == "OnPlaced" || method.Name == "OnDestroy"),
                "Unexpected patch target " + method);
            Expect(Harmony.GetPatchInfo(method).Postfixes.Count(p => p.owner == Plugin.Id) == 1,
                "Expected a single postfix");
        }
    }

    private static void Run()
    {
        var metadata = typeof(Plugin).GetCustomAttribute<BepInPlugin>();
        var product = typeof(Plugin).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        Expect(metadata.GUID == "oathforge.nolimitbuild" && metadata.Name == "Oathforge No Limit Build" &&
            metadata.Version.ToString() == product.InformationalVersion, "BepInEx identity mismatch");
        var plugin = Blank<Plugin>();
        var log = new ManualLogSource(Plugin.Id);
        log.LogEvent += (sender, e) => System.Console.WriteLine(e.Data);
        typeof(BaseUnityPlugin).GetField("<Logger>k__BackingField", Instance).SetValue(plugin, log);
        var part = Blank<WearNTear>();
        SetLive(part, true);
        var piece = Blank<Piece>();
        SetLive(piece, true);
        Set(piece, "m_creator", 123L);
        Set(part, "m_piece", piece);
        var view = Blank<ZNetView>();
        var data = Blank<ZDO>();
        Set(view, "m_zdo", data);
        Set(part, "m_nview", view);
        var owner = typeof(ZDO).GetProperty("Owner", Instance);
        typeof(ZDO).GetProperty("Owned", Instance).SetValue(data, true);
        owner.SetValue(data, true);
        part.m_noSupportWear = true;
        part.m_health = 317f;
        Expect(piece.IsPlacedByPlayer() && view.IsOwner(), "Invalid player fixture");
        Expect(!Read<bool>(part, "HaveSupport"), "Baseline should fail at zero support");
        Expect(Read<float>(part, "GetSupportColorValue") == 0f, "Baseline should be red");
        CheckHighlight();
        var fixture = new Harmony("test.offline.collapse");
        CreateScene(fixture, part);
        fixture.Patch(typeof(WearNTear).GetMethod("UpdateWear"),
            transpiler: new HarmonyMethod(typeof(CheckSupport), nameof(IsolateWear)));
        CheckWear(part, 5f, 100f);
        Load(plugin, true);
        CheckConnections(part);
        CheckWear(part, 0f, 0f);
        CheckWear(part, 5f, 5f);
        var materials = Enum.GetValues(typeof(WearNTear.MaterialType));
        foreach (WearNTear.MaterialType material in materials)
        {
            part.m_materialType = material;
            float min = Read<float>(part, "GetMinSupport");
            float max = Read<float>(part, "GetMaxSupport");
            Expect(0f < min && min < max, "Unexpected support thresholds for " + material);
            foreach (float value in new[] { 0f, min / 2, min, (min + max) / 2, max - 1, max })
            {
                Set(part, "m_support", value);
                Set(part, "m_piece", null);
                bool stable = Read<bool>(part, "HaveSupport");
                float color = Read<float>(part, "GetSupportColorValue");
                Expect(stable == (value >= min), "Changed support on non-piece");
                Expect((color == -1f) == (value >= max), "Changed highlight on non-piece");
                Set(part, "m_piece", piece);
                Set(piece, "m_creator", 0L);
                CheckWear(part, 5f, stable ? 5f : 100f);
                Expect(Read<bool>(part, "HaveSupport") == stable, "Changed natural structure");
                Expect(Read<float>(part, "GetSupportColorValue") == color, "Recolored natural structure");
                foreach (long creator in new[] { 123L, -456L })
                {
                    Set(piece, "m_creator", creator);
                    CheckWear(part, 5f, 5f);
                    Expect(Read<bool>(part, "HaveSupport"), "Player support failed for " + material);
                    Expect(Read<float>(part, "GetSupportColorValue") == -1f, "Player highlight not blue");
                    Expect(Read<float>(part, "GetSupport") == value, "Raw support changed");
                }
                Expect(part.m_health == 317f && part.m_noSupportWear, "Changed health or wear flag");
            }
        }
        Set(part, "m_support", 0f);
        SetLive(piece, false);
        Expect(!Read<bool>(part, "HaveSupport"), "Destroyed piece still supported");
        Expect(Read<float>(part, "GetSupportColorValue") == 0f, "Destroyed piece still blue");
        SetLive(piece, true);
        owner.SetValue(data, false);
        ZDOExtraData.Set(data.m_uid, ZDOVars.s_support, 1f);
        Expect(!view.IsOwner() && Read<float>(part, "GetSupport") == 1f, "Remote support fixture failed");
        Expect(Read<float>(part, "GetSupportColorValue") == -1f, "Remote piece not blue");
        Expect(Read<float>(part, "GetSupport") == 1f, "Remote data changed");
        owner.SetValue(data, true);
        Expect(Read<bool>(part, "HaveSupport"), "Owner transfer failed");
        Load(plugin, false);
        CheckWear(part, 5f, 100f);
        Expect(!Read<bool>(part, "HaveSupport"), "Support remained on unload");
        Expect(Read<float>(part, "GetSupportColorValue") == 0f, "Color remained on unload");
        Load(plugin, true);
        CheckWear(part, 5f, 5f);
        Expect(Read<bool>(part, "HaveSupport"), "Reload failed");
        Expect(Read<float>(part, "GetSupportColorValue") == -1f, "Color failed on reload");
        CheckOtherPatches(plugin, part);
        CheckVehicles(fixture, plugin, part);
        Load(plugin, false);
        fixture.UnpatchSelf();
        System.Console.WriteLine("PASS: " + checks + " checks across " + materials.Length + " materials");
    }

    public static int Main()
    {
        try { Run(); return 0; }
        catch (Exception error) { System.Console.Error.WriteLine(error); return 1; }
    }
}
