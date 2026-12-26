using Comfort.Common;
using EFT;
using EFT.Ballistics;
using Il2CppInterop.Runtime.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using DrakiaXYZ.Hazardifier.Utils;

namespace DrakiaXYZ.Hazardifier
{
    internal class HazardifierComponent : MonoBehaviour
    {
        public static GameObject MineTemplatePrefab;
        public static GameObject MineTemplateAprilFoolsPrefab;

        private GameWorld GameWorld;

        public HazardifierComponent(IntPtr pointer) : base(pointer)
        {
        }

        public void Awake()
        {
            this.GameWorld = Singleton<GameWorld>.Instance;
            string mapName = this.GameWorld.MainPlayer.Location.ToLower();

            // Without the prefabs we can still make the BSG mines shootable
            bool prefabsLoaded = MineTemplatePrefab != null && MineTemplateAprilFoolsPrefab != null;
            if (!prefabsLoaded)
            {
                HazardifierPlugin.LogSource.LogError("Mine prefabs aren't loaded, no new claymores will be created");
            }

            // Replace BSG mines with our implementation
            var baseMines = MineDirectional.Mines.ToArray();
            foreach (var mine in baseMines)
            {
                if (Settings.ConvertBsgClaymores.Value && prefabsLoaded)
                {
                    ReplaceMine(mine);
                }
                else if (Settings.MakeBsgClaymoresShootable.Value)
                {
                    AddMineBallisticCollider(mine);
                }
            }

            if (Settings.EnableNewClaymores.Value && prefabsLoaded)
            {
                // Add our own custom mines
                List<MinePoint> minePoints = GetPositions();

                // Add mine points to the configured amount the user has chosen
                var mineCount = Math.Min(getMineCount(mapName), minePoints.Count);
                for (int i = 0; i < mineCount; i++)
                {
                    var index = UnityEngine.Random.Range(0, minePoints.Count);
                    var minePoint = minePoints[index];
                    var rotation = Quaternion.LookRotation(minePoint.ToWallVector, Vector3.up) * Quaternion.Euler(0, 180, 0);
                    AddMine(minePoint.Position, rotation);

                    minePoints.RemoveAt(index);
                }

                HazardifierPlugin.LogSource.LogDebug($"Created {mineCount} mines out of a potential {mineCount + minePoints.Count} points");
            }
        }

        private int getMineCount(string mapName)
        {
            if (mapName.StartsWith("factory4"))
            {
                return Settings.FactoryClaymoreAmount.Value;
            }
            else if (mapName.StartsWith("sandbox"))
            {
                return Settings.GroundZeroClaymoreAmount.Value;
            }
            else if (mapName == "bigmap")
            {
                return Settings.CustomsClaymoreAmount.Value;
            }
            else if (mapName == "icebreaker")
            {
                return Settings.IcebreakerClaymoreAmount.Value;
            }
            else if (mapName == "interchange")
            {
                return Settings.InterchangeClaymoreAmount.Value;
            }
            else if (mapName.StartsWith("laboratory"))
            {
                return Settings.LabsClaymoreAmount.Value;
            }
            else if (mapName == "lighthouse")
            {
                return Settings.LighthouseClaymoreAmount.Value;
            }
            else if (mapName == "rezervbase")
            {
                return Settings.ReserveClaymoreAmount.Value;
            }
            else if (mapName == "shoreline")
            {
                return Settings.ShorelineClaymoreAmount.Value;
            }
            else if (mapName == "tarkovstreets")
            {
                return Settings.StreetsClaymoreAmount.Value;
            }
            else if (mapName.StartsWith("terminal"))
            {
                return Settings.TerminalClaymoreAmount.Value;
            }
            else if (mapName == "woods")
            {
                return Settings.WoodsClaymoreAmount.Value;
            }

            HazardifierPlugin.LogSource.LogError($"Error, unknown map {mapName}. Disabling claymores");
            return 0;
        }

        [HideFromIl2Cpp]
        private List<MinePoint> GetPositions()
        {
            var botGame = Singleton<IBotGame>.Instance;
            var botsController = botGame.BotsController;
            var aiCoversData = botsController.CoversData;
            var pointsList = aiCoversData.Points;

            var minePoints = new List<MinePoint>();
            foreach (var point in pointsList)
            {
                if (point.CoverType == CoverType.Wall &&
                    point.PointWithNeighborType == PointWithNeighborType.ambush)
                {
                    minePoints.Add(new MinePoint()
                    {
                        Position = point.Position,
                        ToWallVector = point.WallDirection
                    });
                }
            }

            return minePoints;
        }

        private MineDirectional AddMine(Vector3 position, Quaternion rotation)
        {
            // Don't add the mine if it's within 10m of the player position
            var distance = (this.GameWorld.MainPlayer.Position - position).sqrMagnitude;
            if (distance < 100)
            {
                return null;
            }

            GameObject mineObject;
            if (Settings.AprilFoolsMode.Value)
            {
                mineObject = Instantiate(MineTemplateAprilFoolsPrefab);
            }
            else
            {
                mineObject = Instantiate(MineTemplatePrefab);
            }

            mineObject.transform.SetParent(this.gameObject.transform);
            mineObject.transform.rotation = rotation;
            mineObject.transform.position = position;

            MineDirectional mine = mineObject.GetComponent<MineDirectional>();
            mine.SetArmed(true);

            BallisticCollider collider = mineObject.GetComponentInChildren<BallisticCollider>();
            collider.add_OnHitAction(new Action<DamageInfo>(OnMineShot));

            // Add our interactive component if the bundle wasn't able to resolve it
            if (mineObject.GetComponentInChildren<MineInteractiveObject>() == null)
            {
                mineObject.transform.Find("Interactive").gameObject.AddComponent<MineInteractiveObject>();
            }

            return mine;
        }

        private void ReplaceMine(MineDirectional originalMine)
        {
            var newMine = AddMine(originalMine.transform.position, originalMine.transform.rotation);
            if (newMine != null)
            {
                newMine._mineData = originalMine._mineData;
                Destroy(originalMine.gameObject);
            }
        }

        private void AddMineBallisticCollider(MineDirectional mine)
        {
            var collider = mine.gameObject.transform.Find("Collider");
            if (collider != null)
            {
                var ballisticCollider = collider.gameObject.AddComponent<BallisticCollider>();
                ballisticCollider.add_OnHitAction(new Action<DamageInfo>(OnMineShot));
                ballisticCollider.TypeOfMaterial = MaterialType.MetalThick;
                ballisticCollider.PenetrationLevel = 100;
                ballisticCollider.PenetrationChance = 1;
            }
            else
            {
                HazardifierPlugin.LogSource.LogError($"Unable to find collider for {mine}");
            }
        }

        private static void OnMineShot(DamageInfo damage)
        {
            var mine = damage.HittedBallisticCollider.GetComponentInParent<MineDirectional>();
            mine.Explosion();
        }

        public static void Enable()
        {
            if (Singleton<IBotGame>.Instantiated)
            {
                var gameWorld = Singleton<GameWorld>.Instance;
                HazardifierComponent component = gameWorld.gameObject.GetComponent<HazardifierComponent>();
                if (component == null)
                {
                    gameWorld.gameObject.AddComponent<HazardifierComponent>();
                }
            }
        }
    }
}
