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

        /// <summary>True while the character screen is on top; used to skip work elsewhere.</summary>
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

                Message(Localization.ReadyHint);
            }
            catch (Exception exception)
            {
                Log.Error("Could not attach the ReSpec layer.", exception);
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
                var trainableSkills = CountTrainableSkills(hero);
                var currentSkill = developerVm?.CurrentCharacter?.CurrentSkill?.Skill;
                var currentPerks = CountSelectedPerks(hero, currentSkill);
                var allPerks = CountSelectedPerks(hero, null);

                if (attributePoints == 0 && focusPoints == 0 && trainableSkills == 0 && currentPerks == 0 && allPerks == 0)
                {
                    Message(Localization.NoPoints);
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

                if (trainableSkills > 0)
                {
                    options.Add(new InquiryElement("skills", Localization.OptionSkills, default(ImageIdentifier),
                        true, Localization.OptionSkillsHint));
                }


                if (currentPerks > 0)
                {
                    options.Add(new InquiryElement("perk_current", Localization.OptionPerkCurrent, default(ImageIdentifier),
                        true, Localization.OptionPerkCurrentHint));
                }

                if (allPerks > 0)
                {
                    options.Add(new InquiryElement("perk_all", Localization.OptionPerkAll, default(ImageIdentifier),
                        true, Localization.OptionPerkAllHint));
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

                if (choice == "skills")
                {
                    ApplySkillsReset(screen, hero);
                    return;
                }

                if (choice == "perk_current" || choice == "perk_all")
                {
                    ApplyPerkReset(screen, hero, choice == "perk_all");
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

        private static void Apply(ScreenBase screen, Hero hero, bool refundAttributes, bool refundFocus)
        {
            var developerVm = GetDeveloperVm(screen);

            // Drop any point allocation the player staged but did not confirm, otherwise the
            // staged values would be applied on top of the re-spec when the screen is closed.
            if (developerVm != null && developerVm.IsThereAnyChanges())
            {
                developerVm.ExecuteReset();
            }

            var result = RespecEngine.Apply(hero, refundAttributes, refundFocus);
            Log.Info($"Re-spec applied to {hero.Name}: -{result.RefundedAttributePoints} attribute, -{result.RefundedFocusPoints} focus points.");

            Refresh(screen, hero);

            Message(string.Format(Localization.Done, result.RefundedAttributePoints, result.RefundedFocusPoints));
        }

        private static void ApplyPerkReset(ScreenBase screen, Hero hero, bool allSkills)
        {
            var developerVm = GetDeveloperVm(screen);
            if (developerVm != null && developerVm.IsThereAnyChanges())
            {
                developerVm.ExecuteReset();
            }

            var skill = allSkills ? null : developerVm?.CurrentCharacter?.CurrentSkill?.Skill;
            var removed = RespecEngine.ResetPerks(hero, skill);
            Log.Info($"Perk reset applied to {hero.Name}: {removed} perks cleared (scope: {(allSkills ? "all" : skill?.StringId ?? "none")}).");

            Refresh(screen, hero);

            Message(string.Format(Localization.PerksDone, removed));
        }

        private static void ApplySkillsReset(ScreenBase screen, Hero hero)
        {
            var developerVm = GetDeveloperVm(screen);
            if (developerVm != null && developerVm.IsThereAnyChanges())
            {
                developerVm.ExecuteReset();
            }

            var count = RespecEngine.ResetSkills(hero, keepLevel: ReSpecConfig.SkillResetKeepsLevel, clearUnspentPoints: ReSpecConfig.SkillResetClearsUnspentPoints);
            Log.Info($"Skill reset applied to {hero.Name}: {count} skills zeroed, level {hero.Level}.");

            Refresh(screen, hero);

            Message(string.Format(Localization.SkillsDone, count, hero.Level));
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

        private static int CountSelectedPerks(Hero hero, SkillObject onlySkill)
        {
            var total = 0;
            foreach (var perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk) && (onlySkill == null || perk.Skill == onlySkill))
                {
                    total++;
                }
            }

            return total;
        }

        private static int CountTrainableSkills(Hero hero)
        {
            var total = 0;
            foreach (var skill in Skills.All)
            {
                if (hero.GetSkillValue(skill) > 0)
                {
                    total++;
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


