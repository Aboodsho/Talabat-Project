import { Injectable, signal } from '@angular/core';

export type ThemeMode = 'light' | 'dark' | 'system';
const KEY = 'near-market-theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  readonly mode = signal<ThemeMode>(this.readMode());
  private readonly media = typeof window !== 'undefined' ? window.matchMedia('(prefers-color-scheme: dark)') : null;

  constructor() {
    this.apply();
    this.media?.addEventListener('change', () => { if (this.mode() === 'system') this.apply(); });
  }

  set(mode: ThemeMode): void {
    this.mode.set(mode);
    try { localStorage.setItem(KEY, mode); } catch { /* Storage may be disabled. */ }
    this.apply();
  }

  cycle(): void {
    const choices: ThemeMode[] = ['system', 'light', 'dark'];
    this.set(choices[(choices.indexOf(this.mode()) + 1) % choices.length]);
  }

  private readMode(): ThemeMode {
    try {
      const saved = localStorage.getItem(KEY);
      return saved === 'light' || saved === 'dark' || saved === 'system' ? saved : 'system';
    } catch { return 'system'; }
  }

  private apply(): void {
    if (typeof document === 'undefined') return;
    const dark = this.mode() === 'dark' || (this.mode() === 'system' && !!this.media?.matches);
    const theme = dark ? 'dark' : 'light';
    document.documentElement.dataset['theme'] = theme;
    document.documentElement.style.colorScheme = theme;
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', dark ? '#111820' : '#f7f6f2');
  }
}
