using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Temnolessk.Navigation;
using Temnolessk.Gameplay.Narrative;
using Temnolessk.Gameplay;
namespace Temnolessk.UI
{
    // Stage 5 narrative saves. Prototype-v1 files are deliberately left untouched.
    public static class PrototypeSaves
    {
        [Serializable] public sealed class Data { public int version=2; public NarrativeSaveData narrative; public string scene,location,date; public int line; public string[] history; }
        public const int ManualSlots=6;
        public const int Slots=7;
        public const int CheckpointSlot=7;
        private static Data pending;
        private static readonly string[] Scenes={"TownSquare","Tavern","Church","Casino","MayorHouse"};
        private static string PathFor(int slot)=>Path.Combine(Application.persistentDataPath,"Saves",slot==CheckpointSlot?"narrative-v2-before-combat.json":"narrative-v2-slot-"+slot+".json");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset()=>pending=null;
        public static void ClearPending()=>pending=null;
        public static Data Read(int slot)
        {
            if(slot<1||slot>Slots)return null;
            try{var path=PathFor(slot);if(!File.Exists(path))return null;var d=JsonUtility.FromJson<Data>(File.ReadAllText(path));return d!=null&&d.version==2&&d.scene=="TownSquare"&&d.narrative!=null&&d.narrative.Version==1&&d.narrative.State!=null&&d.history!=null?d:null;}
            catch(Exception e){Debug.LogWarning("Save read failed: "+e.Message);return null;}
        }
        public static bool Exists(int slot)=>File.Exists(PathFor(slot));
        public static bool Write(int slot,VNDialogue vn,string location,out string error)
        {
            error=null;if(slot<1||slot>ManualSlots||!vn||!vn.ReadyToSave||!vn.Presenter){error="Сохранение сейчас недоступно.";return false;}
            return WriteCore(slot,vn,location,out error);
        }
        public static bool WriteCheckpoint(VNDialogue vn,string location,out string error)
        {
            error=null;if(!vn||!vn.Presenter){error="Автосохранение недоступно.";return false;}
            return WriteCore(CheckpointSlot,vn,location,out error);
        }
        private static bool WriteCore(int slot,VNDialogue vn,string location,out string error)
        {
            error = null;
            try{
                var history=DialogueHistory.Entries.ToList();var entry=vn.PendingHistoryEntry;if(!string.IsNullOrWhiteSpace(entry))history.Add(entry);
                var d=new Data{scene=vn.gameObject.scene.name,location=location,date=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),line=vn.CurrentLine,narrative=vn.Presenter.Export(),history=history.ToArray()};
                if(!Scenes.Contains(d.scene))throw new InvalidOperationException("Unsupported scene");
                var path=PathFor(slot);Directory.CreateDirectory(Path.GetDirectoryName(path));var tmp=path+".tmp";File.WriteAllText(tmp,JsonUtility.ToJson(d,true));
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);return true;
            }catch(Exception e){Debug.LogException(e);error="Не удалось записать сохранение.";return false;}
        }
        public static bool Load(int slot)
        {
            var d=Read(slot);if(d==null)return false;
            // Validate using an isolated state before discarding the active session.
            try{var asset=Resources.Load<TextAsset>("Narrative/FirstDaySlice");using(var test=new NarrativeController(NarrativeStory.LoadJson(asset.text),new GameState()))if(!test.TryRestoreState(d.narrative))return false;}
            catch(Exception e){Debug.LogWarning(e.Message);return false;}
            if(!SceneNavigation.TryLoad(d.scene))return false;pending=d;return true;
        }
        public static Data TakePending(string scene){if(pending==null||pending.scene!=scene)return null;var d=pending;pending=null;return d;}
    }
}
