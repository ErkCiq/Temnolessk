using System;

namespace Temnolessk.Gameplay.Narrative
{
    // Outer save format. NarrativeSaveData and GameStateSnapshot keep their existing versions.
    [Serializable]
    public class DialogueSaveData
    {
        public int version;
        public NarrativeSaveData narrative;
        public string scene, location, date;
        public int line; // v2 metadata only. Never used to seek a structured node.
        public string[] history;
        public DialogueBookmark dialogue;

        public bool HasHeader => (version == 2 || version == 3 && dialogue != null)
            && scene == "TownSquare" && narrative != null && narrative.Version == 1
            && narrative.State != null && history != null
            && !Array.Exists(history, entry => string.IsNullOrWhiteSpace(entry));

        public bool TryRestore(NarrativeController controller, out DialogueCursor cursor)
        {
            cursor = null;
            if (!HasHeader || controller == null ||
                !controller.Story.TryGetNode(narrative.NodeId, out var node) ||
                !DialogueCursor.TryRestore(node, version, dialogue, out var candidate))
                return false;
            if (node.Kind == NarrativeNodeKind.CombatHandoff && !candidate.AtBoundary) return false;
            if (!controller.TryRestoreState(narrative)) return false;
            cursor = candidate;
            return true;
        }
    }
}
