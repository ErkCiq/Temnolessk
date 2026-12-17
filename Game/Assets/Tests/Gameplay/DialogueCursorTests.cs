using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Temnolessk.Gameplay.Narrative;
using UnityEngine;

namespace Temnolessk.Gameplay.Tests
{
    public sealed class DialogueCursorTests
    {
        private NarrativeController controller;
        private NarrativeStory story;
        [Test]
        public void TavernEveryBeatRestoresWithoutEnteringAgain()
        {
            Choose("start_continue", "street_tavern", "tavern_continue");
            Assert.AreEqual(4, controller.GetAvailableChoices().Count);
            Choose("talk_city");
            var c = new DialogueCursor(controller.CurrentNode);
            Assert.AreEqual(3, c.Node.Lines.Count);
            var before = JsonUtility.ToJson(controller.ExportState());
            do
            {
                c.Reveal(3);
                var d = JsonUtility.FromJson<DialogueSaveData>(JsonUtility.ToJson(Save(c)));
                Assert.IsTrue(d.TryRestore(controller, out var copy));
                Assert.AreEqual(c.Current.Id, copy.Current.Id);
                Assert.AreEqual(3, copy.Visible);
                Assert.IsTrue(copy.Finish());
                Assert.IsFalse(copy.Finish());
                Assert.AreEqual(before, JsonUtility.ToJson(controller.ExportState()));
                c.Finish();
            } while(c.MoveNext());
            Choose("city_back", "talk_drinks", "drinks_water");
            Assert.AreEqual(9, controller.State.Gold);
            var water = Save(new DialogueCursor(controller.CurrentNode));
            Assert.IsTrue(water.TryRestore(controller, out _));
            Assert.AreEqual(9, controller.State.Gold);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TavernR2BlockMigration(bool complete)
        {
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room");
            var d = Save(new DialogueCursor(controller.CurrentNode));
            d.dialogue.lineId = "legacy";
            d.dialogue.complete = complete;
            d.dialogue.visible = complete ? "Комната стоит восемь золотых. Есть деньги?".Length : 3;
            Assert.IsTrue(d.TryRestore(controller, out var restored));
            Assert.AreEqual(complete, restored.AtBoundary);
            Assert.AreEqual(complete ? "pay" : "room", restored.Current.Id);
            d.dialogue.visible = 99999;
            Assert.IsFalse(d.TryRestore(controller, out _));
            Assert.AreEqual(10, controller.State.Gold);
        }
        [Test]
        public void DiskCommitPreservesV2AndRollsBackupOnlyOnSuccess()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string v2 = Path.Combine(dir, "narrative-v2-slot-1.json");
                string v3 = Path.Combine(dir, "narrative-v3-slot-1.json");
                File.WriteAllText(v2, "original");
                var c = Manager();
                bool Check(string s) => JsonUtility.FromJson<DialogueSaveData>(s).TryRestore(controller, out _);
                string first = JsonUtility.ToJson(Save(c));
                DialogueFiles.Commit(v3, first, Check);
                Assert.Throws<InvalidDataException>(() => DialogueFiles.Commit(v3, "{}", Check));
                Assert.That(File.ReadAllText(v3), Is.EqualTo(first));
                c.Reveal(3);
                string second = JsonUtility.ToJson(Save(c));
                DialogueFiles.Commit(v3, second, Check);
                Assert.That(File.ReadAllText(v3 + ".bak"), Is.EqualTo(first));
                c.Finish();
                DialogueFiles.Commit(v3, JsonUtility.ToJson(Save(c)), Check);
                Assert.That(File.ReadAllText(v3 + ".bak"), Is.EqualTo(second));
                Assert.That(File.ReadAllText(v2), Is.EqualTo("original"));
                Assert.That(Directory.GetFiles(dir, "*.tmp"), Is.Empty);
            }
            finally { Directory.Delete(dir, true); }
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(99999)]
        public void CompletedOffsetMustBeCanonical(int visible)
        {
            var c = Manager();
            c.Finish();
            var d = Save(c);
            d.dialogue.visible = visible;
            controller.StartNewGame();
            var before = JsonUtility.ToJson(controller.ExportState());
            Assert.That(d.TryRestore(controller, out _), Is.False);
            Assert.That(JsonUtility.ToJson(controller.ExportState()), Is.EqualTo(before));
        }

        [Test]
        public void NullHistoryRowIsNotAValidSave()
        {
            var d = Save(Manager());
            d.history = new string[] { null };
            Assert.That(d.TryRestore(controller, out _), Is.False);
        }

        [Test]
        public void EveryOffsetSurvivesWithoutReplayingEffects()
        {
            var c = Manager();
            var before = JsonUtility.ToJson(controller.ExportState());
            do
            {
                for (int i=0; i<=c.Current.Text.Length; i++)
                {
                    c.Reveal(i);
                    var data = JsonUtility.FromJson<DialogueSaveData>(JsonUtility.ToJson(Save(c)));
                    Assert.That(data.TryRestore(controller, out var copy), Is.True);
                    Assert.That(copy.Visible, Is.EqualTo(i));
                    Assert.That(copy.Index, Is.EqualTo(c.Index));
                    Assert.That(copy.Finish(), Is.True);
                    Assert.That(copy.Finish(), Is.False);
                    Assert.That(JsonUtility.ToJson(controller.ExportState()), Is.EqualTo(before));
                }
                c.Finish();
            } while(c.MoveNext());
        }


        [SetUp]
        public void SetUp()
        {
            story = NarrativeStory.LoadJson(Resources.Load<TextAsset>("Narrative/FirstDaySlice").text);
            controller = new NarrativeController(story, new GameState());
            controller.StartNewGame();
        }

        [TearDown]
        public void TearDown() => controller.Dispose();

        private void Choose(params string[] ids)
        {
            foreach (var id in ids) Assert.That(controller.TryChoose(id), Is.True, id);
        }

        private DialogueCursor Manager()
        {
            Choose("start_continue", "street_casino", "casino_enter", "casino_manager");
            Assert.That(controller.CurrentNode.Id, Is.EqualTo("pid_55"));
            return new DialogueCursor(controller.CurrentNode);
        }

        private DialogueSaveData Save(DialogueCursor cursor)
        {
            return new DialogueSaveData
            {
                version = 3, scene = "TownSquare", narrative = controller.ExportState(),
                dialogue = cursor.Capture(),
                history = cursor.Node.Lines.Take(cursor.Index + (cursor.Complete ? 1 : 0))
                    .Select(line => line.Text).ToArray()
            };
        }

        [Test]
        public void ReadingNeverTransitionsOrTouchesSharedState()
        {
            var c = Manager();
            var before = JsonUtility.ToJson(controller.ExportState());
            int changes = 0;
            controller.State.StateChanged += () => changes++;
            controller.ChoicesChanged += () => changes++;
            controller.NodeChanged += _ => changes++;
            string[] roles = { "player", "manager", "player", "manager", "narrator" };
            for (int i = 0; i < roles.Length; i++)
            {
                Assert.That(c.Current.SpeakerId, Is.EqualTo(roles[i]));
                Assert.That(c.Index, Is.EqualTo(i));
                Assert.That(c.AtBoundary, Is.False);
                Assert.That(c.MoveNext(), Is.False);
                c.Reveal(2);
                Assert.That(c.Finish(), Is.True);
                Assert.That(c.Finish(), Is.False);
                Assert.That(c.AtBoundary, Is.EqualTo(i == 4));
                Assert.That(c.MoveNext(), Is.EqualTo(i < 4));
            }
            Assert.That(c.Current.Speaker, Is.Empty);
            Assert.That(changes, Is.Zero);
            Assert.That(JsonUtility.ToJson(controller.ExportState()), Is.EqualTo(before));
            Assert.That(controller.GetAvailableChoices().Select(x => x.Id),
                Is.EqualTo(new[] { "manager_hall", "manager_leave" }));
        }

        [TestCase(0, false)]
        [TestCase(1, true)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        [TestCase(4, false)]
        [TestCase(4, true)]
        public void DiskRoundTripRestoresLineOffsetHistoryAndChoiceBoundary(int index, bool complete)
        {
            var c = Manager();
            for (int i = 0; i < index; ++i) { c.Finish(); c.MoveNext(); }
            c.Reveal(7);
            if (complete) c.Finish();
            var data = Save(c);
            string file = Path.GetTempFileName();
            try
            {
                File.WriteAllText(file, JsonUtility.ToJson(data));
                var copy = JsonUtility.FromJson<DialogueSaveData>(File.ReadAllText(file));
                using (var loaded = new NarrativeController(story, new GameState()))
                {
                    Assert.That(copy.TryRestore(loaded, out var restored), Is.True);
                    Assert.That(restored.Index, Is.EqualTo(index));
                    Assert.That(restored.Current.Id, Is.EqualTo(c.Current.Id));
                    Assert.That(restored.Visible, Is.EqualTo(complete ? c.Current.Text.Length : 7));
                    Assert.That(restored.AtBoundary, Is.EqualTo(complete && index == 4));
                    Assert.That(loaded.State.LocationsVisited, Is.EqualTo(1));
                    Assert.That(loaded.State.Gold, Is.EqualTo(10));
                    Assert.That(copy.history, Is.EqualTo(data.history));
                    int entries = copy.history.Length;
                    do { if (restored.Finish()) entries++; } while (restored.MoveNext());
                    Assert.That(entries, Is.EqualTo(5));
                    Assert.That(loaded.TryChoose("manager_hall"), Is.True);
                    Assert.That(loaded.State.LocationsVisited, Is.EqualTo(1));
                }
            }
            finally { File.Delete(file); }
        }

        [Test]
        public void V2WholeBlockIsNotLoggedAgain()
        {
            var d = Save(Manager());
            d.version = 2;
            d.line = 0;
            d.dialogue = null;
            d.history = new[] { "Казино · Вы\nСтарый блок" };
            Assert.That(d.TryRestore(controller, out var restored), Is.True);
            Assert.That(restored.AtBoundary, Is.True);
            Assert.That(restored.Current.Id, Is.EqualTo("look"));
            Assert.That(restored.Finish(), Is.False);
            Assert.That(d.history.Length, Is.EqualTo(1));
        }

        [Test]
        public void LegacyRoomDoesNotChargeTwice()
        {
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_room", "room_buy");
            var c = new DialogueCursor(controller.CurrentNode);
            Assert.That(c.Node.Lines.Count, Is.EqualTo(1));
            Assert.That(c.Current.Text, Is.EqualTo(c.Node.Text));
            var d = Save(c);
            Assert.That(d.TryRestore(controller, out var restored), Is.True);
            restored.Finish();
            Assert.That(restored.MoveNext(), Is.False);
            Assert.That(controller.State.Gold, Is.EqualTo(2));
            Assert.That(controller.State.Lodging, Is.EqualTo(FirstNightLodging.Room));
        }

        [Test]
        public void MultipleLinesWithPaidEntryApplyOneActionExactlyOnce()
        {
            const string json = @"{""startNodeId"":""a"",""nodes"":[
                {""id"":""a"",""choices"":[{""id"":""buy"",""text"":""Buy"",""targetNodeId"":""b""}]},
                {""id"":""b"",""onEnter"":[{""kind"":""spend_gold"",""value"":3}],
                 ""lines"":[{""id"":""x"",""speakerId"":""player"",""text"":""one""},
                 {""id"":""y"",""speakerId"":""narrator"",""text"":""two""}]}]}";
            using (var game = new NarrativeController(NarrativeStory.LoadJson(json), new GameState()))
            {
                game.StartNewGame();
                Assert.That(game.TryChoose("buy"), Is.True);
                var c = new DialogueCursor(game.CurrentNode);
                c.Finish();
                c.MoveNext();
                var save = new DialogueSaveData { version = 3, scene = "TownSquare",
                    history = new[] { "one" }, narrative = game.ExportState(), dialogue = c.Capture() };
                Assert.That(save.TryRestore(game, out var restored), Is.True);
                restored.Finish();
                Assert.That(game.State.Gold, Is.EqualTo(7));
                Assert.That(game.TryChoose("buy"), Is.False);
            }
        }

        [Test]
        public void InvalidBookmarksCannotReplaceCurrentGame()
        {
            var d = Save(Manager());
            controller.StartNewGame();
            var before = JsonUtility.ToJson(controller.ExportState());
            d.dialogue.lineId = "removed";
            Assert.That(d.TryRestore(controller, out _), Is.False);
            d.dialogue.lineId = "ask";
            d.dialogue.nodeId = "pid_1";
            Assert.That(d.TryRestore(controller, out _), Is.False);
            d.dialogue.nodeId = "pid_55";
            d.dialogue.visible = 100000;
            Assert.That(d.TryRestore(controller, out _), Is.False);
            d.dialogue.visible = -1;
            Assert.That(d.TryRestore(controller, out _), Is.False);
            d.dialogue = null;
            Assert.That(d.TryRestore(controller, out _), Is.False);
            d.version = 42;
            Assert.That(d.TryRestore(controller, out _), Is.False);
            Assert.That(JsonUtility.ToJson(controller.ExportState()), Is.EqualTo(before));
        }

        [Test]
        public void ActorPoseIsAvailableWithoutPlayingEarlierLines()
        {
            var c = Manager();
            var save = Save(c);
            save.dialogue.lineId = "close";
            Assert.That(save.TryRestore(controller, out var loaded), Is.True);
            var actor = loaded.Current.Actors.Single();
            Assert.That(actor.Id, Is.EqualTo("manager"));
            Assert.That(actor.Emotion, Is.EqualTo("cold"));
            Assert.That(actor.Slot, Is.EqualTo(DialogueSlot.Right));
            Assert.That(loaded.Current.Visual, Is.EqualTo(DialogueVisual.Dim));
            loaded.Finish();
            loaded.MoveNext();
            Assert.That(loaded.Current.Sound, Is.EqualTo("chip"));
        }

        [TestCase("manager_hall", "pid_53")]
        [TestCase("manager_leave", "pid_37")]
        public void BothOriginalDestinationsRemainAvailable(string id, string expected)
        {
            var c = Manager();
            do { c.Finish(); } while (c.MoveNext());
            Choose(id);
            Assert.That(controller.CurrentNode.Id, Is.EqualTo(expected));
            Assert.That(controller.State.LocationsVisited, Is.EqualTo(1));
        }

        [Test]
        public void CheckpointRestoresWithoutStartingOrResolvingCombat()
        {
            Choose("start_continue", "street_tavern", "tavern_continue", "talk_leave", "leave_sleep",
                "night_street", "street_meet_stranger", "night_begin_combat");
            var c = new DialogueCursor(controller.CurrentNode);
            Assert.That(Save(c).TryRestore(controller, out _), Is.False);
            c.Finish();
            var d = Save(c);
            Assert.That(d.TryRestore(controller, out var loaded), Is.True);
            Assert.That(loaded.AtBoundary, Is.True);
            Assert.That(controller.CurrentNode.Kind, Is.EqualTo(NarrativeNodeKind.CombatHandoff));
            Assert.That(controller.TryResolveCombat("night_vampire", CombatOutcome.Victory), Is.True);
            Assert.That(controller.TryResolveCombat("night_vampire", CombatOutcome.Victory), Is.False);
        }

        [TestCase("{'id':'x','speakerId':'player','text':'Hi'},{'id':'x','speakerId':'player','text':'Again'}")]
        [TestCase("{'id':'x','speakerId':'player','text':'  '}")]
        [TestCase("{'id':'x','speakerId':'npc','text':'Hi'}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','actions':[{'kind':'spend_gold','value':1}]}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','onEnter':[{'kind':'record_visit','name':'church'}]}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','visual':'bad'}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','sound':'../bad'}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','actors':[{'id':'a','slot':'top'}]}")]
        [TestCase("{'id':'x','speakerId':'player','text':'Hi','actors':[{'id':'a','slot':'left'},{'id':'b','slot':'left'}]}")]
        public void InvalidDialogueIsRejectedAtLoad(string lines)
        {
            string json = "{'startNodeId':'a','nodes':[{'id':'a','lines':[" + lines + "]}]}";
            Assert.Throws<ArgumentException>(() => NarrativeStory.LoadJson(json.Replace((char)39, '"')));
        }
    }
}
