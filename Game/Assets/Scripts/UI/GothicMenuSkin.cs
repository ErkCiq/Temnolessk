using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    public sealed class GothicMenuSkin : MonoBehaviour
    {
        [SerializeField] private Button[] buttons;
        [SerializeField] private CanvasGroup content;
        private readonly List<CanvasGroup> intro = new List<CanvasGroup>();
        private AudioSource music;
        private float musicVolume, elapsed;
        private bool ready;
        public void Configure(Button[] targets, CanvasGroup group) { buttons = targets; content = group; }

        private void Awake()
        {
            var skin = Resources.Load<Sprite>("TemnolesskGothic/button_hover");
            if (content != null) { content.alpha = 1f; content.interactable = false; content.blocksRaycasts = false; }
            AddIntro(transform.Find("Title"));
            if (buttons != null) foreach (var b in buttons)
            {
                if (b == null) continue;
                var img = b.image;
                if (img != null)
                {
                    b.transition = Selectable.Transition.None;
                    b.spriteState = new SpriteState();
                    img.overrideSprite = null;
                    if (skin != null) { img.sprite = skin; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 2f; img.color = Color.white; }
                    else { img.color = new Color(.26f,.105f,.12f,1f); }
                    img.canvasRenderer.SetColor(Color.white);
                    b.targetGraphic = img;
                    var colors = ColorBlock.defaultColorBlock;
                    colors.normalColor = new Color(.86f,.79f,.75f,1f);
                    colors.highlightedColor = Color.white;
                    colors.selectedColor = colors.normalColor;
                    colors.pressedColor = new Color(.70f,.59f,.56f,1f);
                    colors.disabledColor = new Color(.47f,.44f,.42f,1f);
                    colors.colorMultiplier = 1f;
                    colors.fadeDuration = .18f;
                    b.colors = colors;
                    b.transition = Selectable.Transition.ColorTint;
                }
                if (b.GetComponent<AnimatedButton>() == null) b.gameObject.AddComponent<AnimatedButton>();
                AddIntro(b.transform);
            }
            music = GetComponent<AudioSource>();
            if (music != null) { musicVolume = music.volume; music.volume = 0f; }
        }

        private void AddIntro(Transform item)
        {
            if (item == null) return;
            var g = item.GetComponent<CanvasGroup>();
            if (g == null) g = item.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f; intro.Add(g);
        }

        private void Update()
        {
            if (ready) { if(music!=null&&!ScreenFader.IsBusy)music.volume=Mathf.MoveTowards(music.volume,DialoguePreferences.MusicGain(musicVolume),Time.unscaledDeltaTime*3f); return; }
            elapsed += Time.unscaledDeltaTime;
            if(!DialoguePreferences.Transitions)elapsed=2.5f;
            for (int i = 0; i < intro.Count; i++)
                if (intro[i] != null) intro[i].alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .40f - i * .12f) / .95f));
            if (music != null) music.volume = DialoguePreferences.MusicGain(musicVolume) * Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 2.5f));
            if (elapsed >= 2.5f && !ScreenFader.IsBusy)
            {
                if (content != null) { content.interactable = true; content.blocksRaycasts = true; }
                ready = true;
            }
        }
    }
}
