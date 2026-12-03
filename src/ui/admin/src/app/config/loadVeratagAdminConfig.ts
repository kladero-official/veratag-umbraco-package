export type VeratagAdminPage = 'general' | 'disclosures' | 'synchronization' | 'settings'
export type VeratagAdminConfig = Readonly<{
  cmsDisplayName: string
  extensionKind: string
  currentPage: VeratagAdminPage
  currentUserDisplayName: string
  userLanguage: string
  restApiBaseUrl: string
  auth: Readonly<{ kind: 'bearer'; accessToken: string }>
  assetBaseUrl: string
  iconsBaseUrl: string
  channelDashboardUrl: string
  settingsPageUrl: string
  wordmarkUrl: string
  statusIcons: Readonly<{ success: string; failure: string }>
  formIcons: Readonly<{ selectChevron: string; server: string; userRound: string }>
}>

declare global {
  interface Window {
    veratagAdminConfig?: unknown
  }
}

export class InvalidHostBootstrapError extends Error {
  constructor(field: string) {
    super(`Invalid host bootstrap: ${field}`)
    this.name = 'InvalidHostBootstrapError'
  }
}
function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function record(value: unknown, field: string): Record<string, unknown> {
  if (!isRecord(value)) {
    throw new InvalidHostBootstrapError(field)
  }
  return value
}
function str(value: unknown, field: string): string {
  if (
    typeof value !== 'string' ||
    value.trim() === '' ||
    Array.from(value).some((character) => character < ' ' || character === '')
  ) {
    throw new InvalidHostBootstrapError(field)
  }
  return value
}
function sameOrigin(value: unknown, field: string): string {
  const path = str(value, field)
  if (!path.startsWith('/') || path.startsWith('//') || path.includes('\\')) {
    throw new InvalidHostBootstrapError(field)
  }
  const url = new URL(path, window.location.origin)
  if (url.origin !== window.location.origin || url.username || url.password) {
    throw new InvalidHostBootstrapError(field)
  }
  return path
}
function base(value: unknown, field: string): string {
  const path = sameOrigin(value, field)
  if (!path.endsWith('/') || path.includes('?') || path.includes('#')) {
    throw new InvalidHostBootstrapError(field)
  }
  return path
}
function https(value: unknown, field: string): string {
  const path = str(value, field)
  if (!URL.canParse(path)) throw new InvalidHostBootstrapError(field)
  const url = new URL(path)
  if (url.protocol !== 'https:' || url.username || url.password)
    throw new InvalidHostBootstrapError(field)
  return path
}
export function loadVeratagAdminConfig(): VeratagAdminConfig {
  const c = record(window.veratagAdminConfig, 'veratagAdminConfig')
  const page = c.currentPage
  if (
    page !== 'general' &&
    page !== 'disclosures' &&
    page !== 'synchronization' &&
    page !== 'settings'
  ) {
    throw new InvalidHostBootstrapError('currentPage')
  }
  const auth = record(c.auth, 'auth')
  if (auth.kind !== 'bearer') throw new InvalidHostBootstrapError('auth.kind')
  const status = record(c.statusIcons, 'statusIcons')
  const form = record(c.formIcons, 'formIcons')
  return {
    cmsDisplayName: str(c.cmsDisplayName, 'cmsDisplayName'),
    extensionKind: str(c.extensionKind, 'extensionKind'),
    currentPage: page,
    currentUserDisplayName: str(c.currentUserDisplayName, 'currentUserDisplayName'),
    userLanguage: str(c.userLanguage, 'userLanguage'),
    restApiBaseUrl: base(c.restApiBaseUrl, 'restApiBaseUrl'),
    auth: { kind: 'bearer', accessToken: str(auth.accessToken, 'auth.accessToken') },
    assetBaseUrl: base(c.assetBaseUrl, 'assetBaseUrl'),
    iconsBaseUrl: base(c.iconsBaseUrl, 'iconsBaseUrl'),
    channelDashboardUrl: https(c.channelDashboardUrl, 'channelDashboardUrl'),
    settingsPageUrl: sameOrigin(c.settingsPageUrl, 'settingsPageUrl'),
    wordmarkUrl: sameOrigin(c.wordmarkUrl, 'wordmarkUrl'),
    statusIcons: {
      success: sameOrigin(status.success, 'statusIcons.success'),
      failure: sameOrigin(status.failure, 'statusIcons.failure'),
    },
    formIcons: {
      selectChevron: sameOrigin(form.selectChevron, 'formIcons.selectChevron'),
      server: sameOrigin(form.server, 'formIcons.server'),
      userRound: sameOrigin(form.userRound, 'formIcons.userRound'),
    },
  }
}
