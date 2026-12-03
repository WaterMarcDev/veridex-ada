/**
 * Text-to-Speech (Screen Reader) engine using the standard Web Speech API.
 * Enables users to read highlighted text, selected text, or click elements to listen.
 */
export class TextReaderService {
  private isSpeaking = false;
  private speechRate = 1.0;
  private isEnabled = false;
  private activeElement: HTMLElement | null = null;
  private clickHandler: ((e: MouseEvent) => void) | null = null;

  constructor() {
    this.clickHandler = this.handleDocumentClick.bind(this);
  }

  get available(): boolean {
    return typeof window !== 'undefined' && 'speechSynthesis' in window;
  }

  get speaking(): boolean {
    return this.isSpeaking;
  }

  get enabled(): boolean {
    return this.isEnabled;
  }

  setRate(rate: number): void {
    this.speechRate = Math.max(0.5, Math.min(2.0, rate));
  }

  enable(): void {
    if (!this.available || this.isEnabled) return;
    this.isEnabled = true;
    this.injectStyles();
    document.addEventListener('click', this.clickHandler!, true);
  }

  disable(): void {
    if (!this.isEnabled) return;
    this.isEnabled = false;
    this.stop();
    if (this.clickHandler) {
      document.removeEventListener('click', this.clickHandler, true);
    }
    this.clearHighlight();
    document.getElementById('veridex-ada-reader-styles')?.remove();
  }

  speak(text: string, onEnd?: () => void): void {
    if (!this.available) return;
    window.speechSynthesis.cancel();

    const cleanText = text.trim();
    if (!cleanText) return;

    const utterance = new SpeechSynthesisUtterance(cleanText);
    utterance.rate = this.speechRate;
    utterance.pitch = 1.0;

    utterance.onstart = () => {
      this.isSpeaking = true;
    };

    utterance.onend = () => {
      this.isSpeaking = false;
      this.clearHighlight();
      if (onEnd) onEnd();
    };

    utterance.onerror = () => {
      this.isSpeaking = false;
      this.clearHighlight();
    };

    window.speechSynthesis.speak(utterance);
  }

  stop(): void {
    if (this.available) {
      window.speechSynthesis.cancel();
    }
    this.isSpeaking = false;
    this.clearHighlight();
  }

  private handleDocumentClick(event: MouseEvent): void {
    if (!this.isEnabled) return;

    // Ignore clicks inside the widget
    const path = typeof event.composedPath === 'function' ? event.composedPath() : [];
    const isWidgetClick = path.some((el) => {
      return (el as HTMLElement)?.id === 'veridex-ada-widget';
    });
    if (isWidgetClick) return;

    // Check if user selected text
    const selection = window.getSelection()?.toString().trim();
    if (selection && selection.length > 0) {
      this.speak(selection);
      return;
    }

    // Find readable text element
    const target = event.target as HTMLElement;
    if (!target) return;

    const readable = target.closest('p, h1, h2, h3, h4, h5, h6, li, blockquote, a, button, label, td, th, span') as HTMLElement | null;
    const textToRead = (readable?.innerText || target.innerText || '').trim();

    if (textToRead && textToRead.length > 0) {
      this.highlightElement(readable || target);
      this.speak(textToRead);
    }
  }

  private highlightElement(el: HTMLElement): void {
    this.clearHighlight();
    this.activeElement = el;
    el.classList.add('veridex-ada-speech-active');
  }

  private clearHighlight(): void {
    if (this.activeElement) {
      this.activeElement.classList.remove('veridex-ada-speech-active');
      this.activeElement = null;
    }
  }

  private injectStyles(): void {
    if (document.getElementById('veridex-ada-reader-styles')) return;
    const style = document.createElement('style');
    style.id = 'veridex-ada-reader-styles';
    style.textContent = `
      .veridex-ada-speech-active {
        outline: 3px solid #c64e27 !important;
        background-color: rgba(198, 78, 39, 0.16) !important;
        border-radius: 4px !important;
        transition: all 0.2s ease-in-out !important;
      }
    `;
    document.head.appendChild(style);
  }
}
