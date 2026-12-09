using System;
using UnityEngine;

namespace Temnolessk.Gameplay
{
    /// <summary>Owns one in-memory game state while scenes change.</summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        private static GameSession instance;

        public GameState State { get; private set; }

        public static GameSession GetOrCreate()
        {
            if (!Application.isPlaying)
                throw new InvalidOperationException("GameSession is available in Play Mode only.");

            if (instance != null)
                return instance;

            var sessionObject = new GameObject("GameSession");
            return sessionObject.AddComponent<GameSession>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void PrepareForPlay()
        {
            // If Unity retains an instance with domain reload disabled, start a fresh game.
            if (instance != null && instance.State != null)
                instance.State.ResetNewGame();
            else
                instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(this);
                return;
            }

            instance = this;
            State = State ?? new GameState();
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }
    }
}
