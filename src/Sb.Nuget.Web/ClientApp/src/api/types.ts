export interface AuthUser {
  username: string
}

export interface UiLoginRequest {
  username: string
  password: string
}

export interface UiConfig {
  title: string
  sourceName: string
  isReadOnlyMode: boolean
  maxPackageSizeGiB: number
  statisticsEnabled: boolean
  uiAuthEnabled: boolean
}

export interface UiAdminPackage {
  id: string
  version: string
  listed: boolean
  isPrerelease: boolean
  downloads: number
  published: string
}

export interface UiAdminPackageResponse {
  totalHits: number
  data: UiAdminPackage[]
}

export interface UiAdminPackageKey {
  id: string
  version: string
}

export interface UiAdminBatchResult {
  succeeded: number
  failed: number
  failures: string[]
}

export interface UiPackageSummary {
  id: string
  version: string
  description: string | null
  authors: string[]
  iconUrl: string | null
  totalDownloads: number
  tags: string[]
}

export interface UiDependency {
  id: string
  versionRange: string
}

export interface UiDependencyGroup {
  targetFramework: string | null
  targetFrameworkDisplay: string
  dependencies: UiDependency[]
}

export interface UiPackageVersion {
  version: string
  downloads: number
  listed: boolean
  published: string
  isPrerelease: boolean
  selected: boolean
}

export interface UiDependent {
  id: string
  description: string | null
  totalDownloads: number
}

export interface UiPackageDetail {
  id: string
  version: string
  latestVersion: string
  isListed: boolean
  isPrerelease: boolean
  title: string | null
  description: string | null
  summary: string | null
  authors: string[]
  tags: string[]
  projectUrl: string | null
  licenseUrl: string | null
  repositoryUrl: string | null
  repositoryType: string | null
  published: string
  downloads: number
  totalDownloads: number
  lastUpdated: string
  hasReadme: boolean
  hasEmbeddedIcon: boolean
  packageTypes: string[]
  iconUrl: string | null
  downloadUrl: string
  readmeMarkdown: string | null
  releaseNotesMarkdown: string | null
  dependencyGroups: UiDependencyGroup[]
  versions: UiPackageVersion[]
  dependents: UiDependent[]
}

export interface UiPackageSearchResult {
  totalHits: number
  data: UiPackageSummary[]
}

export interface UiUploadResult {
  fileName: string
  kind: 'package' | 'symbol'
  success: boolean
  statusCode: number
  packageId: string | null
  version: string | null
  message: string
}

export interface UiUploadResponse {
  results: UiUploadResult[]
}

export interface UiStatistics {
  appVersion: string
  totalPackages: number
  totalVersions: number
  services: string[]
}
