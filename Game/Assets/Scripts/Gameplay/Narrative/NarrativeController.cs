using System;
using System.Collections.Generic;

namespace Temnolessk.Gameplay.Narrative
{
    /// <summary>Runs a validated story against an existing, shared game state.</summary>
    public sealed class NarrativeController : IDisposable
    {
        private bool changing;
        private bool disposed;

        public NarrativeStory Story { get; private set; }
        public GameState State { get; private set; }
        public NarrativeNode CurrentNode { get; private set; }

        public event Action<NarrativeNode> NodeChanged;
        public event Action ChoicesChanged;

        public NarrativeController(NarrativeStory story, GameState state)
        {
            Story = story ?? throw new ArgumentNullException(nameof(story));
            State = state ?? throw new ArgumentNullException(nameof(state));
            State.StateChanged += OnStateChanged;
        }

        /// <summary>Resets the shared state and enters the story's start node.</summary>
        public void StartNewGame()
        {
            EnsureUsable();
            if (changing) throw new InvalidOperationException("A narrative transition is already in progress.");
            NarrativeNode start;
            if (!Story.TryGetNode(Story.StartNodeId, out start))
                throw new InvalidOperationException("The validated start node is missing.");
            Transition(start, null, true);
        }

        /// <summary>Returns a snapshot; reading choices never executes story actions.</summary>
        public IReadOnlyList<NarrativeChoice> GetAvailableChoices()
        {
            EnsureUsable();
            var available = new List<NarrativeChoice>();
            if (CurrentNode != null)
            {
                foreach (NarrativeChoice choice in CurrentNode.Choices)
                    if (IsAvailable(choice)) available.Add(choice);
            }
            return available.AsReadOnly();
        }

        /// <summary>Rechecks a choice against the current state before transitioning.</summary>
        public bool TryChoose(string choiceId)
        {
            EnsureUsable();
            if (changing || CurrentNode == null || string.IsNullOrEmpty(choiceId)) return false;
            foreach (NarrativeChoice choice in CurrentNode.Choices)
            {
                if (!string.Equals(choice.Id, choiceId, StringComparison.Ordinal)) continue;
                if (!IsAvailable(choice)) return false;
                NarrativeNode target;
                if (!Story.TryGetNode(choice.TargetNodeId, out target)) return false;
                return Transition(target, choice.Action ?? target.EntryAction, false);
            }
            return false;
        }

        public void Dispose()
        {
            if (disposed) return;
            State.StateChanged -= OnStateChanged;
            disposed = true;
        }

        private bool IsAvailable(NarrativeChoice choice)
        {
            foreach (NarrativeCondition condition in choice.Conditions)
                if (!condition.IsMet(State)) return false;
            NarrativeNode target;
            if (!Story.TryGetNode(choice.TargetNodeId, out target)) return false;
            NarrativeAction action = choice.Action ?? target.EntryAction;
            return action == null || action.CanApply(State);
        }

        private bool Transition(NarrativeNode target, NarrativeAction action, bool reset)
        {
            bool committed = false;
            changing = true;
            State.BeginNarrativeChange();
            try
            {
                try
                {
                    if (reset) State.ResetNewGame();
                    else if (action != null && !action.TryApply(State)) return false;
                    CurrentNode = target;
                    committed = true;
                }
                finally
                {
                    State.EndNarrativeChange();
                }
            }
            finally
            {
                try
                {
                    if (committed)
                    {
                        try { NodeChanged?.Invoke(CurrentNode); }
                        finally { ChoicesChanged?.Invoke(); }
                    }
                }
                finally { changing = false; }
            }
            return true;
        }

        private void OnStateChanged()
        {
            if (!changing) ChoicesChanged?.Invoke();
        }

        private void EnsureUsable()
        {
            if (disposed) throw new ObjectDisposedException(nameof(NarrativeController));
        }
    }
}
