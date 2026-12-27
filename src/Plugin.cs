using System;
using System.Reflection;
using BepInEx;
using HarmonyLib;

[assembly: AssemblyTitle("Oathforge No Limit Build")]
[assembly: AssemblyProduct("Oathforge No Limit Build")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyInformationalVersion("1.0.0")]

namespace OathforgeNoLimitBuild
{
    [BepInPlugin(Id, "Oathforge No Limit Build", "1.0.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "oathforge.nolimitbuild";
        private Harmony patches;

        private void Awake()
        {
            patches = new Harmony(Id);
            try
            {
                patches.PatchAll(typeof(Foundation));
                Logger.LogInfo("Unlimited structural support enabled for connected builds.");
            }
            catch (Exception error)
            {
                // Never leave a blue indicator active without the collapse protection.
                OnDestroy();
                Logger.LogError("Could not enable structural support. Unsupported builds may collapse. " + error);
            }
        }

        // BepInEx has finished loading the other plugins before Unity calls Start.
        private void Start()
        {
            if (patches == null) return;
            try
            {
                if (VehicleSupport.Detect())
                    Logger.LogInfo("Leaving vehicle-hosted pieces to ValheimRAFT.");
            }
            catch (Exception error)
            {
                Logger.LogWarning("Optional ship support detection failed. " + error.Message);
            }
        }

        private void OnDestroy()
        {
            patches?.UnpatchSelf();
            patches = null;
            Connections.Clear();
        }
    }

    [HarmonyPatch(typeof(WearNTear))]
    internal static class Foundation
    {
        // Respect a prefix that replaced Valheim's answer. Run early among
        // postfixes so other mods can still apply their own rules afterward.
        [HarmonyPostfix, HarmonyPriority(Priority.First), HarmonyPatch("HaveSupport", new Type[0])]
        private static void CheckSupport(WearNTear __instance, Piece ___m_piece, int ___s_rayMask,
            bool __runOriginal, ref bool __result)
        {
            if (__runOriginal && !__result && __instance.m_noSupportWear &&
                ___m_piece && ___m_piece.IsPlacedByPlayer())
                __result = Connections.Anchored(__instance, ___s_rayMask);
        }

        // Valheim uses -1 for foundation blue, including its snow-load check.
        [HarmonyPostfix, HarmonyPriority(Priority.First), HarmonyPatch("GetSupportColorValue", new Type[0])]
        private static void ShowFoundation(WearNTear __instance, Piece ___m_piece, int ___s_rayMask,
            bool __runOriginal, ref float __result)
        {
            if (__runOriginal && __result != -1f && __instance.m_noSupportWear &&
                ___m_piece && ___m_piece.IsPlacedByPlayer() &&
                Connections.Anchored(__instance, ___s_rayMask))
                __result = -1f;
        }

        [HarmonyPostfix, HarmonyPatch("OnDestroy", new Type[0])]
        private static void Removed(WearNTear __instance) => Connections.Removed(__instance);

        [HarmonyPostfix, HarmonyPatch("OnPlaced", new Type[0])]
        private static void Placed() => Connections.Placed();
    }
}
