using TMPro;
using UnityEngine;

namespace Temnolessk.UI
{
    public sealed class TemnolesskMainMenu : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;

        public void SetStatusLabel(TMP_Text label) => status = label;

        public void NewGame()
        {
            if (status != null)
                status.text = "Начало игры станет доступно после добавления первой локации.";
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
