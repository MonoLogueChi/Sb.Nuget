import { settings } from '../settings'

export function updateDocumentTitle(pageTitle?: string | null): void {
  const appTitle = settings.title || 'Sb.Nuget'
  document.title = pageTitle ? `${pageTitle} · ${appTitle}` : appTitle
}
