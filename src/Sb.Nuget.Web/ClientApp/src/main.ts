import { createApp } from 'vue'
import App from './App.vue'
import { router } from './router'
import './styles/main.scss'

async function bootstrap(): Promise<void> {
  const app = createApp(App)
  app.use(router)
  await router.isReady()
  app.mount('#app')
}

void bootstrap()
