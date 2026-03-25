.PHONY: help install train eval export viz tensorboard clean all

# Color output
BLUE := \033[0;34m
GREEN := \033[0;32m
RED := \033[0;31m
YELLOW := \033[0;33m
NC := \033[0m # No Color

help:
	@echo "$(BLUE)DungeonAI-Agents: ML-Agents Training Utilities$(NC)"
	@echo ""
	@echo "$(YELLOW)Usage:$(NC)"
	@echo "  make install          - Install Python dependencies"
	@echo "  make train            - Start training with default config"
	@echo "  make train-resume     - Resume training from checkpoint"
	@echo "  make eval             - Evaluate latest trained model"
	@echo "  make export           - Export trained model to ONNX"
	@echo "  make viz              - Generate training visualizations"
	@echo "  make tensorboard      - Launch TensorBoard"
	@echo "  make all              - Install, train, export, visualize"
	@echo "  make clean            - Clean build artifacts and logs"
	@echo ""
	@echo "$(YELLOW)Advanced:$(NC)"
	@echo "  make train-config=path/to/config.yaml  - Train with custom config"
	@echo "  make eval-episodes=N                   - Evaluate with N episodes"
	@echo "  make export-copy-unity                - Export and copy to Unity"
	@echo ""
	@echo "$(YELLOW)Examples:$(NC)"
	@echo "  make train                   # Start training"
	@echo "  make train tensorboard=yes   # Train with TensorBoard"
	@echo "  make eval run-id=train_001   # Evaluate specific run"
	@echo "  make export run-id=train_001 # Export specific model"

# Variables with defaults
config ?= config/dungeon_enemy.yaml
run_id ?= $(shell date +train_%Y%m%d_%H%M%S)
episodes ?= 100
tensorboard ?= no
output_dir ?= results
seed ?= 42

install:
	@echo "$(BLUE)Installing dependencies...$(NC)"
	pip install --upgrade pip
	pip install -r requirements.txt
	@echo "$(GREEN)✓ Installation complete$(NC)"

train:
	@echo "$(BLUE)Starting training...$(NC)"
	@echo "  Config: $(config)"
	@echo "  Run ID: $(run_id)"
	@echo "  Output: $(output_dir)"
	@echo "  TensorBoard: $(tensorboard)"
	@echo ""
	python scripts/train.py \
		--config $(config) \
		--run-id $(run_id) \
		--output-dir $(output_dir) \
		--seed $(seed) \
		$(if $(filter yes,$(tensorboard)),--tensorboard)

train-resume:
	@echo "$(BLUE)Resuming training...$(NC)"
	@if [ -z "$(run_id)" ] || [ "$(run_id)" = "$(shell date +train_%Y%m%d_%H%M%S)" ]; then \
		echo "$(RED)Error: Must specify run-id to resume$(NC)"; \
		echo "  Usage: make train-resume run_id=train_001"; \
		exit 1; \
	fi
	python scripts/train.py \
		--config $(config) \
		--run-id $(run_id) \
		--resume \
		--output-dir $(output_dir) \
		$(if $(filter yes,$(tensorboard)),--tensorboard)

eval:
	@echo "$(BLUE)Evaluating model...$(NC)"
	@if [ -z "$(run_id)" ] || [ "$(run_id)" = "$(shell date +train_%Y%m%d_%H%M%S)" ]; then \
		echo "$(RED)Error: Must specify run-id to evaluate$(NC)"; \
		echo "  Usage: make eval run_id=train_001"; \
		exit 1; \
	fi
	@echo "  Run ID: $(run_id)"
	@echo "  Episodes: $(episodes)"
	python scripts/evaluate.py \
		--run-id $(run_id) \
		--results-dir $(output_dir) \
		--num-episodes $(episodes) \
		--output $(output_dir)/$(run_id)/evaluation_report.md

export:
	@echo "$(BLUE)Exporting to ONNX...$(NC)"
	@if [ -z "$(run_id)" ] || [ "$(run_id)" = "$(shell date +train_%Y%m%d_%H%M%S)" ]; then \
		echo "$(RED)Error: Must specify run-id to export$(NC)"; \
		echo "  Usage: make export run_id=train_001"; \
		exit 1; \
	fi
	@echo "  Run ID: $(run_id)"
	python scripts/export_onnx.py \
		--run-id $(run_id) \
		--results-dir $(output_dir) \
		--validate

export-copy-unity:
	@echo "$(BLUE)Exporting to ONNX and copying to StreamingAssets...$(NC)"
	@if [ -z "$(run_id)" ] || [ "$(run_id)" = "$(shell date +train_%Y%m%d_%H%M%S)" ]; then \
		echo "$(RED)Error: Must specify run-id$(NC)"; \
		echo "  Usage: make export-copy-unity run_id=train_001"; \
		exit 1; \
	fi
	python scripts/export_onnx.py \
		--run-id $(run_id) \
		--results-dir $(output_dir) \
		--validate \
		--copy-to-streaming-assets

viz:
	@echo "$(BLUE)Generating visualizations...$(NC)"
	@if [ -z "$(run_id)" ] || [ "$(run_id)" = "$(shell date +train_%Y%m%d_%H%M%S)" ]; then \
		echo "$(RED)Error: Must specify run-id$(NC)"; \
		echo "  Usage: make viz run_id=train_001"; \
		exit 1; \
	fi
	@echo "  Run ID: $(run_id)"
	python scripts/visualize_training.py \
		--run-id $(run_id) \
		--results-dir $(output_dir) \
		--plots reward length losses summary

tensorboard:
	@echo "$(BLUE)Launching TensorBoard...$(NC)"
	@echo "  Logdir: $(output_dir)/DungeonEnemy"
	@echo "  URL: http://localhost:6006"
	@echo ""
	tensorboard --logdir $(output_dir)/DungeonEnemy --port 6006

clean:
	@echo "$(BLUE)Cleaning build artifacts...$(NC)"
	find . -type f -name "*.pyc" -delete
	find . -type d -name "__pycache__" -delete
	find . -type d -name ".pytest_cache" -delete
	find . -type d -name "*.egg-info" -exec rm -rf {} + 2>/dev/null || true
	@echo "$(YELLOW)Note: TensorBoard logs preserved in $(output_dir)/$(NC)"
	@echo "$(YELLOW)To remove all results: rm -rf $(output_dir)$(NC)"
	@echo "$(GREEN)✓ Clean complete$(NC)"

all: install train export viz
	@echo ""
	@echo "$(GREEN)✓ Complete training pipeline finished$(NC)"
	@echo "  Results in: $(output_dir)/$(run_id)/"
	@echo "  TensorBoard: make tensorboard"

# Development targets
lint:
	@echo "$(BLUE)Running linters...$(NC)"
	black scripts/ --check
	flake8 scripts/ --max-line-length=100
	@echo "$(GREEN)✓ Lint complete$(NC)"

format:
	@echo "$(BLUE)Formatting code...$(NC)"
	black scripts/
	@echo "$(GREEN)✓ Format complete$(NC)"

type-check:
	@echo "$(BLUE)Running type checker...$(NC)"
	mypy scripts/ --ignore-missing-imports
	@echo "$(GREEN)✓ Type check complete$(NC)"

test:
	@echo "$(BLUE)Running tests...$(NC)"
	pytest tests/ -v
	@echo "$(GREEN)✓ Tests complete$(NC)"

# Print variables for debugging
print-vars:
	@echo "Configuration Variables:"
	@echo "  config: $(config)"
	@echo "  run_id: $(run_id)"
	@echo "  episodes: $(episodes)"
	@echo "  tensorboard: $(tensorboard)"
	@echo "  output_dir: $(output_dir)"
	@echo "  seed: $(seed)"

.DEFAULT_GOAL := help
