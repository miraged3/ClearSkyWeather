#!/usr/bin/env python3
"""Prepare a foreground-only ClearSky icon source as an alpha PNG master."""

from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image, ImageDraw


def smoothstep(value: float) -> float:
    value = max(0.0, min(1.0, value))
    return value * value * (3.0 - 2.0 * value)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()

    source = Image.open(args.input).convert("RGBA")
    original = source.copy()

    # The source must contain only the sun-and-cloud mark on a flat outer canvas.
    # Flood filling keeps similarly colored pixels inside the mark untouched because
    # they are separated from the outer canvas by the foreground silhouette.
    connected_background = source.convert("RGB")
    ImageDraw.floodfill(
        connected_background,
        (0, 0),
        value=(255, 0, 255),
        thresh=72,
    )

    source_pixels = original.load()
    flood_pixels = connected_background.load()
    output_pixels = source.load()

    for y in range(source.height):
        for x in range(source.width):
            if flood_pixels[x, y] != (255, 0, 255):
                continue

            red, green, blue, _ = source_pixels[x, y]
            distance_from_white = max(255 - red, 255 - green, 255 - blue)
            alpha = round(255 * smoothstep((distance_from_white - 2) / 56))
            output_pixels[x, y] = (red, green, blue, alpha)

    # Guard the asset pipeline against accidentally reintroducing the previous
    # opaque blue tile. A foreground-only mark must leave the middle of the left
    # and right margins transparent.
    margin_samples = (
        output_pixels[source.width // 12, source.height // 2][3],
        output_pixels[source.width * 11 // 12, source.height // 2][3],
    )
    if any(alpha > 32 for alpha in margin_samples):
        raise SystemExit(
            "The source still contains an opaque background. "
            "Use a foreground-only sun-and-cloud image."
        )

    args.output.parent.mkdir(parents=True, exist_ok=True)
    source.save(args.output, "PNG", optimize=True)


if __name__ == "__main__":
    main()
