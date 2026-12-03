import { ref, computed } from 'vue';
import type { AuthResponse, UserDto } from '../types/auth';

const STORAGE_ACCESS_KEY = 'veridex_ada_access_token';
const STORAGE_REFRESH_KEY = 'veridex_ada_refresh_token';
const STORAGE_USER_KEY = 'veridex_ada_user';

const API_BASE = import.meta.env.VITE_API_BASE || '/api';

const accessToken = ref<string>(localStorage.getItem(STORAGE_ACCESS_KEY) || '');
const refreshToken = ref<string>(localStorage.getItem(STORAGE_REFRESH_KEY) || '');
const user = ref<UserDto | null>(loadStoredUser());

let refreshPromise: Promise<boolean> | null = null;

function loadStoredUser(): UserDto | null {
  try {
    const raw = localStorage.getItem(STORAGE_USER_KEY);
    return raw ? (JSON.parse(raw) as UserDto) : null;
  } catch {
    return null;
  }
}

function setSession(data: AuthResponse) {
  accessToken.value = data.accessToken;
  refreshToken.value = data.refreshToken;
  user.value = data.user;
  localStorage.setItem(STORAGE_ACCESS_KEY, data.accessToken);
  localStorage.setItem(STORAGE_REFRESH_KEY, data.refreshToken);
  localStorage.setItem(STORAGE_USER_KEY, JSON.stringify(data.user));
}

export function clearSession() {
  accessToken.value = '';
  refreshToken.value = '';
  user.value = null;
  localStorage.removeItem(STORAGE_ACCESS_KEY);
  localStorage.removeItem(STORAGE_REFRESH_KEY);
  localStorage.removeItem(STORAGE_USER_KEY);
}

export async function login(email: string, password: string): Promise<AuthResponse> {
  const res = await fetch(`${API_BASE}/auth/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });

  if (!res.ok) {
    let msg = `Login failed (HTTP ${res.status})`;
    try {
      const err = await res.json();
      if (err?.error) msg = err.error;
    } catch {}
    throw new Error(msg);
  }

  const data = (await res.json()) as AuthResponse;
  setSession(data);
  return data;
}

export async function register(name: string, email: string, password: string): Promise<AuthResponse> {
  const res = await fetch(`${API_BASE}/auth/register`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ name, email, password }),
  });

  if (!res.ok) {
    let msg = `Registration failed (HTTP ${res.status})`;
    try {
      const err = await res.json();
      if (err?.error) msg = err.error;
    } catch {}
    throw new Error(msg);
  }

  const data = (await res.json()) as AuthResponse;
  setSession(data);
  return data;
}

export async function refreshSession(): Promise<boolean> {
  if (!refreshToken.value) return false;
  if (refreshPromise) return refreshPromise;

  refreshPromise = (async () => {
    try {
      const res = await fetch(`${API_BASE}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: refreshToken.value }),
      });

      if (!res.ok) {
        clearSession();
        return false;
      }

      const data = (await res.json()) as AuthResponse;
      setSession(data);
      return true;
    } catch {
      return false;
    } finally {
      refreshPromise = null;
    }
  })();

  return refreshPromise;
}

export async function fetchCurrentUser(): Promise<UserDto | null> {
  if (!accessToken.value) return null;
  try {
    const res = await fetch(`${API_BASE}/auth/me`, {
      headers: { Authorization: `Bearer ${accessToken.value}` },
    });
    if (res.status === 401 && (await refreshSession())) {
      return fetchCurrentUser();
    }
    if (!res.ok) return user.value;
    const me = (await res.json()) as UserDto;
    user.value = me;
    localStorage.setItem(STORAGE_USER_KEY, JSON.stringify(me));
    return me;
  } catch {
    return user.value;
  }
}

export async function logout(): Promise<void> {
  const currentRefresh = refreshToken.value;
  const currentAccess = accessToken.value;
  clearSession();

  if (currentAccess) {
    try {
      await fetch(`${API_BASE}/auth/logout`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          Authorization: `Bearer ${currentAccess}`,
        },
        body: JSON.stringify({ refreshToken: currentRefresh || null }),
      });
    } catch {
      // Ignore network errors during logout cleanup
    }
  }
}

export function useAuth() {
  return {
    user,
    accessToken,
    refreshToken,
    isAuthenticated: computed(() => Boolean(accessToken.value && user.value)),
    isAdmin: computed(() => user.value?.role === 'admin'),
    login,
    register,
    logout,
    refreshSession,
    fetchCurrentUser,
    clearSession,
  };
}
