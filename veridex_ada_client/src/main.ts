import { createApp } from 'vue';
import { createRouter, createWebHistory } from 'vue-router';
import App from './App.vue';
import Overview from './views/Overview.vue';
import NewAudit from './views/NewAudit.vue';
import ScanResults from './views/ScanResults.vue';
import History from './views/History.vue';
import InstallWidget from './views/InstallWidget.vue';
import Methodology from './views/Methodology.vue';

import './styles/main.css';

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', component: Overview },
    { path: '/audit', component: NewAudit },
    { path: '/scan/:id', component: ScanResults },
    { path: '/history', component: History },
    { path: '/install', component: InstallWidget },
    { path: '/methodology', component: Methodology }
  ]
});

const app = createApp(App);
app.use(router);
app.mount('#app');
