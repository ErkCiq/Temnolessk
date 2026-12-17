using System.Collections.Generic;
using Temnolessk.Gameplay.Narrative;
using UnityEngine;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // Rebuild persistent visuals on load. Transient cues only run on a fresh line entry.
    internal sealed class DialogueStage
    {
        private readonly PortraitLighting portrait;
        private readonly Image[] slots = new Image[3];
        private readonly Image shade;
        private readonly AudioSource audio;
        private readonly HashSet<string> missing = new HashSet<string>();

        public DialogueStage(Transform root)
        {
            var layer = root.Find("CharacterLayer");
            if (layer)
            {
                shade = Create(layer, "Dialogue lighting", 0f, 1f);
                portrait = new PortraitLighting(layer);
                for (int i = 0; i < slots.Length; ++i)
                {
                    float x = .5f + (i - 1) * .24f;
                    slots[i] = Create(layer, ((DialogueSlot)i).ToString(), x - .24f, x + .24f);
                    slots[i].preserveAspect = true;
                }
            }
            else Debug.LogWarning("Missing CharacterLayer. Continuing in text mode.");
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            audio.volume = .35f;
        }

        internal static Image Create(Transform parent, string name, float left, float right)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = parent.gameObject.layer;
            var image = go.GetComponent<Image>();
            var rect = image.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        public void Tick(float dt) => portrait?.Tick(dt);
        public void Dispose() => portrait?.Dispose();

        public void Present(DialogueLine line, bool restoring, string background)
        {
            audio.Stop();
            Sprite pose = null;
            if (shade)
            {
                foreach (var image in slots)
                {
                    image.enabled = false;
                    image.sprite = null;
                }
                shade.enabled = line.Visual != DialogueVisual.None;
                shade.color = new Color(0, 0, 0, line.Visual == DialogueVisual.Dim ? .16f : .08f);
                foreach (var actor in line.Actors)
                {
                    var path = "Dialogue/Actors/" + actor.SpriteId + "/";
                    var keyForPose = path + actor.Emotion;
                    var sprite = Resources.Load<Sprite>(keyForPose);
                    if (!sprite && actor.Emotion != "neutral" && missing.Add(keyForPose))
                        Debug.Log("Missing dialogue pose, trying neutral: " + keyForPose);
                    if (!sprite && actor.Emotion != "neutral") sprite = Resources.Load<Sprite>(path + "neutral");
                    if (!sprite)
                    {
                        if (missing.Add(path)) Debug.Log("Optional dialogue portrait not found: " + path);
                        continue;
                    }
                    if (actor.Id == "keeper" && actor.Slot == DialogueSlot.Right)
                    {
                        pose = sprite;
                        continue;
                    }
                    var image = slots[(int)actor.Slot];
                    image.sprite = sprite;
                    float brightness = line.SpeakerId == actor.Id || line.SpeakerId == "narrator" ? 1f : .76f;
                    image.color = new Color(brightness, brightness, brightness, 1f);
                    image.enabled = true;
                }
            }
            portrait?.Show(pose, background == "tavern", restoring, line.Visual);
            if (restoring || string.IsNullOrEmpty(line.Sound)) return;
            string key = "Dialogue/Sounds/" + line.Sound;
            var clip = Resources.Load<AudioClip>(key);
            if (clip) audio.PlayOneShot(clip);
            else if (missing.Add(key)) Debug.LogWarning("Missing dialogue sound: " + key);
        }
    }
}
