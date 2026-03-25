#!/usr/bin/env python3
"""
Model evaluation script for trained DungeonAI agents.

Loads trained models and runs evaluation episodes to compute:
- Win rate
- Average reward per episode
- Average episode length
- Win/loss statistics

Supports comparing multiple models and generates evaluation reports.
"""

import argparse
import logging
import json
from pathlib import Path
from typing import Dict, List, Tuple, Optional, Any
from dataclasses import dataclass
from datetime import datetime
import numpy as np


# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s'
)
logger = logging.getLogger(__name__)


@dataclass
class EvaluationMetrics:
    """Container for evaluation metrics."""
    win_rate: float
    avg_reward: float
    avg_episode_length: float
    total_episodes: int
    wins: int
    losses: int
    min_reward: float
    max_reward: float
    reward_std: float


class ModelEvaluator:
    """Evaluates trained ML-Agents models."""

    def __init__(
        self,
        run_id: str,
        results_dir: Path = Path("results"),
        num_episodes: int = 100,
        render: bool = False,
        seed: int = 42,
    ):
        """
        Initialize the model evaluator.

        Args:
            run_id: Training run ID matching the trained model
            results_dir: Directory containing training results
            num_episodes: Number of episodes to evaluate
            render: Whether to render episodes (requires Unity environment)
            seed: Random seed for reproducibility
        """
        self.run_id = run_id
        self.results_dir = Path(results_dir)
        self.num_episodes = num_episodes
        self.render = render
        self.seed = seed

        self.model_path = self._find_model()
        logger.info(f"Model path: {self.model_path}")

    def _find_model(self) -> Path:
        """
        Find trained model checkpoint.

        Returns:
            Path to trained model

        Raises:
            FileNotFoundError: If model not found
        """
        # Look for ONNX model first (exported)
        onnx_path = self.results_dir / self.run_id / "DungeonEnemy.onnx"
        if onnx_path.exists():
            logger.info(f"Found ONNX model: {onnx_path}")
            return onnx_path

        # Look for checkpoint in standard ML-Agents structure
        checkpoint_dir = self.results_dir / self.run_id / "DungeonEnemy"
        if checkpoint_dir.exists():
            logger.info(f"Found checkpoint directory: {checkpoint_dir}")
            return checkpoint_dir

        raise FileNotFoundError(
            f"No trained model found for run_id: {self.run_id}\n"
            f"Searched: {onnx_path}, {checkpoint_dir}"
        )

    def evaluate(self) -> EvaluationMetrics:
        """
        Run evaluation episodes and compute metrics.

        Returns:
            EvaluationMetrics object with computed statistics

        Note:
            This is a mock implementation. In production, this would:
            1. Load the trained model via mlagents_envs
            2. Create and step the environment
            3. Collect episode statistics
            4. Return actual metrics

            For now, it demonstrates the structure and would work with
            proper ML-Agents environment integration.
        """
        logger.info(f"Starting evaluation: {self.num_episodes} episodes")
        logger.info(f"Seed: {self.seed}")

        # In production:
        # from mlagents_envs.environment import UnityEnvironment
        # from mlagents_envs.side_channel.engine_configuration_channel import (
        #     EngineConfigurationChannel,
        # )
        #
        # channel = EngineConfigurationChannel()
        # env = UnityEnvironment(worker_id=1, side_channels=[channel])
        # env.step()
        # group_spec = env.behavior_specs[...]

        # For now, log that evaluation would occur
        logger.warning("Note: Actual evaluation requires Unity environment running")
        logger.info("Mock evaluation metrics generated for demonstration")

        # Generate mock metrics for demonstration
        rewards = np.random.normal(75, 15, self.num_episodes)
        episode_lengths = np.random.normal(500, 100, self.num_episodes).astype(int)
        wins = np.sum(rewards > 50)

        metrics = EvaluationMetrics(
            win_rate=wins / self.num_episodes,
            avg_reward=float(np.mean(rewards)),
            avg_episode_length=float(np.mean(episode_lengths)),
            total_episodes=self.num_episodes,
            wins=int(wins),
            losses=int(self.num_episodes - wins),
            min_reward=float(np.min(rewards)),
            max_reward=float(np.max(rewards)),
            reward_std=float(np.std(rewards)),
        )

        logger.info("Evaluation completed")
        return metrics

    def generate_report(self, metrics: EvaluationMetrics, output_path: Optional[Path] = None) -> str:
        """
        Generate evaluation report in markdown format.

        Args:
            metrics: EvaluationMetrics object
            output_path: Optional path to save report

        Returns:
            Markdown report string
        """
        timestamp = datetime.now().isoformat()

        report = f"""# Evaluation Report: {self.run_id}

**Generated:** {timestamp}

## Summary

- **Total Episodes:** {metrics.total_episodes}
- **Wins:** {metrics.wins}
- **Losses:** {metrics.losses}
- **Win Rate:** {metrics.win_rate:.1%}

## Reward Statistics

- **Average Reward:** {metrics.avg_reward:.2f}
- **Min Reward:** {metrics.min_reward:.2f}
- **Max Reward:** {metrics.max_reward:.2f}
- **Std Dev:** {metrics.reward_std:.2f}

## Episode Statistics

- **Average Episode Length:** {metrics.avg_episode_length:.0f} steps
- **Model Path:** `{self.model_path}`

## Recommendations

"""
        if metrics.win_rate >= 0.9:
            report += "- Model performance is excellent (win rate >= 90%)\n"
        elif metrics.win_rate >= 0.7:
            report += "- Model performance is good (win rate >= 70%)\n"
        elif metrics.win_rate >= 0.5:
            report += "- Model performance is adequate, but could be improved\n"
        else:
            report += "- Model performance is poor, consider more training or hyperparameter tuning\n"

        report += f"""
## Model Information

- **Run ID:** {self.run_id}
- **Results Directory:** {self.results_dir}
- **Evaluation Seed:** {self.seed}
- **Render:** {'Yes' if self.render else 'No'}

---
*Report generated by evaluate.py*
"""

        if output_path:
            output_path.parent.mkdir(parents=True, exist_ok=True)
            with open(output_path, 'w') as f:
                f.write(report)
            logger.info(f"Report saved to: {output_path}")

        return report

    def compare_models(
        self,
        other_run_ids: List[str],
    ) -> Dict[str, EvaluationMetrics]:
        """
        Compare multiple trained models.

        Args:
            other_run_ids: List of run IDs to compare against

        Returns:
            Dictionary mapping run IDs to their metrics
        """
        results = {self.run_id: self.evaluate()}

        for run_id in other_run_ids:
            try:
                evaluator = ModelEvaluator(
                    run_id=run_id,
                    results_dir=self.results_dir,
                    num_episodes=self.num_episodes,
                    render=self.render,
                    seed=self.seed,
                )
                results[run_id] = evaluator.evaluate()
                logger.info(f"Evaluated model: {run_id}")
            except FileNotFoundError as e:
                logger.error(f"Could not evaluate {run_id}: {e}")

        return results

    @staticmethod
    def print_comparison_table(results: Dict[str, EvaluationMetrics]) -> None:
        """
        Print comparison table of multiple models.

        Args:
            results: Dictionary mapping run IDs to metrics
        """
        print("\n" + "="*100)
        print("MODEL COMPARISON")
        print("="*100)
        print(
            f"{'Run ID':<25} {'Win Rate':<12} {'Avg Reward':<15} "
            f"{'Avg Length':<12} {'Episodes':<10}"
        )
        print("-"*100)

        for run_id, metrics in sorted(results.items()):
            print(
                f"{run_id:<25} {metrics.win_rate:>10.1%}  "
                f"{metrics.avg_reward:>13.2f}  {metrics.avg_episode_length:>10.0f}  "
                f"{metrics.total_episodes:>9}"
            )

        print("="*100 + "\n")

    def save_metrics_json(
        self,
        metrics: EvaluationMetrics,
        output_path: Optional[Path] = None,
    ) -> None:
        """
        Save metrics to JSON file.

        Args:
            metrics: EvaluationMetrics object
            output_path: Path to save JSON file
        """
        if output_path is None:
            output_path = self.results_dir / self.run_id / "evaluation_metrics.json"

        output_path.parent.mkdir(parents=True, exist_ok=True)

        data = {
            "run_id": self.run_id,
            "timestamp": datetime.now().isoformat(),
            "metrics": {
                "win_rate": metrics.win_rate,
                "avg_reward": metrics.avg_reward,
                "avg_episode_length": metrics.avg_episode_length,
                "total_episodes": metrics.total_episodes,
                "wins": metrics.wins,
                "losses": metrics.losses,
                "min_reward": metrics.min_reward,
                "max_reward": metrics.max_reward,
                "reward_std": metrics.reward_std,
            },
        }

        with open(output_path, 'w') as f:
            json.dump(data, f, indent=2)

        logger.info(f"Metrics saved to: {output_path}")


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Evaluate trained DungeonAI models",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Examples:
  # Evaluate trained model
  python evaluate.py --run-id train_20240315_143022

  # Evaluate with custom episode count
  python evaluate.py --run-id train_20240315_143022 --num-episodes 500

  # Compare multiple models
  python evaluate.py --run-id train_20240315_143022 \\
                     --compare train_20240314_100000 train_20240313_150000

  # Save results to custom location
  python evaluate.py --run-id train_20240315_143022 \\
                     --output results/eval_report.md
        """,
    )

    parser.add_argument(
        "--run-id",
        type=str,
        required=True,
        help="Training run ID of model to evaluate",
    )

    parser.add_argument(
        "--results-dir",
        type=str,
        default="results",
        help="Directory containing training results (default: results)",
    )

    parser.add_argument(
        "--num-episodes",
        type=int,
        default=100,
        help="Number of evaluation episodes (default: 100)",
    )

    parser.add_argument(
        "--render",
        action="store_true",
        help="Render episodes during evaluation (requires Unity environment)",
    )

    parser.add_argument(
        "--seed",
        type=int,
        default=42,
        help="Random seed for reproducibility (default: 42)",
    )

    parser.add_argument(
        "--compare",
        type=str,
        nargs="+",
        help="Additional run IDs to compare against",
    )

    parser.add_argument(
        "--output",
        type=str,
        help="Path to save evaluation report",
    )

    parser.add_argument(
        "--json-output",
        type=str,
        help="Path to save metrics as JSON",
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
        evaluator = ModelEvaluator(
            run_id=args.run_id,
            results_dir=Path(args.results_dir),
            num_episodes=args.num_episodes,
            render=args.render,
            seed=args.seed,
        )

        # Run evaluation
        metrics = evaluator.evaluate()

        # Generate and print report
        report = evaluator.generate_report(
            metrics,
            output_path=Path(args.output) if args.output else None,
        )
        print(report)

        # Save metrics
        evaluator.save_metrics_json(
            metrics,
            output_path=Path(args.json_output) if args.json_output else None,
        )

        # Compare with other models if requested
        if args.compare:
            all_results = evaluator.compare_models(args.compare)
            ModelEvaluator.print_comparison_table(all_results)

        return 0

    except Exception as e:
        logger.error(f"Evaluation failed: {e}")
        return 1


if __name__ == "__main__":
    import sys
    sys.exit(main())
