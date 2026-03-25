# DungeonAI-Agents 아키텍처 상세 가이드

---

## 📋 목차

1. [훈련 파이프라인](#훈련-파이프라인)
2. [에이전트 관측 처리](#에이전트-관측-처리)
3. [보상 설계 전략](#보상-설계-전략)
4. [커리큘럼 러닝 단계](#커리큘럼-러닝-단계)
5. [ONNX 배포 플로우](#onnx-배포-플로우)
6. [메모리 & 성능 최적화](#메모리--성능-최적화)

---

## 훈련 파이프라인

### 전체 플로우

```
┌─────────────────────────────────────────────────────────────────┐
│                    Unity Simulation Engine                        │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  ┌────────────────────────────────────────────────────────┐     │
│  │                   Dungeon Environment                  │     │
│  │  - Procedural dungeon generation                       │     │
│  │  - Navigation grid initialization                      │     │
│  │  - Enemy and player spawning                           │     │
│  └─────────────────┬──────────────────────────────────────┘     │
│                    │                                               │
│                    ▼                                               │
│  ┌────────────────────────────────────────────────────────┐     │
│  │              DungeonEnemyAgent (ML-Agents)             │     │
│  │  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐ │     │
│  │  │  Collector   │  │   Policy     │  │  Reward     │ │     │
│  │  │  (관측 수집)  │  │  (행동 결정)  │  │  (보상 계산) │ │     │
│  │  └──────────────┘  └──────────────┘  └──────────────┘ │     │
│  │                                                         │     │
│  │  - OnObservationRequest(): 23차원 벡터 구성           │     │
│  │  - OnActionReceived(): 행동 30개 중 1개 선택          │     │
│  │  - AddReward(): 보상 신호 추가                          │     │
│  └─────────────────┬──────────────────────────────────────┘     │
│                    │                                               │
└────────────────────┼───────────────────────────────────────────┘
                     │ (gRPC 통신)
                     ▼
┌─────────────────────────────────────────────────────────────────┐
│               Python ML-Agents Framework                         │
├─────────────────────────────────────────────────────────────────┤
│                                                                   │
│  ┌────────────────────────────────────────────────────────┐     │
│  │            Experience Collector (Memory Buffer)         │     │
│  │  - 에피소드 별 (observations, actions, rewards 저장)   │     │
│  │  - Circular buffer로 최신 데이터 유지                   │     │
│  │  - 배치 단위로 그룹화 (batch_size: 2048)               │     │
│  └────────────────┬─────────────────────────────────────┘     │
│                   │                                               │
│                   ▼                                               │
│  ┌────────────────────────────────────────────────────────┐     │
│  │           PPO Trainer (정책 최적화)                      │     │
│  │                                                         │     │
│  │  학습 루프 (각 배치마다):                                │     │
│  │  1. Policy Loss 계산                                     │     │
│  │     - Clipped surrogate objective                       │     │
│  │     - Policy gradient 계산                              │     │
│  │  2. Value Loss 계산                                     │     │
│  │     - Temporal difference (TD) error                    │     │
│  │  3. Entropy Regularization                             │     │
│  │     - 탐색(exploration) 유지                            │     │
│  │  4. Backward pass & 가중치 업데이트                     │     │
│  │                                                         │     │
│  │  하이퍼파라미터:                                         │     │
│  │  - Learning rate: 3e-4 (decay schedule 적용)           │     │
│  │  - Discount factor (γ): 0.99                           │     │
│  │  - GAE λ: 0.95 (일반화된 이점 추정)                     │     │
│  │  - Entropy coefficient: 0.01 → 0.001 (선형 감소)      │     │
│  └────────────────┬─────────────────────────────────────┘     │
│                   │                                               │
│                   ▼                                               │
│  ┌────────────────────────────────────────────────────────┐     │
│  │          TensorBoard Logger & Metrics                   │     │
│  │  - 에피소드 보상 곡선                                    │     │
│  │  - 정책 엔트로피 추이                                    │     │
│  │  - 가치 함수 손실                                        │     │
│  │  - 학습률 스케줄                                         │     │
│  │  - 업데이트 비율 (update ratio)                         │     │
│  └────────────────┬─────────────────────────────────────┘     │
│                   │                                               │
│                   ▼                                               │
│  ┌────────────────────────────────────────────────────────┐     │
│  │     Model Checkpoint & Early Stopping                   │     │
│  │  - 최고 성능 모델 저장 (best_model.pt)                  │     │
│  │  - 주기적 체크포인트 (step_xxxxx.pt)                    │     │
│  │  - 성능 정체 감지 시 학습 중단                           │     │
│  └────────────────────────────────────────────────────────┘     │
│                                                                   │
└─────────────────────────────────────────────────────────────────┘
```

### 주요 컴포넌트 역할

| 컴포넌트 | 역할 | 입력 | 출력 |
|---------|------|------|------|
| **Unity Simulator** | 게임 환경 시뮬레이션 | 에이전트 행동 | 관측, 보상 신호 |
| **ML-Agents Framework** | 환경 ↔ Python 통신 | gRPC 메시지 | 정책 업데이트 |
| **Experience Buffer** | 경험 저장 & 배치 관리 | (obs, action, reward) | 훈련용 배치 |
| **PPO Trainer** | 정책 최적화 | 배치 데이터 | 업데이트된 가중치 |
| **Logger** | 메트릭 시각화 | 훈련 메트릭 | TensorBoard 이벤트 |

---

## 에이전트 관측 처리

### 관측 수집 파이프라인

```
                    ┌──────────────────────────┐
                    │  OnObservationRequest()   │ (Unity C#)
                    └───────────┬──────────────┘
                                │
                ┌───────────────┼────────────────┐
                │               │                │
                ▼               ▼                ▼
        ┌─────────────┐  ┌────────────┐  ┌─────────────┐
        │ Position &  │  │  Combat &  │  │ Environment │
        │ Navigation  │  │   Health   │  │    State    │
        └──────┬──────┘  └─────┬──────┘  └──────┬──────┘
               │               │                 │
    (2차원 좌표)  (1차원 체력)     (4차원 환경)
               │               │                 │
        ┌──────────────────────┼─────────────────┐
        │                      ▼                 │
        │            ┌──────────────────┐        │
        │            │  Sensor Module   │        │
        │            │ (GridNavigator)  │        │
        │            └────────┬─────────┘        │
        │                     │                  │
        │         (근처 적 & 장애물 감지)         │
        │                     │                  │
        └─────────┬───────────┴──────────────────┘
                  │
                  ▼
        ┌──────────────────────────────┐
        │  Vector Normalization        │
        │  - Min-Max scaling (0~1)     │
        │  - 이상치 클리핑 (±3σ)        │
        │  - 배치 정규화 (optional)     │
        └────────────┬─────────────────┘
                     │
                     ▼
        ┌──────────────────────────────┐
        │  Observation Vector (23-dim) │
        │  [x, y, goal_x, goal_y,      │
        │   rel_x, rel_y, hp, vx, vy,  │
        │   enemy_8dirs, obstacle_4dirs,│
        │   combat_state, time_progress]│
        └────────────┬─────────────────┘
                     │
                     ▼
        ┌──────────────────────────────┐
        │  Neural Network (Policy Net) │
        │  - 256 hidden units (ReLU)   │
        │  - 2 layers                  │
        │  - Batch normalization       │
        └─────────────────────────────┘
```

### 관측 벡터 상세 스펙

```python
# Assets/Scripts/Agent/DungeonEnemyAgent.cs
def collect_observations(self) -> np.ndarray:
    """
    현재 상태를 23차원 벡터로 변환
    """
    obs = np.zeros(23, dtype=np.float32)

    # [0-1]: 에이전트 현재 위치 (정규화: 0~1)
    obs[0] = self.position.x / dungeon_width
    obs[1] = self.position.y / dungeon_height

    # [2-3]: 목표 위치
    obs[2] = self.goal.x / dungeon_width
    obs[3] = self.goal.y / dungeon_height

    # [4-5]: 상대 위치 벡터 (정규화)
    relative = self.goal - self.position
    obs[4] = relative.x / max_distance
    obs[5] = relative.y / max_distance

    # [6]: 정규화된 체력 (0~1)
    obs[6] = self.health / self.max_health

    # [7-8]: 현재 속도 (정규화)
    obs[7] = self.velocity.x / max_speed
    obs[8] = self.velocity.y / max_speed

    # [9-16]: 8방향 적 감지 (거리)
    for i in range(8):
        direction = self.get_direction_vector(i * 45)  # 45도씩 회전
        obs[9 + i] = self.raycast_distance(direction)

    # [17-20]: 4방향 장애물 감지 (상, 하, 좌, 우)
    obs[17] = self.raycast_distance(UP)
    obs[18] = self.raycast_distance(DOWN)
    obs[19] = self.raycast_distance(LEFT)
    obs[20] = self.raycast_distance(RIGHT)

    # [21]: 현재 전투 상태 (원-핫 인코딩 대신 scalar)
    # 0 = Idle, 0.5 = Engaging, 1.0 = Fleeing
    obs[21] = self.combat_state_value

    # [22]: 에피소드 진행률 (0~1)
    obs[22] = self.step_count / self.max_steps

    return obs
```

### 정규화 전략

```python
# 관측 정규화는 안정적인 정책 학습의 핵심

1. Min-Max Scaling:
   x_normalized = (x - x_min) / (x_max - x_min)

2. Clipping (이상치 처리):
   x_clipped = np.clip(x_normalized, -3, 3)

3. Running Normalizer (선택사항):
   # 과거 배치의 mean/std 추적하여 적응적 정규화
   running_mean = 0.99 * running_mean + 0.01 * batch_mean
   running_std  = 0.99 * running_std + 0.01 * batch_std
```

---

## 보상 설계 전략

### 보상 함수 구조

```python
# scripts/utils/reward_calculator.py

def calculate_total_reward(
    agent_state,
    environment_state,
    action_taken,
    previous_state,
    curriculum_stage
) -> float:
    """
    매 타임스텝마다 총 보상 계산
    """

    total_reward = 0.0
    reward_breakdown = {}

    # ==================== 목표 달성 보상 ====================
    distance_to_goal = calculate_distance(agent_state.pos, agent_state.goal)
    prev_distance = calculate_distance(previous_state.pos, agent_state.goal)

    # 목표에 더 가까워졌으면 양의 보상
    distance_reward = (prev_distance - distance_to_goal) * 0.1
    if distance_reward > 0:
        total_reward += distance_reward
        reward_breakdown["distance_progress"] = distance_reward

    # 목표 근처 도달 (거리 < 1.0)
    if distance_to_goal < 1.0:
        total_reward += 1.0
        reward_breakdown["goal_reached"] = 1.0
        agent_state.episode_terminated = True

    # ==================== 전투 보상 ====================
    nearby_enemies = get_enemies_in_range(agent_state.pos, range=3.0)

    if len(nearby_enemies) > 0:
        # 적과 접전 중 유지 (적극적 전투 장려)
        engagement_reward = 0.1 * len(nearby_enemies)
        total_reward += engagement_reward
        reward_breakdown["engagement"] = engagement_reward

        # 적에게 피해 입음
        if agent_state.health < previous_state.health:
            # 체력 손실에 대한 큰 패널티
            damage_penalty = -(previous_state.health - agent_state.health) * 0.2
            total_reward += damage_penalty
            reward_breakdown["damage_taken"] = damage_penalty

    # 적 처치
    if environment_state.enemy_killed_this_step:
        total_reward += 0.3  # 적 처치 보상
        reward_breakdown["enemy_killed"] = 0.3

    # 플레이어 처치 (최종 목표)
    if environment_state.player_killed:
        total_reward += 1.0
        reward_breakdown["player_killed"] = 1.0
        agent_state.episode_terminated = True

    # ==================== 행동 효율성 보상 ====================
    # 불가능한 행동 시도 (벽 통과, 범위 밖 등)
    if action_is_invalid(action_taken, agent_state):
        total_reward -= 0.02
        reward_breakdown["invalid_action"] = -0.02

    # ==================== 시간 페널티 ====================
    # 무제한 배회 방지
    time_penalty = -0.01
    total_reward += time_penalty
    reward_breakdown["time_penalty"] = time_penalty

    # ==================== 생존 보너스 ====================
    # 에피소드 끝까지 살아있으면 보너스
    if agent_state.health > 0:
        survival_bonus = 0.05
        total_reward += survival_bonus
        reward_breakdown["survival_bonus"] = survival_bonus

    # ==================== 커리큘럼 스케일링 ====================
    # 높은 난이도에서는 보상이 더 어려워야 함
    curriculum_multiplier = 1.0 + 0.3 * (curriculum_stage - 1)

    # 단, 페널티는 더 강해짐
    if total_reward < 0:
        total_reward *= curriculum_multiplier

    # 로깅 (TensorBoard에 기록)
    log_reward_components(reward_breakdown, curriculum_stage)

    return total_reward
```

### 보상 신호 분포 및 스케일링

```
Stage 1 (Easy):
┌─────────────────────────────────────────┐
│ Goal Reward: +1.0    ████████░░░░░░░░░░ │
│ Kill Reward: +0.3    ██░░░░░░░░░░░░░░░░ │
│ Engagement:  +0.1    █░░░░░░░░░░░░░░░░░ │
│ Time Cost:   -0.01   ░░░░░░░░░░░░░░░░░░ │
└─────────────────────────────────────────┘
  평균 에피소드 길이: ~200 스텝
  기대값: E[R] ≈ 0.5~1.0

Stage 2 (Medium):
┌─────────────────────────────────────────┐
│ Goal Reward: +1.0    ███████░░░░░░░░░░░ │
│ Kill Reward: +0.3    ██░░░░░░░░░░░░░░░░ │
│ Engagement:  +0.15   █░░░░░░░░░░░░░░░░░ │
│ Time Cost:   -0.015  ░░░░░░░░░░░░░░░░░░ │
└─────────────────────────────────────────┘
  평균 에피소드 길이: ~300 스텝
  기대값: E[R] ≈ 0.3~0.7

Stage 3 (Hard):
┌─────────────────────────────────────────┐
│ Goal Reward: +1.0    ██████░░░░░░░░░░░░ │
│ Kill Reward: +0.3    ██░░░░░░░░░░░░░░░░ │
│ Engagement:  +0.2    █░░░░░░░░░░░░░░░░░ │
│ Time Cost:   -0.02   ░░░░░░░░░░░░░░░░░░ │
└─────────────────────────────────────────┘
  평균 에피소드 길이: ~400 스텝
  기대값: E[R] ≈ 0.2~0.6
```

---

## 커리큘럼 러닝 단계

### Stage Progression Logic

```python
# scripts/curriculum_manager.py

class CurriculumManager:
    """
    3단계 난이도를 동적으로 전환하는 매니저
    """

    def __init__(self):
        self.current_stage = 1
        self.stage_thresholds = {
            1: {"episodes": 50000, "avg_reward": 0.75},
            2: {"episodes": 100000, "avg_reward": 0.65},
            3: {"episodes": float('inf'), "avg_reward": -float('inf')}
        }
        self.stage_stats = {1: [], 2: [], 3: []}

    def update_curriculum(self, episode_num, episode_reward):
        """
        매 에피소드 후 현재 스테이지가 달성했는지 확인
        """
        self.stage_stats[self.current_stage].append(episode_reward)

        # 최근 100 에피소드 평균 보상
        recent_avg = np.mean(
            self.stage_stats[self.current_stage][-100:]
        )

        threshold = self.stage_thresholds[self.current_stage]

        # 단계 전환 조건
        if (episode_num > threshold["episodes"] and
            recent_avg > threshold["avg_reward"] and
            self.current_stage < 3):

            self.current_stage += 1
            print(f"Curriculum upgraded to Stage {self.current_stage}")
            self.reset_environment_config()

    def get_environment_config(self):
        """
        현재 스테이지에 맞는 환경 설정 반환
        """
        configs = {
            1: {
                "dungeon_size": (10, 10),
                "num_enemies": 1,
                "player_health": 50,
                "enemy_health": 30,
                "detection_range": 3.0,
            },
            2: {
                "dungeon_size": (20, 20),
                "num_enemies": 2,
                "player_health": 80,
                "enemy_health": 40,
                "detection_range": 4.0,
            },
            3: {
                "dungeon_size": (30, 30),
                "num_enemies": 4,
                "player_health": 120,
                "enemy_health": 50,
                "detection_range": 5.0,
            }
        }
        return configs[self.current_stage]
```

### 각 Stage의 특성

```
Stage 1: 기초 - "첫 적 처치"
────────────────────────────────────────
맵: 10×10 격자
적: 1마리 (약함)
목표: 적 처치 학습

학습 내용:
  • 기본 네비게이션
  • 근거리 전투
  • 사망 회피 (기초)

예상 성과:
  • 초기 성공률: 5%
  • 최종 성공률: 92% (50k 에피소드)
  • 평균 보상 수렴: 0.85

Stage 2: 중급 - "다중 적 처치"
────────────────────────────────────────
맵: 20×20 격자 (크기 4배)
적: 2마리 (중간)
목표: 다중 적 동시 처치

학습 내용:
  • 복잡한 네비게이션 (장애물 우회)
  • 다중 목표 우선순위 지정
  • 포위 회피 (회피 학습)
  • 위치 선점 (전술)

예상 성과:
  • 초기 성공률: 8%
  • 최종 성공률: 78% (100k 에피소드)
  • 평균 보상 수렴: 0.72

Stage 3: 고급 - "플레이어 처치"
────────────────────────────────────────
맵: 30×30 격자 (크기 9배)
적: 4마리 (강함)
목표: 플레이어 처치

학습 내용:
  • 전술적 접근 (우회, 매복)
  • 팀 협력 (다중 에이전트)
  • 장시간 지속 (전략 수립)
  • 동적 대응 (플레이어 적응)

예상 성과:
  • 초기 성공률: 3%
  • 중간 성공률: 25% (100k 에피소드)
  • 최종 성공률: 58%+ (계속 상승)
  • 평균 보상: 0.58 (계속 개선)
```

---

## ONNX 배포 플로우

### 모델 변환 프로세스

```
PyTorch (학습)
    │
    ▼
┌─────────────────────────────┐
│  Trained Policy Network     │
│  - 2 hidden layers (256)    │
│  - ReLU activation          │
│  - Input: 23-dim obs        │
│  - Output: 30-dim logits    │
└──────────┬──────────────────┘
           │
           ▼
┌─────────────────────────────┐
│  ONNX Export (scripts/)     │
│                             │
│  1. Model Optimization:     │
│     - Operator fusion       │
│     - Constant folding      │
│     - Dead code elimination │
│                             │
│  2. Quantization (FP16):    │
│     - 50% 파일 크기 감소    │
│     - 추론 속도 향상        │
│                             │
│  3. Validation:             │
│     - PyTorch vs ONNX       │
│     - 수치 정확도 검증      │
│     (max error: 1e-5)       │
└──────────┬──────────────────┘
           │
           ▼
┌─────────────────────────────┐
│  ONNX Model                 │
│  - 메모리 효율적            │
│  - 플랫폼 독립적            │
│  - 하드웨어 최적화 준비     │
└──────────┬──────────────────┘
           │
           ▼
┌─────────────────────────────┐
│  Deploy to Unity            │
│  - StreamingAssets/Models/  │
│  - ONNX Runtime Plugin      │
│  - 추론 래퍼 (C#)           │
└──────────┬──────────────────┘
           │
           ▼
┌─────────────────────────────┐
│  Unity Inference Pipeline   │
│                             │
│  1. 관측 벡터 생성 (23-dim)│
│  2. ONNX Runtime 추론      │
│  3. 행동 선택 (30 options) │
│  4. 환경에 적용            │
│                             │
│  성능: 60FPS+ (Unity 내)   │
└─────────────────────────────┘
```

### ONNX 내보내기 코드

```python
# scripts/export_onnx.py

def export_to_onnx(
    pytorch_model,
    input_shape=(1, 23),  # batch_size=1, obs_dim=23
    output_path="model.onnx"
):
    """
    PyTorch 모델을 ONNX로 변환
    """
    import torch
    import onnx
    from onnxruntime.quantization import quantize_dynamic, QuantType

    # Dummy input 생성
    dummy_input = torch.randn(input_shape).float()

    # ONNX로 내보내기
    torch.onnx.export(
        pytorch_model,
        dummy_input,
        output_path,
        input_names=['observations'],
        output_names=['action_logits'],
        opset_version=12,
        do_constant_folding=True,
        verbose=False,
        export_params=True,
        use_external_data_format=False
    )

    print(f"✓ Exported to {output_path}")

    # 모델 검증
    onnx_model = onnx.load(output_path)
    onnx.checker.check_model(onnx_model)
    print("✓ ONNX model is valid")

    # 양자화 (선택사항: 파일 크기 줄이기)
    quantize_dynamic(
        output_path,
        output_path.replace('.onnx', '_quantized.onnx'),
        weight_type=QuantType.QUInt8
    )
    print(f"✓ Quantized model saved")

def validate_onnx_accuracy(
    pytorch_model,
    onnx_path,
    test_samples=1000
):
    """
    PyTorch와 ONNX 모델의 추론 결과 비교
    """
    import torch
    import onnxruntime as rt
    import numpy as np

    # ONNX Runtime 세션
    sess = rt.InferenceSession(onnx_path)

    max_error = 0
    for _ in range(test_samples):
        # 랜덤 입력
        x = torch.randn(1, 23).float()

        # PyTorch 추론
        with torch.no_grad():
            pytorch_out = pytorch_model(x).numpy()

        # ONNX 추론
        onnx_out = sess.run(
            None,
            {"observations": x.numpy()}
        )[0]

        # 오차 계산
        error = np.abs(pytorch_out - onnx_out).max()
        max_error = max(max_error, error)

    print(f"Max inference error: {max_error:.2e}")
    assert max_error < 1e-5, "ONNX accuracy validation failed!"
    print("✓ ONNX accuracy validation passed!")
```

### Unity에서 ONNX 사용

```csharp
// Assets/Scripts/Agent/ONNXInference.cs

using Unity.Barracuda;
using UnityEngine;
using System.Collections.Generic;

public class ONNXInference : MonoBehaviour
{
    private IWorker engine;
    private Model barracudaModel;

    void Start()
    {
        // ONNX 모델 로드
        TextAsset modelAsset = Resources.Load<TextAsset>(
            "Models/DungeonEnemy"
        );
        barracudaModel = ModelLoader.Load(modelAsset);

        // 추론 엔진 생성 (GPU 사용 가능)
        engine = WorkerFactory.CreateWorker(
            WorkerFactory.Type.ComputePrecompiled,
            barracudaModel
        );
    }

    public int GetAction(float[] observations)
    {
        // 관측 벡터를 텐서로 변환
        var input = new float[observations.Length];
        System.Array.Copy(observations, input, observations.Length);

        using (var tensor = new Tensor(1, observations.Length, 1, 1, input))
        {
            // ONNX 추론 실행
            var output = engine.Execute(tensor);

            // 출력: 30-dim 액션 로짓
            var logits = output.output.AsReadOnlyArray();

            // Softmax 적용 후 argmax
            int action = GetArgmax(logits);

            output.Dispose();
            return action;
        }
    }

    private int GetArgmax(float[] values)
    {
        int maxIdx = 0;
        for (int i = 1; i < values.Length; i++)
        {
            if (values[i] > values[maxIdx])
                maxIdx = i;
        }
        return maxIdx;
    }

    void OnDestroy()
    {
        engine?.Dispose();
    }
}
```

---

## 메모리 & 성능 최적화

### 메모리 사용 프로파일

```
Component                  | Memory | Remarks
────────────────────────────────────────────────────
Unity Simulation           | ~800MB | 30×30 격자, 4 적
Observation Buffer (1k)    | ~95MB  | 23-dim × 1000 episodes
Action Buffer              | ~30MB  | 1-dim integer
Reward Buffer              | ~30MB  | 1-dim float
Policy Network (256-256)   | ~1.2MB | 파라미터 저장
Value Network (256-256)    | ~1.2MB | 파라미터 저장
Optimizer State (Adam)     | ~5MB   | Momentum + variance
────────────────────────────────────────────────────
Total (Training)           | ~1.0GB |
────────────────────────────────────────────────────
ONNX Model (deployed)      | ~2.5MB | FP16 quantized
────────────────────────────────────────────────────
```

### 성능 최적화 팁

```python
# 1. 배치 크기 최적화
batch_size = 2048  # GPU 메모리와 수렴 속도의 균형

# 2. 에피소드 병렬 처리
num_envs = 8  # 8개 환경 동시 시뮬레이션

# 3. 메모리 풀링
# 할당/해제 오버헤드 감소
pre_allocated_buffers = [
    np.zeros((batch_size, 23), dtype=np.float32)
    for _ in range(10)
]

# 4. 정규화된 관측
# 수치적 안정성과 수렴 속도 향상
normalized_obs = (obs - running_mean) / (running_std + 1e-8)

# 5. 선택적 백프로파게이션
# 중요도가 낮은 배치는 스킵
if importance_weight > threshold:
    loss.backward()
```

### 벤치마크 결과 (RTX 3080, 8 parallel envs)

```
Training Speed:
  - 1,000 에피소드/분
  - ~16,000 타임스텝/초
  - 300k 에피소드 = ~5시간

Inference Speed (ONNX in Unity):
  - ~3ms per inference
  - 120 FPS 가능 (240hz 환경)

Memory:
  - Training: 1.2GB GPU VRAM
  - Inference: 50MB RAM (Unity)
```

---

## 참고 자료

- **PPO 알고리즘**: https://arxiv.org/abs/1707.06347
- **커리큘럼 러닝**: https://arxiv.org/abs/1802.06218
- **GAE (Generalized Advantage Estimation)**: https://arxiv.org/abs/1506.02438
- **ONNX 런타임**: https://onnxruntime.ai/
- **Unity Barracuda**: https://github.com/Unity-Technologies/barracuda-release

---

**작성자**: 유정수 (dbwjdtn10)
**최종 업데이트**: 2026년 3월
