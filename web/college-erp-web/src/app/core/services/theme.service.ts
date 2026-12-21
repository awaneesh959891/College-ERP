import { Injectable, computed, effect, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark' | 'system';

const THEME_STORAGE_KEY = 'collegeerp.theme.mode';
const MOTION_STORAGE_KEY = 'collegeerp.ui.reduceMotion';
const SIDEBAR_STORAGE_KEY = 'collegeerp.ui.sidebarCollapsed';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly modeSignal = signal<ThemeMode>(this.readStoredThemeMode());
  private readonly reduceMotionSignal = signal<boolean>(this.readStoredBool(MOTION_STORAGE_KEY, false));
  private readonly defaultSidebarCollapsedSignal = signal<boolean>(
    this.readStoredBool(SIDEBAR_STORAGE_KEY, false)
  );
  private readonly systemPrefersDarkSignal = signal<boolean>(this.detectSystemDark());

  readonly mode = this.modeSignal.asReadonly();
  readonly reduceMotion = this.reduceMotionSignal.asReadonly();
  readonly defaultSidebarCollapsed = this.defaultSidebarCollapsedSignal.asReadonly();

  readonly isDark = computed(() => {
    const mode = this.modeSignal();
    return mode === 'dark' || (mode === 'system' && this.systemPrefersDarkSignal());
  });

  constructor() {
    this.listenToSystemThemeChanges();

    effect(() => {
      const dark = this.isDark();
      if (typeof document !== 'undefined') {
        document.documentElement.classList.toggle('app-dark', dark);
      }
    });

    effect(() => {
      const reduced = this.reduceMotionSignal();
      if (typeof document !== 'undefined') {
        document.documentElement.classList.toggle('reduce-motion', reduced);
      }
    });
  }

  setMode(mode: ThemeMode): void {
    this.modeSignal.set(mode);
    this.writeStorage(THEME_STORAGE_KEY, mode);
  }

  toggleDarkMode(): void {
    this.setMode(this.isDark() ? 'light' : 'dark');
  }

  setReduceMotion(enabled: boolean): void {
    this.reduceMotionSignal.set(enabled);
    this.writeStorage(MOTION_STORAGE_KEY, String(enabled));
  }

  setDefaultSidebarCollapsed(collapsed: boolean): void {
    this.defaultSidebarCollapsedSignal.set(collapsed);
    this.writeStorage(SIDEBAR_STORAGE_KEY, String(collapsed));
  }

  private detectSystemDark(): boolean {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
      return false;
    }

    return window.matchMedia('(prefers-color-scheme: dark)').matches;
  }

  private listenToSystemThemeChanges(): void {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
      return;
    }

    const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
    const listener = (event: MediaQueryListEvent) => this.systemPrefersDarkSignal.set(event.matches);

    if (typeof mediaQuery.addEventListener === 'function') {
      mediaQuery.addEventListener('change', listener);
    }
  }

  private readStoredThemeMode(): ThemeMode {
    try {
      const value = localStorage.getItem(THEME_STORAGE_KEY);
      if (value === 'light' || value === 'dark' || value === 'system') {
        return value;
      }
    } catch {
      // Ignore storage access restrictions
    }

    return 'system';
  }

  private readStoredBool(key: string, fallback: boolean): boolean {
    try {
      const value = localStorage.getItem(key);
      if (value === 'true') return true;
      if (value === 'false') return false;
    } catch {
      // Ignore storage access restrictions
    }

    return fallback;
  }

  private writeStorage(key: string, value: string): void {
    try {
      localStorage.setItem(key, value);
    } catch {
      // Ignore storage access restrictions
    }
  }
}
