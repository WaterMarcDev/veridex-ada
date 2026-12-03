import type { WidgetPreferences, AccessibilityProfile } from '../types/preferences';
import { defaultPreferences } from '../types/preferences';
import { TextReaderService } from './TextReader';

const STORAGE_KEY = 'veridex-ada-prefs';
const MIN_TEXT_SIZE = -2;
const MAX_TEXT_SIZE = 5;

const LARGE_CURSOR_SVG = `data:image/svg+xml;utf8,<svg xmlns="http://www.w3.org/2000/svg" width="40" height="40" viewBox="0 0 24 24" fill="%23ffffff" stroke="%23000000" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><path d="m3 3 7.07 16.97 2.51-7.39 7.39-2.51L3 3z"/></svg>`;

export class WidgetPreferencesManager {
  private preferences: WidgetPreferences;
  private readerService: TextReaderService;
  private maskMouseMoveHandler: ((e: MouseEvent) => void) | null = null;

  constructor() {
    this.preferences = this.loadPreferences();
    this.readerService = new TextReaderService();
  }

  get textReader(): TextReaderService {
    return this.readerService;
  }

  private loadPreferences(): WidgetPreferences {
    try {
      const stored = typeof localStorage !== 'undefined' ? localStorage.getItem(STORAGE_KEY) : null;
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
      if (typeof localStorage !== 'undefined') {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(this.preferences));
      }
    } catch (e) {
      console.warn('Failed to save preferences:', e);
    }
  }

  getPreferences(): WidgetPreferences {
    return { ...this.preferences };
  }

  applyPreferences(): void {
    this.applyTextSize();
    this.applyFilters();
    this.applyUnderlineLinks();
    this.applyReadableFont();
    this.applyTextSpacing();
    this.applyAlignLeft();
    this.applyHighlightHeadings();
    this.applyHideImages();
    this.applyHighlightFocus();
    this.applyReduceMotion();
    this.applyLargeCursor();
    this.applyReadingMask();
    this.applyTextReader();
  }

  // --- Profiles ---
  toggleProfile(profile: AccessibilityProfile): void {
    if (this.preferences.activeProfile === profile) {
      // Toggle off
      this.preferences.activeProfile = null;
      this.reset();
      return;
    }

    // Reset current before applying new profile
    this.removeAllStyles();
    this.preferences = { ...defaultPreferences, activeProfile: profile };

    switch (profile) {
      case 'seizure':
        this.preferences.reduceMotion = true;
        break;
      case 'vision':
        this.preferences.textSize = 2;
        this.preferences.highContrast = true;
        this.preferences.largeCursor = true;
        this.preferences.highlightFocus = true;
        break;
      case 'adhd':
        this.preferences.readingMask = true;
        this.preferences.highlightHeadings = true;
        this.preferences.reduceMotion = true;
        break;
      case 'dyslexia':
        this.preferences.readableFont = true;
        this.preferences.textSpacing = true;
        this.preferences.alignLeft = true;
        this.preferences.underlineLinks = true;
        break;
      case 'motor':
        this.preferences.largeCursor = true;
        this.preferences.highlightFocus = true;
        this.preferences.textSpacing = true;
        break;
    }

    this.savePreferences();
    this.applyPreferences();
  }

  // --- Text & Typography ---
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

  resetTextSize(): void {
    this.preferences.textSize = 0;
    this.savePreferences();
    this.applyTextSize();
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

  toggleAlignLeft(): void {
    this.preferences.alignLeft = !this.preferences.alignLeft;
    this.savePreferences();
    this.applyAlignLeft();
  }

  toggleHighlightHeadings(): void {
    this.preferences.highlightHeadings = !this.preferences.highlightHeadings;
    this.savePreferences();
    this.applyHighlightHeadings();
  }

  // --- Colors & Filters ---
  toggleHighContrast(): void {
    this.preferences.highContrast = !this.preferences.highContrast;
    if (this.preferences.highContrast) {
      this.preferences.invertColors = false;
    }
    this.savePreferences();
    this.applyFilters();
  }

  toggleInvertColors(): void {
    this.preferences.invertColors = !this.preferences.invertColors;
    if (this.preferences.invertColors) {
      this.preferences.highContrast = false;
    }
    this.savePreferences();
    this.applyFilters();
  }

  toggleGrayscale(): void {
    this.preferences.grayscale = !this.preferences.grayscale;
    this.savePreferences();
    this.applyFilters();
  }

  toggleHideImages(): void {
    this.preferences.hideImages = !this.preferences.hideImages;
    this.savePreferences();
    this.applyHideImages();
  }

  // --- Tools & Assistance ---
  toggleLargeCursor(): void {
    this.preferences.largeCursor = !this.preferences.largeCursor;
    this.savePreferences();
    this.applyLargeCursor();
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

  toggleReadingMask(): void {
    this.preferences.readingMask = !this.preferences.readingMask;
    this.savePreferences();
    this.applyReadingMask();
  }

  toggleTextReader(): void {
    this.preferences.textReader = !this.preferences.textReader;
    this.savePreferences();
    this.applyTextReader();
  }

  setSpeechRate(rate: number): void {
    this.preferences.speechRate = rate;
    this.readerService.setRate(rate);
    this.savePreferences();
  }

  reset(): void {
    this.preferences = { ...defaultPreferences };
    this.savePreferences();
    this.removeAllStyles();
    this.applyPreferences();
  }

  // --- Implementation Details ---
  private applyTextSize(): void {
    if (typeof document === 'undefined') return;
    const percentage = this.preferences.textSize * 10;
    if (percentage === 0) {
      document.documentElement.style.removeProperty('font-size');
    } else {
      const newSize = `calc(100% + ${percentage}%)`;
      document.documentElement.style.setProperty('font-size', newSize, 'important');
    }
  }

  private applyFilters(): void {
    if (typeof document === 'undefined') return;
    const filters: string[] = [];
    if (this.preferences.highContrast) {
      filters.push('contrast(1.35)');
    }
    if (this.preferences.invertColors) {
      filters.push('invert(100%) hue-rotate(180deg)');
    }
    if (this.preferences.grayscale) {
      filters.push('grayscale(100%)');
    }

    if (filters.length > 0) {
      document.documentElement.style.setProperty('filter', filters.join(' '), 'important');
    } else {
      document.documentElement.style.removeProperty('filter');
    }
  }

  private applyUnderlineLinks(): void {
    const styleId = 'veridex-ada-underline-links';
    if (this.preferences.underlineLinks) {
      this.ensureStyle(styleId, 'a { text-decoration: underline !important; }');
    } else {
      this.removeElement(styleId);
    }
  }

  private applyReadableFont(): void {
    if (typeof document === 'undefined') return;
    if (this.preferences.readableFont) {
      document.documentElement.style.setProperty(
        'font-family',
        'system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif',
        'important'
      );
    } else {
      document.documentElement.style.removeProperty('font-family');
    }
  }

  private applyTextSpacing(): void {
    const styleId = 'veridex-ada-text-spacing';
    if (this.preferences.textSpacing) {
      this.ensureStyle(
        styleId,
        `
          * {
            line-height: 1.85 !important;
            letter-spacing: 0.12em !important;
            word-spacing: 0.16em !important;
          }
          p { margin-bottom: 2em !important; }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyAlignLeft(): void {
    const styleId = 'veridex-ada-align-left';
    if (this.preferences.alignLeft) {
      this.ensureStyle(
        styleId,
        `
          p, h1, h2, h3, h4, h5, h6, article, section, div, span, li {
            text-align: left !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyHighlightHeadings(): void {
    const styleId = 'veridex-ada-highlight-headings';
    if (this.preferences.highlightHeadings) {
      this.ensureStyle(
        styleId,
        `
          h1, h2, h3, h4, h5, h6 {
            outline: 2px dashed #c64e27 !important;
            outline-offset: 4px !important;
            background-color: rgba(198, 78, 39, 0.1) !important;
            padding: 2px 6px !important;
            border-radius: 4px !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyHideImages(): void {
    const styleId = 'veridex-ada-hide-images';
    if (this.preferences.hideImages) {
      this.ensureStyle(
        styleId,
        `
          img:not(#veridex-ada-widget img),
          video,
          picture,
          svg:not(#veridex-ada-widget svg):not(.widget-button svg) {
            opacity: 0.05 !important;
            filter: blur(8px) !important;
            transition: opacity 0.3s ease !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyHighlightFocus(): void {
    const styleId = 'veridex-ada-highlight-focus';
    if (this.preferences.highlightFocus) {
      this.ensureStyle(
        styleId,
        `
          *:focus-visible, *:focus {
            outline: 3px solid #c64e27 !important;
            outline-offset: 3px !important;
            box-shadow: 0 0 0 5px rgba(198, 78, 39, 0.3) !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyReduceMotion(): void {
    const styleId = 'veridex-ada-reduce-motion';
    if (this.preferences.reduceMotion) {
      this.ensureStyle(
        styleId,
        `
          *, *::before, *::after {
            animation-duration: 0.001ms !important;
            animation-iteration-count: 1 !important;
            transition-duration: 0.001ms !important;
            scroll-behavior: auto !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyLargeCursor(): void {
    const styleId = 'veridex-ada-large-cursor';
    if (this.preferences.largeCursor) {
      this.ensureStyle(
        styleId,
        `
          * {
            cursor: url('${LARGE_CURSOR_SVG}') 0 0, auto !important;
          }
          a, button, input, [role="button"], select, textarea {
            cursor: url('${LARGE_CURSOR_SVG}') 0 0, pointer !important;
          }
        `
      );
    } else {
      this.removeElement(styleId);
    }
  }

  private applyReadingMask(): void {
    if (typeof document === 'undefined' || typeof window === 'undefined') return;
    const maskId = 'veridex-ada-reading-mask';
    let mask = document.getElementById(maskId);

    if (this.preferences.readingMask) {
      if (!mask) {
        mask = document.createElement('div');
        mask.id = maskId;
        mask.style.cssText = 'position:fixed;inset:0;pointer-events:none;z-index:999990;overflow:hidden;';

        const top = document.createElement('div');
        top.id = 'veridex-mask-top';
        top.style.cssText = 'position:absolute;top:0;left:0;width:100%;background:rgba(0,0,0,0.65);transition:height 0.05s ease-out;';

        const slit = document.createElement('div');
        slit.id = 'veridex-mask-slit';
        slit.style.cssText = 'position:absolute;left:0;width:100%;height:80px;border-top:2px solid #c64e27;border-bottom:2px solid #c64e27;box-shadow:0 0 16px rgba(198,78,39,0.35);transition:top 0.05s ease-out;';

        const bottom = document.createElement('div');
        bottom.id = 'veridex-mask-bottom';
        bottom.style.cssText = 'position:absolute;left:0;width:100%;bottom:0;background:rgba(0,0,0,0.65);transition:top 0.05s ease-out, height 0.05s ease-out;';

        mask.appendChild(top);
        mask.appendChild(slit);
        mask.appendChild(bottom);
        document.body.appendChild(mask);

        const updatePosition = (y: number) => {
          const slitHeight = 80;
          const slitTop = Math.max(0, Math.min(window.innerHeight - slitHeight, y - slitHeight / 2));
          top.style.height = `${slitTop}px`;
          slit.style.top = `${slitTop}px`;
          bottom.style.top = `${slitTop + slitHeight}px`;
          bottom.style.height = `${window.innerHeight - (slitTop + slitHeight)}px`;
        };

        updatePosition(window.innerHeight / 2);

        this.maskMouseMoveHandler = (e: MouseEvent) => {
          updatePosition(e.clientY);
        };
        window.addEventListener('mousemove', this.maskMouseMoveHandler);
      }
    } else {
      if (this.maskMouseMoveHandler) {
        window.removeEventListener('mousemove', this.maskMouseMoveHandler);
        this.maskMouseMoveHandler = null;
      }
      mask?.remove();
    }
  }

  private applyTextReader(): void {
    if (this.preferences.textReader) {
      this.readerService.setRate(this.preferences.speechRate);
      this.readerService.enable();
    } else {
      this.readerService.disable();
    }
  }

  private ensureStyle(id: string, css: string): void {
    if (typeof document === 'undefined') return;
    let style = document.getElementById(id);
    if (!style) {
      style = document.createElement('style');
      style.id = id;
      style.textContent = css;
      document.head.appendChild(style);
    }
  }

  private removeElement(id: string): void {
    if (typeof document === 'undefined') return;
    document.getElementById(id)?.remove();
  }

  private removeAllStyles(): void {
    if (typeof document === 'undefined') return;
    document.documentElement.style.removeProperty('font-size');
    document.documentElement.style.removeProperty('filter');
    document.documentElement.style.removeProperty('font-family');

    const styleIds = [
      'veridex-ada-underline-links',
      'veridex-ada-text-spacing',
      'veridex-ada-align-left',
      'veridex-ada-highlight-headings',
      'veridex-ada-hide-images',
      'veridex-ada-highlight-focus',
      'veridex-ada-reduce-motion',
      'veridex-ada-large-cursor'
    ];

    styleIds.forEach((id) => {
      this.removeElement(id);
    });

    // Clean reading mask
    if (this.maskMouseMoveHandler && typeof window !== 'undefined') {
      window.removeEventListener('mousemove', this.maskMouseMoveHandler);
      this.maskMouseMoveHandler = null;
    }
    this.removeElement('veridex-ada-reading-mask');

    // Clean text reader
    this.readerService.disable();
  }
}
