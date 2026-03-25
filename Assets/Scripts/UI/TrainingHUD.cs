using UnityEngine;
using UnityEngine.UI;
using DungeonAI.Environment;

namespace DungeonAI.UI
{
    /// <summary>
    /// 훈련 HUD - 에피소드, 보상, 스텝, 승패 표시
    /// </summary>
    public class TrainingHUD : MonoBehaviour
    {
        #region Serialized Fields

        [SerializeField] private TrainingManager trainingManager;
        [SerializeField] private Text episodeText;
        [SerializeField] private Text rewardText;
        [SerializeField] private Text stepText;
        [SerializeField] private Text winLossText;
        [SerializeField] private Text curriculumText;
        [SerializeField] private Image rewardBar;
        [SerializeField] private float updateInterval = 0.5f;

        #endregion

        #region Private Fields

        private float lastUpdateTime = 0f;
        private float minReward = -10f;
        private float maxReward = 10f;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (trainingManager == null)
            {
                trainingManager = FindObjectOfType<TrainingManager>();
            }

            ValidateUI();
        }

        private void Update()
        {
            if (Time.time - lastUpdateTime >= updateInterval)
            {
                UpdateHUD();
                lastUpdateTime = Time.time;
            }
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// UI 컴포넌트 유효성 확인
        /// </summary>
        private void ValidateUI()
        {
            if (trainingManager == null)
            {
                Debug.LogWarning("TrainingManager가 할당되지 않았습니다!");
            }

            if (episodeText == null)
                Debug.LogWarning("Episode Text가 할당되지 않았습니다!");

            if (rewardText == null)
                Debug.LogWarning("Reward Text가 할당되지 않았습니다!");

            if (stepText == null)
                Debug.LogWarning("Step Text가 할당되지 않았습니다!");

            if (winLossText == null)
                Debug.LogWarning("Win/Loss Text가 할당되지 않았습니다!");
        }

        /// <summary>
        /// HUD 업데이트
        /// </summary>
        private void UpdateHUD()
        {
            if (trainingManager == null)
                return;

            // 에피소드 수
            if (episodeText != null)
            {
                episodeText.text = $"에피소드: {trainingManager.GetTotalEpisodes()}";
            }

            // 평균 보상
            float avgReward = trainingManager.GetAverageReward();
            if (rewardText != null)
            {
                rewardText.text = $"평균 보상: {avgReward:F2}";
            }

            // 보상 바 업데이트
            if (rewardBar != null)
            {
                float normalizedReward = Mathf.Clamp01((avgReward - minReward) / (maxReward - minReward));
                rewardBar.fillAmount = normalizedReward;

                // 색상 변경 (빨강 -> 노랑 -> 초록)
                if (normalizedReward < 0.5f)
                {
                    rewardBar.color = Color.Lerp(Color.red, Color.yellow, normalizedReward * 2f);
                }
                else
                {
                    rewardBar.color = Color.Lerp(Color.yellow, Color.green, (normalizedReward - 0.5f) * 2f);
                }
            }

            // 커리큘럼 정보
            if (curriculumText != null)
            {
                TrainingManager.CurriculumStage stage = trainingManager.GetCurrentStage();
                curriculumText.text = $"난이도: {stage}";
            }

            // 승률
            float winRate = trainingManager.GetWinRate();
            if (winLossText != null)
            {
                winLossText.text = $"승률: {winRate:F1}%";
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 보상 범위 설정
        /// </summary>
        public void SetRewardRange(float min, float max)
        {
            minReward = min;
            maxReward = max;
        }

        /// <summary>
        /// HUD 갱신 주기 설정
        /// </summary>
        public void SetUpdateInterval(float interval)
        {
            updateInterval = Mathf.Max(0.1f, interval);
        }

        #endregion
    }
}
