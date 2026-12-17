using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // Presentation only. Existing Button listeners, hit areas and layout are unchanged.
    [DefaultExecutionOrder(10000)]
    internal sealed class GothicButtonSkin : MonoBehaviour
    {
        private Sprite skin;
        private Texture2D texture;
        private readonly System.Collections.Generic.HashSet<Button> styled = new System.Collections.Generic.HashSet<Button>();
        private float refreshAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var host = new GameObject("Temnolessk button theme");
            DontDestroyOnLoad(host);
            host.AddComponent<GothicButtonSkin>();
        }

        void Awake()
        {
            var raw = Resources.Load<TextAsset>("TemnolesskPolish/ButtonRaw");
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!raw || !ImageConversion.LoadImage(texture, raw.bytes))
            {
                Debug.LogError("Button texture failed to load");
                enabled = false;
                return;
            }
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var tex=texture;
            skin = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(38, 19, 38, 19));
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .12f;
            styled.RemoveWhere(item=>!item);
            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var b in buttons)
            {
                if (!b || !b.isActiveAndEnabled || !b.image) continue;
                var img = b.image;
                if (img.sprite == skin && img.type == Image.Type.Sliced &&
                    styled.Contains(b)) continue;
                // Only wide, visible, explicitly labelled UGUI buttons. Never skin cards,
                // icon controls, sliders, invisible dialogue advance targets or scrollbars.
                var r = (RectTransform)b.transform;
                if (r.rect.height < 20f || r.rect.width < 80f ||
                    r.rect.width / r.rect.height < 1.65f ||
                    img.color.a < .15f || b.transform.Find("Card emblem")) continue;
                if (b.name.ToLowerInvariant().Contains("advance") ||
                    b.GetComponentInParent<Temnolessk.Battle.CardButton>()) continue;
                var labels = b.GetComponentsInChildren<TMP_Text>(true);
                if (labels.Length != 1 || string.IsNullOrWhiteSpace(labels[0].text)) continue;
                // A label belongs to this button, not an unrelated deeply nested widget.
                var lp = labels[0].transform.parent;
                if (labels[0].transform != b.transform && lp != b.transform &&
                    (!lp || lp.parent != b.transform)) continue;
                styled.Add(b);
                img.overrideSprite = null;
                img.sprite = skin;
                img.type = Image.Type.Sliced;
                img.preserveAspect = false;
                img.pixelsPerUnitMultiplier = 2.1f;
                foreach(string id in new[]{"Border top","Border bottom","Border"})
                {
                    var trim=b.transform.Find(id);
                    if(trim && !trim.GetComponentInChildren<TMP_Text>(true)) trim.gameObject.SetActive(false);
                }
                img.color = Color.white;
                b.transition = Selectable.Transition.ColorTint;
                var colors = ColorBlock.defaultColorBlock;
                colors.normalColor = new Color(.90f, .86f, .82f);
                colors.highlightedColor = Color.white;
                colors.selectedColor = colors.highlightedColor;
                colors.pressedColor = new Color(.70f, .62f, .58f);
                colors.disabledColor = new Color(.46f, .43f, .42f, .72f);
                colors.fadeDuration = .13f;
                b.colors = colors;
                labels[0].color = new Color(1f, .93f, .80f);
                var margin = labels[0].margin;
                margin.x = Mathf.Max(margin.x, 10f);
                margin.z = Mathf.Max(margin.z, 10f);
                labels[0].margin = margin;
                if (!b.GetComponent<AnimatedButton>()) b.gameObject.AddComponent<AnimatedButton>();
            }
        }

        void OnDestroy()
        {
            if (skin) Destroy(skin);
            if (texture) Destroy(texture);
        }
    }
}
