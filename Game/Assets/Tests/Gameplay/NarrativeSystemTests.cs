using System;
using System.Linq;
using NUnit.Framework;
using Temnolessk.Gameplay.Narrative;
using UnityEngine;

namespace Temnolessk.Gameplay.Tests
{
    public sealed class NarrativeSystemTests
    {
        private GameState state;
        private NarrativeController controller;

        [SetUp]
        public void SetUp()
        {
            TextAsset asset = Resources.Load<TextAsset>("Narrative/FirstDaySlice");
            Assert.That(asset, Is.Not.Null);
            state = new GameState();
            controller = new NarrativeController(NarrativeStory.LoadJson(asset.text), state);
        }

        [TearDown]
        public void TearDown()
        {
            controller.Dispose();
        }

        [Test]
        public void LoadingResolvesTheStartNodeAndRejectsUnknownNodes()
        {
            NarrativeNode node;
            Assert.That(controller.Story.TryGetNode(controller.Story.StartNodeId, out node), Is.True);
            Assert.That(node.Id, Is.EqualTo("pid_38"));
            Assert.That(controller.Story.TryGetNode("unknown", out node), Is.False);
            Assert.That(node, Is.Null);
            Assert.That(controller.CurrentNode, Is.Null);
            Assert.That(controller.GetAvailableChoices(), Is.Empty);
            Assert.That(controller.TryChoose("start_continue"), Is.False);
        }

        [Test]
        public void FirstDayRoutePurchasesRumAndDiscoversCryptAtCorrectMoments()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_city");
            Assert.That(controller.CurrentNode.SourcePassageId, Is.EqualTo("3"));
            Assert.That(controller.CurrentNode.Speaker, Is.EqualTo("Трактирщик"));
            Choose("city_back", "talk_drinks", "drinks_rum");
            Assert.That(state.Gold, Is.EqualTo(8));
            Assert.That(state.IsIntoxicated, Is.False);
            Choose("rum_drink");
            Assert.That(state.IsIntoxicated, Is.True);
            Choose("rum_drunk_back", "talk_leave", "leave_street", "street_church");
            Assert.That(state.VisitedChurch, Is.True);
            Assert.That(state.LocationsVisited, Is.EqualTo(1));
            Assert.That(state.CryptFound, Is.False);
            Choose("church_enter", "church_inspect", "inspect_slab", "slab_crypt");
            Assert.That(controller.CurrentNode.BackgroundId, Is.EqualTo("crypt"));
            Assert.That(state.CryptFound, Is.True);
            Assert.That(state.LocationsVisited, Is.EqualTo(1));
        }

        [Test]
        public void WaterCostsExactlyOneGold()
        {
            GoToDrinks();
            Choose("drinks_water");
            Assert.That(state.Gold, Is.EqualTo(9));
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_6"));
            Choose("water_drink", "water_drunk_back");
            Assert.That(state.IsIntoxicated, Is.False);
        }

        [Test]
        public void UnaffordableAndStaleChoicesCannotChangeStateOrNode()
        {
            GoToDrinks();
            Assert.That(state.TrySpendGold(9), Is.True);
            Assert.That(HasChoice("drinks_rum"), Is.False);
            Assert.That(HasChoice("drinks_water"), Is.True);
            Assert.That(controller.TryChoose("drinks_rum"), Is.False);
            Assert.That(state.TrySpendGold(1), Is.True);
            int changes = 0;
            state.StateChanged += () => changes++;
            Assert.That(controller.TryChoose("drinks_water"), Is.False);
            Assert.That(controller.TryChoose("not_a_choice"), Is.False);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_2"));
            Assert.That(state.Gold, Is.Zero);
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void ReadsAndRepeatedChoiceDoNotRepeatPurchase()
        {
            GoToDrinks();
            int changes = 0;
            state.StateChanged += () => changes++;
            Choose("drinks_rum");
            for (int i = 0; i < 5; i++)
            {
                Assert.That(controller.CurrentNode.Text, Is.Not.Empty);
                Assert.That(controller.GetAvailableChoices().Count, Is.EqualTo(2));
            }
            Assert.That(controller.TryChoose("drinks_rum"), Is.False);
            Assert.That(state.Gold, Is.EqualTo(8));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void CryptFactIsIdempotentWhenTheNodeIsEnteredAgain()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_church", "church_enter", "church_inspect", "inspect_slab", "slab_crypt");
            int changes = 0;
            state.StateChanged += () => changes++;
            Choose("crypt_leave", "church_inspect", "inspect_slab", "slab_crypt");
            Assert.That(state.CryptFound, Is.True);
            Assert.That(changes, Is.Zero);
            Assert.That(state.LocationsVisited, Is.EqualTo(1));
        }

        [Test]
        public void ThisSliceDoesNotOfferAnotherFirstChurchVisitAfterTheVisitLimit()
        {
            controller.StartNewGame();
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.Casino), Is.True);
            Assert.That(state.TryRecordFirstVisit(FirstDayLocation.MayorHouse), Is.True);
            Choose("start_continue");
            Assert.That(HasChoice("street_church"), Is.False);
            Assert.That(controller.TryChoose("street_church"), Is.False);
            Assert.That(state.VisitedChurch, Is.False);
            Assert.That(state.LocationsVisited, Is.EqualTo(2));
        }

        [Test]
        public void RestartResetsSharedStateAndReportsTheStartNode()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_church");
            Assert.That(state.TrySpendGold(4), Is.True);
            string nodeObservedByStateListener = null;
            state.StateChanged += () => nodeObservedByStateListener = controller.CurrentNode.Id;
            controller.StartNewGame();
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_38"));
            Assert.That(nodeObservedByStateListener, Is.EqualTo("pid_38"));
            Assert.That(state.Gold, Is.EqualTo(10));
            Assert.That(state.VisitedChurch, Is.False);
            Assert.That(state.LocationsVisited, Is.Zero);
        }

        [Test]
        public void EventsSeeTheCommittedNodeAndExternalChangesRefreshChoices()
        {
            GoToDrinks();
            int nodes = 0;
            int choices = 0;
            string stateNode = null;
            controller.NodeChanged += node => { nodes++; Assert.That(node.Id, Is.EqualTo("pid_5")); };
            controller.ChoicesChanged += () => choices++;
            state.StateChanged += () => stateNode = controller.CurrentNode.Id;
            Choose("drinks_rum");
            Assert.That(stateNode, Is.EqualTo("pid_5"));
            Assert.That(nodes, Is.EqualTo(1));
            Assert.That(choices, Is.EqualTo(1));
            state.AddGold(1);
            Assert.That(choices, Is.EqualTo(2));
        }

        [Test]
        public void ThrowingStateListenerCannotLeaveGoldAndNodeOutOfSync()
        {
            GoToDrinks();
            int nodeEvents = 0;
            int choiceEvents = 0;
            controller.NodeChanged += node => nodeEvents++;
            controller.ChoicesChanged += () => choiceEvents++;
            Action badListener = () => throw new InvalidOperationException("listener failure");
            state.StateChanged += badListener;
            Assert.Throws<InvalidOperationException>(() => controller.TryChoose("drinks_rum"));
            state.StateChanged -= badListener;
            Assert.That(state.Gold, Is.EqualTo(8));
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_5"));
            Assert.That(nodeEvents, Is.EqualTo(1));
            Assert.That(choiceEvents, Is.EqualTo(1));
            Choose("rum_leave");
        }

        [Test]
        public void DisposeUnsubscribesFromStateAndPreventsFurtherCalls()
        {
            int choices = 0;
            controller.ChoicesChanged += () => choices++;
            controller.Dispose();
            state.AddGold(1);
            Assert.That(choices, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => controller.GetAvailableChoices());
        }

        [Test]
        public void InvalidGraphReferencesAndUnsupportedOperationsFailAtLoad()
        {
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson("{}"));
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(
                "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\",\"choices\":[{\"id\":\"c\",\"text\":\"C\",\"targetNodeId\":\"missing\"}]}]}"));
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(
                "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\"},{\"id\":\"a\"}]}"));
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(
                "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\",\"choices\":[{\"id\":\"c\",\"text\":\"C\",\"targetNodeId\":\"a\",\"actions\":[{\"kind\":\"invented\"}]}]}]}"));
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(
                "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\",\"choices\":[{\"id\":\"c\",\"text\":\"C\",\"targetNodeId\":\"a\",\"actions\":[{\"kind\":\"spend_gold\",\"value\":1},{\"kind\":\"spend_gold\",\"value\":1}]}]}]}"));
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(
                "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\",\"choices\":[{\"id\":\"c\",\"text\":\"C\",\"targetNodeId\":\"b\",\"actions\":[{\"kind\":\"spend_gold\",\"value\":1}]}]},{\"id\":\"b\",\"onEnter\":[{\"kind\":\"record_fact\",\"name\":\"crypt_found\"}]}]}"));
        }

        [Test]
        public void CombatHandoffIsOnlyADataBoundary()
        {
            const string json = "{\"startNodeId\":\"a\",\"nodes\":[{\"id\":\"a\",\"choices\":[{\"id\":\"c\",\"text\":\"C\",\"targetNodeId\":\"b\"}]},{\"id\":\"b\",\"kind\":\"combat_handoff\",\"encounterId\":\"example\"}]}";
            using (var runner = new NarrativeController(NarrativeStory.LoadJson(json), state))
            {
                runner.StartNewGame();
                Assert.That(runner.TryChoose("c"), Is.True);
                Assert.That(runner.CurrentNode.Kind, Is.EqualTo(NarrativeNodeKind.CombatHandoff));
                Assert.That(runner.CurrentNode.EncounterId, Is.EqualTo("example"));
                Assert.That(runner.GetAvailableChoices(), Is.Empty);
            }
        }

        [Test]
        public void AcceptedBoxQuestLeadsToHuntersHandoffWithoutInventingAnOutcome()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_leave");
            Assert.That(HasChoice("leave_quest"), Is.False);
            Choose("leave_street", "street_tavern", "tavern_continue", "talk_room", "room_ask_offer");
            Assert.That(state.BoxQuestActive, Is.False);
            Choose("quest_accept");
            Assert.That(state.BoxQuestActive, Is.True);
            Assert.That(state.RecordBoxQuestAccepted(), Is.False);
            Choose("quest_exit", "leave_quest", "quest_arrive", "hunters_inspect", "hunters_inspected_back", "hunters_approach");
            Assert.That(HasChoice("hunters_agree_leave"), Is.True);
            NarrativeNode observed = null;
            controller.NodeChanged += node => observed = node;
            Choose("hunters_attack");
            Assert.That(observed, Is.SameAs(controller.CurrentNode));
            Assert.That(observed.Kind, Is.EqualTo(NarrativeNodeKind.CombatHandoff));
            Assert.That(observed.EncounterId, Is.EqualTo("hunters_alchemist"));
            Assert.That(observed.SourcePassageId, Is.EqualTo("50"));
            Assert.That(controller.GetAvailableChoices(), Is.Empty);
            Assert.That(controller.TryChoose("win"), Is.False);
        }

        [Test]
        public void TwoVisitsOpenStreetNightAndReachVampireHandoff()
        {
            controller.StartNewGame();
            Choose("start_continue");
            Assert.That(HasChoice("street_sleep"), Is.False);
            Choose("street_church", "church_outside_street", "street_casino", "casino_enter", "casino_observe");
            Assert.That(state.VisitedChurch && state.VisitedCasino && state.CasinoClue, Is.True);
            Assert.That(state.LocationsVisited, Is.EqualTo(2));
            Choose("observation_leave");
            Assert.That(HasChoice("street_sleep"), Is.True);
            Choose("street_sleep", "street_wait_night");
            Assert.That(state.NightLocation, Is.EqualTo(FirstNightLocation.Street));
            Choose("night_street", "street_meet_stranger");
            Assert.That(state.NightFightStarted, Is.False);
            Assert.That(state.NightWounded, Is.False);
            int changes = 0;
            state.StateChanged += () =>
            {
                changes++;
                Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_83"));
                Assert.That(state.NightFightStarted && state.NightWounded, Is.True);
            };
            Choose("night_begin_combat");
            Assert.That(controller.CurrentNode.Kind, Is.EqualTo(NarrativeNodeKind.CombatHandoff));
            Assert.That(controller.CurrentNode.EncounterId, Is.EqualTo("night_vampire"));
            Assert.That(controller.CurrentNode.SourcePassageId, Is.EqualTo("83"));
            Assert.That(controller.GetAvailableChoices(), Is.Empty);
            Assert.That(controller.TryChoose("night_begin_combat"), Is.False);
            Assert.That(changes, Is.EqualTo(1));
        }

        [TestCase(true, 8, FirstNightLodging.Room, FirstNightLocation.Room)]
        [TestCase(false, 3, FirstNightLodging.Stable, FirstNightLocation.Stable)]
        public void LodgingCostsTheCorrectAmountAndLeadsToNightCombat(
            bool room, int cost, FirstNightLodging lodging, FirstNightLocation location)
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room");
            int changes = 0;
            state.StateChanged += () =>
            {
                if (state.Lodging == lodging && state.NightLocation == FirstNightLocation.Unknown)
                {
                    changes++;
                    Assert.That(state.Gold, Is.EqualTo(10 - cost));
                }
            };
            if (room) Choose("room_buy");
            else Choose("room_ask_offer", "offer_stable");
            Assert.That(state.Gold, Is.EqualTo(10 - cost));
            Assert.That(state.Lodging, Is.EqualTo(lodging));
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(state.TryBookFirstNightLodging(FirstNightLodging.Room), Is.False);
            Assert.That(state.TryBookFirstNightLodging(FirstNightLodging.Stable), Is.False);
            if (room) Choose("room_booked_sleep", "night_room", "room_watch_stranger");
            else Choose("stable_booked_sleep", "night_stable", "stable_hide_stranger");
            Assert.That(state.NightLocation, Is.EqualTo(location));
            Choose("night_begin_combat");
            Assert.That(controller.CurrentNode.EncounterId, Is.EqualTo("night_vampire"));
            Assert.That(state.Gold, Is.EqualTo(10 - cost));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void UnaffordableOrInvalidLodgingLeavesBalanceAndStateUnchanged()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room");
            Assert.That(state.TrySpendGold(8), Is.True);
            Assert.That(HasChoice("room_buy"), Is.False);
            Assert.That(controller.TryChoose("room_buy"), Is.False);
            Choose("room_ask_offer");
            Assert.That(HasChoice("offer_stable"), Is.False);
            int changes = 0;
            state.StateChanged += () => changes++;
            Assert.That(controller.TryChoose("offer_stable"), Is.False);
            Assert.That(state.TryBookFirstNightLodging(FirstNightLodging.None), Is.False);
            Assert.That(state.TryBookFirstNightLodging((FirstNightLodging)999), Is.False);
            Assert.That(state.Gold, Is.EqualTo(2));
            Assert.That(state.Lodging, Is.EqualTo(FirstNightLodging.None));
            Assert.That(state.NightLocation, Is.EqualTo(FirstNightLocation.Unknown));
            Assert.That(changes, Is.Zero);
        }

        [Test]
        public void NewGameClearsQuestLodgingAndNightFlags()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room", "room_ask_offer", "quest_accept");
            Assert.That(state.TryBookFirstNightLodging(FirstNightLodging.Room), Is.True);
            Assert.That(state.RecordFirstNightLocation(), Is.True);
            Assert.That(state.RecordNightFightStarted(), Is.True);
            controller.StartNewGame();
            Assert.That(state.BoxQuestActive, Is.False);
            Assert.That(state.Lodging, Is.EqualTo(FirstNightLodging.None));
            Assert.That(state.NightLocation, Is.EqualTo(FirstNightLocation.Unknown));
            Assert.That(state.NightFightStarted, Is.False);
            Assert.That(state.NightWounded, Is.False);
            Assert.That(state.Gold, Is.EqualTo(10));
        }

        private void GoToDrinks()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_drinks");
        }

        [TestCase(CombatOutcome.Victory, "pid_68", true)]
        [TestCase(CombatOutcome.Defeat, "pid_69", false)]
        public void HuntersOutcomeContinuesOnce(CombatOutcome outcome, string expected, bool won)
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room", "room_ask_offer", "quest_accept", "quest_exit", "leave_quest", "quest_arrive", "hunters_approach", "hunters_attack");
            Assert.That(controller.TryResolveCombat("wrong", outcome), Is.False);
            Assert.That(controller.TryResolveCombat("hunters_alchemist", (CombatOutcome)999), Is.False);
            Assert.That(controller.TryResolveCombat("hunters_alchemist", outcome), Is.True);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo(expected));
            Assert.That(state.HuntersDefeated, Is.EqualTo(won));
            Assert.That(state.AlchemistHelped, Is.EqualTo(won));
            Assert.That(state.AlchemistExiled, Is.True);
            Assert.That(controller.TryResolveCombat("hunters_alchemist", outcome), Is.False);
            if (won) Choose("hunters_victory_leave", "alchemist_exit_street");
            else Choose("hunters_defeat_street");
            Choose("street_tavern", "tavern_continue", "talk_leave");
            Assert.That(HasChoice("leave_quest"), Is.False);
        }

        [TestCase(CombatOutcome.Victory, "pid_85")]
        [TestCase(CombatOutcome.Defeat, "pid_86")]
        public void VampireOutcomeReachesAuthoredResult(CombatOutcome outcome, string expected)
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_leave", "leave_sleep", "night_street", "street_meet_stranger", "night_begin_combat");
            Assert.That(controller.TryResolveCombat("night_vampire", outcome), Is.True);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo(expected));
            Assert.That(controller.GetAvailableChoices(), Is.Empty);
            Assert.That(controller.TryResolveCombat("night_vampire", outcome), Is.False);
        }

        [Test]
        public void NarrativeSaveRoundTripRestoresNodeWithoutReplayingActions()
        {
            GoToDrinks();
            Choose("drinks_rum");
            string json = JsonUtility.ToJson(controller.ExportState());
            NarrativeSaveData saved = JsonUtility.FromJson<NarrativeSaveData>(json);
            Choose("rum_drink");
            int notifications = 0;
            state.StateChanged += () => { notifications++; Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_5")); };
            Assert.That(controller.TryRestoreState(saved), Is.True);
            Assert.That(state.Gold, Is.EqualTo(8));
            Assert.That(state.IsIntoxicated, Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            saved.NodeId = "missing";
            Assert.That(controller.TryRestoreState(saved), Is.False);
            Assert.That(state.Gold, Is.EqualTo(8));
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_5"));
            Assert.That(notifications, Is.EqualTo(1));
        }

        [Test]
        public void RestoringCombatNodeDoesNotRepeatEntryActionAndCanAcceptResult()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_leave", "leave_sleep", "night_street", "street_meet_stranger", "night_begin_combat");
            NarrativeSaveData saved = controller.ExportState();
            Assert.That(controller.TryResolveCombat("night_vampire", CombatOutcome.Victory), Is.True);
            int notifications = 0;
            state.StateChanged += () => notifications++;
            Assert.That(controller.TryRestoreState(saved), Is.True);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_83"));
            Assert.That(state.NightFightStarted && state.NightWounded, Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(controller.TryResolveCombat("night_vampire", CombatOutcome.Defeat), Is.True);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_86"));
        }

        private bool HasChoice(string id)
        {
            return controller.GetAvailableChoices().Any(choice => choice.Id == id);
        }

        private void Choose(params string[] ids)
        {
            foreach (string id in ids)
                Assert.That(controller.TryChoose(id), Is.True, "Could not choose " + id);
        }
    }
}
