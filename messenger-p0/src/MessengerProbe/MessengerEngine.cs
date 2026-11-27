using System;
using TaleWorlds.CampaignSystem;

namespace MessengerProbe
{
    /// <summary>
    /// Pure messenger rules: cost, travel time and the "cannot talk right now" checks.
    /// Kept free of UI so it can be exercised in a harness without the game running.
    /// </summary>
    internal static class MessengerEngine
    {
        internal const int BaseCost = 150;
        internal const int CostPerFiftyDistance = 80;
        internal const int MinimumCost = 100;
        internal const float DistancePerDay = 200f;
        internal const int MaximumDays = 12;

        /// <summary>Cost of sending a messenger. Distance is in campaign map units.</summary>
        internal static int ComputeCost(float distance, int relation, bool isRuler, bool isClanLeader, bool atWar)
        {
            var raw = BaseCost + (distance / 50f) * CostPerFiftyDistance;

            if (isRuler)
            {
                raw *= 3f;
            }
            else if (isClanLeader)
            {
                raw *= 1.5f;
            }

            if (atWar)
            {
                raw *= 2f;
            }

            if (relation > 0)
            {
                var discount = Math.Min(0.25f, relation * 0.01f);
                raw *= 1f - discount;
            }

            return Math.Max(MinimumCost, (int)Math.Ceiling(raw));
        }

        /// <summary>Travel time in days.</summary>
        internal static int ComputeDays(float distance, bool atWar)
        {
            var days = 1 + (int)Math.Floor(distance / DistancePerDay);
            if (atWar)
            {
                days++;
            }

            return Math.Min(MaximumDays, days);
        }

        /// <summary>
        /// Returns null when the hero can be reached right now, otherwise a short reason key:
        /// "dead", "prisoner", "battle", "siege", "no_party".
        /// </summary>
        internal static string GetFailureReason(Hero hero)
        {
            if (hero == null || hero.IsDead)
            {
                return "dead";
            }

            if (hero.IsPrisoner)
            {
                return "prisoner";
            }

            var party = hero.PartyBelongedTo;
            if (party == null)
            {
                return "no_party";
            }

            if (party.MapEvent != null)
            {
                return "battle";
            }

            var settlement = party.CurrentSettlement;
            if (settlement != null && settlement.IsUnderSiege)
            {
                return "siege";
            }

            return null;
        }
    }
}
