using System;
using System.Collections.Generic;

namespace Temnolessk.Gameplay.Narrative
{
    [Serializable]
    internal sealed class LineDocument
    {
        public string id, speakerId, speaker, text, sound, visual;
        public ActorDocument[] actors;
        // JsonUtility normally ignores these misplaced fields. Fail before publishing a broken route.
        public ActionDocument[] actions, onEnter;
    }

    [Serializable]
    internal sealed class ActorDocument
    {
        public string id, spriteId, emotion, slot;
    }

    public enum DialogueSlot { Left, Center, Right }
    public enum DialogueVisual { None, Focus, Dim }

    public sealed class DialogueActor
    {
        public string Id { get; }
        public string SpriteId { get; }
        public string Emotion { get; }
        public DialogueSlot Slot { get; }

        internal DialogueActor(ActorDocument actor)
        {
            if (actor == null) throw new ArgumentException("Null actor.");
            Id = DialogueLine.Key(actor.id);
            SpriteId = string.IsNullOrEmpty(actor.spriteId) ? Id : DialogueLine.Key(actor.spriteId);
            Emotion = string.IsNullOrEmpty(actor.emotion) ? "neutral" : DialogueLine.Key(actor.emotion);
            switch (actor.slot)
            {
                case "left": Slot = DialogueSlot.Left; break;
                case "center": Slot = DialogueSlot.Center; break;
                case "right": Slot = DialogueSlot.Right; break;
                default: throw new ArgumentException("Unknown actor slot for " + Id);
            }
        }
    }

    // Each line describes the whole pose, not deltas from an unknown previous visit.
    public sealed class DialogueLine
    {
        public string Id { get; }
        public string SpeakerId { get; }
        public string Speaker { get; }
        public string Text { get; }
        public string Sound { get; }
        public DialogueVisual Visual { get; }
        public IReadOnlyList<DialogueActor> Actors { get; }

        internal static string Key(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Empty dialogue key.");
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' ||
                      c >= '0' && c <= '9' || c == '_' || c == '-'))
                    throw new ArgumentException("Invalid dialogue key: " + value);
            return value;
        }

        private DialogueLine(NodeDocument node)
        {
            Id = "legacy";
            Speaker = string.IsNullOrWhiteSpace(node.speaker) || node.speaker == "Рассказчик"
                ? "Вы" : node.speaker;
            SpeakerId = "legacy";
            Text = node.text ?? string.Empty;
            Actors = Array.Empty<DialogueActor>();
        }

        private DialogueLine(LineDocument line)
        {
            if (line == null || string.IsNullOrWhiteSpace(line.text))
                throw new ArgumentException("A structured line needs text.");
            if (line.actions?.Length > 0 || line.onEnter?.Length > 0)
                throw new ArgumentException("Actions belong to a choice or node, never a line.");
            Id = Key(line.id);
            SpeakerId = Key(line.speakerId);
            Speaker = SpeakerId == "narrator" ? "" :
                SpeakerId == "player" && string.IsNullOrWhiteSpace(line.speaker) ? "Вы" : line.speaker;
            if (SpeakerId != "narrator" && string.IsNullOrWhiteSpace(Speaker))
                throw new ArgumentException("Missing speaker label on " + Id);
            Text = line.text;
            if (!string.IsNullOrEmpty(line.sound)) Sound = Key(line.sound);
            switch (line.visual)
            {
                case null: case "": Visual = DialogueVisual.None; break;
                case "focus": Visual = DialogueVisual.Focus; break;
                case "dim": Visual = DialogueVisual.Dim; break;
                default: throw new ArgumentException("Unknown visual cue on " + Id);
            }

            var cast = new List<DialogueActor>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var slots = new HashSet<DialogueSlot>();
            foreach (var item in line.actors ?? Array.Empty<ActorDocument>())
            {
                var actor = new DialogueActor(item);
                if (!ids.Add(actor.Id) || !slots.Add(actor.Slot))
                    throw new ArgumentException("Duplicate actor or slot on " + Id);
                cast.Add(actor);
            }
            Actors = cast.AsReadOnly();
        }

        internal static IReadOnlyList<DialogueLine> Parse(NodeDocument node)
        {
            if (node.lines == null || node.lines.Length == 0)
                return Array.AsReadOnly(new[] { new DialogueLine(node) });
            if (!string.IsNullOrWhiteSpace(node.text) || !string.IsNullOrWhiteSpace(node.speaker))
                throw new ArgumentException("Mixed dialogue formats in " + node.id);
            var lines = new List<DialogueLine>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var doc in node.lines)
            {
                var line = new DialogueLine(doc);
                if (!ids.Add(line.Id)) throw new ArgumentException("Duplicate line ID in " + node.id);
                lines.Add(line);
            }
            return lines.AsReadOnly();
        }
    }

    [Serializable]
    public sealed class DialogueBookmark
    {
        public string nodeId, lineId;
        public int visible;
        public bool complete;
    }

    // One instance per visit. There is deliberately no controller, action or GameState reference.
    public sealed class DialogueCursor
    {
        public NarrativeNode Node { get; }
        public int Index { get; private set; }
        public DialogueLine Current => Node.Lines[Index];
        public int Visible { get; private set; }
        public bool Complete { get; private set; }
        public bool AtBoundary => Complete && Index + 1 == Node.Lines.Count;

        public DialogueCursor(NarrativeNode node)
        {
            Node = node ?? throw new ArgumentNullException(nameof(node));
        }

        public void Reveal(int visible)
        {
            if (!Complete) Visible = Math.Max(Visible, Math.Min(visible, Current.Text.Length));
        }

        // The only successful call owns the history append.
        public bool Finish()
        {
            if (Complete) return false;
            Complete = true;
            Visible = Current.Text.Length;
            return true;
        }

        public bool MoveNext()
        {
            if (!Complete || AtBoundary) return false;
            Index++;
            Visible = 0;
            Complete = false;
            return true;
        }

        public DialogueBookmark Capture() => new DialogueBookmark
        {
            nodeId = Node.Id, lineId = Current.Id, visible = Visible, complete = Complete
        };

        public static bool TryRestore(NarrativeNode node, int version, DialogueBookmark mark,
            out DialogueCursor result)
        {
            result = null;
            if (node == null) return false;
            var cursor = new DialogueCursor(node);
            if (version == 2)
            {
                // Old saves already recorded the whole block, including pending text.
                cursor.Index = node.Lines.Count - 1;
                cursor.Finish();
            }
            else
            {
                if (version != 3 || mark == null || mark.nodeId != node.Id || mark.visible < 0)
                    return false;
                // R1/R2 stored each tavern node as a single block. An unfinished
                // block was not logged yet. Restart its prose without re-entering the node.
                if (mark.lineId == "legacy" && node.BackgroundId == "tavern" &&
                    node.Lines[0].Id != "legacy")
                {
                    if (mark.visible > node.PreviousBlockLength ||
                        (mark.complete && mark.visible != node.PreviousBlockLength)) return false;
                    if (mark.complete)
                    {
                        cursor.Index = node.Lines.Count - 1;
                        cursor.Finish();
                    }
                    result = cursor;
                    return true;
                }
                int index = 0;
                while (index < node.Lines.Count && node.Lines[index].Id != mark.lineId) index++;
                if (index == node.Lines.Count) return false;
                cursor.Index = index;
                if (mark.complete)
                {
                    // Finish stores UTF-16 length. Partial offsets are TMP character counts.
                    if (mark.visible != cursor.Current.Text.Length) return false;
                    cursor.Finish();
                }
                else
                {
                    if (mark.visible > cursor.Current.Text.Length) return false;
                    cursor.Reveal(mark.visible);
                }
            }
            result = cursor;
            return true;
        }
    }
}
