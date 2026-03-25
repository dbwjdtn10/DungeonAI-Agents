using System.Collections.Generic;
using UnityEngine;
using DungeonAI.Agent;

namespace DungeonAI.Environment
{
    /// <summary>
    /// 훈련 환경 관리자 - 에피소드 리셋, 통계, 커리큘럼 학습
    /// </summary>
    public class TrainingManager : MonoBehaviour
    {
        #region Enums

        public enum CurriculumStage
        {
            Stage1_Easy = 0,      // 작은 던전, 1-2명 에이전트
            Stage2_Medium = 1,    // 중간 던전, 3-5명 에이전트
            Stage3_Hard = 2,      // 큰 던전, 6-8명 에이전트
            Stage4_Expert = 3     // 매우 큰 던전, 10명 에이전트 + 강한 플레이어
        }

        #endregion

        #region Serialized Fields

        [SerializeField] private DungeonGenerator dungeonGenerator;
        [SerializeField] private GameObject agentPrefab;
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private AgentConfig agentConfig;
        [SerializeField] private Transform agentParent;

        [Header("커리큘럼 설정")]
        [SerializeField] private bool useCurriculum = true;
        [SerializeField] private int stepsPerStage = 100000;
        [SerializeField] private CurriculumStage startingStage = CurriculumStage.Stage1_Easy;

        [Header("훈련 설정")]
        [SerializeField] private int initialAgentCount = 4;
        [SerializeField] private float statsLogInterval = 100f;

        #endregion

        #region Private Fields

        // 에피소드 관리
        private int totalEpisodes = 0;
        private int totalSteps = 0;
        private float cumulativeEpisodeReward = 0f;
        private List<float> episodeRewards = new List<float>();

        // 에이전트 관리
        private List<DungeonEnemyAgent> activeAgents = new List<DungeonEnemyAgent>();
        private GameObject playerInstance;

        // 커리큘럼 관리
        private CurriculumStage currentStage;
        private int stepsInCurrentStage = 0;

        // 통계
        private float lastStatsLogTime = 0f;
        private int episodesWon = 0;
        private int episodesLost = 0;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (dungeonGenerator == null)
                dungeonGenerator = GetComponent<DungeonGenerator>();

            currentStage = startingStage;
        }

        private void Start()
        {
            InitializeTraining();
        }

        private void Update()
        {
            UpdateTrainingStats();
            UpdateCurriculum();
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 훈련 초기화
        /// </summary>
        public void InitializeTraining()
        {
            // 던전 생성
            dungeonGenerator.GenerateDungeon();

            // 플레이어 생성
            Vector3 playerSpawn = dungeonGenerator.GetPlayerSpawnPoint();
            playerInstance = Instantiate(playerPrefab, playerSpawn, Quaternion.identity);
            playerInstance.name = "Player";

            // 에이전트 생성
            SpawnAgents(initialAgentCount);

            Debug.Log($"훈련 초기화 완료 - 커리큘럼: {currentStage}, 에이전트: {activeAgents.Count}");
        }

        /// <summary>
        /// 에피소드 리셋
        /// </summary>
        public void ResetEpisode()
        {
            totalEpisodes++;

            // 던전 재생성 (커리큘럼 단계에 따라)
            RegenerateDungeon();

            // 에이전트 리셋
            foreach (var agent in activeAgents)
            {
                if (agent != null && agent.gameObject.activeInHierarchy)
                {
                    agent.OnEpisodeBegin();
                }
            }

            // 플레이어 리셋
            if (playerInstance != null)
            {
                Vector3 playerSpawn = dungeonGenerator.GetPlayerSpawnPoint();
                playerInstance.transform.position = playerSpawn;
            }
        }

        /// <summary>
        /// 에피소드 종료 - 결과 기록
        /// </summary>
        public void EndEpisode(bool playerWon)
        {
            // 에이전트의 누적 보상 수집
            float episodeReward = 0f;
            foreach (var agent in activeAgents)
            {
                if (agent != null)
                {
                    episodeReward += agent.GetCumulativeReward();
                }
            }

            episodeRewards.Add(episodeReward);
            cumulativeEpisodeReward += episodeReward;

            if (playerWon)
                episodesWon++;
            else
                episodesLost++;

            stepsInCurrentStage += (int)(activeAgents.Count > 0 ? activeAgents[0].GetStepCount() : 0);

            Debug.Log($"에피소드 {totalEpisodes} 종료 - 보상: {episodeReward:F2}, 승리: {episodesWon}, 패배: {episodesLost}");
        }

        /// <summary>
        /// 현재 커리큘럼 단계 반환
        /// </summary>
        public CurriculumStage GetCurrentStage() => currentStage;

        /// <summary>
        /// 전체 에피소드 수 반환
        /// </summary>
        public int GetTotalEpisodes() => totalEpisodes;

        /// <summary>
        /// 평균 에피소드 보상 반환
        /// </summary>
        public float GetAverageReward()
        {
            if (episodeRewards.Count == 0)
                return 0f;

            float sum = 0f;
            int count = Mathf.Min(100, episodeRewards.Count);
            for (int i = episodeRewards.Count - count; i < episodeRewards.Count; i++)
            {
                sum += episodeRewards[i];
            }

            return sum / count;
        }

        /// <summary>
        /// 승률 반환 (%)
        /// </summary>
        public float GetWinRate()
        {
            int total = episodesWon + episodesLost;
            if (total == 0)
                return 0f;

            return (episodesWon / (float)total) * 100f;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 에이전트 스폰
        /// </summary>
        private void SpawnAgents(int count)
        {
            // 기존 에이전트 제거
            foreach (var agent in activeAgents)
            {
                if (agent != null)
                    Destroy(agent.gameObject);
            }
            activeAgents.Clear();

            // 새 에이전트 생성
            List<Vector3> spawnPoints = dungeonGenerator.GetAgentSpawnPoints(count);

            for (int i = 0; i < count; i++)
            {
                Vector3 spawnPos = spawnPoints[i % spawnPoints.Count];
                GameObject agentInstance = Instantiate(agentPrefab, spawnPos, Quaternion.identity, agentParent);
                agentInstance.name = $"Enemy_Agent_{i}";

                DungeonEnemyAgent agent = agentInstance.GetComponent<DungeonEnemyAgent>();
                if (agent != null)
                {
                    agent.SetStartingPosition(spawnPos);
                    activeAgents.Add(agent);
                }
            }
        }

        /// <summary>
        /// 던전 재생성
        /// </summary>
        private void RegenerateDungeon()
        {
            dungeonGenerator.GenerateDungeon();

            // 에이전트 위치 업데이트
            List<Vector3> spawnPoints = dungeonGenerator.GetAgentSpawnPoints(activeAgents.Count);
            for (int i = 0; i < activeAgents.Count; i++)
            {
                if (i < spawnPoints.Count)
                {
                    activeAgents[i].SetStartingPosition(spawnPoints[i]);
                }
            }
        }

        /// <summary>
        /// 훈련 통계 업데이트 및 로깅
        /// </summary>
        private void UpdateTrainingStats()
        {
            float timeSinceLastLog = Time.time - lastStatsLogTime;

            if (timeSinceLastLog >= statsLogInterval)
            {
                lastStatsLogTime = Time.time;

                float avgReward = GetAverageReward();
                float winRate = GetWinRate();

                Debug.Log($"=== 훈련 통계 (에피소드 {totalEpisodes}) ===\n" +
                    $"평균 보상: {avgReward:F2}\n" +
                    $"누적 스텝: {totalSteps}\n" +
                    $"승률: {winRate:F1}%\n" +
                    $"현재 단계: {currentStage}\n" +
                    $"단계별 스텝: {stepsInCurrentStage}");
            }
        }

        /// <summary>
        /// 커리큘럼 학습 단계 업데이트
        /// </summary>
        private void UpdateCurriculum()
        {
            if (!useCurriculum)
                return;

            // 현재 단계 진행도 확인
            if (stepsInCurrentStage >= stepsPerStage)
            {
                ProgressCurriculum();
            }
        }

        /// <summary>
        /// 다음 커리큘럼 단계로 진행
        /// </summary>
        private void ProgressCurriculum()
        {
            if (currentStage == CurriculumStage.Stage4_Expert)
            {
                Debug.Log("최종 단계에 도달했습니다!");
                return;
            }

            currentStage++;
            stepsInCurrentStage = 0;

            ApplyCurriculumSettings();

            Debug.Log($"커리큘럼 진행: {currentStage}");
        }

        /// <summary>
        /// 커리큘럼 단계별 설정 적용
        /// </summary>
        private void ApplyCurriculumSettings()
        {
            switch (currentStage)
            {
                case CurriculumStage.Stage1_Easy:
                    dungeonGenerator.SetDungeonSize(DungeonGenerator.DungeonSize.Small);
                    agentConfig.SetDifficultyLevel(0f);
                    SpawnAgents(1);
                    break;

                case CurriculumStage.Stage2_Medium:
                    dungeonGenerator.SetDungeonSize(DungeonGenerator.DungeonSize.Medium);
                    agentConfig.SetDifficultyLevel(0.33f);
                    SpawnAgents(3);
                    break;

                case CurriculumStage.Stage3_Hard:
                    dungeonGenerator.SetDungeonSize(DungeonGenerator.DungeonSize.Large);
                    agentConfig.SetDifficultyLevel(0.66f);
                    SpawnAgents(6);
                    break;

                case CurriculumStage.Stage4_Expert:
                    dungeonGenerator.SetDungeonSize(DungeonGenerator.DungeonSize.Large);
                    agentConfig.SetDifficultyLevel(1f);
                    SpawnAgents(10);
                    break;
            }

            RegenerateDungeon();
        }

        #endregion

        #region Debug Methods

        /// <summary>
        /// 모든 통계 출력
        /// </summary>
        public void PrintAllStats()
        {
            Debug.Log($"=== 전체 훈련 통계 ===\n" +
                $"총 에피소드: {totalEpisodes}\n" +
                $"총 스텝: {totalSteps}\n" +
                $"평균 에피소드 보상: {GetAverageReward():F2}\n" +
                $"승률: {GetWinRate():F1}%\n" +
                $"현재 커리큘럼: {currentStage}");
        }

        #endregion
    }
}
