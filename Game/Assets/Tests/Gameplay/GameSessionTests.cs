using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Temnolessk.Gameplay.Tests
{
    public sealed class GameSessionTests
    {
        private Scene originalScene;
        private Scene firstScene;
        private Scene secondScene;
        private GameSession session;
        private GameObject duplicateObject;

        [SetUp]
        public void SetUp()
        {
            originalScene = SceneManager.GetActiveScene();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (originalScene.IsValid() && originalScene.isLoaded)
                SceneManager.SetActiveScene(originalScene);

            if (session != null)
                Object.Destroy(session.gameObject);
            if (duplicateObject != null)
                Object.Destroy(duplicateObject);

            if (firstScene.IsValid() && firstScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(firstScene);
            if (secondScene.IsValid() && secondScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(secondScene);

            yield return null;
        }

        [UnityTest]
        public IEnumerator StateSurvivesSceneUnloadAndCanBeReset()
        {
            firstScene = SceneManager.CreateScene("GameplayTestFirst");
            secondScene = SceneManager.CreateScene("GameplayTestSecond");
            Assert.That(SceneManager.SetActiveScene(firstScene), Is.True);
            session = GameSession.GetOrCreate();
            Assert.That(session.State.TrySpendGold(3), Is.True);

            Assert.That(SceneManager.SetActiveScene(secondScene), Is.True);
            yield return SceneManager.UnloadSceneAsync(firstScene);

            Assert.That(GameSession.GetOrCreate(), Is.SameAs(session));
            Assert.That(session.State.Gold, Is.EqualTo(7));
            session.State.ResetNewGame();
            Assert.That(session.State.Gold, Is.EqualTo(10));
        }

        [UnityTest]
        public IEnumerator DuplicateComponentDoesNotReplaceTheExistingSession()
        {
            session = GameSession.GetOrCreate();
            duplicateObject = new GameObject("Duplicate GameSession");
            var duplicate = duplicateObject.AddComponent<GameSession>();

            yield return null;

            Assert.That(duplicate == null, Is.True);
            Assert.That(GameSession.GetOrCreate(), Is.SameAs(session));
        }
    }
}
