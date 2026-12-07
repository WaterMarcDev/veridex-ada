import { createApp } from 'vue';
import { createRouter, createWebHistory } from 'vue-router';
import App from './App.vue';
import Overview from './views/Overview.vue';
import NewAudit from './views/NewAudit.vue';
import ScanResults from './views/ScanResults.vue';
import History from './views/History.vue';
import InstallWidget from './views/InstallWidget.vue';
import Methodology from './views/Methodology.vue';
import Login from './views/Login.vue';
import AdminDashboard from './views/AdminDashboard.vue';
import { useAuth } from './stores/auth';
import { initTheme } from './stores/theme';

import './styles/main.css';

initTheme();

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', component: Login, meta: { guestOnly: true } },
    { path: '/', component: Overview, meta: { requiresAuth: true } },
    { path: '/audit', component: NewAudit, meta: { requiresAuth: true } },
    { path: '/scan/:id', component: ScanResults, meta: { requiresAuth: true } },
    { path: '/history', component: History, meta: { requiresAuth: true } },
    { path: '/install', component: InstallWidget, meta: { requiresAuth: true } },
    { path: '/methodology', component: Methodology },
    { path: '/admin', component: AdminDashboard, meta: { requiresAuth: true, requiresAdmin: true } },
  ],
});

router.beforeEach((to) => {
  const { isAuthenticated, isAdmin } = useAuth();

  if (to.meta.requiresAuth && !isAuthenticated.value) {
    return { path: '/login', query: { redirect: to.fullPath } };
  }

  if (to.meta.requiresAdmin && !isAdmin.value) {
    return { path: '/' };
  }

  if (to.meta.guestOnly && isAuthenticated.value) {
    return { path: '/' };
  }

  return true;
});

const app = createApp(App);
app.use(router);
app.mount('#app');
