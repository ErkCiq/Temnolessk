using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Temnolessk.Navigation;
namespace Temnolessk.UI
{
    public sealed class TemnolesskMainMenu : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;
        private SettingsPanel settings;
        private Button[] buttons;
        private bool[] previous;
        private bool opened,moving;
        public void SetStatusLabel(TMP_Text label)=>status=label;
        private void Start()
        {
            var target=transform.Find("Settings");var sample=transform.Find("NewGame");
            if(!target||!sample||!(transform is RectTransform root))return;
            var button=target.GetComponent<Button>();var template=sample.GetComponent<Button>();if(!button||!template)return;
            var font=button.GetComponentInChildren<TMP_Text>(true);if(!font)return;
            buttons=GetComponentsInChildren<Button>(true);button.interactable=true;font.color=new Color(.96f,.89f,.76f);button.onClick.RemoveAllListeners();button.onClick.AddListener(OpenSettings);
            settings=new SettingsPanel(root,template,font,CloseSettings,null);
        }
        private void OpenSettings()
        {
            if(opened||moving||ScreenFader.IsBusy||settings==null)return;
            opened=true;moving=true;previous=buttons.Select(b=>b&&b.interactable).ToArray();foreach(var b in buttons)if(b)b.interactable=false;
            settings.Prepare();StartCoroutine(Change(null,settings.Root));
        }
        private void CloseSettings()
        {if(!opened||moving)return;if(settings.HandleEscape())return;settings.BeforeClose();moving=true;StartCoroutine(Change(settings.Root,null));}
        private IEnumerator Change(RectTransform from,RectTransform to)
        {yield return ModalMotion.Move(from,to);if(!to){opened=false;for(int i=0;i<buttons.Length;i++)if(buttons[i])buttons[i].interactable=previous[i];}moving=false;}
        private void Update()
        {
            if(!opened||settings==null)return;settings.Tick();var kb=UnityEngine.InputSystem.Keyboard.current;
            if(!moving&&kb!=null&&kb.escapeKey.wasPressedThisFrame)CloseSettings();
        }
        public void NewGame()
        {
            if(opened||ScreenFader.IsBusy)return;
            if(SceneNavigation.TryLoad("TownSquare"))DialogueExtras.ResetSession();else if(status!=null)status.text="Первая локация пока недоступна.";
        }
        public void Quit()=>ScreenFader.QuitWithFade(QuitNow);
        private static void QuitNow(){
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        }
    }
}
