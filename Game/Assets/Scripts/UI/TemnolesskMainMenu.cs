using TMPro;
using UnityEngine;
using Temnolessk.Navigation;

namespace Temnolessk.UI
{
    public sealed class TemnolesskMainMenu : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;
        public void SetStatusLabel(TMP_Text label) => status = label;

        public void NewGame()
        {
            if (ScreenFader.IsBusy) return;
            if (!SceneNavigation.TryLoad("TownSquare") && status != null)
                status.text = "Первая локация пока недоступна.";
        }

        public void Quit()
        {
            ScreenFader.QuitWithFade(QuitNow);
        }

        private static void QuitNow()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
