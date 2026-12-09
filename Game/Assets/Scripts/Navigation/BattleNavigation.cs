using System;
using System.Collections.Generic;
using System.Collections;
using Temnolessk.UI;
using Temnolessk.Battle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Temnolessk.Navigation
{
    public static class BattleNavigation
    {
        public const string HuntersEncounterId = "hunters";
        public const string VampireEncounterId = "vampire";

        private static string returnScene;
        private static string returnDialogue;
        private static string battleScene;
        private static BattleOutcome outcome;
        private static Encounter encounter;

        public static bool IsEncounterActive => encounter != null;
        public static void AbandonForSingleSceneLoad(){Reset();}

        public static bool CanReturn
        {
            get
            {
                Scene activeScene = SceneManager.GetActiveScene();
                if (encounter != null)
                    return !encounter.Returning && encounter.SourceScene.isLoaded
                        && encounter.BattleScene.isLoaded && encounter.BattleScene == activeScene;

                return !string.IsNullOrEmpty(returnScene)
                    && outcome == BattleOutcome.None
                    && (activeScene.name == battleScene || activeScene.path == battleScene);
            }
        }

        public static bool TryStartEncounter(string encounterId, Action<BattleOutcome> onFinished)
        {
            if (!Application.isPlaying || onFinished == null || encounter != null || returnScene != null)
                return false;

            string destination = encounterId switch
            {
                HuntersEncounterId => "BattleHunters",
                VampireEncounterId => "Battle",
                _ => null
            };
            if (destination == null || !Application.CanStreamedLevelBeLoaded(destination)
                || SceneManager.GetSceneByName(destination).isLoaded)
                return false;

            Scene sourceScene = SceneManager.GetActiveScene();
            if (!sourceScene.isLoaded)
                return false;

            AsyncOperation loading = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Additive);
            if (loading == null)
                return false;

            var pending = new Encounter(sourceScene, onFinished);
            encounter = pending;
            loading.completed += _ => ActivateEncounter(pending, destination);
            return true;
        }

        public static bool TryStart(string destination, string scene, string dialogue)
        {
            if (encounter != null)
                return false;

            returnScene = scene;
            returnDialogue = dialogue;
            battleScene = destination;
            outcome = BattleOutcome.None;

            if (SceneNavigation.TryLoad(destination))
                return true;

            Reset();
            return false;
        }

        public static bool TryReturn(BattleOutcome result)
        {
            if (!CanReturn || result == BattleOutcome.None)
                return false;

            if (encounter != null)
                return ScreenFader.TryOperation(()=>ReturnWithFade(encounter,result));

            outcome = result;
            if (SceneNavigation.TryLoad(returnScene))
                return true;

            outcome = BattleOutcome.None;
            return false;
        }

        public static BattleOutcome TakeOutcome(string scene, string dialogue)
        {
            if (outcome == BattleOutcome.None || scene != returnScene || dialogue != returnDialogue)
                return BattleOutcome.None;

            BattleOutcome result = outcome;
            Reset();
            return result;
        }

        private static void ActivateEncounter(Encounter pending, string destination)
        {
            if (encounter != pending)
                return;

            Scene loaded = SceneManager.GetSceneByName(destination);
            if (!loaded.isLoaded || !pending.SourceScene.isLoaded || !SceneManager.SetActiveScene(loaded))
            {
                if (loaded.isLoaded)
                    SceneManager.UnloadSceneAsync(loaded);
                encounter = null;
                pending.OnFinished(BattleOutcome.None);
                return;
            }

            pending.BattleScene = loaded;
            foreach (GameObject root in pending.SourceScene.GetRootGameObjects())
            {
                if (!root.activeSelf)
                    continue;

                pending.HiddenRoots.Add(root);
                root.SetActive(false);
            }
        }

        private static IEnumerator ReturnWithFade(Encounter pending,BattleOutcome result)
        {
            if(!ReturnFromEncounter(pending,result)){
                Debug.LogError("Could not return from combat.");
                foreach(var root in pending.BattleScene.GetRootGameObjects())foreach(var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))if(b.name=="EndTurnButton")b.interactable=true;
                yield break;
            }
            while(encounter==pending)yield return null;
        }
        private static bool ReturnFromEncounter(Encounter pending, BattleOutcome result)
        {
            pending.Returning = true;
            if (!SceneManager.SetActiveScene(pending.SourceScene))
            {
                pending.Returning = false;
                return false;
            }

            AsyncOperation unloading = SceneManager.UnloadSceneAsync(pending.BattleScene);
            if (unloading == null)
            {
                SceneManager.SetActiveScene(pending.BattleScene);
                pending.Returning = false;
                return false;
            }

            unloading.completed += _ => FinishEncounter(pending, result);
            return true;
        }

        private static void FinishEncounter(Encounter pending, BattleOutcome result)
        {
            if (encounter != pending)
                return;

            foreach (GameObject root in pending.HiddenRoots)
            {
                if (root != null)
                    root.SetActive(true);
            }

            encounter = null;
            pending.OnFinished(result);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            returnScene = null;
            returnDialogue = null;
            battleScene = null;
            outcome = BattleOutcome.None;
            encounter = null;
        }

        private sealed class Encounter
        {
            public readonly Scene SourceScene;
            public readonly Action<BattleOutcome> OnFinished;
            public readonly List<GameObject> HiddenRoots = new List<GameObject>();
            public Scene BattleScene;
            public bool Returning;

            public Encounter(Scene sourceScene, Action<BattleOutcome> onFinished)
            {
                SourceScene = sourceScene;
                OnFinished = onFinished;
            }
        }
    }
}
