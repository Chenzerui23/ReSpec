namespace ReSpec
{
    /// <summary>
    /// All player facing text. The mod ships bilingual labels so it is readable on both the
    /// Chinese and the international Workshop pages without a language file.
    /// </summary>
    internal static class Localization
    {
        internal const string ButtonText = "洗点 ReSpec";

        internal const string InquiryTitle = "洗点 ReSpec";

        internal const string InquiryDescription =
            "把已经分配出去的属性点 / 专精点全部退回，重新加点。\n" +
            "技能等级、专精效果与特质不会改变。\n\n" +
            "Refund every spent attribute and focus point. Skill levels, perks and traits are kept.";

        internal const string OptionAttributes = "只洗属性点 Attributes only";
        internal const string OptionFocus = "只洗专精点 Focus only";
        internal const string OptionAll = "属性点 + 专精点 Everything";
        internal const string OptionSkills = "重置技能等级 Skill levels reset";
        internal const string OptionPerkCurrent = "重选当前技能专长 Re-pick perks (this skill)";
        internal const string OptionPerkAll = "重选全部技能专长 Re-pick all perks";

        internal const string OptionPerkCurrentHint = "清掉当前查看的技能已选专长，档位会重新变成可选，可以重新挑。";
        internal const string OptionPerkAllHint = "清掉所有技能已选的专长，全部重新挑一遍。";

        internal const string OptionSkillsHint =
            "所有技能等级清零、已选专精全部清除，等级与经验保留（可在 config.xml 改为回到 1 级）。属性点/专精点不返还，需要重新练。不可撤销！";

        internal const string OptionAttributesHint = "所有属性回到 1，返还全部已分配的属性点。";
        internal const string OptionFocusHint = "所有技能专精清零，返还全部已分配的专精点。";
        internal const string OptionAllHint = "属性点与专精点一起返还。";

        internal const string Confirm = "确认 Confirm";
        internal const string Cancel = "取消 Cancel";

        internal const string NoPoints = "当前角色没有可返还的点数。 (No points to refund.)";
        internal const string ReadyHint = "ReSpec 已就绪：点右下角「洗点」或按 F8。(ReSpec ready: button at bottom-right or press F8.)";        internal const string NoHero = "没有找到当前查看的角色。 (No character selected.)";
        internal const string CompanionBlocked = "配置里关闭了同伴洗点，请切换到主角。(Companions are disabled in config.xml.)";
        internal const string Done = "洗点完成：返还 {0} 属性点、{1} 专精点。 (Refunded {0} attribute / {1} focus points.)";
        internal const string SkillsDone = "技能已重置：{0} 项技能归零、专精清除，当前等级 {1}。(Skills reset: {0} skills zeroed, perks cleared, level {1}.)";
        internal const string PerksDone = "已清掉 {0} 个专长，回到角色界面即可重新选择。(Cleared {0} perks - pick them again.)";
        internal const string Failed = "洗点失败，详情见 Logs\\ReSpec.log。 (ReSpec failed, see Logs\\ReSpec.log.)";
        internal const string RefreshFailed = "洗点已生效，但界面刷新失败，请重新打开角色界面。 (Applied, but the UI refresh failed - reopen the character screen.)";
    }
}
