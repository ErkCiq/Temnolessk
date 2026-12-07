using Temnolessk.Battle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Temnolessk.Navigation
{
    public static class BattleNavigation
    {
        private static string returnScene;
        private static string returnDialogue;
        private static string battleScene;
        private static BattleOutcome outcome;

        public static bool CanReturn
        {
            get
            {
                Scene activeScene = SceneManager.GetActiveScene();
                return !string.IsNullOrEmpty(returnScene)
                    && outcome == BattleOutcome.None
                    && (activeScene.name == battleScene || activeScene.path == battleScene);
            }
        }

        public static bool TryStart(string destination, string scene, string dialogue)
        {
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            returnScene = null;
            returnDialogue = null;
            battleScene = null;
            outcome = BattleOutcome.None;
        }
    }
}
