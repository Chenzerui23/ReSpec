using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace AutoEquip
{
    /// <summary>
    /// Owns the button on the inventory screen and performs the upgrade for the hero that is
    /// currently shown there. Uses public screen APIs + plain reflection (no Harmony).
    /// </summary>
    internal static class InventoryPanel
    {
        internal const string LayerName = "AutoEquipLayer";
        private const string MovieName = "AutoEquipPanel";

        private const BindingFlags InstanceAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ScreenBase, object> Attempted =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ScreenBase, object>();

        private static FieldInfo _dataSourceField;
        private static FieldInfo _currentCharacterField;
        private static bool _fieldsResolved;

        internal static bool IsInventoryScreenOpen => ScreenManager.TopScreen is GauntletInventoryScreen;

        internal static void Attach(ScreenBase screen)
        {
            try
            {
                if (screen == null || !(screen is GauntletInventoryScreen) || !screen.IsActive)
                {
                    return;
                }

                if (screen.Layers.Any(layer => layer.Name == LayerName) || Attempted.TryGetValue(screen, out _))
                {
                    return;
                }

                Attempted.Add(screen, new object());

                var layer = new GauntletLayer(LayerName, 2, false);
                layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
                var movie = layer.LoadMovie(MovieName, new AutoEquipPanelVM(screen));
                screen.AddLayer(layer);

                if (!layer.IsActive)
                {
                    screen.ActivateAllLayers();
                }

                var root = movie?.Movie?.RootWidget;
                Log.Info("AutoEquip layer attached. layerActive=" + layer.IsActive +
                         " root=" + (root == null ? "null" : root.GetType().Name) +
                         " children=" + (root?.Children == null ? -1 : root.Children.Count));
            }
            catch (Exception exception)
            {
                Log.Error("Could not attach the AutoEquip layer.", exception);
            }
        }

        internal static void Run(ScreenBase screen)
        {
            try
            {
                ResolveFields();

                var vm = _dataSourceField?.GetValue(screen) as SPInventoryVM;
                var character = _currentCharacterField?.GetValue(vm) as CharacterObject;
                var hero = character?.HeroObject;

                if (vm == null || hero == null || hero.HeroDeveloper == null)
                {
                    Message(Localization.NoHero);
                    return;
                }

                var equipment = GetEquipment(vm, hero);
                var roster = hero.PartyBelongedTo?.ItemRoster ?? MobileParty.MainParty?.ItemRoster;
                if (equipment == null || roster == null)
                {
                    Message(Localization.NoRoster);
                    return;
                }

                Log.Info($"Auto-equip for {hero.Name} ({equipment.ItemEquipmentType}), roster items: {roster.Count}.");

                var report = EquipmentUpgrader.Upgrade(hero, equipment, roster);
                foreach (var line in report.Lines)
                {
                    Log.Info("  " + line);
                }

                vm.RefreshValues();

                Message(report.Total == 0
                    ? Localization.NothingToDo
                    : string.Format(Localization.Done, report.Weapons, report.Armor, report.Horses + report.Harnesses));
            }
            catch (Exception exception)
            {
                Log.Error("Auto-equip failed.", exception);
                Message(Localization.Failed);
            }
        }

        private static Equipment GetEquipment(SPInventoryVM vm, Hero hero)
        {
            if (vm.IsCivilianMode)
            {
                return hero.CivilianEquipment;
            }

            if (vm.IsStealthMode)
            {
                return hero.StealthEquipment;
            }

            return hero.BattleEquipment;
        }

        private static void ResolveFields()
        {
            if (_fieldsResolved)
            {
                return;
            }

            _fieldsResolved = true;

            _dataSourceField = typeof(GauntletInventoryScreen)
                .GetFields(InstanceAll)
                .FirstOrDefault(field => typeof(SPInventoryVM).IsAssignableFrom(field.FieldType));

            if (_dataSourceField == null)
            {
                Log.Error("Could not find the SPInventoryVM field on GauntletInventoryScreen.");
                return;
            }

            _currentCharacterField = typeof(SPInventoryVM)
                .GetFields(InstanceAll)
                .FirstOrDefault(field => typeof(CharacterObject).IsAssignableFrom(field.FieldType));

            if (_currentCharacterField == null)
            {
                Log.Error("Could not find the _currentCharacter field on SPInventoryVM.");
            }
        }

        private static void Message(string text)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage(text));
            }
            catch (Exception exception)
            {
                Log.Error("Could not display message.", exception);
            }
        }
    }
}
