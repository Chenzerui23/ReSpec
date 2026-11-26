using System;
using System.IO;
using System.Reflection;
using System.Xml.Linq;

namespace ReSpec
{
    /// <summary>
    /// Optional settings, read once at startup from
    /// "Modules\ReSpec\ModuleData\ReSpec\config.xml". A missing file means "use defaults",
    /// so the module works out of the box.
    /// </summary>
    internal static class ReSpecConfig
    {
        internal static bool AllowCompanions { get; private set; } = true;

        /// <summary>
        /// When true (default), zeroing the skills re-grants the hero's previous level and XP,
        /// so a skill reset does not also cost the player their character level.
        /// </summary>
        internal static bool SkillResetKeepsLevel { get; private set; } = true;

        /// <summary>
        /// When true, "reset skill levels" also wipes the unspent attribute/focus points, so
        /// re-levelling does not hand out a second set of level-up points. Off by default.
        /// </summary>
        internal static bool SkillResetClearsUnspentPoints { get; private set; }

        internal static string ConfigPath { get; private set; }

        internal static void Load()
        {
            try
            {
                ConfigPath = FindConfigPath();
                if (ConfigPath == null || !File.Exists(ConfigPath))
                {
                    Log.Info("No config.xml found, using defaults (allowCompanions=True, skillResetClearsUnspentPoints=False).");
                    return;
                }

                var root = XDocument.Load(ConfigPath).Root;
                if (root == null)
                {
                    return;
                }

                AllowCompanions = ReadBool(root, "AllowCompanions", AllowCompanions);
                SkillResetKeepsLevel = ReadBool(root, "SkillResetKeepsLevel", SkillResetKeepsLevel);
                SkillResetClearsUnspentPoints = ReadBool(root, "SkillResetClearsUnspentPoints", SkillResetClearsUnspentPoints);

                Log.Info("Config loaded from " + ConfigPath +
                         ": AllowCompanions=" + AllowCompanions +
                         ", SkillResetKeepsLevel=" + SkillResetKeepsLevel +
                         ", SkillResetClearsUnspentPoints=" + SkillResetClearsUnspentPoints);
            }
            catch (Exception exception)
            {
                Log.Error("Could not read config.xml, using defaults.", exception);
            }
        }

        private static bool ReadBool(XElement root, string name, bool fallback)
        {
            var element = root.Element(name);
            if (element == null)
            {
                return fallback;
            }

            return bool.TryParse(element.Value.Trim(), out var value) ? value : fallback;
        }

        private static string FindConfigPath()
        {
            try
            {
                var assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                if (string.IsNullOrEmpty(assemblyDirectory))
                {
                    return null;
                }

                // ...\Modules\ReSpec\bin\Win64_Shipping_Client -> ...\Modules\ReSpec
                var moduleRoot = Path.GetFullPath(Path.Combine(assemblyDirectory, "..", ".."));
                return Path.Combine(moduleRoot, "ModuleData", "ReSpec", "config.xml");
            }
            catch
            {
                return null;
            }
        }
    }
}

