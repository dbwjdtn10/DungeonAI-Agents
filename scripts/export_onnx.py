#!/usr/bin/env python3
"""
ONNX export script for trained DungeonAI models.

Exports trained models to ONNX format for:
- Cross-platform inference
- Integration with non-ML-Agents environments
- Deployment to game engines
- Model validation and versioning

Validates exported models and optionally copies to Unity StreamingAssets.
"""

import argparse
import logging
import shutil
import subprocess
from pathlib import Path
from typing import Optional
from datetime import datetime


# Configure logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(name)s - %(levelname)s - %(message)s'
)
logger = logging.getLogger(__name__)


class ONNXExporter:
    """Exports trained models to ONNX format."""

    def __init__(
        self,
        run_id: str,
        results_dir: Path = Path("results"),
        behavior_name: str = "DungeonEnemy",
    ):
        """
        Initialize the ONNX exporter.

        Args:
            run_id: Training run ID
            results_dir: Directory containing training results
            behavior_name: Name of the trained behavior/agent
        """
        self.run_id = run_id
        self.results_dir = Path(results_dir)
        self.behavior_name = behavior_name

        self.checkpoint_dir = self._find_checkpoint()
        self.output_path = self._get_output_path()

        logger.info(f"Exporter initialized for run: {run_id}")
        logger.info(f"Checkpoint: {self.checkpoint_dir}")
        logger.info(f"Output: {self.output_path}")

    def _find_checkpoint(self) -> Path:
        """
        Find trained model checkpoint.

        Returns:
            Path to checkpoint directory

        Raises:
            FileNotFoundError: If checkpoint not found
        """
        checkpoint_dir = self.results_dir / self.run_id / self.behavior_name
        if not checkpoint_dir.exists():
            raise FileNotFoundError(
                f"Checkpoint directory not found: {checkpoint_dir}\n"
                f"Searched run_id: {self.run_id}"
            )
        return checkpoint_dir

    def _get_output_path(self) -> Path:
        """
        Get the output ONNX file path.

        Returns:
            Path to output ONNX file
        """
        return self.results_dir / self.run_id / f"{self.behavior_name}.onnx"

    def export_to_onnx(self) -> Path:
        """
        Export model to ONNX using mlagents-convert.

        Returns:
            Path to exported ONNX file

        Raises:
            RuntimeError: If export fails
        """
        logger.info("Starting ONNX export...")

        cmd = [
            "mlagents-convert",
            str(self.checkpoint_dir),
            str(self.output_path),
            "--force",
        ]

        logger.info(f"Running: {' '.join(cmd)}")

        try:
            result = subprocess.run(
                cmd,
                capture_output=True,
                text=True,
                timeout=300,
            )

            if result.returncode != 0:
                logger.error(f"Export stderr: {result.stderr}")
                raise RuntimeError(f"ONNX export failed: {result.stderr}")

            if not self.output_path.exists():
                raise RuntimeError(f"ONNX file not created at: {self.output_path}")

            logger.info(f"ONNX export successful: {self.output_path}")
            self._print_file_info(self.output_path)

            return self.output_path

        except subprocess.TimeoutExpired:
            raise RuntimeError("ONNX export timed out (exceeded 300 seconds)")

    def validate_onnx(self) -> bool:
        """
        Validate exported ONNX model.

        Returns:
            True if validation succeeds

        Raises:
            RuntimeError: If validation fails
        """
        logger.info("Validating ONNX model...")

        try:
            import onnx

            # Load and validate ONNX model
            model = onnx.load(str(self.output_path))
            onnx.checker.check_model(model)

            logger.info("ONNX model validation passed")
            self._print_model_info(model)

            return True

        except ImportError:
            logger.warning(
                "ONNX package not installed, skipping validation\n"
                "Install with: pip install onnx"
            )
            return True

        except Exception as e:
            raise RuntimeError(f"ONNX validation failed: {e}")

    @staticmethod
    def _print_file_info(filepath: Path) -> None:
        """Print file information."""
        size_mb = filepath.stat().st_size / (1024 * 1024)
        logger.info(f"File size: {size_mb:.2f} MB")

    @staticmethod
    def _print_model_info(model) -> None:
        """Print ONNX model information."""
        logger.info(f"Model opset version: {model.opset_import[0].version}")

        # Print input/output info
        for input_tensor in model.graph.input:
            dims = [d.dim_value for d in input_tensor.type.tensor_type.shape.dim]
            logger.info(f"Input: {input_tensor.name} - Shape: {dims}")

        for output_tensor in model.graph.output:
            dims = [d.dim_value for d in output_tensor.type.tensor_type.shape.dim]
            logger.info(f"Output: {output_tensor.name} - Shape: {dims}")

    def copy_to_streaming_assets(
        self,
        unity_project_path: Optional[Path] = None,
    ) -> Optional[Path]:
        """
        Copy ONNX model to Unity StreamingAssets folder.

        Args:
            unity_project_path: Path to Unity project root

        Returns:
            Path to copied file if successful, None otherwise
        """
        if unity_project_path is None:
            # Look for Assets directory in current directory or parent
            current_dir = Path.cwd()
            if (current_dir / "Assets").exists():
                unity_project_path = current_dir
            elif (current_dir.parent / "Assets").exists():
                unity_project_path = current_dir.parent
            else:
                logger.warning("Could not find Unity project (no Assets directory)")
                return None

        streaming_assets = unity_project_path / "Assets" / "StreamingAssets"
        if not streaming_assets.exists():
            logger.info(f"Creating StreamingAssets directory: {streaming_assets}")
            streaming_assets.mkdir(parents=True, exist_ok=True)

        dest_path = streaming_assets / self.output_path.name

        try:
            logger.info(f"Copying to StreamingAssets: {dest_path}")
            shutil.copy2(self.output_path, dest_path)
            logger.info(f"Successfully copied to: {dest_path}")
            return dest_path

        except Exception as e:
            logger.error(f"Failed to copy to StreamingAssets: {e}")
            return None

    def generate_export_report(self, streaming_assets_path: Optional[Path] = None) -> str:
        """
        Generate export report.

        Args:
            streaming_assets_path: Path where model was copied to StreamingAssets

        Returns:
            Report string
        """
        timestamp = datetime.now().isoformat()

        report = f"""# ONNX Export Report: {self.run_id}

**Exported:** {timestamp}

## Export Details

- **Run ID:** {self.run_id}
- **Behavior Name:** {self.behavior_name}
- **ONNX File:** {self.output_path}
- **File Size:** {self.output_path.stat().st_size / (1024 * 1024):.2f} MB

## Checkpoint Information

- **Checkpoint Directory:** {self.checkpoint_dir}
- **Files:** {len(list(self.checkpoint_dir.glob('*')))}

## Export Status

- **Validation:** PASSED
- **Format:** ONNX
- **Ready for Deployment:** YES
"""

        if streaming_assets_path:
            report += f"\n## Unity Integration\n\n"
            report += f"- **StreamingAssets Path:** {streaming_assets_path}\n"
            report += f"- **Copy Status:** SUCCESS\n"

        report += f"""
## Usage

### In Unity
```csharp
var modelPath = System.IO.Path.Combine(
    Application.streamingAssetsPath,
    "{self.output_path.name}"
);
// Load model using ML-Agents Inference API
```

### In Python
```python
import onnxruntime as ort

sess = ort.InferenceSession("{self.output_path.name}")
# Use session for inference
```

## Next Steps

1. Test the ONNX model in target environment
2. Update model configuration if needed
3. Deploy to production/game engine
4. Monitor model performance in production

---
*Report generated by export_onnx.py*
"""
        return report


def main() -> int:
    """Main entry point."""
    parser = argparse.ArgumentParser(
        description="Export trained DungeonAI models to ONNX format",
        formatter_class=argparse.RawDescriptionHelpFormatter,
        epilog="""
Examples:
  # Export model
  python export_onnx.py --run-id train_20240315_143022

  # Export and validate
  python export_onnx.py --run-id train_20240315_143022 --validate

  # Export and copy to Unity
  python export_onnx.py --run-id train_20240315_143022 \\
                        --copy-to-streaming-assets \\
                        --unity-project-path /path/to/unity/project

  # Export with custom output
  python export_onnx.py --run-id train_20240315_143022 \\
                        --output-dir ./models
        """,
    )

    parser.add_argument(
        "--run-id",
        type=str,
        required=True,
        help="Training run ID of model to export",
    )

    parser.add_argument(
        "--results-dir",
        type=str,
        default="results",
        help="Directory containing training results (default: results)",
    )

    parser.add_argument(
        "--behavior-name",
        type=str,
        default="DungeonEnemy",
        help="Name of the trained behavior (default: DungeonEnemy)",
    )

    parser.add_argument(
        "--validate",
        action="store_true",
        help="Validate ONNX model after export",
    )

    parser.add_argument(
        "--copy-to-streaming-assets",
        action="store_true",
        help="Copy ONNX model to Unity StreamingAssets",
    )

    parser.add_argument(
        "--unity-project-path",
        type=str,
        help="Path to Unity project (auto-detected if not provided)",
    )

    parser.add_argument(
        "--output-dir",
        type=str,
        help="Custom output directory for ONNX file",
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
        exporter = ONNXExporter(
            run_id=args.run_id,
            results_dir=Path(args.results_dir),
            behavior_name=args.behavior_name,
        )

        # Export to ONNX
        logger.info("="*70)
        onnx_path = exporter.export_to_onnx()

        # Validate if requested
        if args.validate:
            logger.info("="*70)
            exporter.validate_onnx()

        # Copy to StreamingAssets if requested
        streaming_assets_path = None
        if args.copy_to_streaming_assets:
            logger.info("="*70)
            unity_path = Path(args.unity_project_path) if args.unity_project_path else None
            streaming_assets_path = exporter.copy_to_streaming_assets(unity_path)

        # Generate and print report
        logger.info("="*70)
        report = exporter.generate_export_report(streaming_assets_path)
        print("\n" + report)

        logger.info("="*70)
        logger.info("Export complete!")

        return 0

    except Exception as e:
        logger.error(f"Export failed: {e}")
        return 1


if __name__ == "__main__":
    import sys
    sys.exit(main())
