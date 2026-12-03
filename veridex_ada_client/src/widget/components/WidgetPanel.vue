<template>
  <div class="panel-container">
    <!-- Header -->
    <div class="widget-header">
      <h2 class="widget-title">
        <span class="brand-veri">Veri</span><span class="brand-dex">Dex</span>
        <span class="widget-subtitle">ADA Suite</span>
      </h2>
      <button
        class="close-button"
        @click="$emit('close')"
        aria-label="Close accessibility controls"
      >
        ×
      </button>
    </div>

    <!-- Category Tabs -->
    <nav class="category-tabs" role="tablist" aria-label="Accessibility Categories">
      <button
        v-for="tab in tabs"
        :key="tab.id"
        role="tab"
        :aria-selected="activeTab === tab.id"
        :class="['tab-btn', { active: activeTab === tab.id }]"
        @click="activeTab = tab.id"
      >
        <span class="tab-icon">{{ tab.icon }}</span>
        <span class="tab-label">{{ tab.label }}</span>
      </button>
    </nav>

    <!-- Panel Content -->
    <div class="widget-content">
      <!-- TAB 1: PROFILES -->
      <div v-if="activeTab === 'profiles'" class="tab-pane" role="tabpanel" aria-label="Accessibility Profiles">
        <p class="tab-helper-text">
          Instant pre-set profiles tailored for specific visual, cognitive, or motor accessibility needs.
        </p>

        <div class="profiles-grid">
          <button
            v-for="profile in profiles"
            :key="profile.id"
            :class="['profile-card', { active: preferences.activeProfile === profile.id }]"
            @click="toggleProfile(profile.id)"
            :aria-pressed="preferences.activeProfile === profile.id"
          >
            <div class="profile-card-header">
              <span class="profile-icon">{{ profile.icon }}</span>
              <span class="profile-status">{{ preferences.activeProfile === profile.id ? 'ACTIVE' : 'OFF' }}</span>
            </div>
            <h3 class="profile-title">{{ profile.title }}</h3>
            <p class="profile-desc">{{ profile.desc }}</p>
          </button>
        </div>
      </div>

      <!-- TAB 2: CONTENT & TEXT -->
      <div v-if="activeTab === 'content'" class="tab-pane" role="tabpanel" aria-label="Text & Content Adjustments">
        <!-- Text Size -->
        <div class="control-group">
          <div class="control-label-row">
            <span class="control-label">Text Sizing</span>
            <span class="control-value-badge">{{ textSizeLabel }}</span>
          </div>
          <div class="control-buttons">
            <button
              class="control-btn"
              @click="decreaseTextSize"
              :disabled="preferences.textSize <= -2"
              aria-label="Decrease text size"
            >
              A-
            </button>
            <button
              class="control-btn"
              @click="resetTextSize"
              aria-label="Reset text size to standard"
            >
              Default
            </button>
            <button
              class="control-btn"
              @click="increaseTextSize"
              :disabled="preferences.textSize >= 5"
              aria-label="Increase text size"
            >
              A+
            </button>
          </div>
        </div>

        <button
          :class="['toggle-btn', { active: preferences.textSpacing }]"
          @click="toggleTextSpacing"
          :aria-pressed="preferences.textSpacing"
        >
          <div class="toggle-info">
            <span class="toggle-name">Expanded Spacing</span>
            <span class="toggle-hint">Line leading & letter kerning</span>
          </div>
          <span class="toggle-status">{{ preferences.textSpacing ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.readableFont }]"
          @click="toggleReadableFont"
          :aria-pressed="preferences.readableFont"
        >
          <div class="toggle-info">
            <span class="toggle-name">Dyslexia / Clean Font</span>
            <span class="toggle-hint">High-legibility typography</span>
          </div>
          <span class="toggle-status">{{ preferences.readableFont ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.alignLeft }]"
          @click="toggleAlignLeft"
          :aria-pressed="preferences.alignLeft"
        >
          <div class="toggle-info">
            <span class="toggle-name">Left Align Text</span>
            <span class="toggle-hint">Prevents disruptive word rivers</span>
          </div>
          <span class="toggle-status">{{ preferences.alignLeft ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.highlightHeadings }]"
          @click="toggleHighlightHeadings"
          :aria-pressed="preferences.highlightHeadings"
        >
          <div class="toggle-info">
            <span class="toggle-name">Highlight Headings</span>
            <span class="toggle-hint">Emphasizes H1–H6 structures</span>
          </div>
          <span class="toggle-status">{{ preferences.highlightHeadings ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.underlineLinks }]"
          @click="toggleUnderlineLinks"
          :aria-pressed="preferences.underlineLinks"
        >
          <div class="toggle-info">
            <span class="toggle-name">Underline Hyperlinks</span>
            <span class="toggle-hint">Clearly marks interactive links</span>
          </div>
          <span class="toggle-status">{{ preferences.underlineLinks ? 'ON' : 'OFF' }}</span>
        </button>
      </div>

      <!-- TAB 3: COLOR & DISPLAY -->
      <div v-if="activeTab === 'color'" class="tab-pane" role="tabpanel" aria-label="Color & Display Controls">
        <button
          :class="['toggle-btn', { active: preferences.highContrast }]"
          @click="toggleHighContrast"
          :aria-pressed="preferences.highContrast"
        >
          <div class="toggle-info">
            <span class="toggle-name">High Contrast</span>
            <span class="toggle-hint">Enhances text & element definition</span>
          </div>
          <span class="toggle-status">{{ preferences.highContrast ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.invertColors }]"
          @click="toggleInvertColors"
          :aria-pressed="preferences.invertColors"
        >
          <div class="toggle-info">
            <span class="toggle-name">Invert Colors (Dark Mode)</span>
            <span class="toggle-hint">Reduces glare & eye fatigue</span>
          </div>
          <span class="toggle-status">{{ preferences.invertColors ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.grayscale }]"
          @click="toggleGrayscale"
          :aria-pressed="preferences.grayscale"
        >
          <div class="toggle-info">
            <span class="toggle-name">Monochrome Grayscale</span>
            <span class="toggle-hint">Removes all distracting color hues</span>
          </div>
          <span class="toggle-status">{{ preferences.grayscale ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.hideImages }]"
          @click="toggleHideImages"
          :aria-pressed="preferences.hideImages"
        >
          <div class="toggle-info">
            <span class="toggle-name">Hide Distracting Media</span>
            <span class="toggle-hint">Dims photos, videos & media</span>
          </div>
          <span class="toggle-status">{{ preferences.hideImages ? 'ON' : 'OFF' }}</span>
        </button>
      </div>

      <!-- TAB 4: TOOLS & AUDIO -->
      <div v-if="activeTab === 'tools'" class="tab-pane" role="tabpanel" aria-label="Assistive Tools & Speech">
        <!-- Text Reader (TTS) Controller Card -->
        <div class="tool-card reader-card">
          <div class="tool-card-header">
            <div class="tool-icon-title">
              <span class="tool-icon">🔊</span>
              <div>
                <h4 class="tool-title">Screen Reader / Text-to-Speech</h4>
                <p class="tool-subtitle">Click text or select text on page to listen</p>
              </div>
            </div>
            <button
              :class="['mini-toggle', { active: preferences.textReader }]"
              @click="toggleTextReader"
              :aria-pressed="preferences.textReader"
            >
              {{ preferences.textReader ? 'ON' : 'OFF' }}
            </button>
          </div>

          <div v-if="preferences.textReader" class="reader-controls">
            <div class="reader-btn-row">
              <button
                class="reader-action-btn"
                @click="stopSpeech"
                aria-label="Stop speaking"
              >
                ⏹ Stop
              </button>
              <div class="speed-selector">
                <span class="speed-label">Speed:</span>
                <button
                  v-for="rate in [0.8, 1.0, 1.2, 1.5]"
                  :key="rate"
                  :class="['speed-btn', { active: preferences.speechRate === rate }]"
                  @click="setRate(rate)"
                >
                  {{ rate }}x
                </button>
              </div>
            </div>
            <p class="reader-tip">💡 Tip: Highlight any sentence on the website to hear it spoken.</p>
          </div>
        </div>

        <!-- Reading Mask (Focus Ruler) -->
        <button
          :class="['toggle-btn', { active: preferences.readingMask }]"
          @click="toggleReadingMask"
          :aria-pressed="preferences.readingMask"
        >
          <div class="toggle-info">
            <span class="toggle-name">Reading Mask (Focus Ruler)</span>
            <span class="toggle-hint">Horizontal spotlight follows cursor</span>
          </div>
          <span class="toggle-status">{{ preferences.readingMask ? 'ON' : 'OFF' }}</span>
        </button>

        <!-- Large Cursor -->
        <button
          :class="['toggle-btn', { active: preferences.largeCursor }]"
          @click="toggleLargeCursor"
          :aria-pressed="preferences.largeCursor"
        >
          <div class="toggle-info">
            <span class="toggle-name">Large High-Contrast Cursor</span>
            <span class="toggle-hint">Enlarges mouse pointer for visibility</span>
          </div>
          <span class="toggle-status">{{ preferences.largeCursor ? 'ON' : 'OFF' }}</span>
        </button>

        <!-- Highlight Focus -->
        <button
          :class="['toggle-btn', { active: preferences.highlightFocus }]"
          @click="toggleHighlightFocus"
          :aria-pressed="preferences.highlightFocus"
        >
          <div class="toggle-info">
            <span class="toggle-name">Highlight Keyboard Focus</span>
            <span class="toggle-hint">High-contrast focus ring for tab keys</span>
          </div>
          <span class="toggle-status">{{ preferences.highlightFocus ? 'ON' : 'OFF' }}</span>
        </button>

        <!-- Reduce Motion -->
        <button
          :class="['toggle-btn', { active: preferences.reduceMotion }]"
          @click="toggleReduceMotion"
          :aria-pressed="preferences.reduceMotion"
        >
          <div class="toggle-info">
            <span class="toggle-name">Halt Movement & Animations</span>
            <span class="toggle-hint">Preempts vertigo & vestibular fatigue</span>
          </div>
          <span class="toggle-status">{{ preferences.reduceMotion ? 'ON' : 'OFF' }}</span>
        </button>
      </div>

      <!-- Reset Button -->
      <button class="reset-button" @click="resetAll">
        <span>↺</span>
        <span>Reset All Accommodations</span>
      </button>
    </div>

    <!-- Footer -->
    <div class="widget-footer">
      <span>VeriDex ADA Assistive Engine • Complies with WCAG 2.1 & ADA Title III guidelines</span>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import type { WidgetPreferencesManager } from '../services/WidgetPreferences';
import type { WidgetPreferences, AccessibilityProfile } from '../types/preferences';

interface Props {
  preferencesManager: WidgetPreferencesManager;
  onTelemetry?: (event: 'panel_open' | 'feature_toggle', feature?: string) => void;
}

const props = defineProps<Props>();
defineEmits<{ close: [] }>();

const activeTab = ref<'profiles' | 'content' | 'color' | 'tools'>('profiles');
const preferences = ref<WidgetPreferences>(props.preferencesManager.getPreferences());

const tabs = [
  { id: 'profiles' as const, label: 'Profiles', icon: '⚡' },
  { id: 'content' as const, label: 'Content', icon: '🔤' },
  { id: 'color' as const, label: 'Color', icon: '🎨' },
  { id: 'tools' as const, label: 'Tools', icon: '🛠️' },
];

const profiles = [
  {
    id: 'seizure' as const,
    icon: '🛡️',
    title: 'Seizure Safe Profile',
    desc: 'Eliminates flashes, halts CSS/JS animations, and softens visual motion.',
  },
  {
    id: 'vision' as const,
    icon: '👁️',
    title: 'Vision Impairment',
    desc: 'Amplifies font sizing, enhances contrast, and enlarges cursor pointer.',
  },
  {
    id: 'adhd' as const,
    icon: '🎯',
    title: 'Cognitive & ADHD',
    desc: 'Activates horizontal reading guide mask and outlines headings.',
  },
  {
    id: 'dyslexia' as const,
    icon: '📖',
    title: 'Dyslexia Friendly',
    desc: 'Swaps to clean sans font, expands kerning, and left-aligns text.',
  },
  {
    id: 'motor' as const,
    icon: '🕹️',
    title: 'Motor Skills Aid',
    desc: 'Enlarges cursor target and injects heavy focus indicator outlines.',
  },
];

const textSizeLabel = computed(() => {
  const size = preferences.value.textSize;
  if (size === 0) return 'Standard (100%)';
  if (size > 0) return `+${size * 10}% (${100 + size * 10}%)`;
  return `${size * 10}% (${100 + size * 10}%)`;
});

function sync() {
  preferences.value = props.preferencesManager.getPreferences();
}

function track(feature: string) {
  props.onTelemetry?.('feature_toggle', feature);
}

function toggleProfile(profile: AccessibilityProfile) {
  props.preferencesManager.toggleProfile(profile);
  sync();
  track(`profile_${profile}`);
}

function increaseTextSize() {
  props.preferencesManager.increaseTextSize();
  sync();
  track('text_size');
}

function decreaseTextSize() {
  props.preferencesManager.decreaseTextSize();
  sync();
  track('text_size');
}

function resetTextSize() {
  props.preferencesManager.resetTextSize();
  sync();
}

function toggleTextSpacing() {
  props.preferencesManager.toggleTextSpacing();
  sync();
  track('text_spacing');
}

function toggleReadableFont() {
  props.preferencesManager.toggleReadableFont();
  sync();
  track('readable_font');
}

function toggleAlignLeft() {
  props.preferencesManager.toggleAlignLeft();
  sync();
  track('align_left');
}

function toggleHighlightHeadings() {
  props.preferencesManager.toggleHighlightHeadings();
  sync();
  track('highlight_headings');
}

function toggleUnderlineLinks() {
  props.preferencesManager.toggleUnderlineLinks();
  sync();
  track('underline_links');
}

function toggleHighContrast() {
  props.preferencesManager.toggleHighContrast();
  sync();
  track('high_contrast');
}

function toggleInvertColors() {
  props.preferencesManager.toggleInvertColors();
  sync();
  track('invert_colors');
}

function toggleGrayscale() {
  props.preferencesManager.toggleGrayscale();
  sync();
  track('grayscale');
}

function toggleHideImages() {
  props.preferencesManager.toggleHideImages();
  sync();
  track('hide_images');
}

function toggleLargeCursor() {
  props.preferencesManager.toggleLargeCursor();
  sync();
  track('large_cursor');
}

function toggleHighlightFocus() {
  props.preferencesManager.toggleHighlightFocus();
  sync();
  track('highlight_focus');
}

function toggleReduceMotion() {
  props.preferencesManager.toggleReduceMotion();
  sync();
  track('reduce_motion');
}

function toggleReadingMask() {
  props.preferencesManager.toggleReadingMask();
  sync();
  track('reading_mask');
}

function toggleTextReader() {
  props.preferencesManager.toggleTextReader();
  sync();
  track('text_reader');
}

function setRate(rate: number) {
  props.preferencesManager.setSpeechRate(rate);
  sync();
}

function stopSpeech() {
  props.preferencesManager.textReader.stop();
}

function resetAll() {
  props.preferencesManager.reset();
  sync();
}

onMounted(() => {
  sync();
});
</script>
