using DrakiaXYZ.Hazardifier.Utils;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using System;
using System.Reflection;

namespace DrakiaXYZ.Hazardifier.Patches
{
    internal class MineInteractivePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.DeclaredMethod(
                typeof(InteractionContextHelper),
                nameof(InteractionContextHelper.GetAvailableActions),
                new[] { typeof(GamePlayerOwner), typeof(IInteractive) });
        }

        [PatchPrefix]
        public static bool PatchPrefix(ref AvailableInteractionState __result, GamePlayerOwner owner, IInteractive interactive)
        {
            // If this is a MineInteractiveObject, create our menu
            if (interactive is MineInteractiveObject mineInteractiveObject)
            {
                var menu = new AvailableInteractionState();

                // Only create a menu item if the mine is armed, or we're allowed to re-arm it
                if (mineInteractiveObject.IsArmed() || Settings.AllowArming.Value)
                {
                    // Create the action handler
                    var actionHandler = new DisarmActionHandler
                    {
                        owner = owner,
                        mineInteractiveObject = mineInteractiveObject
                    };

                    menu.Actions.Insert(0, new InteractionAction
                    {
                        Name = mineInteractiveObject.IsArmed() ? "Disarm" : "Arm",
                        Action = new Action(actionHandler.DisarmMine)
                    });
                }

                __result = menu;
                return false;
            }

            return true;
        }

        internal class DisarmActionHandler
        {
            public GamePlayerOwner owner;
            public MineInteractiveObject mineInteractiveObject;

            public void DisarmMine()
            {
                // Only allow disarming if the player is stationary
                if (owner.Player.CurrentState is IdlePlayerState)
                {
                    // Show the timer panel
                    owner.ShowObjectivesPanel(mineInteractiveObject.IsArmed() ? "Disarming Claymore {0:F1}" : "Arming Claymore {0:F1}", Settings.ClaymoreDisarmTime.Value);

                    // Start the countdown, and trigger the ActionCompleteHandler when it's done
                    MovementState currentManagedState = owner.Player.CurrentManagedState;
                    float plantTime = Settings.ClaymoreDisarmTime.Value;
                    ActionCompleteHandler actionCompleteHandler = new ActionCompleteHandler()
                    {
                        owner = owner,
                        mineInteractiveObject = mineInteractiveObject
                    };
                    Action<bool> action = new Action<bool>(actionCompleteHandler.Complete);
                    currentManagedState.Plant(true, false, plantTime, action);
                }
                else
                {
                    if (mineInteractiveObject.IsArmed())
                    {
                        owner.DisplayPreloaderUiNotification("You can't disarm a claymore while moving");
                    }
                    else
                    {
                        owner.DisplayPreloaderUiNotification("You can't arm a claymore while moving");
                    }
                }
            }
        }

        internal class ActionCompleteHandler
        {
            public GamePlayerOwner owner;
            public MineInteractiveObject mineInteractiveObject;

            public void Complete(bool successful)
            {
                owner.CloseObjectivesPanel();
                if (successful)
                {
                    if (mineInteractiveObject.IsArmed())
                    {
                        mineInteractiveObject.DisarmMine();
                    }
                    else
                    {
                        mineInteractiveObject.ArmMine();
                    }
                }
            }
        }
    }
}
