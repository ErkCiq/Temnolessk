using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Temnolessk.Navigation;
using Temnolessk.Gameplay.Narrative;
using Temnolessk.Gameplay;
namespace Temnolessk.UI
{
    // v3 writes never replace a legacy slot. Read v2 only when there is no v3 file.
    public static class PrototypeSaves
    {
        [Serializable] public sealed class Data : DialogueSaveData { }
        public const int ManualSlots=6;
        public const int Slots=7;
        public const int CheckpointSlot=7;
        private static Data pending;
        private static string PathFor(int slot, int version = 3)
        {
            string suffix = slot == CheckpointSlot ? "before-combat" : "slot-" + slot;
            return Path.Combine(Application.persistentDataPath, "Saves", $"narrative-v{version}-{suffix}.json");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Reset()=>pending=null;
        public static void ClearPending()=>pending=null;
        public static Data Read(int slot)
        {
            if(slot<1||slot>Slots)return null;
            try
            {
                int version = File.Exists(PathFor(slot)) ? 3 : 2;
                string path = PathFor(slot, version);
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<Data>(File.ReadAllText(path));
                return d != null && d.version == version && d.HasHeader ? d : null;
            }
            catch(Exception e){Debug.LogWarning("Save read failed: "+e.Message);return null;}
        }
        public static bool Exists(int slot)=>File.Exists(PathFor(slot)) || File.Exists(PathFor(slot, 2));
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
        internal static Data Capture(VNDialogue vn, string location)
        {
            var d = new Data
            {
                version = 3,
                scene = vn.gameObject.scene.name,
                location = location,
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                narrative = vn.Presenter.Export(),
                dialogue = vn.Presenter.CaptureDialogue(),
                history = DialogueHistory.Entries.ToArray()
            };
            if (!d.HasHeader || d.dialogue.nodeId != d.narrative.NodeId)
                throw new InvalidOperationException("Inconsistent dialogue snapshot");
            return d;
        }

        private static bool WriteCore(int slot,VNDialogue vn,string location,out string error)
        {
            error = null;
            try{
                var d = Capture(vn, location);
                var story = vn.Presenter.Story;
                DialogueFiles.Commit(PathFor(slot), JsonUtility.ToJson(d, true), json =>
                {
                    var copy = JsonUtility.FromJson<Data>(json);
                    if (copy == null || copy.version != 3 || !copy.HasHeader ||
                        !copy.history.SequenceEqual(d.history) ||
                        JsonUtility.ToJson(copy.narrative) != JsonUtility.ToJson(d.narrative) ||
                        JsonUtility.ToJson(copy.dialogue) != JsonUtility.ToJson(d.dialogue)) return false;
                    using (var probe = new NarrativeController(story, new GameState()))
                        return copy.TryRestore(probe, out var restored) &&
                            (slot == CheckpointSlot) == (restored.Node.Kind == NarrativeNodeKind.CombatHandoff);
                });
                return true;
            }catch(Exception e){Debug.LogException(e);error="Не удалось записать сохранение.";return false;}
        }
        public static bool Load(int slot)
        {
            var d=Read(slot);if(d==null)return false;
            // Validate using an isolated state before discarding the active session.
            try{var asset=Resources.Load<TextAsset>("Narrative/FirstDaySlice");using(var test=new NarrativeController(NarrativeStory.LoadJson(asset.text),new GameState()))if(!d.TryRestore(test, out var restored) ||
                    (slot == CheckpointSlot) != (restored.Node.Kind == NarrativeNodeKind.CombatHandoff)) return false;}
            catch(Exception e){Debug.LogWarning(e.Message);return false;}
            if(!SceneNavigation.TryLoad(d.scene))return false;pending=d;return true;
        }
        public static Data TakePending(string scene){if(pending==null||pending.scene!=scene)return null;var d=pending;pending=null;return d;}
    }
}
