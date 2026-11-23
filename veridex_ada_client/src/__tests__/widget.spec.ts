import { describe, it, expect, beforeEach } from 'vitest';
import { WidgetPreferencesManager } from '../widget/services/WidgetPreferences';
import { TextReaderService } from '../widget/services/TextReader';

describe('WidgetPreferencesManager', () => {
  let manager: WidgetPreferencesManager;

  beforeEach(() => {
    localStorage.clear();
    manager = new WidgetPreferencesManager();
    manager.reset();
  });

  it('initializes with default preferences', () => {
    const prefs = manager.getPreferences();
    expect(prefs.textSize).toBe(0);
    expect(prefs.highContrast).toBe(false);
    expect(prefs.invertColors).toBe(false);
    expect(prefs.grayscale).toBe(false);
    expect(prefs.readableFont).toBe(false);
    expect(prefs.textSpacing).toBe(false);
    expect(prefs.alignLeft).toBe(false);
    expect(prefs.highlightHeadings).toBe(false);
    expect(prefs.underlineLinks).toBe(false);
    expect(prefs.largeCursor).toBe(false);
    expect(prefs.highlightFocus).toBe(false);
    expect(prefs.reduceMotion).toBe(false);
    expect(prefs.readingMask).toBe(false);
    expect(prefs.textReader).toBe(false);
    expect(prefs.activeProfile).toBeNull();
  });

  it('adjusts text size within bounds (-2 to 5)', () => {
    manager.increaseTextSize();
    expect(manager.getPreferences().textSize).toBe(1);

    for (let i = 0; i < 10; i++) {
      manager.increaseTextSize();
    }
    expect(manager.getPreferences().textSize).toBe(5); // Max clamp

    for (let i = 0; i < 15; i++) {
      manager.decreaseTextSize();
    }
    expect(manager.getPreferences().textSize).toBe(-2); // Min clamp

    manager.resetTextSize();
    expect(manager.getPreferences().textSize).toBe(0);
  });

  it('toggles typography and content preferences', () => {
    manager.toggleReadableFont();
    expect(manager.getPreferences().readableFont).toBe(true);

    manager.toggleTextSpacing();
    expect(manager.getPreferences().textSpacing).toBe(true);

    manager.toggleAlignLeft();
    expect(manager.getPreferences().alignLeft).toBe(true);

    manager.toggleHighlightHeadings();
    expect(manager.getPreferences().highlightHeadings).toBe(true);

    manager.toggleUnderlineLinks();
    expect(manager.getPreferences().underlineLinks).toBe(true);
  });

  it('handles mutually exclusive contrast and invert color modes', () => {
    manager.toggleHighContrast();
    expect(manager.getPreferences().highContrast).toBe(true);
    expect(manager.getPreferences().invertColors).toBe(false);

    manager.toggleInvertColors();
    expect(manager.getPreferences().invertColors).toBe(true);
    expect(manager.getPreferences().highContrast).toBe(false);
  });

  it('applies and toggles accessibility profiles correctly', () => {
    // Seizure Profile
    manager.toggleProfile('seizure');
    expect(manager.getPreferences().activeProfile).toBe('seizure');
    expect(manager.getPreferences().reduceMotion).toBe(true);

    // Vision Profile
    manager.toggleProfile('vision');
    expect(manager.getPreferences().activeProfile).toBe('vision');
    expect(manager.getPreferences().textSize).toBe(2);
    expect(manager.getPreferences().highContrast).toBe(true);
    expect(manager.getPreferences().largeCursor).toBe(true);
    expect(manager.getPreferences().highlightFocus).toBe(true);

    // Dyslexia Profile
    manager.toggleProfile('dyslexia');
    expect(manager.getPreferences().activeProfile).toBe('dyslexia');
    expect(manager.getPreferences().readableFont).toBe(true);
    expect(manager.getPreferences().textSpacing).toBe(true);
    expect(manager.getPreferences().alignLeft).toBe(true);
    expect(manager.getPreferences().underlineLinks).toBe(true);

    // Toggling the active profile turns it off and resets
    manager.toggleProfile('dyslexia');
    expect(manager.getPreferences().activeProfile).toBeNull();
    expect(manager.getPreferences().readableFont).toBe(false);
  });

  it('resets all preferences and DOM modifications', () => {
    manager.increaseTextSize();
    manager.toggleHighContrast();
    manager.toggleLargeCursor();
    manager.toggleReadingMask();

    manager.reset();
    const prefs = manager.getPreferences();
    expect(prefs.textSize).toBe(0);
    expect(prefs.highContrast).toBe(false);
    expect(prefs.largeCursor).toBe(false);
    expect(prefs.readingMask).toBe(false);
  });
});

describe('TextReaderService', () => {
  let reader: TextReaderService;

  beforeEach(() => {
    reader = new TextReaderService();
  });

  it('clamps speech rate within 0.5x to 2.0x', () => {
    reader.setRate(3.0);
    // Should not crash and should cap appropriately
    reader.setRate(0.2);
  });

  it('handles enable and disable without throwing errors', () => {
    expect(() => {
      reader.enable();
      reader.stop();
      reader.disable();
    }).not.toThrow();
  });
});
