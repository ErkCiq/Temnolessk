using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Temnolessk.Gameplay.Narrative
{
    public enum NarrativeNodeKind
    {
        Dialogue,
        CombatHandoff
    }

    public enum CombatOutcome
    {
        Victory,
        Defeat
    }

    public sealed class NarrativeNode
    {
        public string Id { get; private set; }
        public string Speaker { get; private set; }
        public string Text { get; private set; }
        internal int PreviousBlockLength { get; }
        public IReadOnlyList<DialogueLine> Lines { get; }
        public string BackgroundId { get; private set; }
        public string SourcePassageId { get; private set; }
        public NarrativeNodeKind Kind { get; private set; }
        public string EncounterId { get; private set; }

        internal readonly ReadOnlyCollection<NarrativeChoice> Choices;
        internal readonly NarrativeAction EntryAction;
        internal readonly Dictionary<string, string> CombatOutcomes;

        internal NarrativeNode(NodeDocument data, NarrativeNodeKind kind,
            NarrativeChoice[] choices, NarrativeAction entryAction, Dictionary<string, string> combatOutcomes)
        {
            Id = data.id;
            Lines = DialogueLine.Parse(data);
            Speaker = string.IsNullOrEmpty(data.speaker) && data.lines != null && data.lines.Length > 0
                ? Lines[0].Speaker : data.speaker ?? string.Empty;
            PreviousBlockLength = data.legacySize;
            Text = data.lines == null || data.lines.Length == 0 ? data.text ?? string.Empty : string.Join("\n\n", System.Linq.Enumerable.Select(Lines, l => l.Text));
            BackgroundId = data.backgroundId ?? string.Empty;
            SourcePassageId = data.sourcePassageId ?? string.Empty;
            Kind = kind;
            EncounterId = data.encounterId ?? string.Empty;
            Choices = Array.AsReadOnly(choices);
            EntryAction = entryAction;
            CombatOutcomes = combatOutcomes;
        }
    }

    public sealed class NarrativeChoice
    {
        public string Id { get; private set; }
        public string Text { get; private set; }
        public string TargetNodeId { get; private set; }

        internal readonly NarrativeCondition[] Conditions;
        internal readonly NarrativeAction Action;

        internal NarrativeChoice(ChoiceDocument data, NarrativeCondition[] conditions, NarrativeAction action)
        {
            Id = data.id;
            Text = data.text;
            TargetNodeId = data.targetNodeId;
            Conditions = conditions;
            Action = action;
        }
    }

    public sealed class NarrativeStory
    {
        private readonly Dictionary<string, NarrativeNode> nodesById;
        private readonly ReadOnlyCollection<NarrativeNode> nodes;

        public string StartNodeId { get; private set; }
        public IReadOnlyList<NarrativeNode> Nodes => nodes;

        private NarrativeStory(string startNodeId, Dictionary<string, NarrativeNode> nodesById,
            NarrativeNode[] nodes)
        {
            StartNodeId = startNodeId;
            this.nodesById = nodesById;
            this.nodes = Array.AsReadOnly(nodes);
        }

        /// <summary>Parses and validates the supported JSON format before gameplay starts.</summary>
        public static NarrativeStory LoadJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("Narrative JSON is empty.", nameof(json));

            StoryDocument document;
            try
            {
                document = JsonUtility.FromJson<StoryDocument>(json);
            }
            catch (Exception exception)
            {
                throw new ArgumentException("Narrative JSON could not be parsed.", nameof(json), exception);
            }

            if (document == null || string.IsNullOrWhiteSpace(document.startNodeId) ||
                document.nodes == null || document.nodes.Length == 0)
                throw new ArgumentException("A start node and at least one node are required.", nameof(json));

            var byId = new Dictionary<string, NarrativeNode>(StringComparer.Ordinal);
            var choiceIds = new HashSet<string>(StringComparer.Ordinal);
            var builtNodes = new List<NarrativeNode>();

            foreach (NodeDocument node in document.nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id) || byId.ContainsKey(node.id))
                    throw new ArgumentException("Every node must have a unique non-empty id.", nameof(json));

                NarrativeNodeKind kind;
                if (string.IsNullOrEmpty(node.kind) || node.kind == "dialogue")
                    kind = NarrativeNodeKind.Dialogue;
                else if (node.kind == "combat_handoff" && !string.IsNullOrWhiteSpace(node.encounterId))
                    kind = NarrativeNodeKind.CombatHandoff;
                else
                    throw new ArgumentException("Invalid node kind or missing encounter id: " + node.id, nameof(json));

                ChoiceDocument[] choiceData = node.choices ?? Array.Empty<ChoiceDocument>();
                if (kind == NarrativeNodeKind.CombatHandoff && choiceData.Length != 0)
                    throw new ArgumentException("A combat handoff must not contain choices: " + node.id, nameof(json));

                var outcomes = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (CombatOutcomeDocument outcome in node.combatOutcomes ?? Array.Empty<CombatOutcomeDocument>())
                {
                    if (kind != NarrativeNodeKind.CombatHandoff || outcome == null ||
                        string.IsNullOrWhiteSpace(outcome.result) || string.IsNullOrWhiteSpace(outcome.targetNodeId) ||
                        (outcome.result != "victory" && outcome.result != "defeat") ||
                        outcomes.ContainsKey(outcome.result))
                        throw new ArgumentException("Invalid or duplicate combat outcome: " + node.id, nameof(json));
                    outcomes.Add(outcome.result, outcome.targetNodeId);
                }

                var choices = new List<NarrativeChoice>();
                foreach (ChoiceDocument choice in choiceData)
                {
                    if (choice == null || string.IsNullOrWhiteSpace(choice.id) ||
                        !choiceIds.Add(choice.id) || string.IsNullOrWhiteSpace(choice.text) ||
                        string.IsNullOrWhiteSpace(choice.targetNodeId))
                        throw new ArgumentException("Every choice needs a unique id, text and target.", nameof(json));

                    var conditions = new List<NarrativeCondition>();
                    foreach (ConditionDocument condition in choice.conditions ?? Array.Empty<ConditionDocument>())
                        conditions.Add(NarrativeCondition.Parse(condition));

                    choices.Add(new NarrativeChoice(choice, conditions.ToArray(),
                        NarrativeAction.ParseSingle(choice.actions)));
                }

                var built = new NarrativeNode(node, kind, choices.ToArray(),
                    NarrativeAction.ParseSingle(node.onEnter), outcomes);
                byId.Add(built.Id, built);
                builtNodes.Add(built);
            }

            NarrativeNode start;
            if (!byId.TryGetValue(document.startNodeId, out start))
                throw new ArgumentException("The start node does not exist: " + document.startNodeId, nameof(json));
            if (start.EntryAction != null)
                throw new ArgumentException("The start node cannot have an entry action.", nameof(json));

            foreach (NarrativeNode node in builtNodes)
            {
                foreach (var outcome in node.CombatOutcomes)
                    if (!byId.ContainsKey(outcome.Value))
                        throw new ArgumentException("Combat outcome targets a missing node: " + node.Id, nameof(json));
                foreach (NarrativeChoice choice in node.Choices)
                {
                    NarrativeNode target;
                    if (!byId.TryGetValue(choice.TargetNodeId, out target))
                        throw new ArgumentException("Choice " + choice.Id + " targets a missing node.", nameof(json));
                    if (choice.Action != null && target.EntryAction != null)
                        throw new ArgumentException("A transition may have only one state action: " + choice.Id, nameof(json));
                }
            }

            return new NarrativeStory(document.startNodeId, byId, builtNodes.ToArray());
        }

        public bool TryGetNode(string nodeId, out NarrativeNode node)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                node = null;
                return false;
            }

            return nodesById.TryGetValue(nodeId, out node);
        }
    }

    [Serializable]
    internal sealed class StoryDocument
    {
        public string startNodeId;
        public NodeDocument[] nodes;
    }

    [Serializable]
    internal sealed class NodeDocument
    {
        public string id;
        public string speaker;
        public string text;
        public LineDocument[] lines;
        public int legacySize;
        public string backgroundId;
        public string sourcePassageId;
        public string kind;
        public string encounterId;
        public ActionDocument[] onEnter;
        public ChoiceDocument[] choices;
        public CombatOutcomeDocument[] combatOutcomes;
    }

    [Serializable]
    internal sealed class CombatOutcomeDocument
    {
        public string result;
        public string targetNodeId;
    }

    [Serializable]
    internal sealed class ChoiceDocument
    {
        public string id;
        public string text;
        public string targetNodeId;
        public ConditionDocument[] conditions;
        public ActionDocument[] actions;
    }

    [Serializable]
    internal sealed class ConditionDocument
    {
        public string kind;
        public int value;
        public string name;
    }

    [Serializable]
    internal sealed class ActionDocument
    {
        public string kind;
        public int value;
        public string name;
    }
}
