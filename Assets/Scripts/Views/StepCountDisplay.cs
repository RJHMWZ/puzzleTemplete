using UnityEngine;
using TMPro;
using BlockPuzzle.Infrastructure;
using BlockPuzzle.Systems;

namespace BlockPuzzle.Views
{
    /// <summary>
    /// 步数显示组件，监听步数变化事件并更新 UI
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class StepCountDisplay : MonoBehaviour
    {
        private TextMeshProUGUI stepText;
        private IEventBus eventBus;

        [Tooltip("显示的格式，{0}表示当前步数，{1}表示最大步数，{2}表示剩余步数")]
        [SerializeField] private string format = "Steps: {0} / {1}";

        private void Awake()
        {
            stepText = GetComponent<TextMeshProUGUI>();
        }

        private void Start()
        {
            // 尝试从 SceneInitializer 获取 EventBus
            if (SceneInitializer.Instance != null)
            {
                Initialize(SceneInitializer.Instance.EventBus);
            }
        }

        public void Initialize(IEventBus eventBus)
        {
            this.eventBus = eventBus;
            if (this.eventBus != null)
            {
                this.eventBus.Subscribe<StepCountChangedEvent>(OnStepCountChanged);
                this.eventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            }

            // 初始化时尝试拉取当前状态
            if (SceneInitializer.Instance != null && SceneInitializer.Instance.Session != null)
            {
                var session = SceneInitializer.Instance.Session;
                if (session.LevelConfig != null && session.LevelConfig.EnableStepLimit)
                {
                    UpdateText(session.CurrentSteps, session.LevelConfig.StepLimit);
                }
                else
                {
                    // 未启用步数限制时隐藏
                    gameObject.SetActive(false);
                }
            }
        }

        private void OnDestroy()
        {
            if (eventBus != null)
            {
                eventBus.Unsubscribe<StepCountChangedEvent>(OnStepCountChanged);
                eventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            }
        }

        private void OnStepCountChanged(StepCountChangedEvent evt)
        {
            UpdateText(evt.CurrentSteps, evt.MaxSteps);
        }

        private void OnGameStateChanged(GameStateChangedEvent evt)
        {
            if (evt.NewState == GameState.Playing)
            {
                if (SceneInitializer.Instance != null && SceneInitializer.Instance.Session != null)
                {
                    var session = SceneInitializer.Instance.Session;
                    if (session.LevelConfig != null)
                    {
                        gameObject.SetActive(session.LevelConfig.EnableStepLimit);
                        if (session.LevelConfig.EnableStepLimit)
                        {
                            UpdateText(session.CurrentSteps, session.LevelConfig.StepLimit);
                        }
                    }
                }
            }
        }

        private void UpdateText(int currentSteps, int maxSteps)
        {
            if (stepText != null)
            {
                int remainingSteps = Mathf.Max(0, maxSteps - currentSteps);
                stepText.text = string.Format(format, currentSteps, maxSteps, remainingSteps);
            }
        }
    }
}