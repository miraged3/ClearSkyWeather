import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { invoke } from "@tauri-apps/api/core";
import "./index.css";
import { App } from "./App";

function isEditableTarget(target: EventTarget | null): boolean {
  const el = target as HTMLElement | null;
  return Boolean(el?.closest("input, textarea, [contenteditable='true']"));
}

document.addEventListener("contextmenu", (e) => {
  if (isEditableTarget(e.target)) return;
  e.preventDefault();
});

document.addEventListener("dragstart", (e) => {
  if (
    isEditableTarget(e.target) ||
    (e.target as HTMLElement | null)?.closest("[draggable='true']")
  ) {
    return;
  }
  e.preventDefault();
});

document.addEventListener(
  "wheel",
  (e) => {
    if (e.ctrlKey) {
      e.preventDefault();
    }
  },
  { passive: false },
);

const preventMultiTouchZoom = (e: TouchEvent) => {
  if (e.touches.length > 1) {
    e.preventDefault();
  }
};

document.addEventListener("touchstart", preventMultiTouchZoom, { passive: false });
document.addEventListener("touchmove", preventMultiTouchZoom, { passive: false });
document.addEventListener("gesturestart", (e) => e.preventDefault(), { passive: false });
document.addEventListener("gesturechange", (e) => e.preventDefault(), { passive: false });

document.addEventListener("keydown", (e) => {
  const key = e.key.toLowerCase();

  if (key === "f5") {
    e.preventDefault();
    window.dispatchEvent(new CustomEvent("clearsky:refresh"));
    return;
  }

  if (key === "f3") {
    e.preventDefault();
    return;
  }

  if (e.altKey && (key === "arrowleft" || key === "arrowright")) {
    e.preventDefault();
    return;
  }

  if (e.ctrlKey || e.metaKey) {
    if (key === "a" && !isEditableTarget(e.target)) {
      e.preventDefault();
      return;
    }

    if (key === "r") {
      e.preventDefault();
      window.dispatchEvent(new CustomEvent("clearsky:refresh"));
      return;
    }

    if (key === "f") {
      e.preventDefault();
      window.dispatchEvent(new CustomEvent("clearsky:search"));
      return;
    }

    if (["g", "p", "s", "u", "+", "-", "=", "0"].includes(key)) {
      e.preventDefault();
    }
  }
});

document.addEventListener("click", (e) => {
  if (typeof window === "undefined" || !("__TAURI_INTERNALS__" in window)) {
    return;
  }
  const anchor = (e.target as HTMLElement | null)?.closest("a[href]");
  const href = anchor?.getAttribute("href");
  if (href && /^https?:\/\//i.test(href)) {
    e.preventDefault();
    void invoke("open_external_url", { url: href }).catch(() => {});
  }
});

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
