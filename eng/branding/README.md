# ClearSky Weather branding

The selected production artwork is based on the project-root source file
`ChatGPT Image 2026年7月24日 14_09_45.png`.

## Production files

- `clearsky-icon-master.png`: alpha PNG master with the source's outer white
  canvas removed. The blue rounded-square icon, sun, and cloud are preserved.
- `clearsky-icon-preview.png`: 1024 px preview generated from the master.

The previous Atmosphere Lens masters are retired and are not used by the
package asset pipeline.

## Regeneration

From the project root in WSL:

```bash
UV_CACHE_DIR=/tmp/clearsky-uv-cache uv run --with pillow python \
  eng/Prepare-BrandMaster.py \
  --input "ChatGPT Image 2026年7月24日 14_09_45.png" \
  --output eng/branding/clearsky-icon-master.png
```

Then from PowerShell:

```powershell
.\eng\Generate-BrandAssets.ps1
```

The PowerShell script rewrites the MSIX logo, tile, and splash PNGs referenced
by `Package.appxmanifest`, including all scale and target-size variants. Wide
tile and splash resources center the same icon on a transparent canvas; their
blue backdrop comes from the manifest's `#1570EF` background color.
