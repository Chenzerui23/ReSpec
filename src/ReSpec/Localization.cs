namespace ReSpec
{
    /// <summary>
    /// All player facing text. The mod ships bilingual labels so it is readable on both the
    /// Chinese and the international Workshop pages without a language file.
    /// </summary>
    internal static class Localization
    {
        internal const string ButtonText = "洗点 ReSpec";
        internal const string RenameButtonText = "改名 Rename";
        internal const string RenameTitle = "重命名角色 Rename character";
        internal const string RenamePrompt = "输入新的名字（1-32 个字符）：";
        internal const string RenameDone = "已改名为 {0}。";


        internal const string InquiryTitle = "洗点 ReSpec";

        internal const string InquiryDescription =
            "洗属性点 / 专精点会把点数退回「未分配」，可以直接重新加；\n" +
            "重选专长会清掉已选专长，回到界面重新挑。\n" +
            "技能等级、技能经验、特质不受影响。\n\n" +
            "Refund attribute/focus points, or clear perks so you can pick them again.";

        internal const string OptionAttributes = "只洗属性点 Attributes only";
        internal const string OptionFocus = "只洗专精点 Focus only";
        internal const string OptionAll = "属性点 + 专精点 Attributes + focus";
        internal const string OptionPerkAll = "重选全部技能专长 Re-pick all perks";

        internal const string OptionAttributesHint = "所有属性回到 1，返还全部已分配的属性点。";
        internal const string OptionFocusHint = "所有技能专精清零，返还全部已分配的专精点。";
        internal const string OptionAllHint = "属性点与专精点一起返还。";
        internal const string OptionPerkAllHint = "清掉能重新选的专长；技能等级不够、清掉就选不回来的专长会保留。";

        internal const string Confirm = "确认 Confirm";
        internal const string Cancel = "取消 Cancel";

        internal const string NoPoints = "当前角色没有可洗的点数或专长。 (Nothing to reset.)";
        internal const string NoHero = "没有找到当前查看的角色。 (No character selected.)";
        internal const string CompanionBlocked = "配置里关闭了同伴洗点，请切换到主角。(Companions are disabled in config.xml.)";
        internal const string Done = "洗点完成：返还 {0} 属性点、{1} 专精点。 (Refunded {0} attribute / {1} focus points.)";
        internal const string OptionRepair = "修复异常数值 Repair invalid values";
        internal const string OptionRepairHint =
            "检测到属性低于 1 或专精为负数（旧版洗点 bug 造成），点此项可免费校准回正常值。已清掉的专长无法自动恢复，请回界面重选。";
        internal const string RepairDone = "已修复 {0} 处异常数值。(Repaired {0} invalid value(s).)";
        internal const string PerksDone = "已清掉 {0} 个专长，{1} 个因技能等级不足已保留。 (Cleared {0} perks, kept {1} that cannot be re-picked yet.)";
        internal const string SkillLevelTooLow = "已选专长对应的技能等级都不够，清掉就选不回来了，所以没有可重选的专长。先练级再来。(Skill level too low to re-pick any perk.)";
        internal const string Failed = "洗点失败，详情见 Logs\\ReSpec.log。 (ReSpec failed, see Logs\\ReSpec.log.)";
        internal const string RefreshFailed = "洗点已生效，但界面刷新失败，请重新打开角色界面。 (Applied, but the UI refresh failed - reopen the character screen.)";
    }
}
