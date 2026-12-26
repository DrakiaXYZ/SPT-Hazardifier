using Comfort.Common;
using DrakiaXYZ.Hazardifier.Utils;
using EFT;
using Il2CppInterop.Runtime.Attributes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace DrakiaXYZ.Hazardifier
{
    /// <summary>
    /// Waits for the game's asset system to be available, then loads the mine prefabs
    /// </summary>
    internal class AssetLoaderComponent : MonoBehaviour
    {
        private const string LaserBundlePath = "assets/systems/effects/laserbeam/laser.bundle";
        private const string CookieBundlePath = "assets/content/textures/holemanager/glow_particle_bright.bundle";
        private static readonly string PluginFolder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        public AssetLoaderComponent(IntPtr pointer) : base(pointer)
        {
        }

        public async void Update()
        {
            if (!Singleton<ObjectsFactory>.Instantiated)
            {
                return;
            }

            // We only need to load once
            enabled = false;

            HazardifierPlugin.LogSource.LogInfo("ObjectsFactory available, loading assets");
            try
            {
                await LoadAssets();
            }
            catch (Exception ex)
            {
                HazardifierPlugin.LogSource.LogError($"Error loading assets, new claymores will be disabled: {ex}");
            }
        }

        [HideFromIl2Cpp]
        private async Task LoadAssets()
        {
            var bundlePath = Path.Combine(PluginFolder, "minetemplate.bundle");
            var bundle = AssetBundle.LoadFromFile(bundlePath);
            if (bundle == null)
            {
                throw new Exception($"Error loading bundle: {bundlePath}");
            }

            var minePrefab = AssetUtils.LoadAsset<GameObject>(bundle, "Assets/Prefabs/MineTemplate.prefab");
            var aprilFoolsPrefab = AssetUtils.LoadAsset<GameObject>(bundle, "Assets/Prefabs/MineTemplateAprilFools.prefab");

            // Load laser assets
            await AssetUtils.Retain(LaserBundlePath);
            await AssetUtils.Retain(CookieBundlePath);
            Material beamMaterial = AssetUtils.GetAsset<Material>(LaserBundlePath, "LaserBeam");
            Material pointMaterial = AssetUtils.GetAsset<Material>(LaserBundlePath, "LaserPoint");
            Texture2D cookieTexture = AssetUtils.GetAsset<Texture2D>(CookieBundlePath, "glow_particle_bright");

            // Setup the laser beam on the templates
            List<LaserBeam> lasers = new List<LaserBeam>();
            lasers.AddRange(minePrefab.GetComponentsInChildren<LaserBeam>());
            lasers.AddRange(aprilFoolsPrefab.GetComponentsInChildren<LaserBeam>());
            foreach (var laser in lasers)
            {
                laser.BeamMaterial = beamMaterial;
                laser.PointMaterial = pointMaterial;
                laser.Cookie = cookieTexture;
            }

            // Only make the prefabs available once they're completely set up
            HazardifierComponent.MineTemplatePrefab = minePrefab;
            HazardifierComponent.MineTemplateAprilFoolsPrefab = aprilFoolsPrefab;
        }
    }
}
