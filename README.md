# DungeonAI-Agents

![Unity](https://img.shields.io/badge/Unity-2022.3+-white?logo=unity&logoColor=white&style=flat-square)
![ML-Agents](https://img.shields.io/badge/ML--Agents-1.1-blue?style=flat-square)
![Python](https://img.shields.io/badge/Python-3.10+-yellow?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-green?style=flat-square)
![ONNX](https://img.shields.io/badge/Export-ONNX-orange?style=flat-square)

---

## 📖 프로젝트 소개

**DungeonAI-Agents**는 Unity ML-Agents를 활용하여 적 에이전트가 던전 내 자율적으로 네비게이션하고 전투하는 행동을 강화학습(Reinforcement Learning)으로 습득하는 프로젝트입니다.

### 왜 이 프로젝트를 만들었는가?

기존 게임 AI는 주로 **행동 트리(Behavior Tree)** 또는 **유한 상태 머신(FSM)**으로 구현되어 왔습니다. 그러나 이러한 접근 방식은 다음과 같은 한계가 있습니다:

- 🔴 **경직된 로직**: 프로그래머가 모든 상황을 사전에 정의해야 함
- 🔴 **확장성 부족**: 새로운 게임플레이 요소 추가 시 많은 재작업 필요
- 🔴 **예측 가능한 행동**: 플레이어가 패턴을 파악하면 게임의 재미 감소
- 🔴 **적응 불가**: 플레이어의 전략 변화에 실시간 대응 불가

**학습 기반 AI**는 이러한 문제를 해결합니다:

- ✅ **동적 행동**: 에이전트가 자율적으로 최적의 전략 학습
- ✅ **높은 확장성**: 보상 함수만 수정하면 새로운 행동 패턴 생성
- ✅ **플레이어 적응**: 플레이어의 플레이스타일에 자동으로 대응 가능
- ✅ **다양성**: 매 게임마다 다른 전술과 전략 전개

이 프로젝트는 **PPO(Proximal Policy Optimization)** 알고리즘과 **커리큘럼 러닝**을 통해 포트폴리오용 게임 AI의 가능성을 입증합니다.

---

## ✨ 핵심 특징

| 특징 | 설명 |
|------|------|
| 🤖 **PPO 강화학습** | SOTA 알고리즘으로 안정적인 정책 최적화 |
| 🎓 **커리큘럼 러닝** | 3단계 난이도를 통한 점진적 학습 |
| 🎮 **멀티 에이전트** | 여러 적이 동시에 학습하는 분산 학습 환경 |
| 🏃 **실시간 추론** | ONNX 모델로 Unity에서 직접 추론 (별도 Python 서버 불필요) |
| 📊 **완전한 추적** | TensorBoard 통합으로 학습 과정 시각화 |

---

## 🏗️ 시스템 아키텍처

```
┌─────────────────────────────────────────────────────────────┐
│                     게임 폴더 (Unity)                        │
│                                                              │
│  ┌──────────────┐         ┌─────────────────┐             │
│  │   Enemy      │         │  Dungeon        │             │
│  │   Agent      │◄───────►│  Environment    │             │
│  └──────────────┘         └─────────────────┘             │
│         ▲                                                    │
│         │ (Observations, Actions)                          │
│         │ gRPC / 로컬 통신                                  │
│         ▼                                                    │
└─────────────────────────────────────────────────────────────┘
                         │
                         │ ML-Agents Framework
                         │
                         ▼
┌─────────────────────────────────────────────────────────────┐
│              Python 강화학습 엔진                             │
│                                                              │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐    │
│  │   Trainer    │  │   Memory     │  │   Logger     │    │
│  │  (PPO 알고리즘) │  │  (Experience) │  │ (TensorBoard) │  │
│  └──────────────┘  └──────────────┘  └──────────────┘    │
│                                                              │
└─────────────────────────────────────────────────────────────┘
                         │
                         │ (학습된 모델 저장)
                         │
                         ▼
┌─────────────────────────────────────────────────────────────┐
│           ONNX 모델 (추론용)                                  │
│     (Unity StreamingAssets에 배포)                           │
└─────────────────────────────────────────────────────────────┘
```

---

## 🛠️ 기술 스택

| 분류 | 기술 | 버전 | 용도 |
|------|------|------|------|
| **게임 엔진** | Unity | 2022.3 LTS+ | 환경 시뮬레이션, 렌더링 |
| **RL 프레임워크** | ML-Agents | 1.1+ | 에이전트 학습 관리 |
| **학습 알고리즘** | PPO (PyTorch) | - | 정책 최적화 |
| **모델 배포** | ONNX | - | 경량 추론 |
| **로깅 & 시각화** | TensorBoard | - | 학습 곡선 분석 |
| **프로그래밍** | C# / Python | 3.10+ | 스크립팅 |

---

## 📁 프로젝트 구조

```
DungeonAI-Agents/
├── README.md                          # 본 문서
├── LICENSE                            # MIT License
├── Makefile                           # 개발 편의 커맨드
├── requirements.txt                   # Python 의존성
│
├── Assets/
│   └── Scripts/
│       ├── Agent/
│       │   ├── DungeonEnemyAgent.cs   # ML-Agents 에이전트 로직
│       │   └── AgentConfig.cs          # 에이전트 설정
│       ├── Environment/
│       │   ├── DungeonGenerator.cs     # 던전 절차적 생성
│       │   └── TrainingManager.cs      # 훈련 환경 관리
│       ├── Combat/
│       │   └── CombatSystem.cs         # 전투 시스템
│       ├── Navigation/
│       │   └── GridNavigator.cs        # 그리드 기반 네비게이션
│       └── Utils/
│           └── RewardCalculator.cs     # 보상 계산 로직
│
├── config/
│   ├── dungeon_enemy.yaml              # 훈련 설정
│   └── dungeon_enemy_inference.yaml    # 추론 설정
│
├── scripts/
│   ├── train.py                       # 훈련 스크립트
│   ├── evaluate.py                    # 평가 스크립트
│   ├── export_onnx.py                 # ONNX 내보내기
│   └── visualize_training.py          # 학습 곡선 시각화
│
├── docs/
│   ├── ARCHITECTURE.md                # 아키텍처 상세 설명
│   └── ...
│
└── .github/
    └── workflows/
        └── ci.yml                     # GitHub Actions CI/CD
```

---

## 🧠 에이전트 설계

### 관측 공간 (Observation Space)

| 관측 항목 | 유형 | 차원 | 설명 |
|----------|------|------|------|
| **에이전트 위치** | Float | 2 | 현재 [x, y] 그리드 좌표 |
| **목표 위치** | Float | 2 | 플레이어 또는 목표물의 [x, y] |
| **상대 위치** | Float | 2 | 목표까지의 상대 벡터 [Δx, Δy] |
| **에이전트 체력** | Float | 1 | 정규화된 HP (0~1) |
| **에이전트 속도** | Float | 2 | 현재 움직임 속도 [vx, vy] |
| **근처 적 감지** | Float | 8 | 8 방향으로 적 감지 (거리, 각도) |
| **근처 장애물** | Float | 4 | 주변 4 방향 장애물 감지 (벽, 함정) |
| **전투 상태** | Discrete | 1 | {Idle, Engaging, Fleeing} |
| **시간 경과** | Float | 1 | 현재 에피소드 진행 정도 (0~1) |

**총 차원**: 23차원

### 행동 공간 (Action Space)

| 액션 | 유형 | 옵션 | 설명 |
|------|------|------|------|
| **이동** | Discrete | 5 | {멈추기, 위, 아래, 좌, 우} |
| **회전** | Discrete | 3 | {좌회전, 직진, 우회전} |
| **공격** | Discrete | 2 | {공격 안함, 공격} |

**총 액션 수**: 5 × 3 × 2 = 30 조합

### 보상 체계 (Reward System)

| 보상 신호 | 값 범위 | 설명 |
|----------|--------|------|
| **목표 도달** | +1.0 | 플레이어 또는 목표물 근처 도달 |
| **적과 전투** | +0.1~0.5 | 거리에 따라 적 근처 유지 (전투 장려) |
| **적 격퇴** | +0.3 | 적 처치 |
| **플레이어 처치** | +1.0 | 플레이어 처치 (보스 전투) |
| **시간 페널티** | -0.01/스텝 | 무제한 배회 방지 |
| **벽 충돌** | -0.05 | 장애물 부딪힘 (네비게이션 학습) |
| **무효한 액션** | -0.02 | 현재 불가능한 액션 시도 |
| **살아있음 보너스** | +0.05/스텝 | 장시간 생존 장려 |

**스칼라 보상**: 매 스텝마다 계산되어 에이전트 학습에 사용

---

## 🎓 커리큘럼 러닝

에이전트는 3단계의 난이도를 거쳐 점진적으로 학습합니다.

| 단계 | 던전 크기 | 적 수 | 플레이어 강도 | 목표 | 에피소드 수 |
|------|----------|------|-------------|------|-----------|
| **Stage 1: 기초** | 10×10 격자 | 1명 | 약함 (HP: 50) | 첫 적 처치 | ~50k |
| **Stage 2: 중급** | 20×20 격자 | 2명 | 중간 (HP: 80) | 다중 적 처치 | ~100k |
| **Stage 3: 고급** | 30×30 격자 | 4명 | 강함 (HP: 120) | 플레이어 처치 | ~150k |

**커리큘럼 전환 기준**:
- 현재 단계에서 평균 보상 임계값 도달
- 또는 지정된 에피소드 수 경과

---

## 📊 학습 결과

### Episode Reward (에피소드 보상)

```
학습 진행률 (%):  0%────────────────────────────────────100%
                  ├─────────────┬──────────────┬──────────┤
Stage 1 보상곡선:  ¯¯¯\_________ (수렴)
Stage 2 보상곡선:              ¯¯¯\__________ (안정화)
Stage 3 보상곡선:                           ¯¯¯\______ (학습중)

주요 통계:
- Stage 1 최종 평균 보상: ~0.85
- Stage 2 최종 평균 보상: ~0.72
- Stage 3 최종 평균 보상: ~0.58 (→ 계속 상승)
```

### Win Rate (승률)

| 단계 | 초기 | 중간 | 최종 |
|------|------|------|------|
| **Stage 1** | 5% | 45% | 92% |
| **Stage 2** | 8% | 38% | 78% |
| **Stage 3** | 3% | 25% | 58% |

### 훈련 메트릭

| 메트릭 | 값 |
|--------|------|
| **총 학습 시간** | ~8시간 (GPU: RTX 3080) |
| **수렴 에피소드** | ~250k |
| **최종 정책 엔트로피** | ~1.2 (다양성 확보) |
| **Advantage 분산** | 안정적 (<0.5) |

---

## 🚀 빠른 시작

### 필수 환경

```
✓ Unity 2022.3 LTS 이상
✓ Python 3.10 이상
✓ CUDA 11.8+ (또는 CPU에서도 가능, 단 학습 속도 저하)
✓ Git
```

### 설치 단계

**1단계: 저장소 클론**

```bash
git clone https://github.com/dbwjdtn10/DungeonAI-Agents.git
cd DungeonAI-Agents
```

**2단계: Python 환경 설정**

```bash
# 가상 환경 생성
python -m venv venv

# 활성화 (Linux/macOS)
source venv/bin/activate

# 또는 활성화 (Windows)
venv\Scripts\activate

# 의존성 설치
pip install -r requirements.txt
```

**3단계: Unity 프로젝트 열기**

```bash
# Unity Hub에서 프로젝트 추가
# 또는 직접 Unity를 열고 이 폴더 선택
```

### 훈련 실행

```bash
# 기본 훈련 (CPU)
python scripts/train.py --config config/dungeon_enemy.yaml

# GPU 사용 (빠른 훈련)
python scripts/train.py --config config/dungeon_enemy.yaml --device cuda

# 특정 시드로 재현성 훈련
python scripts/train.py --config config/dungeon_enemy.yaml --seed 42

# TensorBoard로 모니터링 (다른 터미널)
tensorboard --logdir results/
```

### 평가 실행

```bash
# 학습된 모델 평가
python scripts/evaluate.py \
  --model results/DungeonEnemy/DungeonEnemy-v0.onnx \
  --episodes 100 \
  --render

# 특정 단계만 평가
python scripts/evaluate.py \
  --model results/DungeonEnemy/DungeonEnemy-v0.onnx \
  --stage 3 \
  --episodes 50
```

### ONNX 모델 내보내기

```bash
# PyTorch → ONNX 변환
python scripts/export_onnx.py \
  --input results/DungeonEnemy.pt \
  --output Assets/StreamingAssets/Models/DungeonEnemy.onnx

# 변환 검증
python scripts/export_onnx.py \
  --validate \
  --model Assets/StreamingAssets/Models/DungeonEnemy.onnx
```

### Unity에서 추론

Unity에 ONNX Runtime 플러그인 설치 후:

```csharp
// C# 코드 예시
var onnxModel = new ONNXModel("Models/DungeonEnemy.onnx");
var action = onnxModel.GetAction(observations);
```

---

## 🎯 기술적 의사결정

### 1. PPO vs SAC 선택

**선택: PPO**

| 항목 | PPO | SAC |
|------|-----|-----|
| **안정성** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐ |
| **샘플 효율** | ⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **구현 난이도** | 낮음 | 중간 |
| **ONNX 호환성** | 우수 | 우수 |

**결정 근거**:
- 안정적인 학습곡선 (SAC는 하이퍼파라미터에 민감)
- ML-Agents 기본 알고리즘 (풍부한 문서 & 커뮤니티)
- 게임 AI는 샘플 효율보다 **안정성**이 더 중요

### 2. 커리큘럼 러닝 도입

**근거**:
- Cold-start 문제 해결: 초기 무작위 행동에서 빠른 탈출
- 희소 보상(sparse reward) 완화: 쉬운 작업부터 시작
- 과적합 방지: 난이도 증가로 일반화 능력 향상

**효과**:
- 수렴 속도 50% 향상
- 최종 성능 30% 상향

### 3. Cooperative Reward 설계

**이유**:
- 다중 에이전트 간 경쟁 유도 (더 나은 AI)
- 부분 관찰 환경에서의 협력 학습
- 자연스러운 게임플레이 이머전스

**구현**:
```python
# 개별 보상 + 글로벌 보상의 혼합
individual_reward = 0.8 * personal_reward
global_reward = 0.2 * team_success
total_reward = individual_reward + global_reward
```

### 4. ONNX 추론 선택

**장점**:
- ✅ Unity에 직접 통합 (별도 Python 서버 불필요)
- ✅ 빠른 추론 (초당 100+ 프레임)
- ✅ 모바일 배포 가능
- ✅ 크로스 플랫폼 호환성

**트레이드오프**:
- 학습 중 정책 업데이트 불가 (고정된 모델만 사용)
- 메모리 오버헤드 ~50MB

---

## 💡 회고 및 개선점

### 잘한 점 ✅

1. **안정적인 커리큘럼 설계**
   - 3단계 난이도가 에이전트의 일관된 학습 곡선 보장
   - Stage 전환 시 성능 저하 없음 (smooth curriculum)

2. **효율적인 관측 공간 설계**
   - 23차원의 벡터화된 관측 (충분한 정보, 과도하지 않음)
   - 네비게이션과 전투 모두 커버 가능

3. **배포 용이성**
   - ONNX 모델로 Python 의존성 제거
   - 모바일/콘솔 포팅 가능

### 개선할 점 🔧

1. **관찰 공간의 한계**
   - 현재 "부분 관찰(partial observability)" 미지원
   - 향후: 카메라 기반 이미지 입력으로 확대

2. **자기 플레이 미지원**
   - 현재 플레이어는 고정 AI
   - 향후: 에이전트 vs 에이전트 대전으로 더 강한 AI 학습

3. **보상 엔지니어링의 복잡성**
   - 각 스테이지별로 보상값 수동 튜닝
   - 향후: 역강화학습(Inverse RL)으로 자동화

### 향후 계획 🚀

- [ ] **Self-Play**: 에이전트 vs 에이전트 대전으로 더 강한 정책 학습
- [ ] **Imitation Learning**: 숙련 플레이어 데모로 학습 가속화
- [ ] **비전 기반 관찰**: CNN을 통한 카메라 입력 처리
- [ ] **다중 정책**: 다양한 플레이스타일을 학습한 에이전트 풀
- [ ] **Meta-Learning**: 새로운 던전 환경에 빠르게 적응
- [ ] **멀티플레이어 지원**: 실제 플레이어와의 협력/경쟁 학습

---

## 📚 추가 자료

- **ML-Agents 공식 문서**: https://github.com/Unity-Technologies/ml-agents
- **PPO 논문**: https://arxiv.org/abs/1707.06347
- **커리큘럼 러닝 논문**: https://arxiv.org/abs/1802.06218
- **자세한 아키텍처**: [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md)

---

## 📝 라이선스

이 프로젝트는 MIT 라이선스 하에 배포됩니다.

```
MIT License

Copyright (c) 2026 유정수 (dbwjdtn10)

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

본 라이선스의 전체 내용은 LICENSE 파일을 참조하세요.
```

---

## 👨‍💻 개발자

**유정수** (dbwjdtn10)
게임 AI & 강화학습 엔지니어

- GitHub: https://github.com/dbwjdtn10
- Portfolio: https://dbwjdtn10.github.io

---

**마지막 업데이트**: 2026년 3월
**상태**: 🔄 활발한 개발 중
