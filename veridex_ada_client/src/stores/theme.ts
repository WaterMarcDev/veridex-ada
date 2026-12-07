import { computed, ref } from 'vue';

export type ThemeMode = 'light' | 'dark';

const STORAGE_KEY = 'veridex_ada_theme';
const LIGHT_META_COLOR = '#FAF7F2';
const DARK_META_COLOR = '#0e0a09';

function readInitialTheme(): ThemeMode {
  if (typeof window === 'undefined') {
    return 'light';
  }
  try {
    const saved = window.localStorage.getItem(STORAGE_KEY);
    if (saved === 'dark' || saved === 'light') {
      return saved;
    }
  } catch {
    // Ignore storage access errors in restricted browser contexts
  }
  return 'light';
}

const theme = ref<ThemeMode>(readInitialTheme());

function applyThemeToDom(mode: ThemeMode) {
  if (typeof document === 'undefined') {
    return;
  }
  const root = document.documentElement;
  root.setAttribute('data-theme', mode);
  root.style.colorScheme = mode;

  const metaTheme = document.querySelector('meta[name="theme-color"]');
  if (metaTheme) {
    metaTheme.setAttribute('content', mode === 'dark' ? DARK_META_COLOR : LIGHT_META_COLOR);
  }
}

export function initTheme() {
  applyThemeToDom(theme.value);
}

export function useTheme() {
  const isDark = computed(() => theme.value === 'dark');
  const isLight = computed(() => theme.value === 'light');
  const brandLogoSrc = computed(() =>
    theme.value === 'light' ? '/veridex-logo-light.png' : '/veridex-logo.png'
  );

  function setTheme(mode: ThemeMode) {
    theme.value = mode;
    applyThemeToDom(mode);
    if (typeof window !== 'undefined') {
      try {
        window.localStorage.setItem(STORAGE_KEY, mode);
      } catch {
        // Ignore storage write errors
      }
    }
  }

  function toggleTheme() {
    setTheme(theme.value === 'light' ? 'dark' : 'light');
  }

  return {
    theme,
    isDark,
    isLight,
    brandLogoSrc,
    setTheme,
    toggleTheme,
  };
}
