# Email Protection for Orchard Core

Protects email addresses published on an [Orchard Core](https://orchardcore.net/) 3.0.2 (.NET 10) website from being harvested by spam bots. The stored content does not change; addresses are protected when the page is rendered.

## Two protection modes

- **Obfuscation:** the address is encoded in the page and JavaScript turns it into a `mailto:` link. The visitor does not have to do anything.
- **Reveal on click:** the page contains only an encrypted token. The server returns the address after the visitor clicks, with a rate limit per IP address.

No website-side protection is unbreakable. See [what each mode stops](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/README.md#protection-level) and [where the module does not protect](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/README.md#where-the-module-does-not-protect).

## Features

- Automatic detection of addresses in page content, links, attributes, the page title and meta tags
- Optional removal of addresses from structured data (JSON-LD)
- Razor helpers for protected addresses in templates
- Parts of a page can be excluded with the `data-no-email-protection` attribute
- Czech translation available

## Installation

1. Add the package to your Orchard Core web project:

   ```shell
   dotnet add package PatrikVolka.OrchardCore.EmailProtection
   ```

2. Run the website and enable **Email Protection** in **Tools → Features**.
3. Open **Settings → Security → Email Protection → Protection settings**, turn on **Automatically detect emails in content** and choose the protection mode.

The theme layout must render the `Stylesheet` and `FootScript` resources. Without them, visitors see only the alternative text or a non-working button.

If the website runs behind a reverse proxy and uses *Reveal on click*, configure forwarded headers. Otherwise all visitors share one rate limit.

For the Czech translation, copy [PV.EmailProtectionModule.cs.po](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/Localization/cs/PV.EmailProtectionModule.cs.po) to `Localization/cs/` of your web project.

## Documentation

- Module page: [English](https://patrik-volka.cz/en/portfolio/email-protection-module), [Czech](https://patrik-volka.cz/portfolio-produktu/email-protection-module)
- Source code: [PV.EmailProtectionModule on GitHub](https://github.com/patrikvolka/PV.EmailProtectionModule)
- Administrator guide: [English](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/GUIDE.md), [Czech](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/NAVOD.md)
- Developer documentation: [English](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/README.md), [Czech](https://github.com/patrikvolka/PV.EmailProtectionModule/blob/main/README.cs.md)
- [Report an issue](https://github.com/patrikvolka/PV.EmailProtectionModule/issues)

The module ID in Orchard Core is `PV.EmailProtectionModule`. The first three numbers of the package version match the Orchard Core version. The fourth is the package revision.

License: MIT. The module is free, including commercial use, and needs no license key.
