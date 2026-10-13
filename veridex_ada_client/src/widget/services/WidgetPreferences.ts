import type { WidgetPreferences } from '../types/preferences';
import { defaultPreferences } from '../types/preferences';

const STORAGE_KEY = 'veridex-ada-prefs';
const MIN_TEXT_SIZE = -2;
const MAX_TEXT_SIZE = 5;

export class WidgetPreferencesManager {
  private preferences: WidgetPreferences;

  constructor() {
    this.preferences = this.loadPreferences();
  }

  private loadPreferences(): WidgetPreferences {
    try {
      const stored = localStorage.getItem(STORAGE_KEY);
      if (stored) {
        return { ...defaultPreferences, ...JSON.parse(stored) };
      }
    } catch (e) {
      console.warn('Failed to load preferences:', e);
    }
    return { ...defaultPreferences };
  }

  private savePreferences(): void {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(this.preferences));
    } catch (e) {
      console.warn('Failed to save preferences:', e);
    }
  }

  getPreferences(): WidgetPreferences {
    return { ...this.preferences };
  }

  applyPreferences(): void {
    this.applyTextSize();
    this.applyHighContrast();
    this.applyGrayscale();
    this.applyUnderlineLinks();
    this.applyReadableFont();
    this.applyTextSpacing();
    this.applyHighlightFocus();
    this.applyReduceMotion();
  }

  increaseTextSize(): void {
    if (this.preferences.textSize < MAX_TEXT_SIZE) {
      this.preferences.textSize++;
      this.savePreferences();
      this.applyTextSize();
    }
  }

  decreaseTextSize(): void {
    if (this.preferences.textSize > MIN_TEXT_SIZE) {
      this.preferences.textSize--;
      this.savePreferences();
      this.applyTextSize();
    }
  }

  toggleHighContrast(): void {
    this.preferences.highContrast = !this.preferences.highContrast;
    this.savePreferences();
    this.applyHighContrast();
  }

  toggleGrayscale(): void {
    this.preferences.grayscale = !this.preferences.grayscale;
    this.savePreferences();
    this.applyGrayscale();
  }

  toggleUnderlineLinks(): void {
    this.preferences.underlineLinks = !this.preferences.underlineLinks;
    this.savePreferences();
    this.applyUnderlineLinks();
  }

  toggleReadableFont(): void {
    this.preferences.readableFont = !this.preferences.readableFont;
    this.savePreferences();
    this.applyReadableFont();
  }

  toggleTextSpacing(): void {
    this.preferences.textSpacing = !this.preferences.textSpacing;
    this.savePreferences();
    this.applyTextSpacing();
  }

  toggleHighlightFocus(): void {
    this.preferences.highlightFocus = !this.preferences.highlightFocus;
    this.savePreferences();
    this.applyHighlightFocus();
  }

  toggleReduceMotion(): void {
    this.preferences.reduceMotion = !this.preferences.reduceMotion;
    this.savePreferences();
    this.applyReduceMotion();
  }

  reset(): void {
    this.preferences = { ...defaultPreferences };
    this.savePreferences();
    this.removeAllStyles();
    this.applyPreferences();
  }

  private applyTextSize(): void {
    const percentage = this.preferences.textSize * 10;
    if (percentage === 0) {
      document.documentElement.style.removeProperty('font-size');
    } else {
      const newSize = `calc(100% + ${percentage}%)`;
      document.documentElement.style.setProperty('font-size', newSize, 'important');
    }
  }

  private applyHighContrast(): void {
    if (this.preferences.highContrast) {
      document.documentElement.style.setProperty('filter', 'contrast(1.3)', 'important');
    } else {
      document.documentElement.style.removeProperty('filter');
    }
  }

  private applyGrayscale(): void {
    if (this.preferences.grayscale) {
      const existing = document.documentElement.style.filter;
      const filter = existing ? `${existing} grayscale(100%)` : 'grayscale(100%)';
      document.documentElement.style.setProperty('filter', filter, 'important');
    } else if (!this.preferences.highContrast) {
      document.documentElement.style.removeProperty('filter');
    }
  }

  private applyUnderlineLinks(): void {
    const styleId = 'veridex-ada-underline-links';
    let style = document.getElementById(styleId);
    
    if (this.preferences.underlineLinks) {
      if (!style) {
        style = document.createElement('style');
        style.id = styleId;
        style.textContent = 'a { text-decoration: underline !important; }';
        document.head.appendChild(style);
      }
    } else {
      style?.remove();
    }
  }

  private applyReadableFont(): void {
    if (this.preferences.readableFont) {
      document.documentElement.style.setProperty(
        'font-family',
        'Arial, Helvetica, sans-serif',
        'important'
      );
    } else {
      document.documentElement.style.removeProperty('font-family');
    }
  }

  private applyTextSpacing(): void {
    const styleId = 'veridex-ada-text-spacing';
    let style = document.getElementById(styleId);
    
    if (this.preferences.textSpacing) {
      if (!style) {
        style = document.createElement('style');
        style.id = styleId;
        style.textContent = `
          * {
            line-height: 1.8 !important;
            letter-spacing: 0.12em !important;
            word-spacing: 0.16em !important;
          }
          p { margin-bottom: 2em !important; }
        `;
        document.head.appendChild(style);
      }
    } else {
      style?.remove();
    }
  }

  private applyHighlightFocus(): void {
    const styleId = 'veridex-ada-highlight-focus';
    let style = document.getElementById(styleId);
    
    if (this.preferences.highlightFocus) {
      if (!style) {
        style = document.createElement('style');
        style.id = styleId;
        style.textContent = `
          *:focus {
            outline: 3px solid #ff6b35 !important;
            outline-offset: 2px !important;
          }
        `;
        document.head.appendChild(style);
      }
    } else {
      style?.remove();
    }
  }

  private applyReduceMotion(): void {
    const styleId = 'veridex-ada-reduce-motion';
    let style = document.getElementById(styleId);
    
    if (this.preferences.reduceMotion) {
      if (!style) {
        style = document.createElement('style');
        style.id = styleId;
        style.textContent = `
          *, *::before, *::after {
            animation-duration: 0.01ms !important;
            animation-iteration-count: 1 !important;
            transition-duration: 0.01ms !important;
          }
        `;
        document.head.appendChild(style);
      }
    } else {
      style?.remove();
    }
  }

  private removeAllStyles(): void {
    document.documentElement.style.removeProperty('font-size');
    document.documentElement.style.removeProperty('filter');
    document.documentElement.style.removeProperty('font-family');
    
    const styleIds = [
      'veridex-ada-underline-links',
      'veridex-ada-text-spacing',
      'veridex-ada-highlight-focus',
      'veridex-ada-reduce-motion'
    ];
    
    styleIds.forEach(id => {
      document.getElementById(id)?.remove();
    });
  }
}
