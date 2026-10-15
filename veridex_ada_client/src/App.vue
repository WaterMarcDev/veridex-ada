<template>
  <div class="app">
    <nav class="nav">
      <div class="nav-container">
        <router-link to="/" class="nav-brand" aria-label="VeriDex ADA Home">
          <div class="brand-logo-wrap">
            <img src="/veridex-logo.png" alt="VeriDex" class="brand-logo-img" />
            <span class="brand-badge">ADA</span>
          </div>
        </router-link>

        <div class="nav-links">
          <router-link to="/" class="nav-link">Overview</router-link>
          <router-link to="/audit" class="nav-link">New Audit</router-link>
          <router-link to="/history" class="nav-link">History</router-link>
          <router-link to="/install" class="nav-link">Install Widget</router-link>
          <router-link to="/audit" class="btn btn-primary nav-cta">Start Audit</router-link>
        </div>
      </div>
    </nav>

    <main class="main">
      <router-view />
    </main>
  </div>
</template>

<script setup lang="ts">
// Main app component with VeriDex brand theme
</script>

<style scoped>
.app {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background-color: var(--color-bg-dark);
  background-image: 
    radial-gradient(circle at 85% 20%, rgba(255, 106, 0, 0.08) 0%, transparent 45%),
    radial-gradient(rgba(255, 106, 0, 0.07) 1px, transparent 1px);
  background-size: 100% 100%, 28px 28px;
  background-attachment: fixed;
  color: var(--color-text-body);
}

.nav {
  background: var(--color-bg-nav);
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 1.5rem;
  position: sticky;
  top: 0;
  z-index: 100;
  backdrop-filter: blur(12px);
}

.nav-container {
  max-width: 1240px;
  margin: 0 auto;
  display: flex;
  align-items: center;
  justify-content: space-between;
  height: 72px;
}

.nav-brand {
  text-decoration: none;
  display: flex;
  align-items: center;
}

.brand-logo-wrap {
  display: flex;
  align-items: center;
  gap: 0.65rem;
}

.brand-logo-img {
  height: 38px;
  width: auto;
  object-fit: contain;
  display: block;
}

.brand-badge {
  font-size: 0.65rem;
  font-weight: 800;
  letter-spacing: 0.08em;
  background: rgba(255, 106, 0, 0.15);
  color: var(--color-accent);
  border: 1px solid rgba(255, 106, 0, 0.35);
  padding: 0.15rem 0.45rem;
  border-radius: 4px;
}

.nav-links {
  display: flex;
  align-items: center;
  gap: 1.75rem;
}

.nav-link {
  text-decoration: none;
  color: #cbd5e1;
  font-weight: 500;
  font-size: 0.9375rem;
  padding: 0.5rem 0;
  border-bottom: 2px solid transparent;
  transition: all 0.2s ease;
}

.nav-link:hover {
  color: #ffffff;
}

.nav-link.router-link-active {
  color: var(--color-primary);
  border-bottom-color: var(--color-primary);
}

.nav-cta {
  padding: 0.5rem 1.125rem;
  font-size: 0.875rem;
  border-radius: 6px;
  margin-left: 0.5rem;
}

.main {
  flex: 1;
}

@media (max-width: 768px) {
  .nav-container {
    height: auto;
    padding: 1rem 0;
    flex-direction: column;
    gap: 1rem;
  }
  
  .nav-links {
    flex-wrap: wrap;
    justify-content: center;
    gap: 1rem;
  }
}
</style>
