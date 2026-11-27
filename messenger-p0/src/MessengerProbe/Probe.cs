using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;

namespace MessengerProbe
{
    /// <summary>
    /// P0 feasibility probe: open a vanilla map conversation with a lord whose party is far away.
    /// Press F11 on the campaign map. Results go to Logs\MessengerProbe.log.
    /// </summary>
    public class SubModule : TaleWorlds.MountAndBlade.MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Log.Info("MessengerProbe loaded. Press F11 on the campaign map to test a remote conversation.");
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);

            try
            {
                if (!Input.IsKeyPressed(InputKey.F11))
                {
                    return;
                }

                RunProbe();
            }
            catch (Exception exception)
            {
                Log.Error("Probe crashed.", exception);
            }
        }

        private static void RunProbe()
        {
            if (Campaign.Current == null || Hero.MainHero == null || MobileParty.MainParty == null)
            {
                Log.Info("Probe: not in a campaign.");
                return;
            }

            if (!(Game.Current.GameStateManager.ActiveState is MapState))
            {
                Log.Info("Probe: active state is " + Game.Current.GameStateManager.ActiveState?.GetType().Name + ", need MapState.");
                return;
            }

            var playerPosition = MobileParty.MainParty.Position;
            var candidates = new List<(Hero Hero, float Distance)>();

            foreach (var hero in Hero.AllAliveHeroes)
            {
                if (hero == null || hero == Hero.MainHero || !hero.HasMet || !hero.IsLord)
                {
                    continue;
                }

                var party = hero.PartyBelongedTo;
                if (party == null)
                {
                    continue;
                }

                var distance = party.Position.Distance(playerPosition);
                candidates.Add((hero, distance));
            }

            if (candidates.Count == 0)
            {
                Log.Info("Probe: no known lord with a party found.");
                return;
            }

            // Pick the farthest known lord: that proves the conversation does not need proximity.
            var target = candidates.OrderByDescending(c => c.Distance).First();
            Log.Info($"Probe: target {target.Hero.Name} at distance {target.Distance:F1} (party {target.Hero.PartyBelongedTo.Name}).");

            var playerData = new ConversationCharacterData(
                Hero.MainHero.CharacterObject,
                MobileParty.MainParty.Party,
                false, false, false, false, false, false);

            var partnerData = new ConversationCharacterData(
                target.Hero.CharacterObject,
                target.Hero.PartyBelongedTo.Party,
                false, false, false, false, false, false);

            try
            {
                CampaignMapConversation.OpenConversation(playerData, partnerData);
                Log.Info("Probe: OpenConversation returned without exception.");
            }
            catch (Exception exception)
            {
                Log.Error("Probe: OpenConversation threw.", exception);
                InformationManager.DisplayMessage(new InformationMessage("MessengerProbe: OpenConversation failed, see MessengerProbe.log"));
            }
        }
    }
}
