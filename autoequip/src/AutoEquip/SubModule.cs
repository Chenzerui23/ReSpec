using System;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace AutoEquip
{
    internal static class Driver
    {
        private static int _errorCooldown;

        internal static void Tick()
        {
            try
            {
                var screen = ScreenManager.TopScreen as SandBox.GauntletUI.GauntletInventoryScreen;
                if (screen == null)
                {
                    return;
                }

                InventoryPanel.Attach(screen);

                if (Input.IsKeyPressed(InputKey.F9))
                {
                    InventoryPanel.Run(screen);
                }
            }
            catch (Exception exception)
            {
                if (_errorCooldown-- <= 0)
                {
                    _errorCooldown = 300;
                    Log.Error("AutoEquip tick failed.", exception);
                }
            }
        }
    }

    public class SubModule : TaleWorlds.MountAndBlade.MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Log.Info("AutoEquip loaded (no Harmony dependency).");
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            Driver.Tick();
        }
    }
}
