using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using SandBox.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace ReSpec
{
    /// <summary>
    /// Harmony entry points. The character developer screen is created by the game state
    /// machine, so the button layer is injected right after the screen is activated (with the
    /// frame tick as an idempotent safety net) and F8 acts as a keyboard fallback.
    /// </summary>
    internal static class Hooks
    {
        internal static void Apply(Harmony harmony)
        {
            var screenType = typeof(GauntletCharacterDeveloperScreen);

            var onActivate = FindActivate(screenType);
            if (onActivate != null)
            {
                harmony.Patch(onActivate, postfix: new HarmonyMethod(
                    typeof(Hooks).GetMethod(nameof(OnScreenActivated), BindingFlags.Static | BindingFlags.NonPublic)));
                Log.Info("Patched " + screenType.Name + "." + onActivate.Name);
            }
            else
            {
                Log.Error("Could not find the OnActivate implementation on " + screenType.FullName + ".");
            }

            var onFrameTick = AccessTools.Method(screenType, "OnFrameTick", new[] { typeof(float) });
            if (onFrameTick != null)
            {
                harmony.Patch(onFrameTick, postfix: new HarmonyMethod(
                    typeof(Hooks).GetMethod(nameof(OnScreenTick), BindingFlags.Static | BindingFlags.NonPublic)));
                Log.Info("Patched " + screenType.Name + ".OnFrameTick");
            }
            else
            {
                Log.Error("Could not find " + screenType.FullName + ".OnFrameTick.");
            }
        }

        /// <summary>
        /// The screen implements IGameStateListener explicitly, so the metadata name looks like
        /// "Some.Namespace.IGameStateListener.OnActivate" instead of a plain "OnActivate".
        /// </summary>
        private static MethodInfo FindActivate(Type screenType)
        {
            var methods = screenType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            return methods.FirstOrDefault(method =>
                       method.Name.EndsWith(".OnActivate", StringComparison.Ordinal) &&
                       method.GetParameters().Length == 0)
                   ?? methods.FirstOrDefault(method =>
                       method.Name == "OnActivate" &&
                       method.DeclaringType == screenType &&
                       method.GetParameters().Length == 0);
        }

        private static void OnScreenActivated(GauntletCharacterDeveloperScreen __instance)
        {
            RespecPanel.Attach(__instance);
        }

        private static void OnScreenTick(GauntletCharacterDeveloperScreen __instance)
        {
            RespecPanel.Attach(__instance);

            try
            {
                if (Input.IsKeyPressed(InputKey.F8))
                {
                    RespecPanel.OpenInquiry(__instance);
                }
            }
            catch (Exception exception)
            {
                Log.Error("F8 hotkey handling failed.", exception);
            }
        }
    }
}
