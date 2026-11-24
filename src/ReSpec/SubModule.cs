using System;
using HarmonyLib;
using TaleWorlds.MountAndBlade;

namespace ReSpec
{
    public class SubModule : MBSubModuleBase
    {
        internal const string HarmonyId = "ReSpec.Bannerlord";

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            try
            {
                Hooks.Apply(new Harmony(HarmonyId));
                Log.Info("ReSpec loaded.");
            }
            catch (Exception exception)
            {
                Log.Error("ReSpec failed to initialise.", exception);
            }
        }
    }
}
