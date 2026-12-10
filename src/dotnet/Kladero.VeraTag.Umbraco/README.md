# vera[tag] for Umbraco

![vera[tag] for Umbraco](https://raw.githubusercontent.com/kladero-official/veratag-umbraco-package/main/docs/images/veratag-umbraco-banner.png)

The official **vera[tag] package for Umbraco** by **Kladero GmbH**. It synchronizes disclosure data from the [vera[tag] platform](https://vera-tag.com), adds a **vera[tag]** section to the Umbraco backoffice, and delivers language-aware AI content disclosures to your visitors.

## Features

- Pull synchronization when the API key is saved, on request, and every 45 minutes through an Umbraco background job.
- Optional authenticated push synchronization.
- Language-aware disclosures, following the page language or the visitor's browser languages, with a configured fallback.
- Render scripts cached locally and served from your own site.
- Backoffice pages for the connection, synchronized content, synchronization status and settings.

## Requirements

- Umbraco CMS 17.7.1 and .NET 10
- A working HTTPS site, outbound HTTPS, persistent storage and a continuously running application
- A backoffice user in the **Administrators** group
- A vera[tag] account, an Umbraco-enabled channel and its API key

## Installation

From your web project directory:

```bash
dotnet add package Kladero.VeraTag.Umbraco
```

Then build and restart your site. On the first start the package creates its database tables, grants the **vera[tag]** section to the Administrators group, and registers its endpoints and background jobs.

## Setup

1. Give the application write access to `App_Data/veratag/`, and keep that directory and your ASP.NET Core data-protection keys across deployments. Stored credentials cannot be read without those keys.
2. Open the **vera[tag]** section in the backoffice.
3. Complete domain verification under **Settings**, as described by the vera[tag] platform.
4. Save the API key of your channel. This starts the first synchronization.
5. Optionally enable push synchronization. Proxies in front of your site must pass the `Authorization` header on unchanged.

Before you uninstall the package, use **Remove connection** under **Settings**: removing the NuGet package alone keeps its stored data.

## Links

- [Documentation and source](https://github.com/kladero-official/veratag-umbraco-package)
- [Changelog](https://github.com/kladero-official/veratag-umbraco-package/blob/main/docs/CHANGELOG.md)
- [Report an issue](https://github.com/kladero-official/veratag-umbraco-package/issues)

Please report suspected security vulnerabilities privately through [kladero.com](https://kladero.com), and never include API keys or other credentials in public reports.

## License

GPL-2.0-or-later. The package contains the files `LICENSE`, `TRADEMARKS.md` and `THIRD_PARTY_NOTICES.txt`.
