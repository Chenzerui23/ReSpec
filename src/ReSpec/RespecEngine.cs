using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.Core;

namespace ReSpec
{
    internal readonly struct RespecResult
    {
        internal RespecResult(int refundedAttributePoints, int refundedFocusPoints)
        {
            RefundedAttributePoints = refundedAttributePoints;
            RefundedFocusPoints = refundedFocusPoints;
        }

        internal int RefundedAttributePoints { get; }

        internal int RefundedFocusPoints { get; }
    }

    internal readonly struct PerkResetResult
    {
        internal PerkResetResult(int cleared, int kept)
        {
            Cleared = cleared;
            Kept = kept;
        }

        internal int Cleared { get; }

        /// <summary>Perks that were kept because the skill level is too low to pick them again.</summary>
        internal int Kept { get; }
    }

    /// <summary>
    /// Pure re-spec logic: move every spent attribute / focus point back into the hero's
    /// unspent pools. Skill levels, perks and traits are intentionally left untouched.
    ///
    /// A few perks (VigorousSmith, StrongSmith, EnduringSmith, WeaponMasterSmith, Durable,
    /// Steady, Strong) permanently grant +1 attribute or +1 focus when picked. The game removes
    /// those points again when the perk is cleared, so they must never be refunded as if the
    /// player had bought them - otherwise clearing the perk afterwards subtracts them twice.
    /// </summary>
    internal static class RespecEngine
    {
        /// <summary>The first point of every attribute is the baseline given to every hero.</summary>
        private const int MinimumAttributeValue = 1;

        /// <summary>Perk StringIds that permanently grant +1 attribute when picked.</summary>
        private static readonly Dictionary<string, string[]> AttributeBonusByPerk =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "VigorousSmith", new[] { "vigor" } },
                { "AthleticsStrong", new[] { "vigor" } },
                { "StrongSmith", new[] { "control" } },
                { "AthleticsSteady", new[] { "control" } },
                { "EnduringSmith", new[] { "endurance" } },
                { "AthleticsDurable", new[] { "endurance" } },
            };

        /// <summary>Perk StringIds that permanently grant +1 focus to the listed skills.</summary>
        private static readonly Dictionary<string, string[]> FocusBonusByPerk =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "WeaponMasterSmith", new[] { "OneHanded", "TwoHanded" } },
            };


        internal static int ComputeRefund(int currentValue, int minimumValue, int perkGrantedBonus)
        {
            return Math.Max(0, currentValue - minimumValue - perkGrantedBonus);
        }

        /// <summary>
        /// A perk can only be re-picked when the hero's skill still meets its requirement.
        /// </summary>
        internal static bool CanBeRepicked(PerkObject perk, int currentSkillValue)
        {
            return perk != null && perk.RequiredSkillValue <= currentSkillValue;
        }

        internal static RespecResult Apply(Hero hero, bool refundAttributes, bool refundFocus)
        {
            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            var developer = hero.HeroDeveloper;
            if (developer == null)
            {
                throw new InvalidOperationException("Hero '" + hero.Name + "' has no HeroDeveloper.");
            }

            var refundedAttributes = 0;
            var refundedFocus = 0;

            if (refundAttributes)
            {
                foreach (var attribute in Attributes.All)
                {
                    var current = hero.GetAttributeValue(attribute);
                    var perkBonus = PerkBonusForAttribute(hero, attribute);
                    var refund = ComputeRefund(current, MinimumAttributeValue, perkBonus);
                    if (refund <= 0)
                    {
                        continue;
                    }

                    developer.RemoveAttribute(attribute, refund);
                    refundedAttributes += refund;
                }

                if (refundedAttributes > 0)
                {
                    developer.UnspentAttributePoints += refundedAttributes;
                }
            }

            if (refundFocus)
            {
                foreach (var skill in Skills.All)
                {
                    var current = developer.GetFocus(skill);
                    var perkBonus = PerkBonusForSkill(hero, skill);
                    var refund = ComputeRefund(current, 0, perkBonus);
                    if (refund <= 0)
                    {
                        continue;
                    }

                    developer.RemoveFocus(skill, refund);
                    refundedFocus += refund;
                }

                if (refundedFocus > 0)
                {
                    developer.UnspentFocusPoints += refundedFocus;
                }
            }

            return new RespecResult(refundedAttributes, refundedFocus);
        }

        /// <summary>
        /// Clears the perks that can be picked again (skill level still meets the requirement)
        /// and keeps the rest, so a reset can never permanently lose a perk the hero cannot
        /// re-select. Permanent bonuses of kept perks are re-applied, because Hero.ClearPerks()
        /// removes them for every perk it touches.
        /// </summary>
        /// <summary>
        /// Counts values the double-deduction bug could have corrupted: attributes below the
        /// baseline, negative focus, negative unspent pools.
        /// </summary>
        internal static int CountInvalidValues(Hero hero)
        {
            if (hero?.HeroDeveloper == null)
            {
                return 0;
            }

            var invalid = 0;
            foreach (var attribute in Attributes.All)
            {
                if (hero.GetAttributeValue(attribute) < MinimumAttributeValue)
                {
                    invalid++;
                }
            }

            foreach (var skill in Skills.All)
            {
                if (hero.HeroDeveloper.GetFocus(skill) < 0)
                {
                    invalid++;
                }
            }

            if (hero.HeroDeveloper.UnspentAttributePoints < 0 || hero.HeroDeveloper.UnspentFocusPoints < 0)
            {
                invalid++;
            }

            return invalid;
        }

        /// <summary>
        /// Repairs the values above without charging the hero any points. Perk choices that were
        /// already cleared cannot be restored automatically; the player re-picks them in the
        /// character screen.
        /// </summary>
        internal static int RepairInvalidValues(Hero hero)
        {
            if (hero?.HeroDeveloper == null)
            {
                return 0;
            }

            var developer = hero.HeroDeveloper;
            var fixes = 0;

            foreach (var attribute in Attributes.All)
            {
                var value = hero.GetAttributeValue(attribute);
                if (value < MinimumAttributeValue)
                {
                    developer.AddAttribute(attribute, MinimumAttributeValue - value, checkUnspentPoints: false);
                    fixes++;
                }
            }

            foreach (var skill in Skills.All)
            {
                var focus = developer.GetFocus(skill);
                if (focus < 0)
                {
                    developer.AddFocus(skill, -focus, checkUnspentFocusPoints: false);
                    fixes++;
                }
            }

            if (developer.UnspentAttributePoints < 0)
            {
                developer.UnspentAttributePoints = 0;
                fixes++;
            }

            if (developer.UnspentFocusPoints < 0)
            {
                developer.UnspentFocusPoints = 0;
                fixes++;
            }

            return fixes;
        }
        internal static PerkResetResult ResetPerks(Hero hero)
        {
            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            var developer = hero.HeroDeveloper;
            if (developer == null)
            {
                throw new InvalidOperationException("Hero '" + hero.Name + "' has no HeroDeveloper.");
            }

            var keep = new List<PerkObject>();
            var cleared = 0;

            foreach (var perk in PerkObject.All)
            {
                if (!hero.GetPerkValue(perk))
                {
                    continue;
                }

                if (CanBeRepicked(perk, hero.GetSkillValue(perk.Skill)))
                {
                    cleared++;
                }
                else
                {
                    keep.Add(perk);
                }
            }

            if (cleared > 0)
            {
                // There is no public "unlearn one perk" API: clear everything, then put back the
                // perks that would not be selectable again...
                hero.ClearPerks();
                foreach (var perk in keep)
                {
                    developer.AddPerk(perk);
                }

                // ...and restore the permanent attribute/focus bonuses those kept perks granted,
                // since Hero.ClearPerks() stripped them.
                foreach (var perk in keep)
                {
                    RestorePermanentBonuses(developer, perk);
                }
            }

            return new PerkResetResult(cleared, keep.Count);
        }

        private static void RestorePermanentBonuses(HeroDeveloper developer, PerkObject perk)
        {
            if (perk == null)
            {
                return;
            }

            if (AttributeBonusByPerk.TryGetValue(perk.StringId ?? string.Empty, out var attributeIds))
            {
                foreach (var attributeId in attributeIds)
                {
                    var attribute = FindAttribute(attributeId);
                    if (attribute != null)
                    {
                        developer.AddAttribute(attribute, 1, checkUnspentPoints: false);
                    }
                }
            }

            if (FocusBonusByPerk.TryGetValue(perk.StringId ?? string.Empty, out var skillIds))
            {
                foreach (var skillId in skillIds)
                {
                    var skill = FindSkill(skillId);
                    if (skill != null)
                    {
                        developer.AddFocus(skill, 1, checkUnspentFocusPoints: false);
                    }
                }
            }
        }

        private static int PerkBonusForAttribute(Hero hero, CharacterAttribute attribute)
        {
            var attributeId = attribute?.StringId;
            if (string.IsNullOrEmpty(attributeId))
            {
                return 0;
            }

            var total = 0;
            foreach (var perk in PerkObject.All)
            {
                if (!hero.GetPerkValue(perk))
                {
                    continue;
                }

                if (AttributeBonusByPerk.TryGetValue(perk.StringId ?? string.Empty, out var ids) && ids.Any(id => string.Equals(id, attributeId, StringComparison.OrdinalIgnoreCase)))
                {
                    total++;
                }
            }

            return total;
        }

        private static int PerkBonusForSkill(Hero hero, SkillObject skill)
        {
            var skillId = skill?.StringId;
            if (string.IsNullOrEmpty(skillId))
            {
                return 0;
            }

            var total = 0;
            foreach (var perk in PerkObject.All)
            {
                if (!hero.GetPerkValue(perk))
                {
                    continue;
                }

                if (FocusBonusByPerk.TryGetValue(perk.StringId ?? string.Empty, out var ids) && ids.Any(id => string.Equals(id, skillId, StringComparison.OrdinalIgnoreCase)))
                {
                    total++;
                }
            }

            return total;
        }

        private static CharacterAttribute FindAttribute(string id)
        {
            foreach (var attribute in Attributes.All)
            {
                if (attribute.StringId == id)
                {
                    return attribute;
                }
            }

            return null;
        }

        private static SkillObject FindSkill(string id)
        {
            foreach (var skill in Skills.All)
            {
                if (skill.StringId == id)
                {
                    return skill;
                }
            }

            return null;
        }
    }
}

