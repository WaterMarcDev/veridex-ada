<template>
  <div class="app">
    <nav class="nav">
      <div class="nav-container">
        <router-link to="/" class="nav-brand">
          <span class="nav-logo">♿</span>
          <span class="nav-title">Veridex ADA</span>
        </router-link>
        <div class="nav-links">
          <router-link to="/" class="nav-link">Overview</router-link>
          <router-link to="/audit" class="nav-link">New Audit</router-link>
          <router-link to="/history" class="nav-link">History</router-link>
          <router-link to="/install" class="nav-link">Install Widget</router-link>
        </div>
      </div>
    </nav>
    <main class="main">
      <router-view />
    </main>
  </div>
</template>

<script setup lang="ts">
// Main app component
</script>

<style scoped>
.app {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}

.nav {
  background: #ffffff;
  border-bottom: 1px solid #e5e7eb;
  padding: 0 1rem;
}

.nav-container {
  max-width: 1200px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 64px;
}

.nav-brand {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  text-decoration: none;
  color: #111827;
  font-weight: 600;
  font-size: 1.25rem;
}

.nav-logo {
  font-size: 1.75rem;
}

.nav-links {
  display: flex;
  gap: 1.5rem;
}

.nav-link {
  text-decoration: none;
  color: #6b7280;
  font-weight: 500;
  padding: 0.5rem 0;
  border-bottom: 2px solid transparent;
  transition: all 0.2s;
}

.nav-link:hover {
  color: #111827;
}

.nav-link.router-link-active {
  color: #2563eb;
  border-bottom-color: #2563eb;
}

.main {
  flex: 1;
  background: #f9fafb;
}
</style>
