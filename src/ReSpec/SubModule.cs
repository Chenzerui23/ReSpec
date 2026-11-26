using TaleWorlds.MountAndBlade;

namespace ReSpec
{
    public class SubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Log.Info("ReSpec loaded (no Harmony dependency).");
            ReSpecConfig.Load();
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            ReSpecDriver.Tick();
        }
    }
}
