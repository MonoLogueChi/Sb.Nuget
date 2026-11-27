import { createRouter, createWebHistory } from 'vue-router'
import type { RouteRecordRaw } from 'vue-router'
import { setUnauthorizedHandler } from './api/client'
import { clearSession, ensureSession } from './auth/session'
import { updateDocumentTitle } from './utils/title'
import LoginView from './views/LoginView.vue'
import PackagesView from './views/PackagesView.vue'
import PackageView from './views/PackageView.vue'
import UploadView from './views/UploadView.vue'
import ConfigureView from './views/ConfigureView.vue'
import ManageView from './views/ManageView.vue'
import StatsView from './views/StatsView.vue'
import NotFoundView from './views/NotFoundView.vue'

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: LoginView,
    meta: { title: 'Sign in', layout: 'blank', public: true },
  },
  {
    path: '/',
    name: 'packages',
    component: PackagesView,
    meta: { title: 'Packages' },
  },
  {
    path: '/packages/:id/:version?',
    name: 'package',
    component: PackageView,
    meta: { title: 'Package' },
  },
  {
    path: '/upload',
    name: 'upload',
    component: UploadView,
    meta: { title: 'Upload' },
  },
  {
    path: '/configure',
    name: 'configure',
    component: ConfigureView,
    meta: { title: 'Configure source' },
  },
  {
    path: '/manage',
    name: 'manage',
    component: ManageView,
    meta: { title: 'Manage packages' },
  },
  {
    path: '/stats',
    name: 'stats',
    component: StatsView,
    meta: { title: 'Statistics' },
  },
  {
    path: '/:pathMatch(.*)*',
    name: 'not-found',
    component: NotFoundView,
    meta: { title: 'Page not found' },
  },
]

export const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
  scrollBehavior(_to, _from, savedPosition) {
    if (savedPosition) {
      return savedPosition
    }
    return { top: 0 }
  },
})

router.beforeEach(async (to) => {
  if (to.meta.public) {
    return true
  }
  const authenticated = await ensureSession()
  if (!authenticated) {
    return { name: 'login' }
  }
  return true
})

setUnauthorizedHandler(() => {
  clearSession()
  if (router.currentRoute.value.name !== 'login') {
    void router.replace({ name: 'login' })
  }
})

router.afterEach((to) => {
  const title = typeof to.meta.title === 'string' ? to.meta.title : null
  updateDocumentTitle(title)
})
