import { loadVeratagAdminConfig } from '../config/loadVeratagAdminConfig'

/** Mirrors the backend's ChannelVisitorDisclosureLanguageModeKey unique_name values exactly. */
export type ChannelVisitorDisclosureLanguageMode = 'visitor_preferred' | 'server_preferred'

/** Mirrors the backend's LanguageKey enum's bcp47 values exactly. */
export type SupportedDisclosureLanguage =
  | 'bg'
  | 'hr'
  | 'cs'
  | 'da'
  | 'nl'
  | 'en'
  | 'et'
  | 'fi'
  | 'fr'
  | 'de'
  | 'el'
  | 'hu'
  | 'ga'
  | 'it'
  | 'lv'
  | 'lt'
  | 'mt'
  | 'pl'
  | 'pt'
  | 'ro'
  | 'sk'
  | 'sl'
  | 'es'
  | 'sv'

export const SUPPORTED_DISCLOSURE_LANGUAGES: readonly SupportedDisclosureLanguage[] = [
  'bg',
  'hr',
  'cs',
  'da',
  'nl',
  'en',
  'et',
  'fi',
  'fr',
  'de',
  'el',
  'hu',
  'ga',
  'it',
  'lv',
  'lt',
  'mt',
  'pl',
  'pt',
  'ro',
  'sk',
  'sl',
  'es',
  'sv',
]

/**
 * The backend-ground-truth visitor disclosure language settings for this
 * channel, synced via /pull-synchronization. `hasBeenSynced` is false only before
 * the very first successful sync has ever populated these — the admin UI
 * must not show the editable section until this is true, since there is no
 * meaningful local default to show or edit before then.
 */
export type ChannelVisitorDisclosureLanguageSettings = {
  preferredMode: ChannelVisitorDisclosureLanguageMode | ''
  fallbackLanguageBcp47: SupportedDisclosureLanguage | ''
  hasBeenSynced: boolean
}

type SettingsResponse = {
  apiKey: string
  channelDashboardUrl: string
  channelDisplayName: string
  channelVisitorDisclosureLanguageSettings: ChannelVisitorDisclosureLanguageSettings
  compatibility: CompatibilityStatus
  hasConnectedSuccessfullyAtLeastOnce: boolean
  /** Setup checklist from hosts that need one-time setup; absent on hosts that do not. */
  hostSetup?: HostSetupStatus
  lastPullSynchronizationStatus: PullSynchronizationAttemptStatus
  veratagDashboardBaseUrl: string
}

/** Whether this integration's own release is still accepted by the backend — see CompatibilityCheckApiService. */
export type CompatibilityStatus = {
  status: 'ok' | 'update_required' | 'disabled'
  message: string | null
}


type VerificationFileState = { exists: boolean; token: string; url: string }

export type HostSetupCheck = {
  id: string
  label: string
  state: 'ok' | 'warning' | 'action_required'
  detail: string
}

/** Host-provided setup checklist. The host words every string; the UI only renders them. */
export type HostSetupStatus = {
  title: string
  checks: HostSetupCheck[]
  actionLabel: string
  actionRequired: boolean
}

type PullSynchronizationAttemptStatus = {
  httpResponseCode: number
  httpStatusText: string
  message: string
  ok: boolean
  receivedDisclosureEntryCount: number | null
  statusSource: 'local-plugin' | 'remote-backend-response' | 'remote-http-protocol'
  updated_at: string
}

const EMPTY_PULL_SYNCHRONIZATION_STATUS: PullSynchronizationAttemptStatus = {
  httpResponseCode: 0,
  httpStatusText: '',
  message: '',
  ok: false,
  receivedDisclosureEntryCount: null,
  statusSource: 'local-plugin',
  updated_at: '',
}

type PullSynchronizationStatusResponse = {
  entryCount: number | null
  lastPullSynchronizationStatus: PullSynchronizationAttemptStatus
  nextPullSynchronizationAt: string | null
  storedContentCount: number
  storedContentSynchronizedAt: string | null
}

type PullSynchronizationRunResponse = PullSynchronizationStatusResponse & {
  batchId: number | null
  message: string
  ok: boolean
}

type SettingsUpdatePayload = {
  apiKey?: string
}

type RawRenderScriptStatus = {
  fileName: string
  requiredVersion: string
  cachedVersion: string | null
  lastFetchOk: boolean
  lastFetchErrorMessage: string | null
  lastFetchAt: string | null
}

type RenderScriptSyncStatusResponse = {
  ok: boolean
  message: string
  statuses: RawRenderScriptStatus[]
}

type RawIssue = {
  id: number | null
  reason: string
  impact: string
  message: string
  detectedAt: string | null
}

type RawEmbeddedPushApiStatus = {
  configured: boolean
  enabled: boolean
  hasSecret: boolean
  secretStub: string | null
  lastPushAttemptAt: string | null
  lastPushAttemptStatus: string | null
  lastPushAttemptStatusMessage: string | null
  lastSuccessfulPushAt: string | null
  lastSuccessfulPushMessage: string | null
}

type RawConfigurationEntry = {
  name: string
  issues: RawIssue[]
  placementRefs: string[]
  slots: Record<string, Record<string, { templateRef: string } | { custom: string }>>
}

type RawPlacementEntry = {
  name: string
  issues: RawIssue[]
  schema: { schemaName: string; schemaVersion: string }
  renderScript: { fileName: string; scriptReleaseVersion: string }
  rawParams: unknown
  slotBindings: Record<string, string>
}

type RawTextTemplateEntry = {
  name: string
  issues: RawIssue[]
  texts: Record<string, string>
}

type RawContentItem = {
  contentId: string
  contentType: string
  contentHtmlTag: string
  contentDisplay: unknown
  disclosureType: string | null
  configurationRef: string | null
  shouldBeDisclosed: boolean | null
  issues: RawIssue[]
}

type RawPage = { pageUrl: string; content: RawContentItem[] }

export type ContentOverviewIssue = RawIssue

export type ContentOverviewItem = {
  id: string
  pageUrl: string
  contentType: string
  contentHtmlTag: string
  contentDisplay: unknown
  disclosureType: string | null
  configurationRef: string | null
  configurationName: string | null
  isDisclosed: boolean | null
  issues: ContentOverviewIssue[]
}

export type ContentOverviewPage = {
  content: ContentOverviewItem[]
  totalPages: number
  totalElements: number
  pageNumber: number
  pageSize: number
  first: boolean
  last: boolean
  numberOfElements: number
  empty: boolean
}

export type ContentOverviewPageUrlOption = { pageUrl: string; contentCount: number }

export type ContentOverviewSortField =
  | 'ADDED_ORDER'
  | 'CONTENT_TYPE'
  | 'DISCLOSURE_TYPE'
  | 'PAGE_URL'
export type ContentOverviewSortDirection = 'asc' | 'desc'

export type ContentOverviewQuery = {
  searchText: string
  contentTypes: readonly string[]
  disclosureTypes: readonly string[]
  pageUrls: readonly string[]
  isDisclosed: boolean | null
  issueImpacts: readonly string[]
  sortBy: ContentOverviewSortField | null
  sortDir: ContentOverviewSortDirection
  pageNumber: number
  pageSize: number
}

/** Mirrors the backend's CmsPluginChannelPathsDto — every value is a path relative to veratagDashboardBaseUrl. */
type RawChannelPaths = {
  channelDashboardPath: string
  channelDisclosureConfigurationsPath: string
  channelDisclosureTextTemplatesPath: string
  channelDisclosurePlacementsPath: string
  channelContentManagementPath: string
  channelSettingsPath: string
}

type RawDisclosuresResponse = {
  channelDetails: {
    displayName: string | null
    paths: RawChannelPaths
    pushApiStatus: RawEmbeddedPushApiStatus | null
  }
  configurations: Record<string, RawConfigurationEntry>
  placements: Record<string, RawPlacementEntry>
  textTemplates: Record<string, RawTextTemplateEntry>
  pages: RawPage[]
}

type PushApiStatus = {
  configured: boolean
  enabled: boolean
  endpointUrl: string | null
  hasCredential: boolean
  secretStub: string | null
  lastPushAttemptAt: string | null
  lastPushAttemptStatus: 'SUCCESS' | 'FAILURE' | null
  lastPushAttemptStatusMessage: string | null
  lastSuccessfulPushAt: string | null
  lastSuccessfulPushMessage: string | null
  /** The fixed receiving route exposed by the host adapter — always present, independent of `configured`/`endpointUrl`. */
  receivingUrl: string
}

type PushReceivedLogEntry = {
  id: number
  receivedAt: string
  instruction: string
  ref: string | null
  appliedSuccessfully: boolean
  errorMessage: string | null
}

export type PushReceivedLogPage = {
  content: PushReceivedLogEntry[]
  totalPages: number
  totalElements: number
  pageNumber: number
  pageSize: number
  first: boolean
  last: boolean
  numberOfElements: number
  empty: boolean
}

const EMPTY_PUSH_API_STATUS: PushApiStatus = {
  configured: false,
  enabled: false,
  endpointUrl: null,
  hasCredential: false,
  secretStub: null,
  lastPushAttemptAt: null,
  lastPushAttemptStatus: null,
  lastPushAttemptStatusMessage: null,
  lastSuccessfulPushAt: null,
  lastSuccessfulPushMessage: null,
  receivingUrl: '',
}

export function decodeSettingsEvent(event: Event): SettingsResponse {
  if (!(event instanceof CustomEvent) || !isSettingsResponse(event.detail)) {
    throw new InvalidAdminResponseError('settings event')
  }
  return event.detail
}

function dispatchSettingsUpdatedEvent(settings: SettingsResponse): void {
  window.dispatchEvent(
    new CustomEvent<SettingsResponse>('veratag:settings-updated', { detail: settings }),
  )
}

type VerificationResponse = { verificationFile: VerificationFileState }
type PageUrlsResponse = { pageUrls: ContentOverviewPageUrlOption[] }
function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function isArray(value: unknown, predicate: (item: unknown) => boolean): boolean {
  return Array.isArray(value) && value.every(predicate)
}
function isDictionary(value: unknown, predicate: (item: unknown) => boolean): boolean {
  return isRecord(value) && Object.values(value).every(predicate)
}
function isJsonValue(value: unknown): boolean {
  return (
    value === null ||
    typeof value === 'string' ||
    typeof value === 'boolean' ||
    (typeof value === 'number' && Number.isFinite(value)) ||
    isArray(value, isJsonValue) ||
    isDictionary(value, isJsonValue)
  )
}
export class InvalidAdminResponseError extends Error {
  constructor(path: string) {
    super(`Invalid administration response for ${path}`)
    this.name = 'InvalidAdminResponseError'
  }
}
function isSettingsResponse(value: unknown): value is SettingsResponse {
  return (
    isRecord(value) &&
    typeof value.apiKey === 'string' &&
    typeof value.channelDashboardUrl === 'string' &&
    typeof value.channelDisplayName === 'string' &&
    isChannelVisitorDisclosureLanguageSettings(value.channelVisitorDisclosureLanguageSettings) &&
    isCompatibilityStatus(value.compatibility) &&
    typeof value.hasConnectedSuccessfullyAtLeastOnce === 'boolean' &&
    (!Object.hasOwn(value, 'hostSetup') || isHostSetupStatus(value.hostSetup)) &&
    isPullSynchronizationAttemptStatus(value.lastPullSynchronizationStatus) &&
    typeof value.veratagDashboardBaseUrl === 'string'
  )
}
function isChannelVisitorDisclosureLanguageSettings(
  value: unknown,
): value is ChannelVisitorDisclosureLanguageSettings {
  return (
    isRecord(value) &&
    (isChannelVisitorDisclosureLanguageMode(value.preferredMode) || value.preferredMode === '') &&
    (isSupportedDisclosureLanguage(value.fallbackLanguageBcp47) ||
      value.fallbackLanguageBcp47 === '') &&
    typeof value.hasBeenSynced === 'boolean'
  )
}
function isHostSetupStatus(value: unknown): value is HostSetupStatus {
  return (
    isRecord(value) &&
    typeof value.title === 'string' &&
    isArray(value.checks, (item) => isHostSetupCheck(item)) &&
    typeof value.actionLabel === 'string' &&
    typeof value.actionRequired === 'boolean'
  )
}
function isVerificationResponse(value: unknown): value is VerificationResponse {
  return isRecord(value) && isVerificationFileState(value.verificationFile)
}
function isPullSynchronizationRunResponse(value: unknown): value is PullSynchronizationRunResponse {
  if (!isRecord(value)) return false
  return (
    isRecord(value) &&
    (value.batchId === null ||
      (typeof value.batchId === 'number' && Number.isFinite(value.batchId))) &&
    typeof value.message === 'string' &&
    typeof value.ok === 'boolean' &&
    isPullSynchronizationStatusResponse(value)
  )
}
function isPullSynchronizationStatusResponse(
  value: unknown,
): value is PullSynchronizationStatusResponse {
  return (
    isRecord(value) &&
    ((typeof value.entryCount === 'number' && Number.isFinite(value.entryCount)) ||
      value.entryCount === null) &&
    isPullSynchronizationAttemptStatus(value.lastPullSynchronizationStatus) &&
    (typeof value.nextPullSynchronizationAt === 'string' ||
      value.nextPullSynchronizationAt === null) &&
    typeof value.storedContentCount === 'number' &&
    Number.isFinite(value.storedContentCount) &&
    (typeof value.storedContentSynchronizedAt === 'string' ||
      value.storedContentSynchronizedAt === null)
  )
}
function isRawDisclosuresResponse(value: unknown): value is RawDisclosuresResponse {
  return (
    isRecord(value) &&
    isRecord(value.channelDetails) &&
    (typeof value.channelDetails.displayName === 'string' ||
      value.channelDetails.displayName === null) &&
    isRawChannelPaths(value.channelDetails.paths) &&
    (isRawEmbeddedPushApiStatus(value.channelDetails.pushApiStatus) ||
      value.channelDetails.pushApiStatus === null) &&
    isDictionary(value.configurations, (entry) => isRawConfigurationEntry(entry)) &&
    isDictionary(value.placements, (entry) => isRawPlacementEntry(entry)) &&
    isDictionary(value.textTemplates, (entry) => isRawTextTemplateEntry(entry)) &&
    isArray(value.pages, (item) => isRawPage(item))
  )
}
function isContentOverviewPage(value: unknown): value is ContentOverviewPage {
  return (
    isRecord(value) &&
    isArray(value.content, (item) => isContentOverviewItem(item)) &&
    typeof value.totalPages === 'number' &&
    Number.isFinite(value.totalPages) &&
    typeof value.totalElements === 'number' &&
    Number.isFinite(value.totalElements) &&
    typeof value.pageNumber === 'number' &&
    Number.isFinite(value.pageNumber) &&
    typeof value.pageSize === 'number' &&
    Number.isFinite(value.pageSize) &&
    typeof value.first === 'boolean' &&
    typeof value.last === 'boolean' &&
    typeof value.numberOfElements === 'number' &&
    Number.isFinite(value.numberOfElements) &&
    typeof value.empty === 'boolean'
  )
}
function isPageUrlsResponse(value: unknown): value is PageUrlsResponse {
  return isRecord(value) && isArray(value.pageUrls, isContentOverviewPageUrlOption)
}
function isRenderScriptSyncStatusResponse(value: unknown): value is RenderScriptSyncStatusResponse {
  return (
    isRecord(value) &&
    typeof value.ok === 'boolean' &&
    typeof value.message === 'string' &&
    isArray(value.statuses, (item) => isRawRenderScriptStatus(item))
  )
}
function isPushApiStatus(value: unknown): value is PushApiStatus {
  return (
    isRecord(value) &&
    typeof value.configured === 'boolean' &&
    typeof value.enabled === 'boolean' &&
    (typeof value.endpointUrl === 'string' || value.endpointUrl === null) &&
    typeof value.hasCredential === 'boolean' &&
    (typeof value.secretStub === 'string' || value.secretStub === null) &&
    (typeof value.lastPushAttemptAt === 'string' || value.lastPushAttemptAt === null) &&
    (value.lastPushAttemptStatus === 'SUCCESS' ||
      value.lastPushAttemptStatus === 'FAILURE' ||
      value.lastPushAttemptStatus === null) &&
    (typeof value.lastPushAttemptStatusMessage === 'string' ||
      value.lastPushAttemptStatusMessage === null) &&
    (typeof value.lastSuccessfulPushAt === 'string' || value.lastSuccessfulPushAt === null) &&
    (typeof value.lastSuccessfulPushMessage === 'string' ||
      value.lastSuccessfulPushMessage === null) &&
    typeof value.receivingUrl === 'string'
  )
}
function isUnregisterFromChannelResult(value: unknown): value is UnregisterFromChannelResult {
  return (
    isRecord(value) &&
    typeof value.ok === 'boolean' &&
    (typeof value.backendRemovalWarning === 'string' || value.backendRemovalWarning === null)
  )
}
function isPushReceivedLogPage(value: unknown): value is PushReceivedLogPage {
  return (
    isRecord(value) &&
    isArray(value.content, (item) => isPushReceivedLogEntry(item)) &&
    typeof value.totalPages === 'number' &&
    Number.isFinite(value.totalPages) &&
    typeof value.totalElements === 'number' &&
    Number.isFinite(value.totalElements) &&
    typeof value.pageNumber === 'number' &&
    Number.isFinite(value.pageNumber) &&
    typeof value.pageSize === 'number' &&
    Number.isFinite(value.pageSize) &&
    typeof value.first === 'boolean' &&
    typeof value.last === 'boolean' &&
    typeof value.numberOfElements === 'number' &&
    Number.isFinite(value.numberOfElements) &&
    typeof value.empty === 'boolean'
  )
}
function isCompatibilityStatus(value: unknown): value is CompatibilityStatus {
  return (
    isRecord(value) &&
    (value.status === 'ok' || value.status === 'update_required' || value.status === 'disabled') &&
    (typeof value.message === 'string' || value.message === null)
  )
}
function isPullSynchronizationAttemptStatus(
  value: unknown,
): value is PullSynchronizationAttemptStatus {
  return (
    isRecord(value) &&
    typeof value.httpResponseCode === 'number' &&
    Number.isFinite(value.httpResponseCode) &&
    typeof value.httpStatusText === 'string' &&
    typeof value.message === 'string' &&
    typeof value.ok === 'boolean' &&
    ((typeof value.receivedDisclosureEntryCount === 'number' &&
      Number.isFinite(value.receivedDisclosureEntryCount)) ||
      value.receivedDisclosureEntryCount === null) &&
    (value.statusSource === 'local-plugin' ||
      value.statusSource === 'remote-backend-response' ||
      value.statusSource === 'remote-http-protocol') &&
    typeof value.updated_at === 'string'
  )
}
function isChannelVisitorDisclosureLanguageMode(
  value: unknown,
): value is ChannelVisitorDisclosureLanguageMode {
  return value === 'visitor_preferred' || value === 'server_preferred'
}
function isSupportedDisclosureLanguage(value: unknown): value is SupportedDisclosureLanguage {
  return (
    value === 'bg' ||
    value === 'hr' ||
    value === 'cs' ||
    value === 'da' ||
    value === 'nl' ||
    value === 'en' ||
    value === 'et' ||
    value === 'fi' ||
    value === 'fr' ||
    value === 'de' ||
    value === 'el' ||
    value === 'hu' ||
    value === 'ga' ||
    value === 'it' ||
    value === 'lv' ||
    value === 'lt' ||
    value === 'mt' ||
    value === 'pl' ||
    value === 'pt' ||
    value === 'ro' ||
    value === 'sk' ||
    value === 'sl' ||
    value === 'es' ||
    value === 'sv'
  )
}
function isHostSetupCheck(value: unknown): value is HostSetupCheck {
  return (
    isRecord(value) &&
    typeof value.id === 'string' &&
    typeof value.label === 'string' &&
    (value.state === 'ok' || value.state === 'warning' || value.state === 'action_required') &&
    typeof value.detail === 'string'
  )
}
function isVerificationFileState(value: unknown): value is VerificationFileState {
  return (
    isRecord(value) &&
    typeof value.exists === 'boolean' &&
    typeof value.token === 'string' &&
    typeof value.url === 'string'
  )
}
function isRawChannelPaths(value: unknown): value is RawChannelPaths {
  return (
    isRecord(value) &&
    typeof value.channelDashboardPath === 'string' &&
    typeof value.channelDisclosureConfigurationsPath === 'string' &&
    typeof value.channelDisclosureTextTemplatesPath === 'string' &&
    typeof value.channelDisclosurePlacementsPath === 'string' &&
    typeof value.channelContentManagementPath === 'string' &&
    typeof value.channelSettingsPath === 'string'
  )
}
function isRawEmbeddedPushApiStatus(value: unknown): value is RawEmbeddedPushApiStatus {
  return (
    isRecord(value) &&
    typeof value.configured === 'boolean' &&
    typeof value.enabled === 'boolean' &&
    typeof value.hasSecret === 'boolean' &&
    (typeof value.secretStub === 'string' || value.secretStub === null) &&
    (typeof value.lastPushAttemptAt === 'string' || value.lastPushAttemptAt === null) &&
    (typeof value.lastPushAttemptStatus === 'string' || value.lastPushAttemptStatus === null) &&
    (typeof value.lastPushAttemptStatusMessage === 'string' ||
      value.lastPushAttemptStatusMessage === null) &&
    (typeof value.lastSuccessfulPushAt === 'string' || value.lastSuccessfulPushAt === null) &&
    (typeof value.lastSuccessfulPushMessage === 'string' ||
      value.lastSuccessfulPushMessage === null)
  )
}
function isRawConfigurationEntry(value: unknown): value is RawConfigurationEntry {
  return (
    isRecord(value) &&
    typeof value.name === 'string' &&
    isArray(value.issues, (item) => isRawIssue(item)) &&
    isArray(value.placementRefs, (item) => typeof item === 'string') &&
    isDictionary(value.slots, (entry) =>
      isDictionary(
        entry,
        (entry) =>
          (isRecord(entry) && typeof entry.templateRef === 'string') ||
          (isRecord(entry) && typeof entry.custom === 'string'),
      ),
    )
  )
}
function isRawPlacementEntry(value: unknown): value is RawPlacementEntry {
  return (
    isRecord(value) &&
    typeof value.name === 'string' &&
    isArray(value.issues, (item) => isRawIssue(item)) &&
    isRecord(value.schema) &&
    typeof value.schema.schemaName === 'string' &&
    typeof value.schema.schemaVersion === 'string' &&
    isRecord(value.renderScript) &&
    typeof value.renderScript.fileName === 'string' &&
    typeof value.renderScript.scriptReleaseVersion === 'string' &&
    isJsonValue(value.rawParams) &&
    isDictionary(value.slotBindings, (entry) => typeof entry === 'string')
  )
}
function isRawTextTemplateEntry(value: unknown): value is RawTextTemplateEntry {
  return (
    isRecord(value) &&
    typeof value.name === 'string' &&
    isArray(value.issues, (item) => isRawIssue(item)) &&
    isDictionary(value.texts, (entry) => typeof entry === 'string')
  )
}
function isRawPage(value: unknown): value is RawPage {
  return (
    isRecord(value) &&
    typeof value.pageUrl === 'string' &&
    isArray(value.content, (item) => isRawContentItem(item))
  )
}
function isContentOverviewItem(value: unknown): value is ContentOverviewItem {
  return (
    isRecord(value) &&
    typeof value.id === 'string' &&
    typeof value.pageUrl === 'string' &&
    typeof value.contentType === 'string' &&
    typeof value.contentHtmlTag === 'string' &&
    isJsonValue(value.contentDisplay) &&
    (typeof value.disclosureType === 'string' || value.disclosureType === null) &&
    (typeof value.configurationRef === 'string' || value.configurationRef === null) &&
    (typeof value.configurationName === 'string' || value.configurationName === null) &&
    (typeof value.isDisclosed === 'boolean' || value.isDisclosed === null) &&
    isArray(value.issues, (item) => isContentOverviewIssue(item))
  )
}
function isContentOverviewPageUrlOption(value: unknown): value is ContentOverviewPageUrlOption {
  return (
    isRecord(value) &&
    typeof value.pageUrl === 'string' &&
    typeof value.contentCount === 'number' &&
    Number.isFinite(value.contentCount)
  )
}
function isRawRenderScriptStatus(value: unknown): value is RawRenderScriptStatus {
  return (
    isRecord(value) &&
    typeof value.fileName === 'string' &&
    typeof value.requiredVersion === 'string' &&
    (typeof value.cachedVersion === 'string' || value.cachedVersion === null) &&
    typeof value.lastFetchOk === 'boolean' &&
    (typeof value.lastFetchErrorMessage === 'string' || value.lastFetchErrorMessage === null) &&
    (typeof value.lastFetchAt === 'string' || value.lastFetchAt === null)
  )
}
function isPushReceivedLogEntry(value: unknown): value is PushReceivedLogEntry {
  return (
    isRecord(value) &&
    typeof value.id === 'number' &&
    Number.isFinite(value.id) &&
    typeof value.receivedAt === 'string' &&
    typeof value.instruction === 'string' &&
    (typeof value.ref === 'string' || value.ref === null) &&
    typeof value.appliedSuccessfully === 'boolean' &&
    (typeof value.errorMessage === 'string' || value.errorMessage === null)
  )
}
function isRawIssue(value: unknown): value is RawIssue {
  return (
    isRecord(value) &&
    ((typeof value.id === 'number' && Number.isFinite(value.id)) || value.id === null) &&
    typeof value.reason === 'string' &&
    typeof value.impact === 'string' &&
    typeof value.message === 'string' &&
    (typeof value.detectedAt === 'string' || value.detectedAt === null)
  )
}
function isRawContentItem(value: unknown): value is RawContentItem {
  return (
    isRecord(value) &&
    typeof value.contentId === 'string' &&
    typeof value.contentType === 'string' &&
    typeof value.contentHtmlTag === 'string' &&
    isJsonValue(value.contentDisplay) &&
    (typeof value.disclosureType === 'string' || value.disclosureType === null) &&
    (typeof value.configurationRef === 'string' || value.configurationRef === null) &&
    (typeof value.shouldBeDisclosed === 'boolean' || value.shouldBeDisclosed === null) &&
    isArray(value.issues, (item) => isRawIssue(item))
  )
}
function isContentOverviewIssue(value: unknown): value is ContentOverviewIssue {
  return isRawIssue(value)
}
async function requestAdminUiBridge<TResponse>(
  path: string,
  validate: (value: unknown) => value is TResponse,
  init: RequestInit,
): Promise<TResponse> {
  const config = loadVeratagAdminConfig()
  const response = await fetch(`${config.restApiBaseUrl}${path}`, {
    ...init,
    credentials: 'same-origin',
    redirect: 'error',
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${config.auth.accessToken}`,
    },
  })
  const responseData: unknown = await response.json()
  if (!response.ok) {
    if (!isRecord(responseData) || typeof responseData.message !== 'string') {
      throw new InvalidAdminResponseError(path)
    }
    throw new Error(responseData.message)
  }
  if (!validate(responseData)) throw new InvalidAdminResponseError(path)
  return responseData
}

export async function loadAdminSettings(): Promise<SettingsResponse> {
  const response = await requestAdminUiBridge('settings', isSettingsResponse, { method: 'GET' })
  dispatchSettingsUpdatedEvent(response)
  return response
}

export async function updateAdminSettings(
  payload: SettingsUpdatePayload,
): Promise<SettingsResponse> {
  const response = await requestAdminUiBridge('settings', isSettingsResponse, {
    body: JSON.stringify(payload),
    method: 'POST',
  })
  dispatchSettingsUpdatedEvent(response)
  return response
}

export async function updateVisitorDisclosureLanguageSettings(
  preferredMode: ChannelVisitorDisclosureLanguageMode,
  fallbackLanguageBcp47: SupportedDisclosureLanguage,
): Promise<ChannelVisitorDisclosureLanguageSettings> {
  return requestAdminUiBridge(
    'visitor-disclosure-language-settings',
    isChannelVisitorDisclosureLanguageSettings,
    {
      body: JSON.stringify({ preferredMode, fallbackLanguageBcp47 }),
      method: 'PUT',
    },
  )
}

/** Runs the host's one-click setup action and returns the refreshed checklist. */
export async function runHostSetup(): Promise<HostSetupStatus> {
  return requestAdminUiBridge('host-setup', isHostSetupStatus, {
    body: JSON.stringify({}),
    method: 'POST',
  })
}

export async function loadVerificationFile(): Promise<{ verificationFile: VerificationFileState }> {
  return requestAdminUiBridge('verification-file', isVerificationResponse, { method: 'GET' })
}
export async function configureVerificationFile(
  verificationFileToken: string,
): Promise<{ verificationFile: VerificationFileState }> {
  return requestAdminUiBridge('verification-file', isVerificationResponse, {
    body: JSON.stringify({ verificationFileToken }),
    method: 'POST',
  })
}
export async function removeVerificationFile(): Promise<{
  verificationFile: VerificationFileState
}> {
  return requestAdminUiBridge('verification-file', isVerificationResponse, { method: 'DELETE' })
}

export async function runPullSynchronization(): Promise<PullSynchronizationRunResponse> {
  return requestAdminUiBridge('pull-synchronization/run', isPullSynchronizationRunResponse, {
    body: JSON.stringify({}),
    method: 'POST',
  })
}
export async function loadPullSynchronizationStatus(): Promise<PullSynchronizationStatusResponse> {
  return requestAdminUiBridge('pull-synchronization/status', isPullSynchronizationStatusResponse, {
    method: 'GET',
  })
}
export async function loadRawDisclosures(): Promise<RawDisclosuresResponse> {
  return requestAdminUiBridge('raw-disclosures', isRawDisclosuresResponse, { method: 'GET' })
}

function buildContentOverviewQueryString(query: ContentOverviewQuery): string {
  const params = new URLSearchParams()
  if (query.searchText.trim() !== '') params.set('searchText', query.searchText.trim())
  for (const contentType of query.contentTypes) params.append('contentType[]', contentType)
  for (const disclosureType of query.disclosureTypes)
    params.append('disclosureType[]', disclosureType)
  for (const pageUrl of query.pageUrls) params.append('pageUrl[]', pageUrl)
  if (query.isDisclosed !== null) params.set('isDisclosed', String(query.isDisclosed))
  for (const issueImpact of query.issueImpacts) params.append('issueImpact[]', issueImpact)
  if (query.sortBy !== null) {
    params.set('sortBy', query.sortBy)
    params.set('sortDir', query.sortDir)
  }
  params.set('pageNumber', String(query.pageNumber))
  params.set('pageSize', String(query.pageSize))
  return params.toString()
}

export async function loadContentOverviewPage(
  query: ContentOverviewQuery,
): Promise<ContentOverviewPage> {
  return requestAdminUiBridge(
    `content-overview?${buildContentOverviewQueryString(query)}`,
    isContentOverviewPage,
    {
      method: 'GET',
    },
  )
}

export async function loadContentOverviewPageUrls(): Promise<{
  pageUrls: ContentOverviewPageUrlOption[]
}> {
  return requestAdminUiBridge('content-overview/page-urls', isPageUrlsResponse, { method: 'GET' })
}

export async function loadRenderScriptSyncStatus(): Promise<RenderScriptSyncStatusResponse> {
  return requestAdminUiBridge('render-script-sync/status', isRenderScriptSyncStatusResponse, {
    method: 'GET',
  })
}
export async function runRenderScriptSync(): Promise<RenderScriptSyncStatusResponse> {
  return requestAdminUiBridge('render-script-sync/pull', isRenderScriptSyncStatusResponse, {
    body: JSON.stringify({}),
    method: 'POST',
  })
}

export async function loadPushApiStatus(): Promise<PushApiStatus> {
  return requestAdminUiBridge('push-api', isPushApiStatus, { method: 'GET' })
}
export async function configurePushApi(): Promise<PushApiStatus> {
  return requestAdminUiBridge('push-api', isPushApiStatus, {
    body: JSON.stringify({}),
    method: 'PUT',
  })
}
export async function setPushApiEnabled(enabled: boolean): Promise<PushApiStatus> {
  return requestAdminUiBridge('push-api/enabled', isPushApiStatus, {
    body: JSON.stringify({ enabled }),
    method: 'PATCH',
  })
}
export async function removePushApi(): Promise<PushApiStatus> {
  return requestAdminUiBridge('push-api', isPushApiStatus, { method: 'DELETE' })
}

export type UnregisterFromChannelResult = {
  ok: boolean
  backendRemovalWarning: string | null
}

/**
 * Tells the backend to remove this channel's push API configuration, then
 * resets this integration's own local state back to exactly how it was on a
 * fresh install — same local reset an authenticated CHANNEL_DELETE push
 * from the backend would trigger. After this resolves, every other
 * settings/status value this admin UI holds is stale and the page should
 * reload or re-fetch everything from scratch.
 */
export async function unregisterFromChannel(): Promise<UnregisterFromChannelResult> {
  return requestAdminUiBridge('unregister-from-channel', isUnregisterFromChannelResult, {
    body: JSON.stringify({}),
    method: 'POST',
  })
}
export async function loadPushReceivedLogPage(
  pageNumber: number,
  pageSize: number,
): Promise<PushReceivedLogPage> {
  return requestAdminUiBridge(
    `push-api/recent?pageNumber=${encodeURIComponent(String(pageNumber))}&pageSize=${encodeURIComponent(String(pageSize))}`,
    isPushReceivedLogPage,
    { method: 'GET' },
  )
}
export async function loadPushReceivedLog(limit = 50): Promise<PushReceivedLogEntry[]> {
  const page = await loadPushReceivedLogPage(1, limit)
  return page.content
}

export { EMPTY_PUSH_API_STATUS, EMPTY_PULL_SYNCHRONIZATION_STATUS }
export type {
  PullSynchronizationStatusResponse,
  PushApiStatus,
  PushReceivedLogEntry,
  RawChannelPaths,
  RawConfigurationEntry,
  RawContentItem,
  RawDisclosuresResponse,
  RawEmbeddedPushApiStatus,
  RawIssue,
  RawPage,
  RawPlacementEntry,
  RawRenderScriptStatus,
  RawTextTemplateEntry,
  RenderScriptSyncStatusResponse,
  SettingsResponse,
  PullSynchronizationRunResponse,
  PullSynchronizationAttemptStatus,
  VerificationFileState,
}
