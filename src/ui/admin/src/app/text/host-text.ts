export type VeratagUiText = Readonly<{
  documentTitle: string
  contentOverviewIntroduction: string
  contentOverviewCount: string
  rendererStorageIntroduction: string
  rendererStorageTableDescription: string
  debugCurrentHostTimeLabel: string
  generalChannelOverview: string
  setupRequiredIntroduction: string
  welcomeIntroduction: string
  welcomeHowItWorksTitle: string
  welcomeSyncDescription: string
  welcomeFrontendDescription: string
  mockPushEndpointExplanation: string
  pullKeyExplanation: string
  pullRequiredExplanation: string
  pullAfterSaveExplanation: string
  pushKeyExplanation: string
  pushEndpointExplanation: string
  removeConfirmText: string
  removeSuccessText: string
  removeWarningText: string
  removeErrorText: string
  removeIntroduction: string
  removeLocalDeletionText: string
  removePlatformNote: string
  verificationPeriodicText: string
  verificationIntroduction: string
  verificationAutoHostText: string
  verificationAccessReminder: string
  languageSitePreferredText: string
  languageFallbackText: string
  syncPullIntroduction: string
  syncPullKeyRequiredText: string
  syncPullNextRunText: string
  syncPushIntroduction: string
  hostSetupTitle: string
  hostSetupActionLabel: string
  hostCacheWritableLabel: string
  hostCacheWritableDetail: string
  hostBackgroundLabel: string
  hostBackgroundDetail: string
}>

export const HOST_TEXT = {
  documentTitle: 'vera[tag] Umbraco | Kladero',
  contentOverviewIntroduction:
    'The local vera[tag] package stores the content items and disclosure configurations registered for this site. Pull and push synchronization keep these records up to date.',
  contentOverviewCount:
    'This Umbraco site currently stores {count} content items. Last synchronized: {date}.',
  rendererStorageIntroduction:
    "The vera[tag] package also stores locally the rendering engine required to display disclosures in visitors' browsers.",
  rendererStorageTableDescription:
    'The table below shows the rendering engines cached for this Umbraco site.',
  debugCurrentHostTimeLabel: 'Current Umbraco server time',
  generalChannelOverview:
    'These are the channel details registered on the vera[tag] platform for this Umbraco site.',
  setupRequiredIntroduction:
    'The vera[tag] package is not connected because no Pull Synchronization API Key has been configured. Follow the vera[tag] dashboard instructions, then enter the key in Settings.',
  welcomeIntroduction:
    'Welcome aboard! The vera[tag] Umbraco package connects this site to the vera[tag] platform to display language-aware AI content disclosures.',
  welcomeHowItWorksTitle: 'How the vera[tag] Umbraco package works',
  welcomeSyncDescription:
    'Once connected to the corresponding channel, the package pulls disclosures periodically or receives immediate authenticated changes when push synchronization is enabled.',
  welcomeFrontendDescription:
    'When someone visits an eligible page, the package provides applicable disclosures in the selected site or visitor language.',
  mockPushEndpointExplanation:
    'Development mock responses come from the local fixture directory. Incoming pushes continue to use the actual Umbraco-hosted endpoint and generated bearer-secret authentication.',
  pullKeyExplanation:
    'The Pull Synchronization API Key belongs to a vera[tag] channel and lets this Umbraco package securely retrieve channel data after domain verification.',
  pullRequiredExplanation:
    "A Pull Synchronization API Key is required because pull synchronization is this package's default method for retrieving channel data.",
  pullAfterSaveExplanation:
    'After saving the Pull Synchronization API Key, the vera[tag] package immediately retrieves data and subsequently synchronizes every 45 minutes while the Umbraco host is running.',
  pushKeyExplanation:
    'The Push Synchronization API Key belongs to this vera[tag] Umbraco package installation and authorizes the vera[tag] platform to send changes to it.',
  pushEndpointExplanation:
    'The vera[tag] platform pushes data to this Umbraco site at the URL below and authenticates each request with the generated Push Synchronization API Key.',
  removeConfirmText:
    'Remove the connection and push synchronization configuration and permanently delete locally stored vera[tag] disclosures and credentials on this Umbraco site? This cannot be undone. Other channel data on the vera[tag] platform is not deleted.',
  removeSuccessText:
    'The connection and the platform push synchronization configuration have been removed from this vera[tag] Umbraco package.',
  removeWarningText:
    'The connection was removed locally, but the vera[tag] platform could not confirm push configuration removal: {reason}. You may need to remove it in the vera[tag] dashboard.',
  removeErrorText: 'Unable to remove the vera[tag] Umbraco package connection.',
  removeIntroduction:
    'Remove the connection between this vera[tag] Umbraco package and the vera[tag] platform, including its push synchronization configuration.',
  removeLocalDeletionText:
    'All disclosures, credentials and associated records stored by the package on this Umbraco site will be deleted, returning it to its initial state.',
  removePlatformNote:
    'Except for the push configuration, channel data on the vera[tag] platform is retained. To reconnect this Umbraco site, configure a new Pull Synchronization API Key.',
  verificationPeriodicText:
    'The vera[tag] platform periodically retrieves the verification token to confirm that you still administer this Umbraco site.',
  verificationIntroduction:
    'To connect this Umbraco site to the vera[tag] platform, the platform must first verify administrative control of the configured site URL.',
  verificationAutoHostText:
    'Enter the verification token below and this Umbraco package will serve the verification text at the required /.well-known/ URL. You do not need to create a server file.',
  verificationAccessReminder:
    'Keep the verification URL reachable: the vera[tag] platform periodically checks continued administrative access to this Umbraco site.',
  languageSitePreferredText:
    "Site-preferred: Show disclosures in the current Umbraco page's language.",
  languageFallbackText:
    'For site-preferred mode, use the configured fallback language when the selected Umbraco page language lacks a usable translation.',
  syncPullIntroduction:
    'This vera[tag] Umbraco package retrieves and stores channel disclosures from the vera[tag] platform using the Pull Synchronization API Key.',
  syncPullKeyRequiredText:
    'A Pull Synchronization API Key is required to synchronize this Umbraco site with the vera[tag] platform. Configure it in Settings.',
  syncPullNextRunText:
    'The next scheduled pull for this vera[tag] Umbraco package is {date}. A manual pull can be started here.',
  syncPushIntroduction:
    'When enabled, the vera[tag] platform sends live changes to this Umbraco package and updates its local disclosure database.',
  hostSetupTitle: 'Extension setup',
  hostSetupActionLabel: 'Recheck environment',
  hostCacheWritableLabel: 'Renderer cache is writable',
  hostCacheWritableDetail:
    'The Umbraco process must be able to write App_Data/veratag/render-scripts.',
  hostBackgroundLabel: 'Scheduled synchronization host is running',
  hostBackgroundDetail:
    'Keep the Umbraco application running so both recurring 45-minute jobs execute.',
} satisfies VeratagUiText
