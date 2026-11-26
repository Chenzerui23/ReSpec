using System;
using System.Collections.Generic;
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
    /// </summary>
    internal static class RespecEngine
    {
        /// <summary>The first point of every attribute is the baseline given to every hero.</summary>
        private const int MinimumAttributeValue = 1;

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
                    if (current <= MinimumAttributeValue)
                    {
                        continue;
                    }

                    var refund = current - MinimumAttributeValue;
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
                    if (current <= 0)
                    {
                        continue;
                    }

                    developer.RemoveFocus(skill, current);
                    refundedFocus += current;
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
        /// re-select. Skill levels, attributes and focus points are not touched.
        /// </summary>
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
            var kept = 0;

            foreach (var perk in PerkObject.All)
            {
                if (!hero.GetPerkValue(perk))
                {
                    continue;
                }

                if (perk.RequiredSkillValue <= hero.GetSkillValue(perk.Skill))
                {
                    cleared++;
                }
                else
                {
                    keep.Add(perk);
                    kept++;
                }
            }

            if (cleared > 0)
            {
                // There is no public "unlearn one perk" API: clear everything, then put back the
                // perks that would not be selectable again.
                hero.ClearPerks();
                foreach (var perk in keep)
                {
                    developer.AddPerk(perk);
                }
            }

            return new PerkResetResult(cleared, kept);
        }
    }
}
