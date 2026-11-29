import { useEffect, useRef, useState } from "react";
import { createPortal } from "react-dom";
import { X, ZoomIn } from "lucide-react";
import { t } from "../i18n/strings";

interface BackgroundCropModalProps {
  imageDataUrl: string;
  isZh: boolean;
  onCancel: () => void;
  onApply: (croppedDataUrl: string) => void;
}

export function BackgroundCropModal({
  imageDataUrl,
  isZh,
  onCancel,
  onApply,
}: BackgroundCropModalProps) {
  const viewportRef = useRef<HTMLDivElement>(null);
  const imgRef = useRef<HTMLImageElement>(null);
  const dragStartRef = useRef<{ x: number; y: number; ox: number; oy: number } | null>(null);

  const [zoom, setZoom] = useState(1);
  const [offset, setOffset] = useState({ x: 0, y: 0 });
  const [naturalSize, setNaturalSize] = useState({ w: 1600, h: 900 });

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") onCancel();
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, [onCancel]);

  const handleApply = () => {
    const viewport = viewportRef.current;
    const img = imgRef.current;
    if (!viewport || !img) return;

    const vw = viewport.clientWidth;
    const vh = viewport.clientHeight;
    if (vw <= 0 || vh <= 0) return;

    const baseScale = Math.max(vw / naturalSize.w, vh / naturalSize.h);
    const totalScale = baseScale * zoom;

    const outW = 1600;
    const outH = 900;
    const ratio = outW / vw;

    const canvas = document.createElement("canvas");
    canvas.width = outW;
    canvas.height = outH;
    const ctx = canvas.getContext("2d");
    if (!ctx) return;

    const drawW = naturalSize.w * totalScale * ratio;
    const drawH = naturalSize.h * totalScale * ratio;
    const drawX = (outW - drawW) / 2 + offset.x * ratio;
    const drawY = (outH - drawH) / 2 + offset.y * ratio;

    ctx.fillStyle = "#020617";
    ctx.fillRect(0, 0, outW, outH);
    ctx.drawImage(img, drawX, drawY, drawW, drawH);

    onApply(canvas.toDataURL("image/jpeg", 0.88));
  };

  const baseCoverScale =
    viewportRef.current && viewportRef.current.clientWidth > 0
      ? Math.max(
          viewportRef.current.clientWidth / naturalSize.w,
          viewportRef.current.clientHeight / naturalSize.h,
        )
      : 1;

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
      <div className="animate-modal-in w-full max-w-2xl rounded-2xl border border-white/15 bg-slate-900/95 p-5 text-white shadow-2xl backdrop-blur-xl">
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 className="text-lg font-semibold">
              {t(isZh, "裁切背景图片", "Crop background image")}
            </h2>
            <p className="mt-0.5 text-xs text-white/70">
              {t(
                isZh,
                "拖动调整位置，滑块缩放 (16:9)",
                "Drag to pan, slider to zoom (16:9)",
              )}
            </p>
          </div>
          <button
            type="button"
            onClick={onCancel}
            className="rounded-lg p-1.5 text-white/70 transition-colors hover:bg-white/10 hover:text-white"
            aria-label={t(isZh, "取消", "Cancel")}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* 16:9 Interactive Crop Viewport */}
        <div
          ref={viewportRef}
          onPointerDown={(e) => {
            e.currentTarget.setPointerCapture(e.pointerId);
            dragStartRef.current = {
              x: e.clientX,
              y: e.clientY,
              ox: offset.x,
              oy: offset.y,
            };
          }}
          onPointerMove={(e) => {
            if (!dragStartRef.current) return;
            setOffset({
              x: dragStartRef.current.ox + (e.clientX - dragStartRef.current.x),
              y: dragStartRef.current.oy + (e.clientY - dragStartRef.current.y),
            });
          }}
          onPointerUp={() => {
            dragStartRef.current = null;
          }}
          className="relative mt-4 aspect-video w-full cursor-grab overflow-hidden rounded-xl border border-white/20 bg-slate-950 select-none active:cursor-grabbing"
        >
          <img
            ref={imgRef}
            src={imageDataUrl}
            alt=""
            draggable={false}
            onLoad={(e) => {
              const target = e.currentTarget;
              setNaturalSize({
                w: target.naturalWidth || 1600,
                h: target.naturalHeight || 900,
              });
            }}
            style={{
              width: `${naturalSize.w * baseCoverScale}px`,
              height: `${naturalSize.h * baseCoverScale}px`,
              transform: `translate(-50%, -50%) translate(${offset.x}px, ${offset.y}px) scale(${zoom})`,
            }}
            className="pointer-events-none absolute top-1/2 left-1/2 max-w-none origin-center"
          />
        </div>

        {/* Zoom Slider */}
        <div className="mt-4 flex items-center gap-3">
          <ZoomIn className="h-4 w-4 shrink-0 text-white/70" />
          <input
            type="range"
            min={1}
            max={3}
            step={0.02}
            value={zoom}
            onChange={(e) => setZoom(Number(e.target.value))}
            className="w-full accent-sky-400"
          />
          <span className="w-12 text-right text-xs font-semibold text-white/80">
            {zoom.toFixed(1)}×
          </span>
        </div>

        {/* Actions */}
        <div className="mt-5 flex justify-end gap-2.5">
          <button
            type="button"
            onClick={onCancel}
            className="rounded-xl border border-white/15 bg-white/8 px-4 py-2 text-xs font-semibold transition-colors hover:bg-white/15"
          >
            {t(isZh, "取消", "Cancel")}
          </button>
          <button
            type="button"
            onClick={handleApply}
            className="rounded-xl bg-sky-500 px-4 py-2 text-xs font-semibold text-white transition-colors hover:bg-sky-400"
          >
            {t(isZh, "应用背景", "Apply background")}
          </button>
        </div>
      </div>
    </div>,
    document.body,
  );
}
