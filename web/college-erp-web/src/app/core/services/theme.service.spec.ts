import { TestBed } from '@angular/core/testing';
import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  let service: ThemeService;

  beforeEach(() => {
    localStorage.clear();
    document.documentElement.classList.remove('app-dark', 'reduce-motion');
    TestBed.configureTestingModule({});
    service = TestBed.inject(ThemeService);
  });

  it('should persist and apply dark mode class', () => {
    service.setMode('dark');
    TestBed.flushEffects();

    expect(service.mode()).toBe('dark');
    expect(service.isDark()).toBe(true);
    expect(document.documentElement.classList.contains('app-dark')).toBe(true);
    expect(localStorage.getItem('collegeerp.theme.mode')).toBe('dark');
  });

  it('should toggle between light and dark modes', () => {
    service.setMode('light');
    expect(service.isDark()).toBe(false);

    service.toggleDarkMode();
    expect(service.isDark()).toBe(true);
  });

  it('should persist reduced motion preference', () => {
    service.setReduceMotion(true);
    TestBed.flushEffects();

    expect(service.reduceMotion()).toBe(true);
    expect(document.documentElement.classList.contains('reduce-motion')).toBe(true);
  });
});
