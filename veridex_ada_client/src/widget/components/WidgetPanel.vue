<template>
  <div>
    <div class="widget-header">
      <h2 class="widget-title">
        <span class="brand-veri">Veri</span><span class="brand-dex">Dex</span>
        <span class="widget-subtitle">Accessibility</span>
      </h2>
      <button
        class="close-button"
        @click="$emit('close')"
        aria-label="Close accessibility controls"
      >
        ×
      </button>
    </div>

    <div class="widget-content">
      <div class="control-group">
        <span class="control-label">Text Size</span>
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
            aria-label="Reset text size"
          >
            Reset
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

      <div class="control-group">
        <button
          :class="['toggle-btn', { active: preferences.highContrast }]"
          @click="toggleHighContrast"
          :aria-pressed="preferences.highContrast"
        >
          <span>High Contrast</span>
          <span class="toggle-status">{{ preferences.highContrast ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.grayscale }]"
          @click="toggleGrayscale"
          :aria-pressed="preferences.grayscale"
        >
          <span>Grayscale</span>
          <span class="toggle-status">{{ preferences.grayscale ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.underlineLinks }]"
          @click="toggleUnderlineLinks"
          :aria-pressed="preferences.underlineLinks"
        >
          <span>Underline Links</span>
          <span class="toggle-status">{{ preferences.underlineLinks ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.readableFont }]"
          @click="toggleReadableFont"
          :aria-pressed="preferences.readableFont"
        >
          <span>Readable Font</span>
          <span class="toggle-status">{{ preferences.readableFont ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.textSpacing }]"
          @click="toggleTextSpacing"
          :aria-pressed="preferences.textSpacing"
        >
          <span>Text Spacing</span>
          <span class="toggle-status">{{ preferences.textSpacing ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.highlightFocus }]"
          @click="toggleHighlightFocus"
          :aria-pressed="preferences.highlightFocus"
        >
          <span>Highlight Focus</span>
          <span class="toggle-status">{{ preferences.highlightFocus ? 'ON' : 'OFF' }}</span>
        </button>

        <button
          :class="['toggle-btn', { active: preferences.reduceMotion }]"
          @click="toggleReduceMotion"
          :aria-pressed="preferences.reduceMotion"
        >
          <span>Reduce Motion</span>
          <span class="toggle-status">{{ preferences.reduceMotion ? 'ON' : 'OFF' }}</span>
        </button>
      </div>

      <button class="reset-button" @click="resetAll">
        Reset All Settings
      </button>
    </div>

    <div class="widget-footer">
      This widget provides display and navigation preferences but does not automatically fix all accessibility issues.
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted } from 'vue';
import type { WidgetPreferencesManager } from '../services/WidgetPreferences';
import type { WidgetPreferences } from '../types/preferences';

interface Props {
  preferencesManager: WidgetPreferencesManager;
}

const props = defineProps<Props>();
defineEmits<{ close: [] }>();

const preferences = ref<WidgetPreferences>(props.preferencesManager.getPreferences());

function updatePreferences() {
  preferences.value = props.preferencesManager.getPreferences();
}

function increaseTextSize() {
  props.preferencesManager.increaseTextSize();
  updatePreferences();
}

function decreaseTextSize() {
  props.preferencesManager.decreaseTextSize();
  updatePreferences();
}

function resetTextSize() {
  const current = preferences.value.textSize;
  if (current > 0) {
    for (let i = 0; i < current; i++) {
      props.preferencesManager.decreaseTextSize();
    }
  } else if (current < 0) {
    for (let i = 0; i < Math.abs(current); i++) {
      props.preferencesManager.increaseTextSize();
    }
  }
  updatePreferences();
}

function toggleHighContrast() {
  props.preferencesManager.toggleHighContrast();
  updatePreferences();
}

function toggleGrayscale() {
  props.preferencesManager.toggleGrayscale();
  updatePreferences();
}

function toggleUnderlineLinks() {
  props.preferencesManager.toggleUnderlineLinks();
  updatePreferences();
}

function toggleReadableFont() {
  props.preferencesManager.toggleReadableFont();
  updatePreferences();
}

function toggleTextSpacing() {
  props.preferencesManager.toggleTextSpacing();
  updatePreferences();
}

function toggleHighlightFocus() {
  props.preferencesManager.toggleHighlightFocus();
  updatePreferences();
}

function toggleReduceMotion() {
  props.preferencesManager.toggleReduceMotion();
  updatePreferences();
}

function resetAll() {
  props.preferencesManager.reset();
  updatePreferences();
}

onMounted(() => {
  updatePreferences();
});
</script>
