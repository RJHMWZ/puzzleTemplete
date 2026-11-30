using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;
using Manager;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 分数显示组件 - 订阅 ScoreChangedEvent 并以滚动动画更新分数
    /// </summary>
    public class ScoreDisplay : MonoBehaviour
    {
        [Header("UI 引用")]
        [SerializeField] private Text scoreText;
        
        [Header("动画设置")]
        [SerializeField] private float rollDuration = 0.5f;
        [SerializeField] private AnimationCurve rollCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("格式设置")]
        [SerializeField] private string scoreFormat = "{0}";
        [SerializeField] private bool useThousandsSeparator = true;
        
        private IEventBus eventBus;
        private int displayedScore;
        private int targetScore;
        private Coroutine rollCoroutine;
        
        private void Start()
        {
            // 自动从 SceneInitializer 获取 EventBus
            if (Systems.SceneInitializer.Instance != null)
            {
                Initialize(Systems.SceneInitializer.Instance.EventBus);
            }
        }
        
        public void Initialize(IEventBus eventBus)
        {
            this.eventBus = eventBus;

            if (eventBus != null)
            {
                eventBus.Subscribe<ScoreChangedEvent>(OnScoreChanged);
            }

            // 优先使用ConfigManager配置的分数，否则默认为0
            int initialScore = ConfigManager.Instance.Score != 0
                ? (int)ConfigManager.Instance.Score
                : 0;

            displayedScore = initialScore;
            targetScore = initialScore;
            UpdateText(initialScore);
        }
        
        public void SetScore(int score)
        {
            StopRolling();
            displayedScore = score;
            targetScore = score;
            UpdateText(score);
        }
        
        private void OnScoreChanged(ScoreChangedEvent e)
        {
            targetScore = e.CurrentScore;
            StartRolling();
        }
        
        private void StartRolling()
        {
            if (rollCoroutine != null)
            {
                StopCoroutine(rollCoroutine);
            }
            rollCoroutine = StartCoroutine(RollScoreCoroutine());
        }
        
        private void StopRolling()
        {
            if (rollCoroutine != null)
            {
                StopCoroutine(rollCoroutine);
                rollCoroutine = null;
            }
        }
        
        private IEnumerator RollScoreCoroutine()
        {
            int startScore = displayedScore;
            int endScore = targetScore;
            float elapsed = 0f;
            
            while (elapsed < rollDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / rollDuration);
                float curveValue = rollCurve.Evaluate(t);
                
                displayedScore = Mathf.RoundToInt(Mathf.Lerp(startScore, endScore, curveValue));
                UpdateText(displayedScore);
                
                yield return null;
            }
            
            displayedScore = endScore;
            UpdateText(displayedScore);
            rollCoroutine = null;
        }
        
        private void UpdateText(int score)
        {
            if (scoreText == null) return;
            
            string scoreStr = useThousandsSeparator 
                ? score.ToString("N0") 
                : score.ToString();
            scoreText.text = string.Format(scoreFormat, scoreStr);
        }
        
        private void OnDestroy()
        {
            StopRolling();
            
            if (eventBus != null)
            {
                eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            }
        }
    }
}
