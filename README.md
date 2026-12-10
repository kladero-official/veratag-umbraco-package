<div align="center">
  <a href="https://vera-tag.com">
    <img src="docs/images/vera-tag-wordmark.svg" alt="vera[tag]" width="250">
  </a>

  <h1>AI content disclosures, seamlessly connected to Umbraco.</h1>

  <p>
    The official <strong>vera[tag] package for Umbraco</strong> by <strong>Kladero GmbH</strong>.<br>
    Synchronize disclosure data from vera[tag], manage your integration in the Umbraco backoffice,
    and deliver language-aware AI content disclosures to your visitors.
  </p>

  <p>
    <a href="https://vera-tag.com"><strong>Explore vera[tag]</strong></a>
    &nbsp;·&nbsp;
    <a href="#getting-started"><strong>Get started</strong></a>
    &nbsp;·&nbsp;
    <a href="#build-from-source"><strong>Build from source</strong></a>
    &nbsp;·&nbsp;
    <a href="#how-it-works"><strong>How it works</strong></a>
  </p>

  <p>
    <img alt="Release 1.0.0" src="https://img.shields.io/badge/release-1.0.0-0066FF?style=flat-square">
    <img alt="Umbraco 17.7.1" src="https://img.shields.io/badge/Umbraco-17.7.1-3544B1?style=flat-square&logo=umbraco&logoColor=white">
    <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white">
    <img alt="License GPL version 2 or later" src="https://img.shields.io/badge/license-GPLv2%2B-002255?style=flat-square">
    <img alt="Source available" src="https://img.shields.io/badge/source-available-10B981?style=flat-square">
  </p>
</div>

![vera[tag] for Umbraco — product overview](docs/images/veratag-umbraco-banner.png)

> **Disclosure data belongs in one place.** Manage your AI content disclosures in the vera[tag] platform; let the Umbraco package take care of synchronization and delivery on your site.

---

## At a glance

| Capability | Description |
| :-- | :-- |
| **Centralized disclosure management** | Connect an Umbraco site to its corresponding vera[tag] channel. |
| **Automatic synchronization** | Fetch current disclosure data every 45 minutes through an Umbraco background job. No cron setup is needed. |
| **Optional push updates** | Receive authenticated changes from vera[tag] without waiting for the next scheduled pull. |
| **Language-aware delivery** | Use the page's language or the visitor's preferred languages, according to the configured mode and available disclosure translations. |
| **Content visibility** | Review synchronized content, disclosure-related issues and render-script status. |
| **Native backoffice section** | A **vera[tag]** section with its own pages and a setup checklist. |

### Explore the admin experience

<table>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/umbraco-general.png" alt="vera[tag] General page showing the channel and connection overview" width="100%"><br>
      <strong>01 — General</strong><br>
      <sub>Connection overview, channel information, and synchronization status.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/umbraco-content.png" alt="vera[tag] Content page with synchronized content and disclosure information" width="100%"><br>
      <strong>02 — Content</strong><br>
      <sub>Content overview, disclosure status, and render-script information.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <img src="docs/images/umbraco-synchronization.png" alt="vera[tag] Synchronization page showing pull and push activity" width="100%"><br>
      <strong>03 — Synchronization</strong><br>
      <sub>Latest pull and push activity, with status and diagnostics.</sub>
    </td>
    <td width="50%" valign="top">
      <img src="docs/images/umbraco-settings.png" alt="vera[tag] Settings page with package configuration" width="100%"><br>
      <strong>04 — Settings</strong><br>
      <sub>API connection, domain verification, optional push, language preferences, and setup status.</sub>
    </td>
  </tr>
</table>

---

## Getting started

### Requirements

| For an Umbraco installation | Requirement |
| :-- | :-- |
| **Umbraco CMS** | **17.7.1** |
| **.NET** | **10** |
| **Database** | Tested with SQLite |
| **Server** | A working HTTPS site, outbound HTTPS, a continuously running application, and persistent storage |
| **Backoffice account** | A member of the **Administrators** user group |
| **vera[tag]** | A vera[tag] account, an Umbraco-enabled channel, and an API key |
| **Channel verification** | Follow the domain-verification instructions in the vera[tag] platform |

An installed site does not need Node.js.

### 1. Install the package

The release ZIP `veratag-umbraco-package-1.0.0.zip` contains the NuGet package in `artifacts/`. The package includes the backoffice files.

1. Extract the ZIP to a folder that stays available to your builds, for example `packages/veratag/` next to your web project.
2. Register `artifacts/` as a package source and add the package, from your web project directory:

   ```bash
   dotnet nuget add source /absolute/path/to/packages/veratag/artifacts --name veratag
   dotnet add package Kladero.VeraTag.Umbraco --version 1.0.0
   ```

3. Build, publish and restart your site as usual.

On the first start the package creates its database tables, grants the **vera[tag]** section to the Administrators group, and registers its endpoints and background jobs. Your `Program.cs` needs the usual Umbraco `.AddComposers()` call.

### 2. Prepare the server (one-time)

| Step | Automatic? | What to do |
| :-- | :-- | :-- |
| Database tables and section access | **On first start** | Nothing. |
| Scheduled synchronization | **Automatic** | Keep the application running; see below. |
| Renderer directory | **Manual** | The application needs write access to `App_Data/veratag/`. |
| Persistent storage | **Manual** | Keep `App_Data/veratag/` and the data-protection keys across deployments. |
| `Authorization` header for push | **Manual** | Only needed for push. See [step 4](#4-choose-your-synchronization-setup). |
| Page caching | **Manual** | Do not serve disclosed pages from a proxy or CDN cache that ignores updates or the visitor's language. |

**Data-protection keys.** The package stores credentials encrypted with the ASP.NET Core data-protection keys of your site. If those keys are lost, the stored credentials cannot be read again. On containers and other hosts without a lasting user profile, persist them explicitly in `Program.cs`:

```csharp
using Microsoft.AspNetCore.DataProtection;

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/path/to/persistent/keys"));
```

**Continuous hosting.** The background jobs run inside your application. Configure your host so that the application is not shut down when idle, for example with **Always On** or the equivalent setting of your platform.

### 3. Connect your vera[tag] channel

1. Open the **vera[tag]** section in the Umbraco backoffice.
2. Follow the connection instructions in the [vera[tag] platform](https://vera-tag.com) to obtain the API key for your channel.
3. Complete domain verification under **Settings** as instructed by the platform.
4. Save the API key under **Settings**. Saving a changed key starts the first pull synchronization.
5. Check **General** or **Synchronization** to confirm that the first pull succeeded.

The **Extension setup** panel in **Settings** reports the current state:

| Check | Turns to *Done* when |
| :-- | :-- |
| **Renderer cache directory writable** | The application can write to its renderer cache. |
| **Continuous background hosting** | A background job ran within the last three minutes. Allow about a minute after a restart. |

Persistent storage and header forwarding cannot be detected from inside the application, so they are not listed there; check them as described in [step 2](#2-prepare-the-server-one-time) and [step 4](#4-choose-your-synchronization-setup).

### 4. Choose your synchronization setup

**Pull synchronization is the standard connection mechanism.** It runs when you save the API key, when you start it manually in the backoffice, and every 45 minutes while the application is running.

For more immediate updates, you can **optionally configure push synchronization** in Settings. The package generates the push credential and registers your receiving address with the platform. The address, `/veratag/v1/push-api/receive`, must use HTTPS, be reachable from the platform, and not redirect.

<details>
<summary><strong>Push returns 401 Unauthorized? The <code>Authorization</code> header must reach the application</strong></summary>

The platform authenticates each push with `Authorization: Bearer <secret>`. Make sure that reverse proxies, firewalls and CDNs in front of your site pass this header on unchanged and never cache push responses.

Behind a proxy that terminates HTTPS, configure forwarded headers for a proxy you trust (for example with `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`), so that your site knows its public `https` address.

</details>

### 5. Choose the disclosure language

After the first successful synchronization, **Settings** offers the visitor disclosure language:

- **Visitor-preferred:** follow the languages of the visitor's browser.
- **Site-preferred:** use the language of the current page.

In both cases the configured fallback language is used when no suitable translation is available. A disclosure is shown only when its texts are complete in the fallback language.

### 6. Review the result

Use the **Content** page to review synchronized content and disclosure state. On your site, the package supplies the disclosure data registered for a page's address, and the vera[tag] render script draws the disclosures for visitors.

![Example of a vera[tag] disclosure displayed on an Umbraco site](docs/images/umbraco-frontend.png)

If nothing appears, check on the **Content** page that the page URL matches, including `https` and the host name, and that the render script was fetched successfully. To inspect the result in the page source, look for the `application/json` element with the id `disclosure-data` in `<head>` and the render script before `</body>`.

---

## How it works

The package connects your site to the matching vera[tag] channel. Disclosure information is managed in the vera[tag] platform, synchronized into your database, and used to render the relevant disclosures for visitors.

```mermaid
flowchart TD
    A["vera[tag] platform<br/>Channel & disclosure configuration"]
    B["Scheduled pull<br/>Umbraco → vera[tag]"]
    C["Optional authenticated push<br/>vera[tag] → Umbraco"]
    D["Umbraco package<br/>Disclosure records in your database"]
    E["Page request<br/>Match address & language"]
    F["Frontend renderer<br/>Visitor-facing disclosures"]

    A --> B
    A --> C
    B --> D
    C --> D
    D --> E
    E --> F

    classDef platform fill:#002255,color:#fff,stroke:#002255;
    classDef process fill:#F0F6FF,color:#002255,stroke:#99C2FF;
    classDef output fill:#0066FF,color:#fff,stroke:#0066FF;
    class A platform;
    class B,C,D,E process;
    class F output;
```

**Behind the scenes:**

1. **Connect** — An administrator configures domain verification and saves the channel API key.
2. **Synchronize** — A background job fetches disclosure data when it is due; an optional authenticated push endpoint accepts platform-originated changes.
3. **Store** — The package keeps disclosure and synchronization records in its own database tables.
4. **Resolve** — The package's middleware selects the disclosure data for the page address and determines the language according to the configured mode.
5. **Render** — It adds the disclosure data to `<head>` and, before `</body>`, the render script, which is served from your own site.

Only successful, uncompressed HTML responses to `GET` requests with matching disclosures are changed; backoffice requests are left alone. A page must be a complete HTML document with one `</head>` and one `</body>`. Changed pages are sent with `Cache-Control: private, no-store`.

**Removing the connection** under **Settings** asks the platform to remove the push configuration, then deletes the locally stored disclosures, credentials, settings and render scripts. If the platform cannot confirm the removal, the backoffice tells you. Removing the NuGet package keeps its stored data, so remove the connection **before** you uninstall.

For further implementation detail, inspect [`src/dotnet/Kladero.VeraTag.Umbraco/Features/`](src/dotnet/Kladero.VeraTag.Umbraco/Features/).

---

## Built for transparency

This repository contains the **readable C# implementation**, the **React/TypeScript admin UI source**, the **backoffice files**, the **prebuilt NuGet package**, the **public release builder**, and **version-locked npm and NuGet dependency graphs**.

| What you can inspect | Where |
| :-- | :-- |
| API controllers and authorization | [`Api/`](src/dotnet/Kladero.VeraTag.Umbraco/Api/) |
| Synchronization, background jobs and page output | [`Features/`](src/dotnet/Kladero.VeraTag.Umbraco/Features/) |
| Persistence, migrations and credential protection | [`Storage/`](src/dotnet/Kladero.VeraTag.Umbraco/Storage/) · [`Settings/`](src/dotnet/Kladero.VeraTag.Umbraco/Settings/) |
| Communication with vera[tag] and payload decoding | [`Backend/`](src/dotnet/Kladero.VeraTag.Umbraco/Backend/) · [`Decoding/`](src/dotnet/Kladero.VeraTag.Umbraco/Decoding/) |
| Backoffice manifest and files | [`App_Plugins/VeraTag/`](App_Plugins/VeraTag/) |
| React admin UI and styles | [`src/ui/admin/`](src/ui/admin/) |
| Prebuilt NuGet package | [`artifacts/`](artifacts/) |
| Public, standalone ZIP builder | [`scripts/build-zip-release.mjs`](scripts/build-zip-release.mjs) |
| Third-party dependencies and licenses | [`package-lock.json`](package-lock.json) · [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) |

### Security and service boundaries

- The package communicates with the vera[tag] backend over **HTTPS**, only with the fixed service addresses built into the release, and does not follow redirects.
- The API key and the push credential are stored **encrypted** with the data-protection keys of your site. Protect those keys, your database and their backups.
- Administration requests require a signed-in backoffice user in the **Administrators** group. The push receiver uses a separate credential check and an explicit enable switch.
- The package can serve a **publicly reachable verification file** so the platform can verify continued site control.
- Render scripts are checked before they are cached under `App_Data/veratag/render-scripts/`, and are served from your own site only while their content hash matches.
- An active connection requires the external vera[tag] service. It is **not** a standalone disclosure-management platform.

> **Handling credentials:** Never put real API keys, push secrets, verification tokens, or personal information in screenshots, GitHub issues, pull requests, or example configuration files.

Before deploying, also review the applicable vera[tag] service terms and privacy documentation provided by Kladero GmbH.

---

## Build from source

Want to verify the public source or create your own release ZIP? The repository includes everything needed for the **public release build**.

### Prerequisites

- **Node.js 22.12 or newer**, with npm
- An internet connection for the initial npm dependency installation

The ZIP build needs neither the .NET SDK nor Docker. It packages the NuGet package shipped in `artifacts/` unchanged, after checking that its backoffice files match `App_Plugins/`.

### Build commands

```bash
# Install the exact dependencies from package-lock.json
npm ci

# Optional: lint and compile the React/TypeScript admin UI
npm run lint:ui
npm run build:ui

# Create the release ZIP
npm run zip:release
```

**Output**

```text
dist/
└── veratag-umbraco-package-<version>.zip
```

<details>
<summary><strong>What's inside the generated ZIP?</strong></summary>

```text
artifacts/
└── Kladero.VeraTag.Umbraco.<version>.nupkg   # Add this to your site
LICENSE
TRADEMARKS.md
THIRD_PARTY_NOTICES.txt
```

</details>

<details>
<summary><strong>How reproducible is the release build?</strong></summary>

- `npm ci` installs dependency versions locked in `package-lock.json`.
- The Node.js ZIP writer uses a fixed entry order and fixed timestamps.
- The NuGet package is taken as shipped. Compiling the C# source yourself needs the .NET SDK declared in `global.json` and is not part of this command.

</details>

### Repository map

```text
.
├── App_Plugins/VeraTag/                  # Backoffice manifest, host and compiled resources
├── artifacts/                            # Prebuilt NuGet package
├── assets/                               # Brand assets, icons and fonts
├── docs/                                 # Changelog and README images
├── scripts/                              # Standalone public release builder
├── src/
│   ├── dotnet/Kladero.VeraTag.Umbraco/   # Package implementation (C#)
│   └── ui/admin/                         # React + TypeScript + Vite
├── global.json                           # .NET SDK version
├── package.json                          # Build scripts and package version
├── package-lock.json                     # Locked npm dependency graph
├── LICENSE
├── TRADEMARKS.md
└── THIRD_PARTY_NOTICES.txt
```

---

## FAQ

<details>
<summary><strong>Is a vera[tag] account required?</strong></summary>

Yes. The package connects an Umbraco site to a channel on the external vera[tag] platform. You need the relevant channel and API key to synchronize disclosures.

</details>

<details>
<summary><strong>Do I need to enable push synchronization?</strong></summary>

No. Pull synchronization runs independently. Push synchronization is an optional mechanism for receiving platform changes more directly.

</details>

<details>
<summary><strong>Do disclosures update automatically?</strong></summary>

Yes. The package pulls the disclosures every 45 minutes while your application is running. Push updates arrive between pulls, once push is enabled and configured.

</details>

<details>
<summary><strong>The vera[tag] section is missing in the backoffice. Why?</strong></summary>

Check that your user belongs to the **Administrators** group and that the application was rebuilt and restarted after installation. Your published site must contain `wwwroot/App_Plugins/VeraTag/umbraco-package.json`. Then reload the backoffice.

</details>

<details>
<summary><strong>Why are some disclosures not shown?</strong></summary>

A disclosure appears only when it is mapped to the current page address, has a usable configuration and render script, and its texts are complete in the fallback language. Responses that are already compressed when they reach the package are not changed. The **Content** page shows the state of each item.

</details>

<details>
<summary><strong>Does the package change my content?</strong></summary>

No. It adds disclosure data and the render script to the delivered HTML; your content, templates and views are not modified.

</details>

<details>
<summary><strong>Does my server need Node.js?</strong></summary>

No. The backoffice files ship already compiled, and the package is installed through NuGet. Node.js is only needed to rebuild the public release.

</details>

<details>
<summary><strong>What happens if my package version is no longer supported?</strong></summary>

The admin UI checks compatibility with the vera[tag] backend. When the backend reports an unsupported version, the package shows an update-required screen instead of the normal pages.

</details>

---

## Contributing and reporting issues

Source transparency is an important part of vera[tag]. You can inspect the implementation, reproduce the release build, and use this repository to discuss code-level issues or potential improvements. Please [open an issue](https://github.com/kladero-official/veratag-umbraco-package/issues) for bug reports. See [`docs/CHANGELOG.md`](docs/CHANGELOG.md) for release notes.

For a useful report, include your Umbraco and .NET versions, the vera[tag] package version, the affected screen or feature, and steps to reproduce the problem. **Redact all credentials and personal data.**

**Security issues:** Please report suspected vulnerabilities privately to Kladero GmbH through the [official company website](https://kladero.com), rather than publicly disclosing exploit details in an issue.

## Licensing and trademarks

The package is published under the **GNU General Public License, version 2 or later**. See [`LICENSE`](LICENSE) for the complete license text. Umbraco CMS itself is a separate product with its own license.

Additional details:

- [`THIRD_PARTY_NOTICES.txt`](THIRD_PARTY_NOTICES.txt) lists relevant third-party components and their licenses.
- [`TRADEMARKS.md`](TRADEMARKS.md) explains the trademark and branding status of **vera[tag]** and **Kladero**.
- The package is an integration with the separately operated vera[tag] service. Publishing the package source does not mean that the service itself is part of this repository.

---

<div align="center">
  <img src="docs/images/vera-tag-wordmark.svg" alt="vera[tag]" width="155">
  <p><strong>Content transparency, connected.</strong></p>
  <p>
    Developed and maintained by <a href="https://kladero.com"><strong>Kladero GmbH</strong></a>.<br>
    <a href="https://vera-tag.com">vera-tag.com</a>
  </p>
</div>
