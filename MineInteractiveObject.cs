using UnityEngine;
using EFT.Interactive;
using System;
using DrakiaXYZ.Hazardifier.Utils;

namespace DrakiaXYZ.Hazardifier
{
    // The Unity project has a stub of this class for the prefabs, the namespace and class name need to match
    public class MineInteractiveObject : InteractableObject
    {
        private MineDirectional mineDirectional;

        public MineInteractiveObject(IntPtr pointer) : base(pointer)
        {
        }

        public void Awake()
        {
            mineDirectional = GetComponentInParent<MineDirectional>();
            this.InteractionDirection = Vector3.zero;

            if (Settings.DisableLasers.Value)
            {
                var lasers = mineDirectional.GetComponentsInChildren<LaserBeam>();
                foreach (var laser in lasers)
                {
                    laser.enabled = false;
                }
            }
        }

        public bool IsArmed()
        {
            return !mineDirectional._cleared;
        }

        public void DisarmMine()
        {
            mineDirectional.SetArmed(false);

            var lasers = mineDirectional.GetComponentsInChildren<LaserBeam>();
            foreach (var laser in lasers)
            {
                laser.enabled = false;
            }
        }

        public void ArmMine()
        {
            mineDirectional.SetArmed(true);

            if (!Settings.DisableLasers.Value)
            {
                var lasers = mineDirectional.GetComponentsInChildren<LaserBeam>();
                foreach (var laser in lasers)
                {
                    laser.enabled = true;
                }
            }
        }
    }
}
