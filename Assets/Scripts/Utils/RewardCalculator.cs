using UnityEngine;

namespace DungeonAI.Utils
{
    /// <summary>
    /// 보상 계산 - 중앙화된 보상 로직 및 보상 성형(Reward Shaping)
    /// 모든 보상 값을 설정 가능하도록 구성
    /// </summary>
    public class RewardCalculator : MonoBehaviour
    {
        #region Reward Constants

        [Header("기본 보상")]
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

        [Header("협력 보상")]
        [SerializeField] private float cooperativeAttackReward = 0.3f;
        public float CooperativeAttackReward => cooperativeAttackReward;

        [SerializeField] private int maxCooperativeBonus = 3; // 최대 3명까지만 협력 보상
        public int MaxCooperativeBonus => maxCooperativeBonus;

        [Header("환경 보상")]
        [SerializeField] private float wallCollisionPenalty = 0.1f;
        public float WallCollisionPenalty => wallCollisionPenalty;

        [SerializeField] private float idlePenalty = 0.05f;
        public float IdlePenalty => idlePenalty;

        [Header("보상 성형 (Potential-Based)")]
        [SerializeField] private bool usePotentialBasedShaping = true;
        public bool UsePotentialBasedShaping => usePotentialBasedShaping;

        [SerializeField] private float potentialWeight = 0.1f;
        public float PotentialWeight => potentialWeight;

        #endregion

        #region Singleton Pattern

        private static RewardCalculator instance;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        public static RewardCalculator Instance => instance;

        #endregion

        #region Public Methods

        /// <summary>
        /// 플레이어 공격 성공 보상
        /// </summary>
        public float CalculateHitReward()
        {
            return hitPlayerReward;
        }

        /// <summary>
        /// 플레이어에 접근한 보상
        /// </summary>
        public float CalculateApproachReward(float currentDistance, float previousDistance)
        {
            // 더 가까워졌으면 보상
            if (currentDistance < previousDistance)
            {
                return approachPlayerReward;
            }

            // 멀어졌으면 페널티
            if (currentDistance > previousDistance)
            {
                return -approachPlayerReward * 0.5f;
            }

            return 0f;
        }

        /// <summary>
        /// 피해 받은 페널티
        /// </summary>
        public float CalculateDamagePenalty(float damageReceived)
        {
            return -hitByPlayerPenalty;
        }

        /// <summary>
        /// 사망 페널티
        /// </summary>
        public float CalculateDeathPenalty()
        {
            return -deathPenalty;
        }

        /// <summary>
        /// 스텝 페널티 (시간 경과)
        /// </summary>
        public float CalculateStepPenalty()
        {
            return -stepPenalty;
        }

        /// <summary>
        /// 협력 공격 보상
        /// </summary>
        public float CalculateCooperativeReward(int nearbyAlliesCount)
        {
            int bonusCount = Mathf.Min(nearbyAlliesCount, maxCooperativeBonus);
            return cooperativeAttackReward * bonusCount;
        }

        /// <summary>
        /// 벽 충돌 페널티
        /// </summary>
        public float CalculateWallCollisionPenalty()
        {
            return -wallCollisionPenalty;
        }

        /// <summary>
        /// 유휴 상태 페널티 (움직이지 않는 경우)
        /// </summary>
        public float CalculateIdlePenalty(float movementMagnitude, float movementThreshold = 0.1f)
        {
            if (movementMagnitude < movementThreshold)
            {
                return -idlePenalty;
            }

            return 0f;
        }

        /// <summary>
        /// 잠재력 기반 보상 성형
        /// φ(s') - φ(s) 형태로 현재와 다음 상태의 잠재력 함수 차이 계산
        /// </summary>
        public float CalculatePotentialBasedReward(float currentPotential, float nextPotential)
        {
            if (!usePotentialBasedShaping)
                return 0f;

            return potentialWeight * (nextPotential - currentPotential);
        }

        /// <summary>
        /// 플레이어까지의 거리를 기반으로 한 잠재력 함수
        /// 거리가 가까울수록 높은 잠재력
        /// </summary>
        public float CalculateDistancePotential(float distanceToPlayer, float maxDistance = 50f)
        {
            // 거리를 정규화하고 역함수로 변환
            float normalizedDistance = Mathf.Clamp01(distanceToPlayer / maxDistance);
            return 1f - normalizedDistance;
        }

        /// <summary>
        /// 체력 기반 잠재력 함수
        /// 체력이 높을수록 높은 잠재력
        /// </summary>
        public float CalculateHealthPotential(float currentHealth, float maxHealth)
        {
            return currentHealth / maxHealth;
        }

        /// <summary>
        /// 복합 잠재력 함수 (거리 + 체력)
        /// </summary>
        public float CalculateCompositePotential(float distanceToPlayer, float currentHealth, float maxHealth)
        {
            float distPotential = CalculateDistancePotential(distanceToPlayer);
            float healthPotential = CalculateHealthPotential(currentHealth, maxHealth);

            // 가중 평균
            return 0.6f * distPotential + 0.4f * healthPotential;
        }

        /// <summary>
        /// 전체 에피소드 보상 계산
        /// </summary>
        public float CalculateTotalReward(RewardContext context)
        {
            float totalReward = 0f;

            if (context.hasHitPlayer)
                totalReward += CalculateHitReward();

            if (context.distanceChange > 0) // 가까워짐
                totalReward += CalculateApproachReward(context.currentDistance, context.previousDistance);
            else if (context.distanceChange < 0) // 멀어짐
                totalReward += CalculateApproachReward(context.currentDistance, context.previousDistance);

            if (context.damageReceived > 0)
                totalReward += CalculateDamagePenalty(context.damageReceived);

            if (context.hasDied)
                totalReward += CalculateDeathPenalty();

            totalReward += CalculateStepPenalty();

            if (context.nearbyAlliesCount > 0)
                totalReward += CalculateCooperativeReward(context.nearbyAlliesCount);

            if (context.hasHitWall)
                totalReward += CalculateWallCollisionPenalty();

            if (context.movementMagnitude < 0.1f)
                totalReward += CalculateIdlePenalty(context.movementMagnitude);

            // 잠재력 기반 보상 성형
            if (usePotentialBasedShaping)
            {
                float currentPotential = CalculateCompositePotential(context.previousDistance, context.previousHealth, context.maxHealth);
                float nextPotential = CalculateCompositePotential(context.currentDistance, context.currentHealth, context.maxHealth);
                totalReward += CalculatePotentialBasedReward(currentPotential, nextPotential);
            }

            return totalReward;
        }

        /// <summary>
        /// 모든 보상 값 출력 (디버그)
        /// </summary>
        public void PrintRewardValues()
        {
            Debug.Log($"=== 보상 설정 ===\n" +
                $"Hit Player: {hitPlayerReward}\n" +
                $"Approach Player: {approachPlayerReward}\n" +
                $"Hit By Player Penalty: {hitByPlayerPenalty}\n" +
                $"Death Penalty: {deathPenalty}\n" +
                $"Step Penalty: {stepPenalty}\n" +
                $"Cooperative Reward: {cooperativeAttackReward}\n" +
                $"Wall Collision Penalty: {wallCollisionPenalty}\n" +
                $"Idle Penalty: {idlePenalty}\n" +
                $"Use Potential-Based Shaping: {usePotentialBasedShaping}\n" +
                $"Potential Weight: {potentialWeight}");
        }

        #endregion
    }

    /// <summary>
    /// 보상 계산용 컨텍스트 정보
    /// </summary>
    public struct RewardContext
    {
        public bool hasHitPlayer;
        public bool hasDied;
        public bool hasHitWall;
        public float currentDistance;
        public float previousDistance;
        public float distanceChange => currentDistance - previousDistance;
        public float damageReceived;
        public float currentHealth;
        public float previousHealth;
        public float maxHealth;
        public float movementMagnitude;
        public int nearbyAlliesCount;
        public int stepCount;

        /// <summary>
        /// 컨텍스트 초기화
        /// </summary>
        public static RewardContext CreateEmpty()
        {
            return new RewardContext
            {
                hasHitPlayer = false,
                hasDied = false,
                hasHitWall = false,
                currentDistance = 0f,
                previousDistance = 0f,
                damageReceived = 0f,
                currentHealth = 100f,
                previousHealth = 100f,
                maxHealth = 100f,
                movementMagnitude = 0f,
                nearbyAlliesCount = 0,
                stepCount = 0
            };
        }
    }
}
