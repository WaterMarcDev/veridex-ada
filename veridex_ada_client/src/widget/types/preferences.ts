export type AccessibilityProfile =
  | 'seizure'
  | 'vision'
  | 'adhd'
  | 'dyslexia'
  | 'motor'
  | null;

export interface WidgetPreferences {
  // Active Profile
  activeProfile: AccessibilityProfile;

  // Text & Typography
  textSize: number; // -2 to +5
  textSpacing: boolean;
  readableFont: boolean;
  alignLeft: boolean;
  underlineLinks: boolean;
  highlightHeadings: boolean;

  // Color & Display
  highContrast: boolean;
  invertColors: boolean;
  grayscale: boolean;
  hideImages: boolean;

  // Assistive Tools
  textReader: boolean;
  speechRate: number; // 0.8, 1.0, 1.2, 1.5
  readingMask: boolean;
  largeCursor: boolean;
  highlightFocus: boolean;
  reduceMotion: boolean;
}

export const defaultPreferences: WidgetPreferences = {
  activeProfile: null,
  textSize: 0,
  textSpacing: false,
  readableFont: false,
  alignLeft: false,
  underlineLinks: false,
  highlightHeadings: false,
  highContrast: false,
  invertColors: false,
  grayscale: false,
  hideImages: false,
  textReader: false,
  speechRate: 1.0,
  readingMask: false,
  largeCursor: false,
  highlightFocus: false,
  reduceMotion: false
};
