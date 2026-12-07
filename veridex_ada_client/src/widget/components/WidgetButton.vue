<template>
  <div>
    <button
      ref="buttonRef"
      :class="['widget-button', position]"
      @click="togglePanel"
      aria-label="Open accessibility controls"
      :aria-expanded="isPanelOpen"
    >
      ♿
    </button>

    <div
      v-if="isPanelOpen"
      ref="panelRef"
      :class="['widget-panel', position]"
      role="dialog"
      aria-label="Accessibility Controls"
      aria-modal="true"
    >
      <widget-panel
        @close="togglePanel"
        :preferences-manager="preferencesManager"
        :on-telemetry="onTelemetry"
      />
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';
import WidgetPanel from './WidgetPanel.vue';
import type { WidgetPreferencesManager } from '../services/WidgetPreferences';

interface Props {
  position: 'bottom-right' | 'bottom-left' | 'top-right' | 'top-left';
  apiBase?: string;
  siteKey?: string;
  preferencesManager: WidgetPreferencesManager;
  onTelemetry?: (event: 'panel_open' | 'feature_toggle', feature?: string) => void;
}

const props = defineProps<Props>();

const isPanelOpen = ref(false);
const buttonRef = ref<HTMLElement | null>(null);
const panelRef = ref<HTMLElement | null>(null);

function togglePanel() {
  isPanelOpen.value = !isPanelOpen.value;
  
  if (isPanelOpen.value) {
    props.onTelemetry?.('panel_open');
    // Focus first interactive element in panel
    setTimeout(() => {
      const firstButton = panelRef.value?.querySelector('button');
      firstButton?.focus();
    }, 100);
  } else {
    // Return focus to button
    buttonRef.value?.focus();
  }
}

function handleEscape(event: KeyboardEvent) {
  if (event.key === 'Escape' && isPanelOpen.value) {
    togglePanel();
  }
}

function handleClickOutside(event: MouseEvent) {
  if (!isPanelOpen.value) return;

  // Use composedPath() to properly inspect elements inside Shadow DOM
  const path = typeof event.composedPath === 'function' ? event.composedPath() : [];
  
  if (path.length > 0) {
    const clickedInside =
      (panelRef.value !== null && path.includes(panelRef.value)) ||
      (buttonRef.value !== null && path.includes(buttonRef.value));

    if (!clickedInside) {
      isPanelOpen.value = false;
    }
  } else {
    // Fallback for environments where composedPath is unavailable
    const target = event.target as Node;
    if (
      panelRef.value &&
      buttonRef.value &&
      !panelRef.value.contains(target) &&
      !buttonRef.value.contains(target)
    ) {
      isPanelOpen.value = false;
    }
  }
}

onMounted(() => {
  document.addEventListener('keydown', handleEscape);
  document.addEventListener('click', handleClickOutside, true);
});

onUnmounted(() => {
  document.removeEventListener('keydown', handleEscape);
  document.removeEventListener('click', handleClickOutside, true);
});
</script>
