using System;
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
        /// Clears every chosen perk so the player can pick them again. Skill levels, skill XP,
        /// attributes and focus points are not touched.
        /// </summary>
        internal static int ResetPerks(Hero hero)
        {
            if (hero == null)
            {
                throw new ArgumentNullException(nameof(hero));
            }

            var removed = 0;
            foreach (var perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk))
                {
                    removed++;
                }
            }

            if (removed > 0)
            {
                // There is no public "unlearn one perk" API; clearing all of them is exactly
                // what "pick them again" needs.
                hero.ClearPerks();
            }

            return removed;
        }
    }
}
