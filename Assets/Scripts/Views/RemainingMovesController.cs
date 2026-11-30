using TMPro;
using System.Collections;
using UnityEngine;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// Tracks remaining moves and displays them in a TMP text component.
    /// </summary>
    public class RemainingMovesController : MonoBehaviour
    {
        [Header("Display")]
        [SerializeField] private TMP_Text movesText;
        [SerializeField] private string textFormat = "{0}";

        [Header("Moves")]
        [Min(0)]
        [SerializeField] private int initialMoves = 20;
        [SerializeField] private bool endGameWhenDepleted = true;

        private IEventBus eventBus;
        private int remainingMoves;
        private bool subscribed;
        private Coroutine subscribeRoutine;

        public int RemainingMoves => remainingMoves;

        private void Awake()
        {
            if (movesText == null)
            {
                movesText = GetComponent<TMP_Text>();
            }

            remainingMoves = initialMoves;
            RefreshDisplay();
        }

        private void OnEnable()
        {
            TrySubscribe();
            if (!subscribed)
            {
                subscribeRoutine = StartCoroutine(WaitAndSubscribe());
            }
        }

        private void Start()
        {
            TrySubscribe();
            RefreshDisplay();
        }

        private void OnDisable()
        {
            if (subscribeRoutine != null)
            {
                StopCoroutine(subscribeRoutine);
                subscribeRoutine = null;
            }

            Unsubscribe();
        }

        public void SetInitialMoves(int moves)
        {
            initialMoves = Mathf.Max(0, moves);
            ResetMoves();
        }

        public void ResetMoves()
        {
            remainingMoves = initialMoves;
            RefreshDisplay();
        }

        public void AddMoves(int amount)
        {
            if (amount == 0) return;
            remainingMoves = Mathf.Max(0, remainingMoves + amount);
            RefreshDisplay();
        }

        private void TrySubscribe()
        {
            if (subscribed) return;

            eventBus = SceneInitializer.Instance?.EventBus;
            if (eventBus == null) return;

            eventBus.Subscribe<ShapePlacedEvent>(OnShapePlaced);
            eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            subscribed = true;
        }

        private IEnumerator WaitAndSubscribe()
        {
            while (!subscribed)
            {
                TrySubscribe();
                if (subscribed) yield break;
                yield return null;
            }
        }

        private void Unsubscribe()
        {
            if (!subscribed || eventBus == null) return;

            eventBus.Unsubscribe<ShapePlacedEvent>(OnShapePlaced);
            eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            subscribed = false;
            eventBus = null;
        }

        private void OnShapePlaced(ShapePlacedEvent evt)
        {
            if (remainingMoves <= 0) return;

            remainingMoves--;
            RefreshDisplay();

            if (endGameWhenDepleted && remainingMoves <= 0)
            {
                SceneInitializer.Instance?.Session?.GameOver(GameOverReason.OutOfSteps);
            }
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Playing && evt.OldState != GameState.Paused)
            {
                ResetMoves();
            }
        }

        private void RefreshDisplay()
        {
            if (movesText == null) return;
            movesText.text = string.Format(textFormat, remainingMoves);
        }
    }
}
