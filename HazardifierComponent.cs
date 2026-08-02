#if !UNITY_EDITOR
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using System;
using System.Collections.Generic;
using UnityEngine;
using DrakiaXYZ.Hazardifier.Utils;

namespace DrakiaXYZ.Hazardifier
{
    internal class HazardifierComponent : MonoBehaviour
    {
        protected ManualLogSource Logger { get; private set; }
        public static GameObject MineTemplatePrefab;
        public static GameObject MineTemplateAprilFoolsPrefab;

        private GameWorld GameWorld;

        private HazardifierComponent()
        {
            if (Logger == null)
            {
                Logger = BepInEx.Logging.Logger.CreateLogSource(nameof(HazardifierComponent));
            }
        }

        public void Awake()
        {
            this.GameWorld = Singleton<GameWorld>.Instance;
            string mapName = this.GameWorld.MainPlayer.Location.ToLower();

            // Replace BSG mines with our implementation
            var baseMines = MineDirectional.Mines.ToArray();
            foreach (var mine in baseMines)
            {
                if (Settings.ConvertBsgClaymores.Value)
                {
                    ReplaceMine(mine);
                }
                else if (Settings.MakeBsgClaymoresShootable.Value)
                {
                    AddMineBallisticCollider(mine);
                }
            }

            if (Settings.EnableNewClaymores.Value)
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

                Logger.LogDebug($"Created {mineCount} mines out of a potential {mineCount + minePoints.Count} points");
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
            else if (mapName == "interchange")
            {
                return Settings.InterchangeClaymoreAmount.Value;
            }
            else if (mapName == "laboratory")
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
            else if (mapName == "woods")
            {
                return Settings.WoodsClaymoreAmount.Value;
            }

            Logger.LogError($"Error, unknown map {mapName}. Disabling claymores");
            return 0;
        }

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
            collider.OnHitAction += OnMineShot;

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
                ballisticCollider.OnHitAction += OnMineShot;
                ballisticCollider.TypeOfMaterial = MaterialType.MetalThick;
                ballisticCollider.PenetrationLevel = 100;
                ballisticCollider.PenetrationChance = 1;
            }
            else
            {
                Logger.LogError($"Unable to find collider for {mine}");
            }
        }

        private void OnMineShot(DamageInfo damage)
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
#endif