using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using DrakiaXYZ.Hazardifier.Patches;
using DrakiaXYZ.Hazardifier.Utils;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using System.Reflection;

namespace DrakiaXYZ.Hazardifier
{
    [BepInPlugin("xyz.drakia.hazardifier", "DrakiaXYZ-Hazardifier", "1.5.0")]
    [BepInDependency("com.sptushonka.core", "~5.0.0")]
    public class HazardifierPlugin : BasePlugin
    {
        internal static ManualLogSource LogSource { get; private set; }

        public override void Load()
        {
            LogSource = Log;
            Settings.Init(Config);

            // The mine prefabs contain a MineInteractiveObject. The bundle references it as part of Assembly-CSharp, which only
            // resolves to our class if it's registered in IL2CPP before the bundle is loaded
            Il2CppInjection.RegisterAll(typeof(HazardifierPlugin).Assembly, Log);
            AddComponent<AssetLoaderComponent>();

            new HazardifierPatch().Enable();
            new MineTriggerRaycastPatch().Enable();
            new MineInteractivePatch().Enable();
        }
    }

    internal class HazardifierPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));
        }

        [PatchPrefix]
        public static void PatchPrefix()
        {
            HazardifierComponent.Enable();
        }
    }
}
