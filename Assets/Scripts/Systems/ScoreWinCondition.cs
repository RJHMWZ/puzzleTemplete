using UnityEngine;
using BlockPuzzle.Infrastructure;

namespace BlockPuzzle.Systems
{
    /// <summary>
    /// 分数胜利条件
    /// 当分数达到目标值时，发布游戏成功事件
    /// </summary>
    public class ScoreWinCondition : MonoBehaviour
    {
        [Header("胜利条件")]
        [Tooltip("目标分数")]
        [SerializeField] private int targetScore = 100;
        
        [Header("设置")]
        [Tooltip("是否只触发一次")]
        [SerializeField] private bool triggerOnce = true;
        
        private IEventBus eventBus;
        private GameSession gameSession;
        private bool hasTriggered;
        
        private void Start()
        {
            if (SceneInitializer.Instance != null)
            {
                Bind(SceneInitializer.Instance.Session, SceneInitializer.Instance.EventBus);
            }
        }
        
        private void OnScoreChanged(ScoreChangedEvent e)
        {
            if (!isActiveAndEnabled || e == null) return;
            if (triggerOnce && hasTriggered) return;
            if (gameSession == null || gameSession.State != GameState.Playing) return;
            
            if (e.CurrentScore >= targetScore)
            {
                hasTriggered = true;
                TriggerWin();
            }
        }
        
        private void TriggerWin()
        {
            if (gameSession != null)
            {
                gameSession.GameWin();
            }
        }
        
        /// <summary>
        /// 设置目标分数（运行时修改）
        /// </summary>
        public void SetTargetScore(int score)
        {
            targetScore = score;
        }

        public int TargetScore => targetScore;

        public void Bind(GameSession session, IEventBus bus)
        {
            if (gameSession == session && eventBus == bus) return;
            if (eventBus != null) eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            gameSession = session;
            eventBus = bus;
            if (eventBus != null) eventBus.Subscribe<ScoreChangedEvent>(OnScoreChanged);
        }
        
        /// <summary>
        /// 重置触发状态
        /// </summary>
        public void Reset()
        {
            hasTriggered = false;
        }
        
        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            }
        }
    }
}
