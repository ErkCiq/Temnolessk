using UnityEngine;
namespace Temnolessk.UI
{
    public static class DialoguePreferences
    {
        public static float Height => Mathf.Clamp(PlayerPrefs.GetFloat("VN.Height", .20f), .18f,.45f);
        public static float Opacity => Mathf.Clamp(PlayerPrefs.GetFloat("VN.Opacity", 1f), .2f,1f);
        public static float TextScale => Mathf.Clamp(PlayerPrefs.GetFloat("VN.TextScale", 1f), .75f,1.75f);
        public static float TextSpeed => Mathf.Clamp(PlayerPrefs.GetFloat("VN.TextSpeed",45),10,120);
        public static bool InstantText => PlayerPrefs.GetInt("VN.Instant",0)!=0;
        public static bool Transitions => PlayerPrefs.GetInt("VN.Transitions",1)!=0;
        public static float Master => Mathf.Clamp01(PlayerPrefs.GetFloat("VN.Master",1));
        public static float Music => Mathf.Clamp01(PlayerPrefs.GetFloat("VN.Music",.35f));
        public static bool MusicDuringPause => PlayerPrefs.GetInt("VN.PauseMusic",1)!=0;
        public static bool PauseActive {get;set;}
        public static float MusicGain(float baseline) => Mathf.Clamp01(baseline*Music/.35f);
        public static void Set(float height,float opacity,float scale)
        {
            PlayerPrefs.SetFloat("VN.Height",Mathf.Clamp(height,.18f,.45f));
            PlayerPrefs.SetFloat("VN.Opacity",Mathf.Clamp(opacity,.2f,1f));
            PlayerPrefs.SetFloat("VN.TextScale",Mathf.Clamp(scale,.75f,1.75f));
        }
        public static void Flush()=>PlayerPrefs.Save();
        public static void SetSpeed(float v){PlayerPrefs.SetFloat("VN.TextSpeed",Mathf.Clamp(v,10,120));}
        public static void SetInstant(bool v)=>SetBool("VN.Instant",v);
        public static void SetTransitions(bool v)=>SetBool("VN.Transitions",v);
        public static void SetPauseMusic(bool v)=>SetBool("VN.PauseMusic",v);
        private static void SetBool(string key,bool value){PlayerPrefs.SetInt(key,value?1:0);PlayerPrefs.Save();}
        public static void SetMaster(float v){PlayerPrefs.SetFloat("VN.Master",Mathf.Clamp01(v));AudioListener.volume=Master;}
        public static void SetMusic(float v){PlayerPrefs.SetFloat("VN.Music",Mathf.Clamp01(v));}
        public struct Video
        {
            public FullScreenMode Mode;
            public int Width, Height, FPS;
            public bool VSync;
        }
        public static Video CurrentVideo => new Video {
            Mode=(FullScreenMode)PlayerPrefs.GetInt("VN.Video.Mode",(int)Screen.fullScreenMode),
            Width=PlayerPrefs.GetInt("VN.Video.Width",Screen.width), Height=PlayerPrefs.GetInt("VN.Video.Height",Screen.height),
            FPS=PlayerPrefs.GetInt("VN.Video.FPS",Application.targetFrameRate>0?Application.targetFrameRate:-1), VSync=PlayerPrefs.GetInt("VN.Video.VSync",QualitySettings.vSyncCount>0?1:0)!=0};
        public static Video DefaultVideo => new Video { Mode=FullScreenMode.FullScreenWindow,
            Width=Mathf.Max(640,Screen.currentResolution.width),Height=Mathf.Max(360,Screen.currentResolution.height),FPS=60,VSync=true};
        public static void ApplyVideo(Video v)
        {
            QualitySettings.vSyncCount=v.VSync?1:0;
            Application.targetFrameRate=v.FPS>0?v.FPS:-1;
#if !UNITY_EDITOR
            Screen.SetResolution(Mathf.Max(640,v.Width),Mathf.Max(360,v.Height),v.Mode);
#endif
        }
        public static void SaveVideo(Video v)
        {
            PlayerPrefs.SetInt("VN.Video.Mode",(int)v.Mode);PlayerPrefs.SetInt("VN.Video.Width",v.Width);PlayerPrefs.SetInt("VN.Video.Height",v.Height);
            PlayerPrefs.SetInt("VN.Video.FPS",v.FPS);PlayerPrefs.SetInt("VN.Video.VSync",v.VSync?1:0);PlayerPrefs.Save();
        }
        public static void ResetInterface(){Set(.20f,1,1);SetSpeed(45);SetInstant(false);SetTransitions(true);}
        public static void ResetAudio(){SetMaster(1);SetMusic(.35f);SetPauseMusic(true);}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset()=>PauseActive=false;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] private static void Init()
        {
            AudioListener.volume=Master;
            if(PlayerPrefs.HasKey("VN.Video.Mode"))ApplyVideo(CurrentVideo);
        }
    }
}
