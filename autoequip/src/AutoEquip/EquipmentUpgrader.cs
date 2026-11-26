using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace AutoEquip
{
    internal sealed class UpgradeReport
    {
        internal int Weapons;
        internal int Armor;
        internal int Horses;
        internal int Harnesses;
        internal readonly List<string> Lines = new List<string>();

        internal int Total => Weapons + Armor + Horses + Harnesses;
    }

    /// <summary>
    /// Upgrades a hero's current equipment set from the party item roster.
    ///
    /// Rules:
    ///  * weapons: only replaced by an item of the SAME item type (a bow never replaces a sword),
    ///    and only when the new item scores higher;
    ///  * armor: replaced (or filled when the slot is empty) by the piece with the higher armor value;
    ///  * horse: only replaced when the hero already owns a horse - no hero is given a horse;
    ///  * harness: only touched when the hero has a horse.
    /// </summary>
    internal static class EquipmentUpgrader
    {
        private static readonly EquipmentIndex[] WeaponSlots =
        {
            EquipmentIndex.Weapon0, EquipmentIndex.Weapon1, EquipmentIndex.Weapon2,
            EquipmentIndex.Weapon3, EquipmentIndex.ExtraWeaponSlot
        };

        private static readonly EquipmentIndex[] ArmorSlots =
        {
            EquipmentIndex.Head, EquipmentIndex.Body, EquipmentIndex.Leg,
            EquipmentIndex.Gloves, EquipmentIndex.Cape
        };

        internal static UpgradeReport Upgrade(Hero hero, Equipment equipment, ItemRoster roster)
        {
            var report = new UpgradeReport();
            if (hero == null || equipment == null || roster == null)
            {
                return report;
            }

            foreach (var slot in WeaponSlots)
            {
                TryUpgradeWeapon(equipment, roster, slot, report);
            }

            foreach (var slot in ArmorSlots)
            {
                TryUpgradeArmor(equipment, roster, slot, report);
            }

            TryUpgradeHorse(equipment, roster, report);
            TryUpgradeHarness(equipment, roster, report);

            return report;
        }

        private static void TryUpgradeWeapon(Equipment equipment, ItemRoster roster, EquipmentIndex slot, UpgradeReport report)
        {
            var current = equipment.GetEquipmentFromSlot(slot);
            if (current.IsEmpty || current.Item == null)
            {
                // Same-type replacement only: never fill an empty weapon slot with a new weapon type.
                return;
            }

            var type = current.Item.Type;
            var currentScore = WeaponScore(current.Item);
            var best = FindBest(roster, equipment, slot, item => item.Type == type, WeaponScore, currentScore);
            if (best.Item == null)
            {
                return;
            }

            Swap(equipment, slot, roster, best, current);
            report.Weapons++;
            report.Lines.Add("weapon " + slot + ": " + Name(current) + " -> " + Name(best));
        }

        private static void TryUpgradeArmor(Equipment equipment, ItemRoster roster, EquipmentIndex slot, UpgradeReport report)
        {
            var current = equipment.GetEquipmentFromSlot(slot);
            var currentScore = current.IsEmpty || current.Item == null ? -1f : ArmorScore(current.Item, slot);
            var best = FindBest(roster, equipment, slot, item => item.ArmorComponent != null, item => ArmorScore(item, slot), currentScore);
            if (best.Item == null)
            {
                return;
            }

            Swap(equipment, slot, roster, best, current);
            report.Armor++;
            report.Lines.Add("armor " + slot + ": " + Name(current) + " -> " + Name(best));
        }

        private static void TryUpgradeHorse(Equipment equipment, ItemRoster roster, UpgradeReport report)
        {
            var current = equipment.GetEquipmentFromSlot(EquipmentIndex.Horse);
            if (current.IsEmpty || current.Item == null)
            {
                // Never hand a horse to a hero who does not have one.
                return;
            }

            var currentScore = HorseScore(current.Item);
            var best = FindBest(roster, equipment, EquipmentIndex.Horse,
                item => item.HorseComponent != null && item.HorseComponent.IsMount, HorseScore, currentScore);
            if (best.Item == null)
            {
                return;
            }

            Swap(equipment, EquipmentIndex.Horse, roster, best, current);
            report.Horses++;
            report.Lines.Add("horse: " + Name(current) + " -> " + Name(best));
        }

        private static void TryUpgradeHarness(Equipment equipment, ItemRoster roster, UpgradeReport report)
        {
            var horse = equipment.GetEquipmentFromSlot(EquipmentIndex.Horse);
            if (horse.IsEmpty || horse.Item == null)
            {
                return;
            }

            var current = equipment.GetEquipmentFromSlot(EquipmentIndex.HorseHarness);
            // The hero owns a horse, so an empty harness slot may be filled as well.
            var currentScore = current.IsEmpty || current.Item == null ? -1f : HarnessScore(current.Item);

            var best = FindBest(roster, equipment, EquipmentIndex.HorseHarness,
                item => item.ArmorComponent != null, HarnessScore, currentScore);
            if (best.Item == null)
            {
                return;
            }

            Swap(equipment, EquipmentIndex.HorseHarness, roster, best, current);
            report.Harnesses++;
            report.Lines.Add("harness: " + Name(current) + " -> " + Name(best));
        }

        private static EquipmentElement FindBest(
            ItemRoster roster,
            Equipment equipment,
            EquipmentIndex slot,
            Func<ItemObject, bool> filter,
            Func<ItemObject, float> score,
            float currentScore)
        {
            var best = default(EquipmentElement);
            var bestScore = currentScore;

            for (var i = 0; i < roster.Count; i++)
            {
                var rosterElement = roster.GetElementCopyAtIndex(i);
                if (rosterElement.Amount <= 0)
                {
                    continue;
                }

                var element = rosterElement.EquipmentElement;
                var item = element.Item;
                if (item == null || element.IsQuestItem || !filter(item))
                {
                    continue;
                }

                if (!Equipment.IsItemFitsToSlot(slot, item))
                {
                    continue;
                }

                var value = score(item);
                if (value <= bestScore + 0.01f)
                {
                    continue;
                }

                bestScore = value;
                best = element;
            }

            return best;
        }

        private static void Swap(Equipment equipment, EquipmentIndex slot, ItemRoster roster, EquipmentElement incoming, EquipmentElement outgoing)
        {
            if (incoming.Item == null || roster.GetItemNumber(incoming.Item) <= 0)
            {
                return;
            }

            roster.AddToCounts(incoming, -1);
            if (!outgoing.IsEmpty && outgoing.Item != null)
            {
                roster.AddToCounts(outgoing, 1);
            }

            equipment.AddEquipmentToSlotWithoutAgent(slot, incoming);
        }

        private static float WeaponScore(ItemObject item)
        {
            var weapon = item?.WeaponComponent?.PrimaryWeapon;
            if (weapon == null)
            {
                return 0f;
            }

            if (weapon.IsShield)
            {
                return weapon.BodyArmor * 3f + weapon.SwingDamage * 0.5f;
            }

            if (weapon.IsRangedWeapon)
            {
                return weapon.MissileDamage * 2f + weapon.Accuracy * 0.1f + weapon.MissileSpeed * 0.02f;
            }

            return Math.Max(weapon.SwingDamage, weapon.ThrustDamage) * 2f
                   + weapon.WeaponLength * 0.05f
                   + Math.Max(weapon.SwingSpeed, weapon.ThrustSpeed) * 0.1f;
        }

        private static float ArmorScore(ItemObject item, EquipmentIndex slot)
        {
            var armor = item?.ArmorComponent;
            if (armor == null)
            {
                return 0f;
            }

            switch (slot)
            {
                case EquipmentIndex.Head: return armor.HeadArmor;
                case EquipmentIndex.Body: return armor.BodyArmor;
                case EquipmentIndex.Leg: return armor.LegArmor;
                case EquipmentIndex.Gloves: return armor.ArmArmor;
                case EquipmentIndex.Cape: return armor.BodyArmor;
                default: return 0f;
            }
        }

        private static float HorseScore(ItemObject item)
        {
            var horse = item?.HorseComponent;
            if (horse == null)
            {
                return 0f;
            }

            return horse.Speed + horse.Maneuver + horse.ChargeDamage * 2f + horse.HitPoints * 0.1f;
        }

        private static float HarnessScore(ItemObject item)
        {
            var armor = item?.ArmorComponent;
            return armor == null ? 0f : armor.BodyArmor + armor.HeadArmor;
        }

        private static string Name(EquipmentElement element)
        {
            return element.Item?.Name?.ToString() ?? "(empty)";
        }
    }
}


