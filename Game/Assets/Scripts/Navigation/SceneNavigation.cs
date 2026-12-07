using UnityEngine;
using UnityEngine.SceneManagement;

namespace Temnolessk.Navigation
{
    public sealed class SceneNavigation : MonoBehaviour
    {
        [SerializeField] private string destination;
        public void SetDestination(string sceneName) => destination = sceneName;
        public void Navigate() => TryLoad(destination);

        public static bool TryLoad(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning("Scene is not available in the active build: " + sceneName);
                return false;
            }
            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }
    }
}
