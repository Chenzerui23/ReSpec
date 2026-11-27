// ReSpec harness: loads the real Bannerlord v1.5.7 assemblies plus the built ReSpec.dll,
// builds heroes in memory and runs the real re-spec code paths.
//
// usage: dotnet ReSpecHarness.dll "<game folder>" "<path to ReSpec.dll>"
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

internal static class Program
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static int _failures;
    private static Type _engine;
    private static MethodInfo _apply;
    private static MethodInfo _computeRefund;
    private static MethodInfo _canBeRepicked;
    private static List<SkillObject> _skills;
    private static List<PerkObject> _perks = new List<PerkObject>();

    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("usage: ReSpecHarness <game folder> <ReSpec.dll>");
            return 2;
        }

        var game = args[0];
        var client = Path.Combine(game, @"bin\Win64_Shipping_Client");
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            foreach (var dir in new[] { client, Path.Combine(game, @"Modules\SandBox\bin\Win64_Shipping_Client") })
            {
                var path = Path.Combine(dir, name.Name + ".dll");
                if (File.Exists(path))
                {
                    return context.LoadFromAssemblyPath(path);
                }
            }

            return null;
        };

        var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
        _engine = mod.GetType("ReSpec.RespecEngine", throwOnError: true);
        _apply = _engine.GetMethod("Apply", All);
        _computeRefund = _engine.GetMethod("ComputeRefund", All);
        _canBeRepicked = _engine.GetMethod("CanBeRepicked", All);

        Console.WriteLine("ReSpec.dll : " + mod.Location);

        Scenario("ComputeRefund", TestComputeRefund);
        Scenario("CanBeRepicked", TestCanBeRepicked);
        Scenario("Apply refunds bought attribute/focus points", TestApplyBaseline);
        Scenario("Apply is idempotent", TestApplyTwice);
        Scenario("Apply keeps perk-granted points out of the refund", TestPerkGrantedBonus);
        Scenario("Repair normalizes corrupted values", TestRepair);

        Console.WriteLine(_failures == 0 ? "RESULT: ALL PASSED" : "RESULT: " + _failures + " FAILED");
        return _failures == 0 ? 0 : 1;
    }

    private static void Scenario(string name, Func<string> body)
    {
        try
        {
            var detail = body();
            Console.WriteLine("PASS  " + name + "  | " + detail);
        }
        catch (Exception exception)
        {
            while (exception is TargetInvocationException && exception.InnerException != null)
            {
                exception = exception.InnerException;
            }

            _failures++;
            Console.WriteLine("FAIL  " + name + "  | " + exception.ToString());
        }
    }

    private static string TestComputeRefund()
    {
        Expect(2, Refund(3, 1, 0), "3-1-0");
        Expect(0, Refund(2, 1, 1), "2-1-1 (perk grants the point)");
        Expect(0, Refund(1, 1, 0), "1-1-0");
        Expect(0, Refund(0, 0, 1), "0-0-1 never negative");
        return "refund math ok";
    }

    private static string TestCanBeRepicked()
    {
        var perk = Bare<PerkObject>();
        Set(perk, "RequiredSkillValue", 50f);
        Expect(true, CanRepick(perk, 60), "skill 60 >= 50");
        Expect(false, CanRepick(perk, 40), "skill 40 < 50");
        Expect(false, CanRepick(null, 60), "null perk");
        return "perk eligibility ok";
    }

    private static string TestApplyBaseline()
    {
        var hero = BuildHero(vigor: 3, control: 2, oneHandedFocus: 2, twoHandedFocus: 3);
        var result = _apply.Invoke(null, new object[] { hero, true, true });

        var attributes = (PropertyOwner<CharacterAttribute>)Get(hero, "_characterAttributes");
        var developer = hero.HeroDeveloper;
        var skills = _skills;
        var focuses = (PropertyOwner<SkillObject>)Get(developer, "_newFocuses");

        Expect(1, attributes.GetPropertyValue(Attribute(0)), "vigor -> 1");
        Expect(1, attributes.GetPropertyValue(Attribute(1)), "control -> 1");
        Expect(3, developer.UnspentAttributePoints, "unspent attribute points");
        Expect(0, focuses.GetPropertyValue(skills[0]), "one-handed focus -> 0");
        Expect(0, focuses.GetPropertyValue(skills[1]), "two-handed focus -> 0");
        Expect(5, developer.UnspentFocusPoints, "unspent focus points");

        var refundedAttributes = (int)GetMember(result, "RefundedAttributePoints");
        var refundedFocus = (int)GetMember(result, "RefundedFocusPoints");
        Expect(3, refundedAttributes, "refunded attribute points");
        Expect(5, refundedFocus, "refunded focus points");
        return "attributes 3/2 -> 1/1, focus 2/3 -> 0/0, pools 3/5";
    }

    private static string TestApplyTwice()
    {
        var hero = BuildHero(vigor: 2, control: 1, oneHandedFocus: 1, twoHandedFocus: 0);
        _apply.Invoke(null, new object[] { hero, true, true });
        var second = _apply.Invoke(null, new object[] { hero, true, true });

        Expect(0, (int)GetMember(second, "RefundedAttributePoints"), "second attribute refund");
        Expect(0, (int)GetMember(second, "RefundedFocusPoints"), "second focus refund");
        Expect(1, hero.HeroDeveloper.UnspentAttributePoints, "pool unchanged on second click");
        Expect(1, hero.HeroDeveloper.UnspentFocusPoints, "focus pool unchanged");
        return "second click refunds nothing";
    }

    private static void AddPerk(Hero hero, string stringId)
    {
        var perk = Bare<PerkObject>();
        Set(perk, "StringId", stringId);
        Set(perk, "RequiredSkillValue", 0f);
        _perks.Add(perk);
        Set(Campaign.Current, "AllPerks", new MBReadOnlyList<PerkObject>(_perks));
        var owner = (PropertyOwner<PerkObject>)Get(hero, "_heroPerks");
        owner.SetPropertyValue(perk, 1);
    }

    private static string TestPerkGrantedBonus()
    {
        var hero = BuildHero(vigor: 3, control: 1, oneHandedFocus: 2, twoHandedFocus: 0);
        AddPerk(hero, "VigorousSmith");
        AddPerk(hero, "WeaponMasterSmith");

        Console.WriteLine("   [debug] PerkObject.All=" + PerkObject.All.Count + " selected=" + hero.GetPerkValue(_perks[0]));
        var result = _apply.Invoke(null, new object[] { hero, true, true });
        var attributes = (PropertyOwner<CharacterAttribute>)Get(hero, "_characterAttributes");
        var focuses = (PropertyOwner<SkillObject>)Get(hero.HeroDeveloper, "_newFocuses");

        Expect(1, (int)GetMember(result, "RefundedAttributePoints"), "only the bought vigor point is refunded");
        Expect(2, attributes.GetPropertyValue(Attribute(0)), "vigor keeps the perk-granted point (3 -> 2)");
        Expect(1, hero.HeroDeveloper.UnspentAttributePoints, "unspent attributes");

        Expect(1, (int)GetMember(result, "RefundedFocusPoints"), "only the bought focus point is refunded");
        Expect(1, focuses.GetPropertyValue(_skills[0]), "one-handed keeps the perk point (2 -> 1)");
        Expect(1, hero.HeroDeveloper.UnspentFocusPoints, "unspent focus");
        return "perk-granted points stay with the stat, no double deduction";
    }
    private static string TestRepair()
    {
        var hero = BuildHero(vigor: 0, control: 1, oneHandedFocus: -2, twoHandedFocus: 0);
        var repair = _engine.GetMethod("RepairInvalidValues", All);
        var count = _engine.GetMethod("CountInvalidValues", All).Invoke(null, new object[] { hero });
        Expect(2, (int)count, "invalid values detected");

        var fixes = (int)repair.Invoke(null, new object[] { hero });
        var attributes = (PropertyOwner<CharacterAttribute>)Get(hero, "_characterAttributes");
        var focuses = (PropertyOwner<SkillObject>)Get(hero.HeroDeveloper, "_newFocuses");

        Expect(2, fixes, "two values repaired");
        Expect(1, attributes.GetPropertyValue(Attribute(0)), "vigor 0 -> 1");
        Expect(0, focuses.GetPropertyValue(_skills[0]), "focus -2 -> 0");
        return "attributes and negative focus repaired";
    }
    // ---------------------------------------------------------------- helpers

    private static Hero BuildHero(int vigor, int control, int oneHandedFocus, int twoHandedFocus)
    {
        var attributeIds = new[] { "vigor", "control", "endurance", "cunning", "social", "intelligence" };
        var attributes = attributeIds.Select(id =>
        {
            var attribute = Bare<CharacterAttribute>();
            Set(attribute, "StringId", id);
            return attribute;
        }).ToList();

        var skills = new List<SkillObject>();
        foreach (var id in new[] { "OneHanded", "TwoHanded" })
        {
            var skill = Bare<SkillObject>();
            Set(skill, "StringId", id);
            skills.Add(skill);
        }

        var campaign = Bare<Campaign>();
        Set(campaign, "AllCharacterAttributes", new MBReadOnlyList<CharacterAttribute>(attributes));
        Set(campaign, "AllSkills", new MBReadOnlyList<SkillObject>(skills));
        _perks = new List<PerkObject>();
        Set(campaign, "AllPerks", new MBReadOnlyList<PerkObject>(_perks));
        var model = Bare<DefaultCharacterDevelopmentModel>();
        var models = Bare<GameModels>();
        Set(models, "CharacterDevelopmentModel", model);
        Set(campaign, "_gameModels", models);
        typeof(Campaign).GetProperty("Current", All).SetValue(null, campaign);

        var hero = Bare<Hero>();
        Set(hero, "_name", new TextObject("Harness Hero"));
        Set(hero, "_heroPerks", new PropertyOwner<PerkObject>());
        Set(hero, "_heroSkills", new PropertyOwner<SkillObject>());
        _skills = skills;

        var owner = new PropertyOwner<CharacterAttribute>();
        owner.SetPropertyValue(attributes[0], vigor);
        owner.SetPropertyValue(attributes[1], control);
        for (var i = 2; i < attributes.Count; i++)
        {
            owner.SetPropertyValue(attributes[i], 1);
        }

        Set(hero, "_characterAttributes", owner);

        var developer = Bare<HeroDeveloper>();
        Set(developer, "Hero", hero);
        Set(developer, "_skillXps", new Dictionary<PropertyObject, float>());
        var focuses = new PropertyOwner<SkillObject>();
        if (oneHandedFocus != 0)
        {
            focuses.SetPropertyValue(skills[0], oneHandedFocus);
        }

        if (twoHandedFocus != 0)
        {
            focuses.SetPropertyValue(skills[1], twoHandedFocus);
        }

        Set(developer, "_newFocuses", focuses);
        Set(developer, "UnspentAttributePoints", 0);
        Set(developer, "UnspentFocusPoints", 0);
        Set(hero, "_heroDeveloper", developer);

        return hero;
    }

    private static CharacterAttribute Attribute(int index)
    {
        var list = (MBReadOnlyList<CharacterAttribute>)typeof(Campaign)
            .GetProperty("AllCharacterAttributes", All)
            .GetValue(Campaign.Current);
        return list[index];
    }

    private static T Bare<T>()
    {
        return (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    }

    private static void Set(object target, string member, object value)
    {
        var type = target.GetType();
        var field = type.GetField(member, All) ?? type.GetField("<" + member + ">k__BackingField", All);
        if (field != null)
        {
            field.SetValue(target, value);
            return;
        }

        var property = type.GetProperty(member, All);
        if (property?.SetMethod != null)
        {
            property.SetValue(target, value);
            return;
        }

        throw new MissingMemberException(type.FullName, member);
    }

    private static object Get(object target, string member)
    {
        var type = target.GetType();
        var field = type.GetField(member, All) ?? type.GetField("<" + member + ">k__BackingField", All);
        if (field != null)
        {
            return field.GetValue(target);
        }

        return type.GetProperty(member, All).GetValue(target);
    }

    private static object GetMember(object target, string member)
    {
        return target.GetType().GetProperty(member, All).GetValue(target);
    }

    private static int Refund(int current, int minimum, int perkBonus)
    {
        return (int)_computeRefund.Invoke(null, new object[] { current, minimum, perkBonus });
    }

    private static bool CanRepick(PerkObject perk, int skill)
    {
        return (bool)_canBeRepicked.Invoke(null, new object[] { perk, skill });
    }

    private static void Expect<T>(T expected, T actual, string what)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Exception($"{what}: expected {expected}, got {actual}");
        }
    }
}








