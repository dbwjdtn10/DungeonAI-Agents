using UnityEngine;

namespace DungeonAI.Agent
{
    /// <summary>
    /// 에이전트 설정 ScriptableObject - 하이퍼파라미터 및 게임플레이 파라미터
    /// 커리큘럼 학습을 위한 난이도 설정 포함
    /// </summary>
    [CreateAssetMenu(fileName = "AgentConfig", menuName = "DungeonAI/AgentConfig", order = 1)]
    public class AgentConfig : ScriptableObject
    {
        #region Movement Settings

        [Header("이동 설정")]
        [SerializeField] private float moveSpeed = 5f;
        /// <summary>에이전트의 이동 속도</summary>
        public float MoveSpeed => moveSpeed * DifficultyMultiplier;

        #endregion

        #region Combat Settings

        [Header("전투 설정")]
        [SerializeField] private float attackRange = 2f;
        /// <summary>공격 범위</summary>
        public float AttackRange => attackRange;

        [SerializeField] private float attackDamage = 10f;
        /// <summary>공격 데미지</summary>
        public float AttackDamage => attackDamage * DifficultyMultiplier;

        [SerializeField] private float attackCooldown = 1f;
        /// <summary>공격 쿨다운 (초)</summary>
        public float AttackCooldown => attackCooldown / DifficultyMultiplier;

        [SerializeField] private float maxHealth = 100f;
        /// <summary>최대 체력</summary>
        public float MaxHealth => maxHealth * DifficultyMultiplier;

        #endregion

        #region Observation Settings

        [Header("관찰 설정")]
        [SerializeField] private float observationRadius = 15f;
        /// <summary>관찰 반경 (근처 아군/플레이어 감지)</summary>
        public float ObservationRadius => observationRadius;

        [SerializeField] private int raycastCount = 8;
        /// <summary>주변 환경 감지용 레이캐스트 개수</summary>
        public int RaycastCount => raycastCount;

        [SerializeField] private float raycastDistance = 10f;
        /// <summary>레이캐스트 최대 거리</summary>
        public float RaycastDistance => raycastDistance;

        #endregion

        #region Learning Settings

        [Header("학습 설정")]
        [SerializeField] private float difficultyMultiplier = 1f;
        /// <summary>
        /// 난이도 배수 (커리큘럼 학습)
        /// 0.5: 쉬움, 1.0: 정상, 2.0: 어려움
        /// </summary>
        public float DifficultyMultiplier
        {
            get => difficultyMultiplier;
            set => difficultyMultiplier = Mathf.Clamp(value, 0.25f, 4f);
        }

        [SerializeField] private bool useLineSightOptimization = true;
        /// <summary>시야 확인 최적화 사용 여부</summary>
        public bool UseLineSightOptimization => useLineSightOptimization;

        #endregion

        #region Reward Shaping

        [Header("보상 설정")]
        [SerializeField] private float hitPlayerReward = 1.0f;
        public float HitPlayerReward => hitPlayerReward;

        [SerializeField] private float approachPlayerReward = 0.1f;
        public float ApproachPlayerReward => approachPlayerReward;

        [SerializeField] private float hitByPlayerPenalty = 0.5f;
        public float HitByPlayerPenalty => hitByPlayerPenalty;

        [SerializeField] private float deathPenalty = 1.0f;
        public float DeathPenalty => deathPenalty;

        [SerializeField] private float stepPenalty = 0.01f;
        public float StepPenalty => stepPenalty;

        [SerializeField] private float cooperativeAttackReward = 0.3f;
        public float CooperativeAttackReward => cooperativeAttackReward;

        [SerializeField] private float wallCollisionPenalty = 0.1f;
        public float WallCollisionPenalty => wallCollisionPenalty;

        #endregion

        #region Public Methods

        /// <summary>
        /// 난이도 수준에 따라 설정 초기화 (커리큘럼 학습)
        /// </summary>
        /// <param name="difficultyLevel">0 (쉬움) ~ 1 (어려움)</param>
        public void SetDifficultyLevel(float difficultyLevel)
        {
            difficultyLevel = Mathf.Clamp01(difficultyLevel);
            // 난이도 0: 배수 0.5x (쉬움)
            // 난이도 1: 배수 2.0x (어려움)
            DifficultyMultiplier = Mathf.Lerp(0.5f, 2f, difficultyLevel);
        }

        /// <summary>
        /// 설정 유효성 검사
        /// </summary>
        public bool ValidateSettings()
        {
            if (moveSpeed <= 0)
            {
                Debug.LogError("MoveSpeed는 0보다 커야 합니다.");
                return false;
            }

            if (attackRange <= 0)
            {
                Debug.LogError("AttackRange는 0보다 커야 합니다.");
                return false;
            }

            if (attackDamage <= 0)
            {
                Debug.LogError("AttackDamage는 0보다 커야 합니다.");
                return false;
            }

            if (attackCooldown <= 0)
            {
                Debug.LogError("AttackCooldown은 0보다 커야 합니다.");
                return false;
            }

            if (maxHealth <= 0)
            {
                Debug.LogError("MaxHealth는 0보다 커야 합니다.");
                return false;
            }

            return true;
        }

        #endregion

        #region Inspector Debug

        /// <summary>
        /// 현재 설정 정보 로그 출력
        /// </summary>
        public void PrintSettings()
        {
            Debug.Log($"=== Agent Config ===\n" +
                $"MoveSpeed: {MoveSpeed}\n" +
                $"AttackRange: {AttackRange}\n" +
                $"AttackDamage: {AttackDamage}\n" +
                $"AttackCooldown: {AttackCooldown}\n" +
                $"MaxHealth: {MaxHealth}\n" +
                $"DifficultyMultiplier: {DifficultyMultiplier}");
        }

        #endregion
    }
}
