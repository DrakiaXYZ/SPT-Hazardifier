using Comfort.Common;
using Diz.Resources;
using EFT;
using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DrakiaXYZ.Hazardifier.Utils
{
    public class AssetUtils
    {
        public static Task Retain(string bundlePath)
        {
            return Singleton<IEasyAssets>.Instance.System.Retain(bundlePath, null).LoadingJob.AsManaged();
        }

        public static T GetAsset<T>(string bundlePath, string assetName) where T : UnityEngine.Object
        {
            T asset = EasyAssetsExtensions.GetAsset<T>(Singleton<IEasyAssets>.Instance, bundlePath, assetName);
            if (asset == null)
            {
                throw new Exception($"Error loading asset {assetName} from {bundlePath}");
            }

            return asset;
        }

        public static T LoadAsset<T>(AssetBundle bundle, string assetPath) where T : UnityEngine.Object
        {
            T asset = Il2CppAssets.LoadAsset<T>(bundle, assetPath);
            if (asset == null)
            {
                throw new Exception($"Error loading asset {assetPath}");
            }

            return Il2CppAssets.KeepLoaded(asset);
        }
    }
}
