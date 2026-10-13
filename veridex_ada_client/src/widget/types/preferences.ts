export interface WidgetPreferences {
  textSize: number;
  highContrast: boolean;
  grayscale: boolean;
  underlineLinks: boolean;
  readableFont: boolean;
  textSpacing: boolean;
  highlightFocus: boolean;
  reduceMotion: boolean;
}

export const defaultPreferences: WidgetPreferences = {
  textSize: 0,
  highContrast: false,
  grayscale: false,
  underlineLinks: false,
  readableFont: false,
  textSpacing: false,
  highlightFocus: false,
  reduceMotion: false
};
