using System.Collections.Generic;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace DungeonAI.Agent
{
    /// <summary>
    /// 던전 적 AI 에이전트 - ML-Agents 강화학습 기반
    /// 플레이어 추적, 전투 전술, 협력 공격을 학습합니다.
    /// </summary>
    public class DungeonEnemyAgent : Unity.MLAgents.Agent
    {
        #region Serialized Fields

        [SerializeField] private AgentConfig agentConfig;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private int agentIndex = 0; // 여러 에이전트 구분용
        [SerializeField] private float raycastDistance = 10f;
        [SerializeField] private int raycastCount = 8;
        [SerializeField] private float stepPenalty = 0.01f;

        #endregion

        #region Private Fields

        // 상태 정보
        private float currentHealth;
        private float attackCooldown;
        private Vector3 startingPosition;
        private Rigidbody2D rb;
        private CircleCollider2D circleCollider;

        // 보상 관련
        private float cumulativeReward;
        private int stepCount;
        private int episodeCount;

        // 액션 캐시
        private Vector2 moveDirection = Vector2.zero;
        private bool shouldAttack = false;
        private bool shouldDodge = false;

        // 관찰 캐시
        private List<float> raycastObservations = new List<float>();

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            circleCollider = GetComponent<CircleCollider2D>();

            if (agentConfig == null)
            {
                Debug.LogError("AgentConfig가 할당되지 않았습니다!");
            }
        }

        private void FixedUpdate()
        {
            // 공격 쿨다운 감소
            if (attackCooldown > 0)
                attackCooldown -= Time.fixedDeltaTime;

            // 이동 처리
            ApplyMovement();
        }

        #endregion

        #region ML-Agents Methods

        /// <summary>
        /// 에피소드 시작 - 환경 초기화
        /// </summary>
        public override void OnEpisodeBegin()
        {
            // 초기 위치로 리셋
            transform.position = startingPosition;
            currentHealth = agentConfig.MaxHealth;
            attackCooldown = 0f;
            moveDirection = Vector2.zero;
            shouldAttack = false;
            shouldDodge = false;
            cumulativeReward = 0f;
            stepCount = 0;
            episodeCount++;

            // 속도 리셋
            if (rb != null)
                rb.velocity = Vector2.zero;
        }

        /// <summary>
        /// 관찰값 수집 - 신경망 입력
        /// </summary>
        public override void CollectObservations(VectorSensor sensor)
        {
            // 1. 에이전트 위치 (정규화)
            Vector3 normalizedPosition = transform.position / 50f; // 게임 월드를 50x50으로 정규화
            sensor.AddObservation(normalizedPosition.x);
            sensor.AddObservation(normalizedPosition.y);

            // 2. 플레이어 위치 (정규화)
            if (playerTransform != null)
            {
                Vector3 playerNormalized = playerTransform.position / 50f;
                sensor.AddObservation(playerNormalized.x);
                sensor.AddObservation(playerNormalized.y);
            }
            else
            {
                sensor.AddObservation(0f);
                sensor.AddObservation(0f);
            }

            // 3. 플레이어까지 거리
            float distanceToPlayer = playerTransform != null ?
                Vector2.Distance(transform.position, playerTransform.position) : 100f;
            sensor.AddObservation(distanceToPlayer / 50f);

            // 4. 자신의 체력 (정규화)
            sensor.AddObservation(currentHealth / agentConfig.MaxHealth);

            // 5. 공격 쿨다운 (정규화)
            sensor.AddObservation(attackCooldown / agentConfig.AttackCooldown);

            // 6. 레이캐스트 관찰 (주변 벽 감지)
            CollectRaycastObservations(sensor);

            // 7. 근처 아군 수 (협력 보상용)
            int nearbyAlliesCount = CountNearbyAllies();
            sensor.AddObservation(nearbyAlliesCount / 5f); // 최대 5명으로 정규화

            // 총 관찰값: 2 + 2 + 1 + 1 + 1 + raycastCount*2 + 1 = 8 + raycastCount*2
        }

        /// <summary>
        /// 에이전트 액션 처리
        /// </summary>
        public override void OnActionReceived(ActionBuffers actions)
        {
            var discreteActions = actions.DiscreteActions;

            // 이동 액션 (0-4): 0=정지, 1=위, 2=아래, 3=좌, 4=우
            moveDirection = GetMovementFromAction(discreteActions[0]);

            // 공격 액션 (0-1)
            shouldAttack = discreteActions[1] == 1;

            // 회피 액션 (0-1)
            shouldDodge = discreteActions[2] == 1;

            // 스텝 페널티 (시간 경과 페널티)
            AddReward(-stepPenalty);
            stepCount++;

            // 액션 실행
            ExecuteActions();

            // 에피소드 종료 조건
            if (currentHealth <= 0)
            {
                AddReward(-1.0f); // 사망 페널티
                EndEpisode();
            }
            else if (stepCount >= 2000) // 타임아웃
            {
                EndEpisode();
            }
        }

        /// <summary>
        /// 수동 입력 (테스트 모드)
        /// </summary>
        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var discreteActionsOut = actionsOut.DiscreteActions;

            // 키보드 입력으로 이동
            int moveAction = 0; // 기본값: 정지
            if (Input.GetKey(KeyCode.W)) moveAction = 1; // 위
            else if (Input.GetKey(KeyCode.S)) moveAction = 2; // 아래
            else if (Input.GetKey(KeyCode.A)) moveAction = 3; // 좌
            else if (Input.GetKey(KeyCode.D)) moveAction = 4; // 우

            discreteActionsOut[0] = moveAction;
            discreteActionsOut[1] = Input.GetKey(KeyCode.Space) ? 1 : 0; // 공격
            discreteActionsOut[2] = Input.GetKey(KeyCode.E) ? 1 : 0; // 회피
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// 플레이어가 이 에이전트를 공격했을 때 호출
        /// </summary>
        public void TakeDamage(float damage)
        {
            currentHealth -= damage;
            cumulativeReward -= 0.5f; // 피해 받음 페널티
            AddReward(-0.5f);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                Die();
            }
        }

        /// <summary>
        /// 플레이어를 성공적으로 공격했을 때 호출
        /// </summary>
        public void OnHitPlayer()
        {
            AddReward(1.0f); // 플레이어 공격 성공 보상
            cumulativeReward += 1.0f;
        }

        /// <summary>
        /// 협력 공격 (여러 에이전트가 함께 공격)
        /// </summary>
        public void OnCooperativeAttack(int alliesNearby)
        {
            AddReward(0.3f * Mathf.Min(alliesNearby, 3)); // 최대 3명까지 협력 보상
        }

        /// <summary>
        /// 현재 누적 보상 반환
        /// </summary>
        public float GetCumulativeReward() => cumulativeReward;

        /// <summary>
        /// 현재 스텝 수 반환
        /// </summary>
        public int GetStepCount() => stepCount;

        /// <summary>
        /// 에피소드 수 반환
        /// </summary>
        public int GetEpisodeCount() => episodeCount;

        /// <summary>
        /// 시작 위치 설정
        /// </summary>
        public void SetStartingPosition(Vector3 position)
        {
            startingPosition = position;
            transform.position = position;
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// 이동 액션에서 방향 벡터 획득
        /// </summary>
        private Vector2 GetMovementFromAction(int action)
        {
            return action switch
            {
                1 => Vector2.up,      // 위
                2 => Vector2.down,    // 아래
                3 => Vector2.left,    // 좌
                4 => Vector2.right,   // 우
                _ => Vector2.zero     // 정지
            };
        }

        /// <summary>
        /// 이동 적용
        /// </summary>
        private void ApplyMovement()
        {
            if (rb == null || moveDirection == Vector2.zero)
                return;

            Vector2 targetVelocity = moveDirection * agentConfig.MoveSpeed;
            rb.velocity = targetVelocity;
        }

        /// <summary>
        /// 액션 실행
        /// </summary>
        private void ExecuteActions()
        {
            // 공격 처리
            if (shouldAttack && attackCooldown <= 0)
            {
                PerformAttack();
            }

            // 회피 처리 (향후 확장: 무적 프레임, 이동 부스트 등)
            if (shouldDodge)
            {
                // 회피 로직 구현
            }
        }

        /// <summary>
        /// 공격 실행
        /// </summary>
        private void PerformAttack()
        {
            attackCooldown = agentConfig.AttackCooldown;

            // 범위 내의 플레이어에게 데미지
            if (playerTransform != null)
            {
                float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                if (distanceToPlayer <= agentConfig.AttackRange)
                {
                    OnHitPlayer();
                    // CombatSystem을 통해 플레이어에게 데미지 전달
                }
            }
        }

        /// <summary>
        /// 죽음 처리
        /// </summary>
        private void Die()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 레이캐스트로 주변 환경 관찰
        /// </summary>
        private void CollectRaycastObservations(VectorSensor sensor)
        {
            raycastObservations.Clear();
            float angleStep = 360f / raycastCount;

            for (int i = 0; i < raycastCount; i++)
            {
                float angle = i * angleStep;
                Vector2 direction = new Vector2(
                    Mathf.Cos(angle * Mathf.Deg2Rad),
                    Mathf.Sin(angle * Mathf.Deg2Rad)
                );

                // 레이캐스트: 벽 감지
                if (Physics2D.Raycast(transform.position, direction, raycastDistance, LayerMask.GetMask("Walls")))
                {
                    sensor.AddObservation(1f); // 벽 감지
                }
                else
                {
                    sensor.AddObservation(0f); // 벽 없음
                }

                // 플레이어 방향 관찰
                if (playerTransform != null)
                {
                    Vector2 toPlayer = (playerTransform.position - transform.position).normalized;
                    float dotProduct = Vector2.Dot(direction, toPlayer);
                    sensor.AddObservation(Mathf.Max(0, dotProduct)); // 플레이어 방향성
                }
                else
                {
                    sensor.AddObservation(0f);
                }
            }
        }

        /// <summary>
        /// 근처 아군 수 계산
        /// </summary>
        private int CountNearbyAllies()
        {
            float allyDetectionRadius = agentConfig.ObservationRadius;
            Collider2D[] nearbyColliders = Physics2D.OverlapCircleAll(
                transform.position,
                allyDetectionRadius,
                LayerMask.GetMask("Enemies")
            );

            // 자신을 제외하고 카운트
            return Mathf.Max(0, nearbyColliders.Length - 1);
        }

        #endregion
    }
}
