using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    /// <summary>
    /// Fills its parent RectTransform with an image, scaling the rect so the
    /// picture always covers the full area without stretching or letterboxing.
    /// Uses Image.Type.Simple + AspectRatioFitter (EnvelopeParent).
    /// Uses the sprite assigned to the Image when no override is provided.
    /// </summary>
    [RequireComponent(typeof(Image))]
    [RequireComponent(typeof(AspectRatioFitter))]
    [DisallowMultipleComponent]
    public sealed class BackgroundCover : MonoBehaviour
    {
        [Tooltip("Optional sprite to display. Leave null to keep the sprite already set on the Image.")]
        [SerializeField] private Sprite sprite;

        [Tooltip("Tint applied on top of the sprite.")]
        [SerializeField] private Color tint = Color.white;

        private Image image;
        private AspectRatioFitter fitter;

        private void Awake()
        {
            image = GetComponent<Image>();
            fitter = GetComponent<AspectRatioFitter>();
            Configure();
        }

        private void OnValidate()
        {
            if (image == null) image = GetComponent<Image>();
            if (fitter == null) fitter = GetComponent<AspectRatioFitter>();
            Configure();
        }

        private void Configure()
        {
            if (image == null || fitter == null) return;

            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;

            // EnvelopeParent: the rect is scaled up so that it fully covers the
            // parent rect while keeping the sprite's aspect ratio (no distortion).
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            if (sprite != null) image.sprite = sprite;
            fitter.aspectRatio = SpriteAspect(image.overrideSprite != null ? image.overrideSprite : image.sprite);
            image.color = tint;
        }

        private static float SpriteAspect(Sprite s)
        {
            return s != null && s.rect.height > 0f
                ? (float)s.rect.width / s.rect.height
                : 16f / 9f;
        }

        /// <summary>Replaces the displayed sprite at runtime.</summary>
        public void SetSprite(Sprite newSprite)
        {
            sprite = newSprite;
            if (image != null)
            {
                image.overrideSprite = null;
                image.sprite = newSprite;
            }
            if (fitter != null) fitter.aspectRatio = SpriteAspect(newSprite);
        }

        /// <summary>Replaces the tint at runtime.</summary>
        public void SetTint(Color newTint)
        {
            tint = newTint;
            if (image != null) image.color = newTint;
        }
    }
}
