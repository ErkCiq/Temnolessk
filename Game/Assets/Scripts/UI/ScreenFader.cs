using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Temnolessk.UI
{
    public sealed class ScreenFader : MonoBehaviour
    {
        private static ScreenFader instance;
        private CanvasGroup curtain;
        private bool busy;
        public static bool IsBusy => instance != null && instance.busy;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => Ensure();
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
            black.GetComponent<Image>().color = Color.black;
            instance = go.AddComponent<ScreenFader>();
            instance.curtain = go.GetComponent<CanvasGroup>();
            instance.curtain.alpha = 1;
            instance.SetBusy(true);
            instance.StartCoroutine(instance.Boot());
            return instance;
        }
        private IEnumerator Boot()
        {
            if(DialoguePreferences.Transitions)yield return new WaitForSecondsRealtime(.35f);
            yield return Fade(0, 1.5f);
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
        // A persistent curtain also handles additive combat and in-scene location changes.
        public static bool TryOperation(Func<IEnumerator> operation)
        {
            var fader=Ensure();if(fader.busy||operation==null)return false;
            fader.SetBusy(true);fader.StartCoroutine(fader.Operation(operation));return true;
        }
        private IEnumerator Operation(Func<IEnumerator> action)
        {
            yield return Fade(1,.45f,SceneMusic());yield return null;
            IEnumerator routine=null;
            try {routine=action();}catch(Exception e){Debug.LogException(e);}
            if(routine!=null){while(true){object current=null;bool more=false;try{more=routine.MoveNext();if(more)current=routine.Current;}catch(Exception e){Debug.LogException(e);break;}if(!more)break;yield return current;}}
            if(DialoguePreferences.Transitions)yield return new WaitForSecondsRealtime(.18f);
            yield return Fade(0,.55f);SetBusy(false);
        }
        public static void QuitWithFade(Action quit)
        {
            var fader = Ensure();
            if (fader.busy) return;
            fader.SetBusy(true);
            fader.StartCoroutine(fader.QuitRoutine(quit));
        }
        private void SetBusy(bool value)
        { busy = value; curtain.blocksRaycasts = value; curtain.interactable = value; }
        private IEnumerator Fade(float target, float seconds, List<AudioLevel> audio = null)
        {
            if(!DialoguePreferences.Transitions)seconds=0;
            float from = curtain.alpha, t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / seconds));
                curtain.alpha = Mathf.Lerp(from, target, k);
                if (audio != null) foreach (var a in audio) if (a.Source != null) a.Source.volume = a.Volume * (1-k);
                yield return null;
            }
            curtain.alpha = target;
            if (audio != null) foreach (var a in audio) if (a.Source != null) a.Source.volume = 0;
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
            bool fromMenu = SceneManager.GetActiveScene().name == "MainMenu";
            var music = SceneMusic();
            yield return Fade(1, fromMenu ? 1f : .65f, music);
            // Give the fully opaque frame a chance to render before loading.
            yield return null;
            float blackStart = Time.realtimeSinceStartup;
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single); }
            catch (Exception ex) { Debug.LogException(ex); }
            if (operation != null)
            {
                Temnolessk.Navigation.BattleNavigation.AbandonForSingleSceneLoad();
                yield return operation;
                yield return null;
                float remaining = (fromMenu ? .85f : .5f) - (Time.realtimeSinceStartup - blackStart);
                if (DialoguePreferences.Transitions && remaining > 0) yield return new WaitForSecondsRealtime(remaining);
            }
            else { PrototypeSaves.ClearPending(); foreach (var a in music) if (a.Source != null) a.Source.volume = a.Volume; }
            yield return Fade(0, fromMenu ? 1.2f : .85f);
            SetBusy(false);
        }
        private IEnumerator QuitRoutine(Action quit)
        { yield return Fade(1, .65f, SceneMusic()); quit?.Invoke(); SetBusy(false); }
    }
}
