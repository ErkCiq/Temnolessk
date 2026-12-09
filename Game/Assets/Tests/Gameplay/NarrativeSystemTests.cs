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

        private void GoToDrinks()
        {
            controller.StartNewGame();
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_drinks");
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
