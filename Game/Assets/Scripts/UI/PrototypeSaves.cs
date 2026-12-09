using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Temnolessk.Navigation;
namespace Temnolessk.UI
{
    // Stage 4 checkpoint format. Intentionally separate from future narrative saves.
    public static class PrototypeSaves
    {
        [Serializable] public sealed class Data { public int version=1; public string scene,location,date; public int line; public string[] history; }
        public const int Slots=6;
        private static Data pending;
        private static readonly string[] Scenes={"TownSquare","Tavern","Church","Casino","MayorHouse"};
        private static string PathFor(int slot)=>Path.Combine(Application.persistentDataPath,"Saves","prototype-v1-slot-"+slot+".json");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset()=>pending=null;
        public static void ClearPending()=>pending=null;
        public static Data Read(int slot)
        {
            if(slot<1||slot>Slots)return null;
            try{var path=PathFor(slot);if(!File.Exists(path))return null;var d=JsonUtility.FromJson<Data>(File.ReadAllText(path));return d!=null&&d.version==1&&Scenes.Contains(d.scene)&&d.line>=0&&d.history!=null?d:null;}
            catch(Exception e){Debug.LogWarning("Save read failed: "+e.Message);return null;}
        }
        public static bool Exists(int slot)=>File.Exists(PathFor(slot));
        public static bool Write(int slot,VNDialogue vn,string location,out string error)
        {
            error=null;if(slot<1||slot>Slots||!vn||!vn.ReadyToSave){error="Сохранение сейчас недоступно.";return false;}
            try{
                var history=DialogueHistory.Entries.ToList();var entry=vn.PendingHistoryEntry;if(!string.IsNullOrWhiteSpace(entry))history.Add(entry);
                var d=new Data{scene=vn.gameObject.scene.name,location=location,date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),line=vn.CurrentLine,history=history.ToArray()};
                if(!Scenes.Contains(d.scene))throw new InvalidOperationException("Unsupported scene");
                var path=PathFor(slot);Directory.CreateDirectory(Path.GetDirectoryName(path));var tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(d,true));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);return true;
            }catch(Exception e){Debug.LogException(e);error="Не удалось записать сохранение.";return false;}
        }
        public static bool Load(int slot)
        {
            var d=Read(slot);if(d==null||!SceneNavigation.TryLoad(d.scene))return false;pending=d;return true;
        }
        public static Data TakePending(string scene){if(pending==null||pending.scene!=scene)return null;var d=pending;pending=null;return d;}
    }
}
