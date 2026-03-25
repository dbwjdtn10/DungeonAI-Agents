using System.Collections.Generic;
using UnityEngine;
using DungeonAI.Agent;

namespace DungeonAI.Combat
{
    /// <summary>
    /// 전투 시스템 - 체력, 데미지, 공격 쿨다운, 사망 처리
    /// </summary>
    public class CombatSystem : MonoBehaviour
    {
        #region Serialized Fields

        [SerializeField] private AgentConfig agentConfig;
        [SerializeField] private float currentHealth;
        [SerializeField] private bool isEnemy = true;
        [SerializeField] private float invulnerabilityDuration = 0.5f;

        #endregion

        #region Private Fields

        private float maxHealth;
        private float lastDamageTime;
        private bool isAlive = true;
        private DungeonEnemyAgent linkedAgent;
        private bool isInvulnerable = false;

        #endregion

        #region Properties

        /// <summary>현재 체력</summary>
        public float CurrentHealth
        {
            get => currentHealth;
            private set => currentHealth = Mathf.Max(0, value);
        }

        /// <summary>최대 체력</summary>
        public float MaxHealth => maxHealth;

        /// <summary>체력 비율 (0-1)</summary>
        public float HealthRatio => maxHealth > 0 ? CurrentHealth / maxHealth : 0f;

        /// <summary>생존 여부</summary>
        public bool IsAlive => isAlive;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            linkedAgent = GetComponent<DungeonEnemyAgent>();

            if (agentConfig != null)
            {
                maxHealth = agentConfig.MaxHealth;
                currentHealth = maxHealth;
            }
            else
            {
                Debug.LogWarning("AgentConfig가 할당되지 않았습니다!");
                maxHealth = 100f;
                currentHealth = maxHealth;
            }
        }

        private void Update()
        {
            // 무적 상태 업데이트
            if (isInvulnerable && Time.time - lastDamageTime >= invulnerabilityDuration)
            {
                isInvulnerable = false;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 데미지 입히기
        /// </summary>
        /// <param name="damage">입힐 데미지</param>
        /// <param name="source">데미지 출처</param>
        public void TakeDamage(float damage, GameObject source = null)
        {
            if (!isAlive || isInvulnerable)
                return;

            CurrentHealth -= damage;
            lastDamageTime = Time.time;
            isInvulnerable = true;

            // 에이전트에 알림
            if (isEnemy && linkedAgent != null)
            {
                linkedAgent.TakeDamage(damage);
            }

            // 사망 처리
            if (CurrentHealth <= 0)
            {
                Die(source);
            }
        }

        /// <summary>
        /// 체력 회복
        /// </summary>
        public void Heal(float amount)
        {
            if (!isAlive)
                return;

            CurrentHealth = Mathf.Min(CurrentHealth + amount, maxHealth);
        }

        /// <summary>
        /// 체력 완전 회복
        /// </summary>
        public void FullHeal()
        {
            currentHealth = maxHealth;
        }

        /// <summary>
        /// 공격 범위 내의 대상에게 데미지 입히기
        /// </summary>
        /// <param name="attackerTransform">공격자 위치</param>
        /// <param name="damage">데미지</param>
        /// <param name="range">공격 범위</param>
        public static void DealDamageInRange(Transform attackerTransform, float damage, float range)
        {
            Collider2D[] hitColliders = Physics2D.OverlapCircleAll(attackerTransform.position, range);

            foreach (Collider2D collider in hitColliders)
            {
                // 자신 제외
                if (collider.gameObject == attackerTransform.gameObject)
                    continue;

                CombatSystem combat = collider.GetComponent<CombatSystem>();
                if (combat != null)
                {
                    combat.TakeDamage(damage, attackerTransform.gameObject);
                }
            }
        }

        /// <summary>
        /// 데미지 계산 (범위, 회피 등을 고려)
        /// </summary>
        public float CalculateDamage(float baseDamage, float distance, float range)
        {
            // 범위 확인
            if (distance > range)
                return 0f;

            // 거리에 따른 데미지 감소
            float rangeFalloff = 1f - (distance / range) * 0.2f;
            return baseDamage * rangeFalloff;
        }

        /// <summary>
        /// 공격자까지의 거리 반환
        /// </summary>
        public float GetDistanceToAttacker(Vector3 attackerPosition)
        {
            return Vector3.Distance(transform.position, attackerPosition);
        }

        /// <summary>
        /// 재설정 (에피소드 시작)
        /// </summary>
        public void Reset()
        {
            currentHealth = maxHealth;
            isAlive = true;
            isInvulnerable = false;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 사망 처리
        /// </summary>
        private void Die(GameObject killer = null)
        {
            isAlive = false;

            // 에이전트에 알림
            if (isEnemy && linkedAgent != null)
            {
                linkedAgent.AddReward(-1.0f);
            }

            // 게임 오브젝트 비활성화
            gameObject.SetActive(false);

            Debug.Log($"{gameObject.name}이(가) 사망했습니다.");
        }

        #endregion

        #region Debug Methods

        /// <summary>
        /// 현재 상태 로그 출력
        /// </summary>
        public void PrintStatus()
        {
            Debug.Log($"=== {gameObject.name} 상태 ===\n" +
                $"체력: {CurrentHealth:F1}/{MaxHealth:F1}\n" +
                $"체력 비율: {HealthRatio:P1}\n" +
                $"생존: {IsAlive}\n" +
                $"무적: {isInvulnerable}");
        }

        #endregion
    }
}
