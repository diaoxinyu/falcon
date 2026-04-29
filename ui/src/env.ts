interface ElectronAPI {
  platform: string;
  isElectron: true;
  apiBaseUrl: string;
  invoke: (channel: string, ...args: unknown[]) => Promise<unknown>;
  on: (channel: string, callback: (...args: unknown[]) => void) => () => void;
}

declare global {
  interface Window {
    electronAPI?: ElectronAPI;
  }
}

export const isElectron = !!window.electronAPI?.isElectron;

/**
 * Base URL for API requests.
 * - Web mode (dev): empty string — Vite proxy handles `/api/*`
 * - Web mode (prod): empty string — reverse proxy (Nginx etc.) handles it
 * - Electron mode: absolute URL to the local backend process
 */
export const API_BASE = window.electronAPI?.apiBaseUrl ?? '';
