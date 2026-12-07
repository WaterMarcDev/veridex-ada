import { describe, it, expect, beforeEach } from 'vitest';

describe('theme store', () => {
  beforeEach(async () => {
    window.localStorage.clear();
    document.documentElement.removeAttribute('data-theme');
    document.head.innerHTML = '<meta name="theme-color" content="#FAF7F2" />';
  });

  it('defaults to light theme and light logo when no storage preference exists', async () => {
    const { initTheme, useTheme } = await import('../stores/theme');
    const { setTheme, theme, isLight, isDark, brandLogoSrc } = useTheme();
    setTheme('light');
    window.localStorage.clear();
    initTheme();

    expect(theme.value).toBe('light');
    expect(isLight.value).toBe(true);
    expect(isDark.value).toBe(false);
    expect(brandLogoSrc.value).toBe('/veridex-logo-light.png');
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
  });

  it('toggles between light and dark themes, updates DOM attributes, logo, and persists choice', async () => {
    const { useTheme } = await import('../stores/theme');
    const { theme, isDark, brandLogoSrc, toggleTheme, setTheme } = useTheme();

    setTheme('light');
    expect(brandLogoSrc.value).toBe('/veridex-logo-light.png');

    toggleTheme();
    expect(theme.value).toBe('dark');
    expect(isDark.value).toBe(true);
    expect(brandLogoSrc.value).toBe('/veridex-logo.png');
    expect(document.documentElement.getAttribute('data-theme')).toBe('dark');
    expect(window.localStorage.getItem('veridex_ada_theme')).toBe('dark');
    expect(document.querySelector('meta[name="theme-color"]')?.getAttribute('content')).toBe('#0e0a09');

    toggleTheme();
    expect(theme.value).toBe('light');
    expect(isDark.value).toBe(false);
    expect(brandLogoSrc.value).toBe('/veridex-logo-light.png');
    expect(document.documentElement.getAttribute('data-theme')).toBe('light');
    expect(window.localStorage.getItem('veridex_ada_theme')).toBe('light');
    expect(document.querySelector('meta[name="theme-color"]')?.getAttribute('content')).toBe('#FAF7F2');
  });
});
