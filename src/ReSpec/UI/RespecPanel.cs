using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SandBox.GauntletUI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.ViewModelCollection.CharacterDeveloper;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ScreenSystem;

namespace ReSpec
{
    /// <summary>
    /// Owns the floating button layer, the confirmation dialog and the refresh of the vanilla
    /// character developer screen after a re-spec.
    ///
    /// The mod uses plain reflection and the public screen APIs (no Harmony), so the game does
    /// not need to load any third party assembly at startup.
    /// </summary>
    internal static class RespecPanel
    {
        internal const string LayerName = "ReSpecLayer";
        private const string MovieName = "ReSpecPanel";

        private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags InstanceAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Guards against retrying (and log spamming) every frame if the layer fails.</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ScreenBase, object> Attempted =
            new System.Runtime.CompilerServices.ConditionalWeakTable<ScreenBase, object>();

        private static FieldInfo _dataSourceField;
        private static bool _dataSourceFieldResolved;

        /// <summary>True while the character screen is on top.</summary>
        internal static bool IsCharacterScreenOpen => ScreenManager.TopScreen is GauntletCharacterDeveloperScreen;

        /// <summary>Adds the button layer to the character screen. Safe to call repeatedly.</summary>
        internal static void Attach(ScreenBase screen)
        {
            try
            {
                if (screen == null || !(screen is GauntletCharacterDeveloperScreen))
                {
                    return;
                }

                if (screen.Layers.Any(layer => layer.Name == LayerName))
                {
                    return;
                }

                if (Attempted.TryGetValue(screen, out _))
                {
                    return;
                }

                // Only mount once the screen itself is active, otherwise the new layer would
                // never be activated (and therefore never rendered).
                if (!screen.IsActive)
                {
                    return;
                }

                Attempted.Add(screen, new object());

                var gauntletLayer = new GauntletLayer(LayerName, 2, false);
                gauntletLayer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
                var movie = gauntletLayer.LoadMovie(MovieName, new ReSpecPanelVM(screen));
                screen.AddLayer(gauntletLayer);

                if (!gauntletLayer.IsActive)
                {
                    screen.ActivateAllLayers();
                }

                var root = movie?.Movie?.RootWidget;
                Log.Info(
                    "ReSpec layer attached. screenActive=" + screen.IsActive +
                    " layerActive=" + gauntletLayer.IsActive +
                    " root=" + (root == null ? "null" : root.GetType().Name) +
                    " children=" + (root?.Children == null ? -1 : root.Children.Count));
            }
            catch (Exception exception)
            {
                Log.Error("Could not attach the ReSpec layer.", exception);
            }
        }

        /// <summary>Opens the rename dialog for the hero currently shown on the screen.</summary>
        internal static void OpenRenameDialog(ScreenBase screen)
        {
            try
            {
                var hero = GetDeveloperVm(screen)?.CurrentCharacter?.Hero;
                if (hero == null || hero.HeroDeveloper == null)
                {
                    Message(Localization.NoHero);
                    return;
                }

                var current = hero.Name?.ToString() ?? string.Empty;
                var data = new TextInquiryData(
                    Localization.RenameTitle,
                    Localization.RenamePrompt,
                    true,
                    true,
                    Localization.Confirm,
                    Localization.Cancel,
                    text => ApplyRename(screen, hero, text),
                    null,
                    false,
                    text => Tuple.Create(!string.IsNullOrWhiteSpace(text) && text.Trim().Length <= 32, Localization.RenamePrompt),
                    string.Empty,
                    current);

                InformationManager.ShowTextInquiry(data, false, false);
            }
            catch (Exception exception)
            {
                Log.Error("Could not open the rename dialog.", exception);
                Message(Localization.Failed);
            }
        }

        private static void ApplyRename(ScreenBase screen, Hero hero, string text)
        {
            try
            {
                var name = (text ?? string.Empty).Trim();
                if (name.Length == 0)
                {
                    return;
                }

                if (name.Length > 32)
                {
                    name = name.Substring(0, 32);
                }

                hero.SetName(new TextObject(name), new TextObject(name));

                var vm = GetDeveloperVm(screen);
                if (vm != null)
                {
                    vm.CurrentCharacterNameText = name;
                }

                Refresh(screen, hero);
                Log.Info("Renamed character to '" + name + "'.");
                Message(string.Format(Localization.RenameDone, name));
            }
            catch (Exception exception)
            {
                Log.Error("Could not rename the character.", exception);
                Message(Localization.Failed);
            }
        }
        internal static void OpenInquiry(ScreenBase screen)
        {
            try
            {
                var developerVm = GetDeveloperVm(screen);
                var heroVm = developerVm?.CurrentCharacter;
                var hero = heroVm?.Hero;

                if (hero == null || hero.HeroDeveloper == null)
                {
                    Message(Localization.NoHero);
                    return;
                }

                if (!ReSpecConfig.AllowCompanions && hero != Hero.MainHero)
                {
                    Message(Localization.CompanionBlocked);
                    return;
                }

                var attributePoints = CountRefundableAttributePoints(hero);
                var focusPoints = CountRefundableFocusPoints(hero);
                var reselectablePerks = CountReselectablePerks(hero);
                var selectedPerks = CountSelectedPerks(hero);
                var invalidValues = RespecEngine.CountInvalidValues(hero);

                if (attributePoints == 0 && focusPoints == 0 && reselectablePerks == 0 && invalidValues == 0)
                {
                    Message(selectedPerks > 0 ? Localization.SkillLevelTooLow : Localization.NoPoints);
                    return;
                }

                var options = new List<InquiryElement>();
                if (attributePoints > 0)
                {
                    options.Add(new InquiryElement("attributes", Localization.OptionAttributes, default(ImageIdentifier),
                        true, Localization.OptionAttributesHint));
                }

                if (focusPoints > 0)
                {
                    options.Add(new InquiryElement("focus", Localization.OptionFocus, default(ImageIdentifier),
                        true, Localization.OptionFocusHint));
                }

                if (attributePoints > 0 && focusPoints > 0)
                {
                    options.Add(new InquiryElement("all", Localization.OptionAll, default(ImageIdentifier),
                        true, Localization.OptionAllHint));
                }

                if (reselectablePerks > 0)
                {
                    options.Add(new InquiryElement("perk_all", Localization.OptionPerkAll, default(ImageIdentifier),
                        true, Localization.OptionPerkAllHint));
                }

                if (invalidValues > 0)
                {
                    options.Add(new InquiryElement("repair", Localization.OptionRepair, default(ImageIdentifier),
                        true, Localization.OptionRepairHint));
                }

                var data = new MultiSelectionInquiryData(
                    Localization.InquiryTitle,
                    Localization.InquiryDescription,
                    options,
                    true,
                    1,
                    1,
                    Localization.Confirm,
                    Localization.Cancel,
                    selected => OnOptionSelected(screen, hero, selected),
                    null);

                MBInformationManager.ShowMultiSelectionInquiry(data, false, false);
            }
            catch (Exception exception)
            {
                Log.Error("Could not open the ReSpec inquiry.", exception);
                Message(Localization.Failed);
            }
        }

        private static void OnOptionSelected(ScreenBase screen, Hero hero, List<InquiryElement> selected)
        {
            try
            {
                var choice = selected?.FirstOrDefault()?.Identifier as string;
                if (string.IsNullOrEmpty(choice))
                {
                    return;
                }

                if (choice == "perk_all")
                {
                    ApplyPerkReset(screen, hero);
                    return;
                }

                if (choice == "repair")
                {
                    ApplyRepair(screen, hero);
                    return;
                }

                var refundAttributes = choice == "attributes" || choice == "all";
                var refundFocus = choice == "focus" || choice == "all";

                Apply(screen, hero, refundAttributes, refundFocus);
            }
            catch (Exception exception)
            {
                Log.Error("Re-spec failed.", exception);
                Message(Localization.Failed);
            }
        }

        /// <summary>
        /// Drops the unconfirmed point allocation of the hero being re-specced only.
        /// CharacterDeveloperVM.ExecuteReset() must not be used here: it resets every character
        /// in the panel, wiping allocations the player staged for other companions.
        /// </summary>
        private static void DiscardStagedChanges(ScreenBase screen, Hero hero)
        {
            var heroVm = GetDeveloperVm(screen)?.CurrentCharacter;
            if (heroVm != null && heroVm.Hero == hero && heroVm.IsThereAnyChanges())
            {
                heroVm.ResetChanges(true);
            }
        }
        private static void Apply(ScreenBase screen, Hero hero, bool refundAttributes, bool refundFocus)
        {
            DiscardStagedChanges(screen, hero);

            var result = RespecEngine.Apply(hero, refundAttributes, refundFocus);
            Log.Info($"Re-spec applied to {hero.Name}: -{result.RefundedAttributePoints} attribute, -{result.RefundedFocusPoints} focus points.");

            Refresh(screen, hero);

            Message(string.Format(Localization.Done, result.RefundedAttributePoints, result.RefundedFocusPoints));
        }

        private static void ApplyRepair(ScreenBase screen, Hero hero)
        {
            var fixes = RespecEngine.RepairInvalidValues(hero);
            Log.Info($"Repair applied to {hero.Name}: {fixes} invalid value(s) normalized.");
            Refresh(screen, hero);
            Message(string.Format(Localization.RepairDone, fixes));
        }

        private static void ApplyPerkReset(ScreenBase screen, Hero hero)
        {
            DiscardStagedChanges(screen, hero);

            var result = RespecEngine.ResetPerks(hero);
            Log.Info($"Perk reset applied to {hero.Name}: {result.Cleared} cleared, {result.Kept} kept (skill too low).");

            Refresh(screen, hero);

            Message(string.Format(Localization.PerksDone, result.Cleared, result.Kept));
        }

        /// <summary>
        /// Rebuilds the character page from the hero's current values. The vanilla page caches
        /// attribute values and the "original" unspent points when it is created, so both have
        /// to be reset before <see cref="CharacterDeveloperHeroItemVM"/> is reinitialised.
        /// </summary>
        private static void Refresh(ScreenBase screen, Hero hero)
        {
            try
            {
                var developerVm = GetDeveloperVm(screen);
                var heroVm = developerVm?.CurrentCharacter;
                if (heroVm == null || heroVm.Hero != hero)
                {
                    Log.Info("Screen is no longer showing the re-specced hero, skipping UI refresh.");
                    return;
                }

                var developer = hero.HeroDeveloper;
                SetBackingField(heroVm, "<OrgUnspentAttributePoints>k__BackingField", developer.UnspentAttributePoints);
                SetBackingField(heroVm, "<OrgUnspentFocusPoints>k__BackingField", developer.UnspentFocusPoints);
                heroVm.UnspentAttributePoints = developer.UnspentAttributePoints;
                heroVm.UnspentCharacterPoints = developer.UnspentFocusPoints;

                var initialize = typeof(CharacterDeveloperHeroItemVM).GetMethod("InitializeCharacter", InstanceAll, null, Type.EmptyTypes, null);
                if (initialize == null)
                {
                    Log.Error("CharacterDeveloperHeroItemVM.InitializeCharacter not found, UI refresh skipped.");
                    Message(Localization.RefreshFailed);
                    return;
                }

                initialize.Invoke(heroVm, null);
                heroVm.RefreshCharacterValues();
            }
            catch (Exception exception)
            {
                Log.Error("Could not refresh the character developer screen.", exception);
                Message(Localization.RefreshFailed);
            }
        }

        private static int CountRefundableAttributePoints(Hero hero)
        {
            var total = 0;
            foreach (var attribute in Attributes.All)
            {
                var value = hero.GetAttributeValue(attribute);
                if (value > 1)
                {
                    total += value - 1;
                }
            }

            return total;
        }

        private static int CountRefundableFocusPoints(Hero hero)
        {
            var developer = hero.HeroDeveloper;
            var total = 0;
            foreach (var skill in Skills.All)
            {
                var value = developer.GetFocus(skill);
                if (value > 0)
                {
                    total += value;
                }
            }

            return total;
        }

        private static int CountSelectedPerks(Hero hero)
        {
            var total = 0;
            foreach (var perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk))
                {
                    total++;
                }
            }

            return total;
        }

        /// <summary>
        /// Perks that would still be selectable after clearing (skill level meets the
        /// requirement). Only those may be cleared, otherwise they would be lost for good.
        /// </summary>
        private static int CountReselectablePerks(Hero hero)
        {
            var total = 0;
            foreach (var perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk) && perk.RequiredSkillValue <= hero.GetSkillValue(perk.Skill))
                {
                    total++;
                }
            }

            return total;
        }

        private static CharacterDeveloperVM GetDeveloperVm(ScreenBase screen)
        {
            try
            {
                if (!_dataSourceFieldResolved)
                {
                    _dataSourceFieldResolved = true;
                    _dataSourceField = typeof(GauntletCharacterDeveloperScreen).GetField("_dataSource", InstanceNonPublic);
                    if (_dataSourceField == null)
                    {
                        Log.Error("Field _dataSource not found on GauntletCharacterDeveloperScreen.");
                    }
                }

                return _dataSourceField?.GetValue(screen) as CharacterDeveloperVM;
            }
            catch (Exception exception)
            {
                Log.Error("Could not read the character developer view model.", exception);
                return null;
            }
        }

        private static void SetBackingField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, InstanceNonPublic);
            if (field == null)
            {
                Log.Error("Field " + fieldName + " not found on " + target.GetType().Name + ".");
                return;
            }

            field.SetValue(target, value);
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

