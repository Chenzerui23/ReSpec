using System;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace ReSpec
{
    /// <summary>
    /// Frame driver. <see cref="TaleWorlds.MountAndBlade.MBSubModuleBase.OnApplicationTick"/> is
    /// an official hook, so no Harmony patch (and no Harmony assembly) is needed: every frame we
    /// check whether the character developer screen is on top and act accordingly.
    /// </summary>
    internal static class ReSpecDriver
    {
        private static int _errorCooldown;

        internal static void Tick()
        {
            try
            {
                var screen = ScreenManager.TopScreen as SandBox.GauntletUI.GauntletCharacterDeveloperScreen;
                if (screen == null)
                {
                    return;
                }

                RespecPanel.Attach(screen);

                if (Input.IsKeyPressed(InputKey.F8))
                {
                    RespecPanel.OpenInquiry(screen);
                }
            }
            catch (Exception exception)
            {
                // Never throw out of a per-frame hook; log at most once per ~5 seconds.
                if (_errorCooldown-- <= 0)
                {
                    _errorCooldown = 300;
                    Log.Error("ReSpec tick failed.", exception);
                }
            }
        }
    }
}
