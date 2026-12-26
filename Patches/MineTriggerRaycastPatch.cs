using SPTushonka.Reflection.Patching;
using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace DrakiaXYZ.Hazardifier.Patches
{
    internal class MineTriggerRaycastPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(MineDirectional), nameof(MineDirectional.ShouldIgnore));
        }

        [PatchPrefix]
        public static bool PatchPrefix(MineDirectional __instance, Collider other, ref bool __result)
        {
            var minePosition = __instance.gameObject.transform.position + (Vector3.up * 0.2f);
            var colliderPosition = other.bounds.center;

            if (Physics.Linecast(minePosition, colliderPosition, LayersMaskController.HighPolyWithTerrainMask))
            {
                // Line of sight blocked, skip original
                __result = true;
                return false;
            }

            return true;
        }
    }
}
