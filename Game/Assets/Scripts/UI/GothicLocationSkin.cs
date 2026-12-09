using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    [DisallowMultipleComponent]
    public sealed class GothicLocationSkin : MonoBehaviour
    {
        [SerializeField] private Button[] buttons;
        [SerializeField] private Image dialoguePanel, nameplate;
        [SerializeField] private CanvasGroup hud;
        public void Configure(Button[] targets, Image panel, Image plate, CanvasGroup group)
        { buttons = targets; dialoguePanel = panel; nameplate = plate; hud = group; }
        private static Sprite Load(string name) => Resources.Load<Sprite>("TemnolesskGothic/" + name);
        private static void Skin(Image image, Sprite sprite, Color fallback, float multiplier)
        {
            if (!image) return;
            image.overrideSprite = null;
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = sprite != null ? Color.white : fallback;
        }
        private void Awake()
        {
            Skin(dialoguePanel, Load("dialog_box"), new Color(.075f,.045f,.045f,.95f), 3f);
            Skin(nameplate, Load("name_plate"), new Color(.22f,.085f,.10f,.98f), 3f);
            var choice = Load("choice_hover") ?? Load("button_hover");
            if (buttons != null) foreach (var b in buttons)
            {
                if (!b || !b.image) continue;
                Skin(b.image, choice, new Color(.28f,.10f,.13f,1), 3f);
                b.targetGraphic = b.image;
                b.spriteState = new SpriteState();
                var c = ColorBlock.defaultColorBlock;
                c.normalColor = new Color(.87f,.80f,.76f,1);
                c.highlightedColor = Color.white;
                c.selectedColor = new Color(.96f,.9f,.83f,1);
                c.pressedColor = new Color(.68f,.53f,.52f,1);
                c.disabledColor = new Color(.5f,.47f,.46f,.65f);
                c.fadeDuration = .15f;
                b.colors = c; b.transition = Selectable.Transition.ColorTint;
                if (!b.GetComponent<AnimatedButton>()) b.gameObject.AddComponent<AnimatedButton>();
            }
            if (hud) { hud.alpha = 0; hud.interactable = false; hud.blocksRaycasts = false; }
        }
        private IEnumerator Start()
        {
            while (ScreenFader.IsBusy) yield return null;
            if (!hud) yield break;
            float t = 0;
            while (DialoguePreferences.Transitions && t < .4f) { t += Time.unscaledDeltaTime; hud.alpha = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.4f)); yield return null; }
            hud.alpha = 1; hud.interactable = true; hud.blocksRaycasts = true;
        }
    }
}
