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
        /// Clears chosen perks so the player can pick them again. When <paramref name="onlySkill"/>
        /// is given only that skill's perks are cleared, otherwise every perk is reset.
        /// </summary>
        internal static int ResetPerks(Hero hero, SkillObject onlySkill)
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
            var removed = 0;
            foreach (var perk in PerkObject.All)
            {
                if (!hero.GetPerkValue(perk))
                {
                    continue;
                }

                if (onlySkill == null || perk.Skill == onlySkill)
                {
                    removed++;
                }
                else
                {
                    keep.Add(perk);
                }
            }

            if (removed == 0)
            {
                return 0;
            }

            // There is no public "unlearn one perk" API: clear everything, then put back the
            // perks that were not targeted.
            hero.ClearPerks();
            foreach (var perk in keep)
            {
                developer.AddPerk(perk);
            }

            return removed;
        }

        /// <summary>
        /// Skill levels are earned from XP, not bought with points, so "resetting skills" means
        /// setting every skill back to 0 and clearing the perks that were unlocked by them.
        /// </summary>
        internal static int ResetSkills(Hero hero, bool keepLevel, bool clearUnspentPoints)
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

            var previousLevel = hero.Level;
            var resetSkills = 0;
            foreach (var skill in Skills.All)
            {
                if (hero.GetSkillValue(skill) > 0)
                {
                    resetSkills++;
                }

                developer.SetInitialSkillLevel(skill, 0);
            }

            // Perks are unlocked by skill level; keeping them after a reset would leave the
            // character with bonuses it no longer qualifies for.
            hero.ClearPerks();

            // Level is derived from the total skill XP, so zeroing the skills also zeroes the
            // level. Re-grant the level (and its XP) unless the caller wants a full reset.
            var targetLevel = keepLevel ? previousLevel : 1;
            hero.Level = targetLevel;
            developer.SetInitialLevel(targetLevel);

            if (clearUnspentPoints)
            {
                developer.ClearUnspentPoints();
            }

            return resetSkills;
        }
    }
}

