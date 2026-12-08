using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    // One persistent overlay, independent of the scene and local UI assets.
    public sealed class ScreenFader : MonoBehaviour
    {
        private static ScreenFader instance;
        private CanvasGroup curtain;
        private bool busy;
        public static bool IsBusy => instance != null && instance.busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() { Ensure(); }

        private static ScreenFader Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("Temnolessk Screen Fader", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            var black = new GameObject("Black curtain", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(go.transform, false);
            var rect = (RectTransform)black.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = black.GetComponent<Image>(); image.color = Color.black; image.raycastTarget = true;
            instance = go.AddComponent<ScreenFader>();
            instance.curtain = go.GetComponent<CanvasGroup>();
            instance.curtain.alpha = 1f;
            instance.SetBusy(true);
            return instance;
        }

        private void Start() { StartCoroutine(Boot()); }
        private IEnumerator Boot()
        {
            yield return new WaitForSecondsRealtime(.35f);
            yield return Fade(0f, 1.5f);
            SetBusy(false);
        }

        public static bool TryTransition(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
            var fader = Ensure();
            if (fader.busy) return false;
            fader.SetBusy(true);
            fader.StartCoroutine(fader.Transition(sceneName));
            return true;
        }

        public static void QuitWithFade(Action quit)
        {
            var fader = Ensure();
            if (fader.busy) return;
            fader.SetBusy(true);
            fader.StartCoroutine(fader.QuitRoutine(quit));
        }

        private void SetBusy(bool value)
        {
            busy = value; curtain.blocksRaycasts = value; curtain.interactable = value;
        }

        private IEnumerator Fade(float target, float seconds, List<AudioLevel> audio = null)
        {
            float from = curtain.alpha, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / seconds));
                curtain.alpha = Mathf.Lerp(from, target, k);
                if (audio != null) foreach (var a in audio) if (a.Source != null) a.Source.volume = a.Volume * (1f - k);
                yield return null;
            }
            curtain.alpha = target;
            if (audio != null) foreach (var a in audio) if (a.Source != null) a.Source.volume = 0f;
        }

        private struct AudioLevel { public AudioSource Source; public float Volume; }
        private static List<AudioLevel> SceneMusic()
        {
            var list = new List<AudioLevel>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var a in root.GetComponentsInChildren<AudioSource>(false))
                    if (a.isPlaying && a.loop && a.spatialBlend < .01f)
                        list.Add(new AudioLevel { Source = a, Volume = a.volume });
            return list;
        }

        private IEnumerator Transition(string sceneName)
        {
            var music = SceneMusic();
            yield return Fade(1f, .65f, music);
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single); }
            catch (Exception ex) { Debug.LogException(ex); }
            if (operation != null) { yield return operation; yield return null; }
            else foreach (var a in music) if (a.Source != null) a.Source.volume = a.Volume;
            yield return Fade(0f, .85f);
            SetBusy(false);
        }

        private IEnumerator QuitRoutine(Action quit)
        {
            yield return Fade(1f, .65f, SceneMusic());
            quit?.Invoke();
        }
    }
}
