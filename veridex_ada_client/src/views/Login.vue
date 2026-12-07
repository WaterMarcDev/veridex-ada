<template>
  <div class="auth-page">
    <div class="auth-card">
      <div class="auth-header">
        <div class="eyebrow">ENTERPRISE ACCESSIBILITY</div>
        <h1 class="auth-title">{{ mode === 'login' ? 'Sign in to VeriDex' : 'Create an Account' }}</h1>
        <p class="auth-subtitle">
          {{
            mode === 'login'
              ? 'Access your audit archive, remediation widget keys, and compliance exports.'
              : 'Provision your personal site key and begin automated WCAG & ADA auditing.'
          }}
        </p>
      </div>

      <div class="mode-switch" role="tablist" aria-label="Authentication Mode">
        <button
          type="button"
          :class="['mode-btn', { active: mode === 'login' }]"
          @click="switchMode('login')"
        >
          Sign In
        </button>
        <button
          type="button"
          :class="['mode-btn', { active: mode === 'register' }]"
          @click="switchMode('register')"
        >
          Create Account
        </button>
      </div>

      <form @submit.prevent="handleSubmit" class="auth-form">
        <div v-if="mode === 'register'" class="form-group">
          <label for="name" class="label">Full Name</label>
          <input
            id="name"
            v-model="name"
            type="text"
            class="input"
            placeholder="Alex Sterling"
            required
            autocomplete="name"
          />
        </div>

        <div class="form-group">
          <label for="email" class="label">Email Address</label>
          <input
            id="email"
            v-model="email"
            type="email"
            class="input"
            placeholder="alex@company.com"
            required
            autocomplete="email"
          />
        </div>

        <div class="form-group">
          <label for="password" class="label">Password</label>
          <input
            id="password"
            v-model="password"
            type="password"
            class="input"
            :placeholder="mode === 'register' ? 'Minimum 8 characters' : 'Enter your password'"
            required
            :minlength="mode === 'register' ? 8 : 1"
            :autocomplete="mode === 'register' ? 'new-password' : 'current-password'"
          />
        </div>

        <div v-if="errorMessage" class="auth-error" role="alert">
          {{ errorMessage }}
        </div>

        <button type="submit" class="btn btn-primary btn-submit" :disabled="submitting">
          <span v-if="submitting" class="spinner-sm"></span>
          <span>{{ submitting ? 'Authenticating...' : mode === 'login' ? 'Sign In' : 'Create Account' }}</span>
        </button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import { useRouter, useRoute } from 'vue-router';
import { useAuth } from '../stores/auth';

const router = useRouter();
const route = useRoute();
const auth = useAuth();

const mode = ref<'login' | 'register'>('login');
const name = ref('');
const email = ref('');
const password = ref('');
const errorMessage = ref('');
const submitting = ref(false);

function switchMode(next: 'login' | 'register') {
  mode.value = next;
  errorMessage.value = '';
}

async function handleSubmit() {
  errorMessage.value = '';
  submitting.value = true;
  try {
    if (mode.value === 'login') {
      await auth.login(email.value.trim(), password.value);
    } else {
      await auth.register(name.value.trim(), email.value.trim(), password.value);
    }
    const redirect = (route.query.redirect as string) || '/';
    await router.push(redirect);
  } catch (err: any) {
    errorMessage.value = err?.message || 'Authentication failed. Please try again.';
  } finally {
    submitting.value = false;
  }
}
</script>

<style scoped>
.auth-page {
  min-height: calc(100vh - 180px);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 3rem 1.25rem;
}

.auth-card {
  width: 100%;
  max-width: 440px;
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 12px;
  padding: 2.5rem 2.25rem;
  box-shadow: var(--color-shadow-card);
}

.auth-header {
  text-align: center;
  margin-bottom: 1.75rem;
}

.eyebrow {
  font-size: 0.7rem;
  color: var(--color-accent);
  margin-bottom: 0.5rem;
}

.auth-title {
  font-size: 2.15rem;
  line-height: 1.15;
  margin-bottom: 0.5rem;
}

.auth-subtitle {
  font-size: 0.9rem;
  color: var(--color-text-body);
  line-height: 1.5;
}

.mode-switch {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.4rem;
  padding: 0.3rem;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  margin-bottom: 1.5rem;
}

.mode-btn {
  padding: 0.55rem 0.75rem;
  border: none;
  border-radius: 6px;
  background: transparent;
  color: var(--color-text-body);
  font-size: 0.85rem;
  font-weight: 600;
  transition: all 0.2s ease;
}

.mode-btn.active {
  background: var(--color-bg-card-hover);
  color: var(--color-text-white);
  border: 1px solid var(--color-border);
}

.auth-form {
  display: flex;
  flex-direction: column;
  gap: 1.15rem;
}

.form-group {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
}

.label {
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--color-text-title);
}

.input {
  width: 100%;
  padding: 0.72rem 0.9rem;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 6px;
  color: var(--color-text-white);
  font-family: var(--font-sans);
  font-size: 0.9375rem;
  transition: border-color 0.2s ease;
}

.input:focus {
  outline: none;
  border-color: var(--color-border-focus);
}

.auth-error {
  padding: 0.75rem 0.9rem;
  border-radius: 6px;
  background: var(--color-badge-error-bg);
  border: 1px solid var(--color-badge-error-border);
  color: var(--color-badge-error-text);
  font-size: 0.85rem;
}

.btn-submit {
  width: 100%;
  padding: 0.8rem 1.25rem;
  margin-top: 0.25rem;
  font-size: 0.9375rem;
}

.spinner-sm {
  width: 14px;
  height: 14px;
  border: 2px solid rgba(255, 255, 255, 0.3);
  border-top-color: #fff;
  border-radius: 50%;
  animation: spin 0.7s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}
</style>
