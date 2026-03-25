#!/usr/bin/env python3
"""
Training launcher script for ML-Agents DungeonAI training.

This script wraps the mlagents-learn command with additional utilities:
- Configuration management
- TensorBoard auto-launch
- Training stats summary
- Experiment tracking
- Resume capability
"""

import argparse
import logging
import subprocess
import sys
import json
import time
from pathlib import Path
from datetime import datetime
from typing import Optional, Dict, Any


# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s'
)
logger = logging.getLogger(__name__)


class TrainingLauncher:
    """Manages ML-Agents training execution and monitoring."""

    def __init__(
        self,
        config_path: Path,
        run_id: Optional[str] = None,
        resume: bool = False,
        tensorboard: bool = False,
        output_dir: Optional[Path] = None,
        seed: int = 42,
    ):
        """
        Initialize the training launcher.

        Args:
            config_path: Path to training config YAML file
            run_id: Unique identifier for this training run
            resume: Whether to resume from previous checkpoint
            tensorboard: Whether to auto-launch TensorBoard
            output_dir: Directory for training outputs
            seed: Random seed for reproducibility
        """
        self.config_path = Path(config_path)
        self.run_id = run_id or self._generate_run_id()
        self.resume = resume
        self.launch_tensorboard = tensorboard
        self.output_dir = Path(output_dir) if output_dir else Path("results")
        self.seed = seed
        self.tensorboard_process = None
        self.training_start_time: Optional[datetime] = None
        self.training_process: Optional[subprocess.Popen] = None

        self._validate_config()

    def _validate_config(self) -> None:
        """Validate that config file exists and is readable."""
        if not self.config_path.exists():
            raise FileNotFoundError(f"Config file not found: {self.config_path}")
        if not self.config_path.suffix == '.yaml':
            raise ValueError(f"Config must be YAML file, got: {self.config_path.suffix}")

        logger.info(f"Config validated: {self.config_path}")

    def _generate_run_id(self) -> str:
        """Generate a unique run ID based on timestamp."""
        return datetime.now().strftime("train_%Y%m%d_%H%M%S")

    def _build_command(self) -> list:
        """
        Build the mlagents-learn command.

        Returns:
            List of command arguments
        """
        cmd = [
            "mlagents-learn",
            str(self.config_path),
            "--run-id", self.run_id,
            "--output-dir", str(self.output_dir),
            "--seed", str(self.seed),
        ]

        if self.resume:
            cmd.append("--force")  # Force resume from existing run-id
            logger.info(f"Resume mode enabled for run: {self.run_id}")

        return cmd

    def _launch_tensorboard(self) -> None:
        """Launch TensorBoard to monitor training."""
        try:
            tensorboard_logdir = self.output_dir / "DungeonEnemy"
            cmd = [
                "tensorboard",
                "--logdir", str(tensorboard_logdir),
                "--port", "6006",
                "--load_fast=false",
            ]

            logger.info(f"Launching TensorBoard with logdir: {tensorboard_logdir}")
            self.tensorboard_process = subprocess.Popen(
                cmd,
                stdout=subprocess.PIPE,
                stderr=subprocess.PIPE,
            )

            # Wait a moment for TensorBoard to start
            time.sleep(2)

            logger.info("TensorBoard started at http://localhost:6006")
        except Exception as e:
            logger.warning(f"Failed to launch TensorBoard: {e}")

    def _stop_tensorboard(self) -> None:
        """Stop TensorBoard process."""
        if self.tensorboard_process:
            try:
                self.tensorboard_process.terminate()
                self.tensorboard_process.wait(timeout=5)
                logger.info("TensorBoard stopped")
            except subprocess.TimeoutExpired:
                self.tensorboard_process.kill()
                logger.warning("TensorBoard killed (did not terminate gracefully)")

    def train(self) -> int:
        """
        Execute training with mlagents-learn.

        Returns:
            Exit code from training process
        """
        cmd = self._build_command()

        logger.info(f"Starting training with run ID: {self.run_id}")
        logger.info(f"Command: {' '.join(cmd)}")

        self.training_start_time = datetime.now()

        if self.launch_tensorboard:
            self._launch_tensorboard()

        try:
            self.training_process = subprocess.Popen(cmd)
            exit_code = self.training_process.wait()

            if exit_code == 0:
                logger.info("Training completed successfully")
                self._print_summary()
            else:
                logger.error(f"Training failed with exit code: {exit_code}")

            return exit_code

        except KeyboardInterrupt:
            logger.info("Training interrupted by user")
            if self.training_process:
                self.training_process.terminate()
                try:
                    self.training_process.wait(timeout=5)
                except subprocess.TimeoutExpired:
                    self.training_process.kill()
            return 1

        except Exception as e:
            logger.error(f"Training error: {e}")
            return 1

        finally:
            self._stop_tensorboard()

    def _print_summary(self) -> None:
        """Print training summary statistics."""
        if not self.training_start_time:
            return

        duration = datetime.now() - self.training_start_time
        duration_str = str(duration).split('.')[0]  # Remove microseconds

        summary = f"""
{'='*70}
TRAINING SUMMARY
{'='*70}
Run ID:              {self.run_id}
Config:              {self.config_path.name}
Output Directory:    {self.output_dir}
Duration:            {duration_str}
Seed:                {self.seed}
Resume:              {self.resume}
TensorBoard:         {self.launch_tensorboard}

To view results:
  tensorboard --logdir {self.output_dir}/DungeonEnemy

To export the model to ONNX:
  python scripts/export_onnx.py --run-id {self.run_id}

To evaluate the trained model:
  python scripts/evaluate.py --run-id {self.run_id}

To visualize training curves:
  python scripts/visualize_training.py --run-id {self.run_id}
{'='*70}
"""
        print(summary)

    @staticmethod
    def load_config_metadata(config_path: Path) -> Dict[str, Any]:
        """
        Load metadata from config file.

        Args:
            config_path: Path to config YAML file

        Returns:
            Dictionary with config metadata
        """
        try:
            import yaml
            with open(config_path) as f:
                config = yaml.safe_load(f)
            return config
        except Exception as e:
            logger.warning(f"Could not parse config metadata: {e}")
            return {}


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Launch ML-Agents training for DungeonAI",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Examples:
  # Basic training
  python train.py --config config/dungeon_enemy.yaml

  # Training with custom run ID and TensorBoard
  python train.py --config config/dungeon_enemy.yaml \\
                  --run-id my_experiment_001 \\
                  --tensorboard

  # Resume training from checkpoint
  python train.py --config config/dungeon_enemy.yaml \\
                  --run-id my_experiment_001 \\
                  --resume

  # Custom seed and output directory
  python train.py --config config/dungeon_enemy.yaml \\
                  --seed 123 \\
                  --output-dir /data/training_results
        """,
    )

    parser.add_argument(
        "--config",
        type=str,
        default="config/dungeon_enemy.yaml",
        help="Path to training config YAML file (default: config/dungeon_enemy.yaml)",
    )

    parser.add_argument(
        "--run-id",
        type=str,
        default=None,
        help="Unique identifier for this training run (auto-generated if not provided)",
    )

    parser.add_argument(
        "--resume",
        action="store_true",
        help="Resume training from existing run-id checkpoint",
    )

    parser.add_argument(
        "--tensorboard",
        action="store_true",
        help="Auto-launch TensorBoard during training",
    )

    parser.add_argument(
        "--output-dir",
        type=str,
        default="results",
        help="Output directory for training results (default: results)",
    )

    parser.add_argument(
        "--seed",
        type=int,
        default=42,
        help="Random seed for reproducibility (default: 42)",
    )

    parser.add_argument(
        "--verbose",
        action="store_true",
        help="Enable verbose logging",
    )

    args = parser.parse_args()

    if args.verbose:
        logging.getLogger().setLevel(logging.DEBUG)

    try:
        launcher = TrainingLauncher(
            config_path=args.config,
            run_id=args.run_id,
            resume=args.resume,
            tensorboard=args.tensorboard,
            output_dir=args.output_dir,
            seed=args.seed,
        )

        return launcher.train()

    except Exception as e:
        logger.error(f"Fatal error: {e}")
        return 1


if __name__ == "__main__":
    sys.exit(main())
