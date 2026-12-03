# Changelog

All notable changes to the vera[tag] package for Umbraco are documented in this file. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses [Semantic Versioning](https://semver.org/).

## [1.0.0] - 2026-12-02

Initial release of the vera[tag] package for Umbraco.

### Added

- A **vera[tag]** section in the Umbraco backoffice, for administrators, with General, Content, Synchronization and Settings pages.
- Domain verification through a public verification file served by the package.
- Pull synchronization when the API key is saved, on request, and every 45 minutes through an Umbraco background job.
- Optional authenticated push synchronization.
- Language-aware disclosures, following either the page language or the visitor's browser languages, with a configured fallback.
- A local, verified cache of the render scripts, served from your own site.
- An **Extension setup** panel that reports whether the renderer directory is writable and the background jobs are running.
- Removal of the connection, which deletes the locally stored disclosures, credentials, settings and render scripts.
- Credentials protected with the ASP.NET Core data-protection keys of your site.

It requires Umbraco CMS 17.7.1 and .NET 10. Other versions are not supported by this release. It has been tested with SQLite.
