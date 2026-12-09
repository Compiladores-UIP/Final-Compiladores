"use client";

import { useSyncExternalStore } from "react";

const key = "forja-studio-preferences";
export const defaults = { editor: "oscuro", text: "normal", motion: "sistema" } as const;
export type StudioPreferences = {
  editor: "oscuro" | "claro";
  text: "normal" | "grande";
  motion: "sistema" | "reducido";
};
const initial = JSON.stringify(defaults);

function subscribe(listener: () => void) {
  window.addEventListener("storage", listener);
  window.addEventListener(key, listener);
  return () => {
    window.removeEventListener("storage", listener);
    window.removeEventListener(key, listener);
  };
}
function read() {
  try {
    return window.localStorage.getItem(key) ?? initial;
  } catch {
    return initial;
  }
}
const serverSnapshot = () => initial;

export function useStudioPreferences(): StudioPreferences {
  const raw = useSyncExternalStore(subscribe, read, serverSnapshot);
  try {
    const value = JSON.parse(raw);
    return {
      editor: value.editor === "claro" ? "claro" : "oscuro",
      text: value.text === "grande" ? "grande" : "normal",
      motion: value.motion === "reducido" ? "reducido" : "sistema",
    };
  } catch {
    return defaults;
  }
}

export function saveStudioPreferences(value: StudioPreferences) {
  window.localStorage.setItem(key, JSON.stringify(value));
  window.dispatchEvent(new Event(key));
}
