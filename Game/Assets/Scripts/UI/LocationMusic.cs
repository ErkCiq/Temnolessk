using System.Collections;
using UnityEngine;
namespace Temnolessk.UI
{
    [DisallowMultipleComponent]
    public sealed class LocationMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0,1)] private float volume=.35f;
        private AudioSource source;
        private bool started,paused;
        public void Configure(AudioClip value){clip=value;}
        public void ChangeClip(AudioClip value){if(clip==value)return;clip=value;if(!source)return;source.Stop();source.clip=value;source.volume=0;paused=false;if(value)source.Play();}
        private void OnEnable(){if(started&&source&&source.clip){source.volume=0;source.Play();paused=false;}}
        private void OnDisable(){if(source)source.Stop();}
        private IEnumerator Start()
        {
            
            source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.clip=clip;source.volume=0;
            while(ScreenFader.IsBusy)yield return null;if(source.clip)source.Play();started=true;
        }
        private void Update()
        {
            if(!started||!source||ScreenFader.IsBusy)return;
            bool silence=DialoguePreferences.PauseActive&&!DialoguePreferences.MusicDuringPause;
            if(!silence&&paused){source.UnPause();paused=false;}
            float goal=silence?0:DialoguePreferences.MusicGain(volume);
            source.volume=Mathf.MoveTowards(source.volume,goal,Time.unscaledDeltaTime*(silence?2f:.30f));
            if(silence&&!paused&&source.volume<=.001f){source.Pause();paused=true;}
        }
    }
}
