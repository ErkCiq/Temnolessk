using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Temnolessk.Gameplay.Narrative;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Temnolessk.Gameplay.Tests
{
    // Tests in an asmdef cannot reference Assembly-CSharp. Reflection stays in this fixture.
    public sealed class DialogueSceneTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static Type UI(string name) => Type.GetType("Temnolessk.UI." + name + ", Assembly-CSharp", true);
        private static FieldInfo Pending => UI("PrototypeSaves").GetField("pending", PrivateStatic);
        private Scene scene;
        private Component view;
        private Component presenter;
        private bool ownsSession;
        [UnityTest]
        public IEnumerator TavernPortraitSurvivesLoadAndExposesFourAnswers()
        {
            if (SceneManager.GetSceneByName("TownSquare").isLoaded ||
                Resources.FindObjectsOfTypeAll<GameSession>().Any(s => s.gameObject.scene.IsValid()))
                Assert.Ignore("Use an isolated Play Mode scene.");
            ownsSession = true;
            foreach (var emotion in new[] {"neutral","friendly","worried","suspicious"})
                Assert.IsNotNull(Resources.Load<Sprite>("Dialogue/Actors/keeper/" + emotion));
            foreach (var cue in new[] {"door","cup","key"})
                Assert.IsNotNull(Resources.Load<AudioClip>("Dialogue/Sounds/" + cue));
            var story = NarrativeStory.LoadJson(Resources.Load<TextAsset>("Narrative/FirstDaySlice").text);
            using (var game = new NarrativeController(story, new GameState()))
            {
                game.StartNewGame();
                foreach (var id in new[] {"start_continue","street_tavern","tavern_continue"})
                    Assert.IsTrue(game.TryChoose(id));
                var c = new DialogueCursor(game.CurrentNode);
                do { c.Finish(); } while(c.MoveNext());
                yield return LoadAt(new DialogueSaveData { version = 3, scene = "TownSquare",
                    narrative = game.ExportState(), dialogue = c.Capture(),
                    history = c.Node.Lines.Select(l=>l.Text).ToArray() });
                Assert.AreEqual(4, AnswerCount());
                Assert.AreEqual(3, Capture().history.Length);
                var layer = view.transform.Find("CharacterLayer");
                var image = Type.GetType("UnityEngine.UI.Image, UnityEngine.UI", true);
                Assert.IsTrue(layer.GetComponentsInChildren(image, true)
                    .Any(img => ((Behaviour)img).enabled &&
                        image.GetProperty("sprite").GetValue(img) is Sprite sprite && sprite.name=="friendly"));
            }
        }
        [UnityTest]
        public IEnumerator DisablingDuringTypingResumesExactlyOnce()
        {
            if (SceneManager.GetSceneByName("TownSquare").isLoaded ||
                Resources.FindObjectsOfTypeAll<GameSession>().Any(s => s.gameObject.scene.IsValid()))
                Assert.Ignore("Use an isolated Play Mode scene.");
            ownsSession = true;
            bool had = PlayerPrefs.HasKey("VN.Instant");
            int old = PlayerPrefs.GetInt("VN.Instant", 0);
            try
            {
                PlayerPrefs.SetInt("VN.Instant", 0);
                var story = NarrativeStory.LoadJson(Resources.Load<TextAsset>("Narrative/FirstDaySlice").text);
                using (var game = new NarrativeController(story, new GameState()))
                {
                    game.StartNewGame();
                    var mark = new DialogueCursor(game.CurrentNode).Capture();
                    mark.visible = 2;
                    yield return LoadAt(new DialogueSaveData { version = 3, scene = "TownSquare",
                        narrative = game.ExportState(), dialogue = mark, history = new string[0] });
                }
                var before = Capture();
                Assert.That(before.dialogue.complete, Is.False);
                var component = (Behaviour)view;
                component.enabled = false;
                yield return null;
                Assert.That(Capture().dialogue.visible, Is.EqualTo(before.dialogue.visible));
                component.enabled = true;
                var advance = view.GetType().GetMethod("Advance");
                advance.Invoke(view, null);
                advance.Invoke(view, null);
                var after = Capture();
                Assert.That(after.dialogue.complete, Is.True);
                Assert.That(after.history.Length, Is.EqualTo(1));
                Assert.That(JsonUtility.ToJson(after.narrative), Is.EqualTo(JsonUtility.ToJson(before.narrative)));
            }
            finally
            {
                if (had) PlayerPrefs.SetInt("VN.Instant", old);
                else PlayerPrefs.DeleteKey("VN.Instant");
            }
        }


        private static IEnumerator Until(Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 15;
            while (!ready())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Timed out waiting for the TownSquare HUD.");
                yield return null;
            }
        }

        private IEnumerator LoadAt(DialogueSaveData save)
        {
            Pending.SetValue(null, JsonUtility.FromJson(JsonUtility.ToJson(save), Pending.FieldType));
            yield return SceneManager.LoadSceneAsync("TownSquare", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("TownSquare");
            view = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren(UI("VNDialogue"), false)).Single();
            presenter = view.GetComponent(UI("NarrativePresenter"));
            yield return Until(() => (bool)presenter.GetType().GetProperty("CanSave").GetValue(presenter));
        }

        private DialogueSaveData Capture() => (DialogueSaveData)UI("PrototypeSaves")
            .GetMethod("Capture", PrivateStatic).Invoke(null, new object[] { view, "Казино" });

        private int AnswerCount()
        {
            var buttons = (Component[])presenter.GetType().GetField("buttons", PrivateInstance).GetValue(presenter);
            return buttons.Count(b => b.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator ManagerRestoresInTownSquareAndOnlyOffersChoicesAfterLastLine()
        {
            if (SceneManager.GetSceneByName("TownSquare").isLoaded || Resources.FindObjectsOfTypeAll<GameSession>().FirstOrDefault(s => s.gameObject.scene.IsValid()))
                Assert.Ignore("Start in an isolated Play Mode test scene.");
            ownsSession = true;
            var story = NarrativeStory.LoadJson(Resources.Load<TextAsset>("Narrative/FirstDaySlice").text);
            DialogueSaveData save;
            using (var game = new NarrativeController(story, new GameState()))
            {
                game.StartNewGame();
                foreach (var id in new[] { "start_continue", "street_casino", "casino_enter", "casino_manager" })
                    Assert.That(game.TryChoose(id), Is.True);
                save = new DialogueSaveData { version = 3, scene = "TownSquare", narrative = game.ExportState(),
                    dialogue = new DialogueCursor(game.CurrentNode).Capture(), history = new string[0] };
            }
            yield return LoadAt(save);
            var advance = view.GetType().GetMethod("Advance");
            for (int i = 0; i < 5; i++)
            {
                var snapshot = Capture();
                Assert.That(snapshot.dialogue.lineId, Is.EqualTo(new[] { "ask", "refuse", "when", "close", "look" }[i]));
                if (i == 2)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                    yield return LoadAt(snapshot);
                    Assert.That(Capture().dialogue.lineId, Is.EqualTo("when"));
                }
                if (!Capture().dialogue.complete)
                {
                    Assert.That(AnswerCount(), Is.Zero);
                    advance.Invoke(view, null);
                    yield return null;
                }
                var finished = Capture();
                var next = (Component)view.GetType().GetField("nextButton", PrivateInstance).GetValue(view);
                Assert.That(next.gameObject.activeSelf, Is.EqualTo(i < 4));
                if (i == 4)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                    yield return LoadAt(finished);
                    CollectionAssert.AreEqual(finished.history, Capture().history);
                    next = (Component)view.GetType().GetField("nextButton", PrivateInstance).GetValue(view);
                    Assert.IsFalse(next.gameObject.activeSelf);
                }
                Assert.That(finished.history.Length, Is.EqualTo(i + 1));
                Assert.That(finished.narrative.State.Gold, Is.EqualTo(10));
                Assert.That(finished.narrative.State.LocationsVisited, Is.EqualTo(1));
                Assert.That(AnswerCount(), Is.EqualTo(i == 4 ? 2 : 0));
                if (i < 4)
                {
                    advance.Invoke(view, null);
                    advance.Invoke(view, null); // duplicate submit in the same frame
                    yield return null;
                }
            }
            Assert.That(view.transform.Find("Stage 4 HUD/Nameplate").gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator ChronicleFollowsOnlyAtBottom()
        {
            if (SceneManager.GetSceneByName("Battle").isLoaded)
                Assert.Ignore("Use an isolated Play Mode scene.");
            yield return SceneManager.LoadSceneAsync("Battle", LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName("Battle");
            yield return null;
            var type = Type.GetType("Temnolessk.Battle.BattleController, Assembly-CSharp", true);
            var battle = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren(type, false)).Single();
            var add = type.GetMethod("AddLog", PrivateInstance);
            var label = (Component)type.GetField("logText", PrivateInstance).GetValue(battle);
            var content = (RectTransform)label.transform;
            var viewport = (RectTransform)content.parent;
            void Append(int i) => add.Invoke(battle, new object[] { i + ". Длинная запись для проверки переноса строки в журнале боя." });
            for (int i = 0; i < 15; i++) Append(i);
            yield return null;
            float Bottom() => content.rect.height - viewport.rect.height;
            Assert.That(Bottom(), Is.GreaterThan(100f));
            Assert.That(content.anchoredPosition.y, Is.EqualTo(Bottom()).Within(2f));
            content.anchoredPosition = new Vector2(0, 40);
            yield return null;
            Append(16);
            yield return null;
            Assert.That(content.anchoredPosition.y, Is.EqualTo(40).Within(2f));
            content.anchoredPosition = new Vector2(0, Bottom());
            for (int i = 17; i < 50; i++) Append(i);
            yield return null;
            Assert.That(content.anchoredPosition.y, Is.EqualTo(Bottom()).Within(2f));
            var bounds = (Bounds)label.GetType().GetProperty("textBounds").GetValue(label);
            var last = viewport.InverseTransformPoint(content.TransformPoint(bounds.min));
            Assert.That(last.y, Is.GreaterThanOrEqualTo(viewport.rect.yMin - 1f));
            Assert.That(last.y, Is.LessThan(viewport.rect.yMax));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!ownsSession)
            {
                if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
                yield break;
            }
            Pending.SetValue(null, null);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            ownsSession = false;
            UI("DialogueHistory").GetMethod("Clear").Invoke(null, null);
            var session = Resources.FindObjectsOfTypeAll<GameSession>().FirstOrDefault(s => s.gameObject.scene.IsValid());
            if (session) UnityEngine.Object.Destroy(session.gameObject);
            yield return null;
        }
    }
}
