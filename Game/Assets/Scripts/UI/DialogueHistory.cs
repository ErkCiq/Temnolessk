using System.Collections.Generic;
namespace Temnolessk.UI
{
    public static class DialogueHistory
    {
        private static readonly List<string> entries = new List<string>();
        public static IReadOnlyList<string> Entries => entries;
        public static void Clear() => entries.Clear();
        public static void Restore(string[] saved){entries.Clear();if(saved!=null)entries.AddRange(saved); }
        internal static void RecordCompletion(Gameplay.Narrative.DialogueCursor cursor, string location)
        {
            if (!cursor.Finish()) return;
            var line = cursor.Current;
            Add(location, line.SpeakerId == "narrator" ? "Рассказчик" : line.Speaker, line.Text);
        }

        public static void Add(string location, string speaker, string text)
        {
            if (!string.IsNullOrWhiteSpace(text)) entries.Add(location + " · " + speaker + "\n" + text);
        }
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Clear();
    }
}
