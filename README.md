# PV Email Protection for Orchard Core

**English** · [Čeština](README.cs.md)

[![NuGet version](https://img.shields.io/nuget/v/PatrikVolka.OrchardCore.EmailProtection?label=NuGet)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection)
[![NuGet downloads](https://img.shields.io/nuget/dt/PatrikVolka.OrchardCore.EmailProtection?label=NuGet%20downloads)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**NuGet package:** [`PatrikVolka.OrchardCore.EmailProtection`](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection) · **Module page:** [patrik-volka.cz](https://patrik-volka.cz/en/portfolio/email-protection-module)

`PV.EmailProtectionModule` and `PatrikVolka.OrchardCore.EmailProtection` are the same module: the first is the project name and the Orchard Core feature ID, the second is the package ID on nuget.org, where the `PV.` prefix is reserved. The module is free under the MIT license and needs no license key.

An [Orchard Core](https://orchardcore.net) 3.0 module that protects email addresses published on your website from being harvested by spam bots. It offers two modes:

- **Obfuscation:** the address is encoded in the page and JavaScript turns it into a `mailto:` link in the browser. The visitor does not have to do anything.
- **Reveal on click:** the address is not in the page at all. The page contains only an encrypted token, and the server returns the address after the visitor clicks, with a per-IP rate limit.

> **Important:** No mode hides an address from a human, and no website-side protection is unbreakable. What each mode stops is described in [Protection level](#protection-level). Where the module does not protect is described in [Where the module does not protect](#where-the-module-does-not-protect).

A non-technical guide for site administrators is in [GUIDE.md](GUIDE.md).

---

## Contents

1. [How it works](#how-it-works)
2. [Installation and requirements](#installation-and-requirements)
3. [Admin settings](#admin-settings)
4. [Automatic email detection](#automatic-email-detection)
5. [Usage in templates](#usage-in-templates)
6. [Client script](#client-script)
7. [Reveal-on-click endpoint](#reveal-on-click-endpoint)
8. [Protection level](#protection-level)
9. [Where the module does not protect](#where-the-module-does-not-protect)
10. [Verifying protection on your site](#verifying-protection-on-your-site)
11. [Security of the module itself](#security-of-the-module-itself)
12. [Technical details](#technical-details)
13. [For developers](#for-developers)
14. [License](#license)

---

## How it works

### Obfuscation mode

1. The **server** finds the address in the page output and replaces it with an element:

   ```html
   <span class="email-protected" data-encoded="9cfddcfeb2ffe6">[Email protected from spam bots]</span>
   ```

   The `data-encoded` value is the address encoded with XOR. The element contains a **fallback text** that bots and visitors without JavaScript see.

2. The **browser** loads `email-protection.js`, decodes the value and replaces the element with `<a href="mailto:a@b.cz">a@b.cz</a>`.

### Reveal-on-click mode

1. The **server** encrypts the address (ASP.NET Data Protection, keys stay on the server) and inserts only a token:

   ```html
   <span class="email-protected" role="button" tabindex="0"
         data-email-token="CfDJ8…" data-reveal-url="/email-protection/reveal">Show email</span>
   ```

2. The **visitor** clicks (or presses Enter or Space). The script sends the token to `POST /email-protection/reveal`.
3. The **server** decrypts the token, counts the request against the IP rate limit and returns the address. The script replaces the element with a `mailto:` link. For a link with custom text ("Write to us") it opens the email client right away.

In both modes the **stored content does not change**. Protection is applied only when the page is rendered, so content editing in the admin stays the same.

---

## Installation and requirements

| Item | Value |
| --- | --- |
| Platform | .NET 10, Orchard Core 3.0.x |
| Module dependencies | `OrchardCore.Contents`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| NuGet | `HtmlAgilityPack` 1.13.0 |
| Project references | none |
| License | MIT (see [LICENSE](LICENSE)), no license key required |
| Browser | A modern browser with `TextDecoder` and `fetch` (all current browsers; not Internet Explorer) |

Steps:

1. Install the package with `dotnet add package PatrikVolka.OrchardCore.EmailProtection`, or add the project to your solution and reference it from your web application. Do not use both in one website.
2. In the admin, enable the **Email Protection** feature (category *Security*).
3. Make sure your theme renders resources, typically `<resources type="Stylesheet" />` in `<head>` and `<resources type="FootScript" />` before `</body>`. Without them the script is not loaded and visitors see only the fallback text or a non-working button.
4. **For reveal-on-click behind a reverse proxy** (IIS ARR, nginx, Cloudflare, load balancer), configure `ForwardedHeaders` in your application so that `HttpContext.Connection.RemoteIpAddress` holds the real visitor IP. Otherwise all visitors share one rate limit (the proxy's IP).
5. Optional: for the Czech admin UI, copy `Localization/cs/PV.EmailProtectionModule.cs.po` to the `Localization/cs/` folder of your host application.

---

## Admin settings

**Location:** *Settings → Security → Email Protection → Protection settings* (`/Admin/Settings/emailprotection`).
Module information page: *… → Email Protection → Information* (`/Admin/EmailProtection/EmailProtectionInfo`).

**Permission:** `ManageEmailProtection`. By default only the *Administrator* role has it. The permission is marked as **security critical** because the settings affect the output of every public page.

### Basic settings

| Setting | Default | Description |
| --- | --- | --- |
| **Enable Email Protection** | on | Main switch. When off, nothing is encoded and the script is not loaded. The `ProtectedEmailAsync` helper then returns a plain `mailto:` link. |
| **Encoding Key** | 156 | A number 1–255 used for XOR in obfuscation mode and for attributes. **The value does not affect the protection level**, because the key is part of the output. |
| **CSS class for protected emails** | `email-protected` | Extra class added to the protected element. The `email-protected` class is always added, because the script looks for it. One class matching `^-?[A-Za-z_][A-Za-z0-9_-]{0,99}$` is allowed. |
| **Alternative text** | empty | An empty field means the default text in the language of the page (`[Email protected from spam bots]`, translated through the `.po` files). Text shown instead of the address in obfuscation mode until the script decodes it (and permanently without JavaScript). **Plain text only**, HTML is escaped. Max. 200 characters. |
| **Automatically detect emails in content** | **off** | Turns on automatic protection of all addresses in the output of public pages, see [Automatic email detection](#automatic-email-detection). **When off, only addresses inserted through the template helpers are protected.** |
| **Show email icon** | on | Adds a `bi bi-envelope` icon (Bootstrap Icons) before the text. Applies **only** to `ProtectedEmailAsync`. |

### Protection mode and scope

| Setting | Default | Description |
| --- | --- | --- |
| **Protection mode** | Obfuscation | *Obfuscation (automatic decoding)* or *Reveal on click (address loaded from server)*. Applies to visible addresses and `mailto:` links (automatic detection and `ProtectedEmailAsync`). The mode can be overridden for a single address with a helper parameter. |
| **Reveal button text** | empty | An empty field means the default text in the language of the page (`Show email`). Text shown in place of the address in reveal-on-click mode. Plain text, max. 100 characters. |
| **Maximum reveals per IP address** | 20 | How many addresses one IP address can reveal within the time window. Further requests get HTTP 429. |
| **Rate limit window (minutes)** | 10 | Length of the window for the limit above (1–1440 minutes). |
| **Protect emails in attributes** | on | Processes element attributes (`title`, `alt`, `value`, `placeholder`, `aria-*`, `data-*`, `content` …), see [Attributes](#attributes). |
| **Remove emails from structured data (JSON-LD)** | on | Removes addresses from `<script type="application/ld+json">`, see [Structured data](#structured-data-json-ld). |

### Settings that are not implemented yet

The following fields are shown in the form and saved, but **the module does not use them anywhere**. Changing them has no effect:

- Excluded CSS selectors (`ExcludedSelectors`). To exclude content, use the `data-no-email-protection` attribute, see below.
- Debug mode, logging and logging level
- Caching and cache expiration
- Custom JavaScript and custom CSS
- Domain whitelist and blacklist

---

## Automatic email detection

When both **Enable Email Protection** and **Automatically detect emails in content** are on, the module processes the output of every shape on public pages (`IShapeDisplayEvents`), including the whole layout with `<head>`.

### Visible content

Processed according to the selected mode (obfuscation / reveal on click):

| Situation | Result |
| --- | --- |
| Address in plain text (`<p>Write to info@example.com</p>`) | The address is replaced with a protected element showing the fallback text / button text. |
| Address as the text of a link to another page (`<a href="https://example.com">info@example.com</a>`, relative links too) | The address inside the link is protected. After decoding or revealing, it stays as plain text inside the original link so that no nested link is created. Clicking the "Show email" button inside the link does not navigate. |
| `mailto:` link whose text is the address | The whole link is replaced with a protected element. The link's CSS classes are restored after decoding. |
| `mailto:` link with custom content (`<a href="mailto:…"><i class="bi"></i> Write to us</a>`) | The link content **stays visible**, only the target is protected. In reveal-on-click mode a click opens the email client right away. |
| `mailto:` with parameters (`?subject=…&body=…`) | Parameters are encoded/encrypted together with the address and kept in the link. Only the address is displayed. |
| `<a>` without `href` whose only content is the address | Replaced with a protected element. The result is a `mailto:` link. |

### `<title>` and meta tags

An address in `<title>` and in attributes of elements in `<head>` (e.g. `<meta name="author" content="…">`, OpenGraph) is **permanently replaced** with `[e-mail]`. These values are read mostly by bots (search engines, social networks) that do not run the page like a user, so restoring them with a script would make no sense.

### Attributes

Attributes of elements in `<body>` (e.g. `title`, `alt`, `value`, `placeholder`, `aria-label`, `data-*`, `content`):

- An address in the attribute value is replaced with `[e-mail]`.
- The original value is stored encoded (XOR) in a `data-ep-{name}` attribute and the name is added to the `data-ep-attrs` list.
- The client script restores the values as soon as it loads, so forms (`<input value>`) and scripts working with `data-*` get the original value.

In **both modes** attributes are protected at the obfuscation level, because an attribute value cannot be left "for a click" without breaking the page.

**Not processed:** URL attributes (`href`, `src`, `srcset`, `action`, `formaction`, `poster`, `cite`), `style`, `class`, `id`, `type`, `name`, `rel`, `on*` event handlers (JavaScript) and attributes with unusual names (e.g. containing a colon).

### Structured data (JSON-LD)

In `<script type="application/ld+json">`:

- Properties and array items whose value is **only an address** (`"email": "info@example.com"`, `"mailto:…"`) are **removed**.
- Addresses inside longer text (e.g. in `description`) are replaced with `[e-mail]`.
- All other data is kept. The JSON is written back with HTML characters escaped (`<`, `>`, `&`).
- Invalid JSON is not discarded; addresses in it are only replaced with text.

> **SEO impact:** Search engines will not see the address in structured data. If you want it there, turn off *Remove emails from structured data*, or mark the `<script>` with the `data-no-email-protection` attribute.

### Intentionally not processed

- Content of `<script>` (except JSON-LD), `<style>`, `<textarea>`, `<noscript>`, `<template>` and `<option>`
- Elements that are already protected (`data-encoded`, `data-email-token`)
- **The whole admin** (detected via `AdminAttribute`). Content editors always work with the original addresses.

### Excluding part of a page

Add the `data-no-email-protection` attribute to an element. The element and all its descendants (text, links, attributes, JSON-LD) are then not processed:

```html
<div data-no-email-protection>
    This address stays unchanged: info@example.com
</div>
```

### Processing limits

- Shape output without an `@` character is skipped (quick pre-check).
- HTML larger than **5 MB** is not processed and a warning is logged.
- The regular expression has a **250 ms timeout**. When exceeded, the HTML is left unchanged.
- Processing is idempotent: processing already protected output again does not change it.

---

## Usage in templates

In a Razor template, add the namespaces first:

```razor
@using PV.EmailProtectionModule.Extensions
@using PV.EmailProtectionModule.Models
```

### `Orchard.ProtectedEmailAsync(email, displayText, mode, showIcon)` (recommended)

Uses the admin settings: mode, key, CSS class, texts and icon.

```razor
@await Orchard.ProtectedEmailAsync("info@example.com")

@* Always "Reveal on click" for this address, regardless of the global mode *@
@await Orchard.ProtectedEmailAsync("director@example.com", mode: EmailProtectionMode.RevealOnClick)

@* The template has its own icon – do not add the module's icon *@
@await Orchard.ProtectedEmailAsync("info@example.com", showIcon: false)
```

- `showIcon` overrides the **Show email icon** setting for this address (`null` = according to the settings).
- **Do not encode the address with your own code** in templates (`data-encoded`). The module does not process an
  already encoded element and the script always decodes it, so reveal-on-click mode would not apply to it.
- When protection is **off** (or the module feature is not enabled), it returns a plain `mailto:` link with `displayText` (or the address) as text.
- When protection is **on**, `displayText` is not used. The fallback text or the button text is shown.

### `Orchard.ProtectedEmailLink(email, linkText, key)`

A protected link with **custom text** that stays visible after decoding (always obfuscation mode):

```razor
@Orchard.ProtectedEmailLink("info@example.com", "Write to us")
```

### `Orchard.ProtectedEmail(email, displayText, key)` and `Html.ProtectedEmail(email, displayText, key)`

Static variants without access to the settings:

```razor
@Orchard.ProtectedEmail("info@example.com", "[e-mail]")
@Html.ProtectedEmail("info@example.com")
```

These methods **ignore** the main switch and the admin settings. They always encode, **in obfuscation mode only**, using the key from the parameter (default 156). Without a text they show the untranslated English `[Email protected from spam bots]`.

### `Orchard.ProtectEmailsInHtmlAsync(html)`

Protects all addresses in the given HTML fragment according to the settings (mode, attributes, JSON-LD). It respects the main switch, but **not** the automatic detection option:

```razor
@await Orchard.ProtectEmailsInHtmlAsync(Model.Html)
```

> **Warning:** The input is treated as **trusted HTML** and returned unescaped. Do not pass user input to this method.

### Loading the script and styles

On public pages served by MVC (regular Orchard Core pages) the script and styles are registered automatically. Elsewhere, register them manually:

```razor
@Orchard.EmailProtectionScript()
@Orchard.EmailProtectionStyles()
```

Both methods output nothing. They only register the `EmailProtection` resource with the resource manager (no duplicates, Content Security Policy compatible).

`EmailProtectionUtility.GetDecodeScript()` and `GetProtectionStyles()` return **inline** `<script>`/`<style>` and are marked `[Obsolete]`. The inline script supports only obfuscation mode and does not restore attributes.

### Usage from code (C#)

```csharp
// Service (DI) – respects the settings
string html  = await _emailProtectionService.CreateProtectedEmailElementAsync("info@example.com");
string html2 = await _emailProtectionService.CreateProtectedEmailElementAsync("info@example.com", EmailProtectionMode.RevealOnClick);
string page  = await _emailProtectionService.ProtectEmailsInHtmlAsync(rawHtml);

// Static utility – always escaped output (TagBuilder), obfuscation mode
IHtmlContent span = EmailProtectionUtility.CreateProtectedEmailHtml("info@example.com");
string encoded   = EmailProtectionUtility.EncodeEmail("info@example.com", key: 156);
```

---

## Client script

File: `wwwroot/js/email-protection.js` (resource `EmailProtection`, loaded at the end of the page).

- **Attributes** (`data-ep-attrs`) are restored immediately when the script loads, before `DOMContentLoaded`.
- **Obfuscation mode:** after the DOM is loaded, it decodes `.email-protected[data-encoded]` elements and replaces them with a `mailto:` link.
- **Reveal-on-click mode:** on click or Enter/Space on `.email-protected[data-email-token]` it sends a `POST` with the token to the URL from `data-reveal-url`. It calls only a relative path on the same site and ignores foreign URLs. On error or HTTP 429 it keeps the button and adds an explanation to `title`.
- It uses a `MutationObserver` to process content added later (AJAX, SPA). Clicks are handled by delegation, so they work for new content too.
- CSS classes and other attributes are copied to the link, except `on*` event handlers and the module's internal attributes.
- It adds the `js-enabled` class to the root `<html>` element and removes `no-js`.
- Invalid input (non-hex characters, odd length, invalid UTF-8, control characters) is ignored.

Public API for your own scripts:

```js
window.EmailProtection.decodeEmail('9cfddcfeb2ffe6');        // "a@b.cz"
window.EmailProtection.updateProtectedElements(rootElement); // decodes and restores attributes under the given root
window.EmailProtection.reveal(element);                      // reveals the address (reveal-on-click mode)
window.EmailProtection.initialize();
```

---

## Reveal-on-click endpoint

`POST {PathBase}/email-protection/reveal`

| Request | Value |
| --- | --- |
| Headers | `Content-Type: application/json`, `X-Email-Protection: 1` |
| Body | `{ "token": "CfDJ8…" }` |

| Response | Meaning |
| --- | --- |
| `200` `{ "email": "info@example.com?subject=…" }` | Valid token |
| `400` | Missing header, invalid or forged token, token longer than 4096 characters |
| `429` + `Retry-After` | The IP address exceeded the limit |

All responses have `Cache-Control: no-store` and `X-Robots-Tag: noindex, nofollow`.

- **Tokens** are encrypted and authenticated (ASP.NET Data Protection, purpose `PV.EmailProtectionModule.Reveal.v1`, keys separated per tenant). A forged or modified token is rejected. Tokens **do not expire**, so cached pages keep working. They are valid until the Data Protection keys change.
- **An antiforgery token is intentionally not required.** The endpoint changes nothing and a foreign site cannot read the response because of the same-origin policy: the custom header and JSON force a CORS preflight that the server does not allow. Requiring an antiforgery token would also break cached pages.
- The **rate limit** is a fixed time window per IP address in `IMemoryCache`, separated per tenant. Exceeding it is logged as a warning.

---

## Protection level

| Harvester type / situation | Obfuscation | Reveal on click |
| --- | --- | --- |
| Bot downloads the HTML and searches for addresses with a regex (no JavaScript) | ✅ Protected | ✅ Protected |
| Bot also looks for common obfuscations (`[at]`, HTML entities) | ✅ Protected | ✅ Protected |
| Bot knows the "key in the first byte + XOR" format (same as Cloudflare `data-cfemail`) | ❌ Not protected | ✅ Protected (the address is not in the page) |
| Bot renders the page in a headless browser (runs JavaScript) but does not click | ❌ Not protected | ✅ Protected |
| Bot clicks elements in a headless browser or calls the endpoint with tokens from the page | ❌ Not protected | ⚠️ Partially. It gets addresses, but only up to the per-IP limit. A bot with many IP addresses bypasses the limit. |
| Human (manual collection, copying) | ❌ Not protected | ❌ Not protected |
| Addresses in element attributes | ⚠️ Obfuscation level | ⚠️ Obfuscation level |

**Summary:**

- **Obfuscation** greatly reduces spam from wide-scale, cheap address harvesting and does not bother visitors at all.
- **Reveal on click** also stops bots that run JavaScript. In exchange, the visitor has to click and gets no address without JavaScript.
- Neither mode is a security measure in the cryptographic sense. Treat any address you publish on the web as public.

---

## Where the module does not protect

Addresses in the following places stay readable. Check them on your site.

### Because of settings

- **"Automatically detect emails in content" is off** (the default). Only addresses inserted through the template helpers are protected.
- **Protection is turned off with the main switch.** The exception is the static `ProtectedEmail`/`ProtectedEmailLink` helpers, which always encode.
- **Turned-off options** *Protect emails in attributes* or *Remove emails from structured data*.
- **Parts of the page marked with `data-no-email-protection`.**

### Places in the page HTML

- **Inline JavaScript** (`<script>` other than JSON-LD) and **event handlers** (`onclick="…"`). Code is intentionally not changed so it does not break.
- **URL attributes:** e.g. `<a href="https://…?email=info@example.com">`, `<img src>`, `<form action="mailto:…">`.
- **Content of `<textarea>`, `<noscript>`, `<template>` and `<option>`.**
- **Structured data in a format other than JSON-LD in `<script>`** (e.g. JSON embedded in a different script type). Microdata (`itemprop`) is processed as regular text and attributes.
- **The admin** is never processed (addresses are visible only to signed-in users).

### Output other than HTML pages

The module processes only HTML rendered through Orchard Core shapes. These stay unprotected:

- RSS/Atom feeds and sitemaps
- GraphQL, REST API and other JSON/XML endpoints
- Uploaded files and media (PDF, vCard, documents)
- Emails sent by the site (notifications, newsletters)
- HTML generated outside the shape system (custom middleware, `Content(...)` from a controller, etc.)

### Addresses automatic detection does not recognize

Automatic detection uses the regex `\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b`. It does not recognize:

- addresses with **diacritics** or other non-ASCII characters (`jiří@příklad.cz`)
- addresses whose top-level domain contains digits or a hyphen (e.g. punycode `xn--…`)
- addresses written with HTML entities (`info&#64;example.com`), which a simple bot will not find either

You can protect such addresses manually with the helpers. The encoding (UTF-8) supports non-ASCII characters.

### Limitations of reveal-on-click mode

- **Attributes** (`title`, `value`, `data-*` …) are protected only by obfuscation even in this mode.
- **The rate limit is in the memory of a single server.** With several instances (web farm) the limit is multiplied by the number of instances, and it resets when the application restarts.
- **Behind a reverse proxy** without `ForwardedHeaders`, all visitors share one limit (see [Installation](#installation-and-requirements)).
- **Tokens do not expire.** A bot can collect them and reveal them gradually within the limit, or from several IP addresses.
- **The `ProtectedEmail`, `ProtectedEmailLink` and `Html.ProtectedEmail` helpers** do not support this mode (obfuscation only).

### Other limitations

- **Visitors without JavaScript** see only the fallback text or a non-working "Show email" button. Consider an alternative contact for them, such as a contact form.
- **Screen readers** read the fallback text until the script decodes the address. In reveal-on-click mode the button is keyboard accessible (`role="button"`, `tabindex="0"`).
- **Search engines** that run JavaScript (Google) see the address in obfuscation mode and may index it.
- **Orchard Core dynamic cache:** the interaction of the protection with cached shape output has not been verified. After turning the cache on, check the output as described below.
- **Fallback text and button text** are output as entered. If you put an email address in them, it will be readable.

---

## Verifying protection on your site

The most reliable test is to look at the site as a bot: download the HTML without running JavaScript and search it for addresses:

```bash
# Main pages
for url in / /contact /about; do
  echo "== $url"
  curl -s "https://your-site.com$url" | grep -oE '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}' | sort -u
done

# Output other than HTML
curl -s https://your-site.com/sitemap.xml | grep -c '@'
curl -s https://your-site.com/rss         | grep -c '@'
```

Every address found is one the module did not protect. The source of a protected page should contain only elements with `data-encoded` or `data-email-token`, and attributes with the text `[e-mail]`.

In the browser:

- **Obfuscation:** after the page loads, the addresses must be clickable `mailto:` links.
- **Reveal on click:** after clicking the button, the address must appear. In the developer tools (Network tab) you will see a `POST …/email-protection/reveal` request with a 200 response.
- If the fallback text stays or the button does not respond, the script was not loaded. Check that the theme renders `FootScript` resources.

---

## Security of the module itself

The module modifies the output of every public page, so it includes these measures:

- **Escaping:** all generated HTML is built with `TagBuilder` or explicit HTML encoding. The email, texts, CSS class and attribute values are always escaped. No HTML or script can be injected into attributes or content. JSON-LD is written with `<`, `>` and `&` escaped.
- **Settings validation:** key 1–255, CSS class format, text lengths, limit ranges and a valid mode value. Invalid values are not saved and are replaced with defaults on output.
- **Security-critical permission** `ManageEmailProtection`.
- **No response buffering:** protection does not run in middleware, so large files and streamed responses are not loaded into memory.
- **ReDoS protection:** regex timeout and a size limit for processed HTML.
- **CSP compatibility:** the script and styles are loaded as external files through the resource manager.
- **Endpoint:** authenticated encrypted tokens, token length limit, rate limit, `no-store`. The client script calls only a relative path on the same site.
- **The client script** restores only attributes with a valid name and never sets event handlers (`on*`).
- **Admin:** configuration import accepts only known keys with validated values. Form values are escaped in the preview.

---

## Technical details

### Encoding format (obfuscation and attributes)

```text
value = HEX(key) + HEX(byte₁ XOR key) + HEX(byte₂ XOR key) + …
```

- `key` is one byte (1–255); the bytes are the UTF-8 representation of the value (the address including any `?subject=…`, or the whole original attribute value).
- Example: `a@b.cz`, key 156 → `9c` `fd dc fe b2 ff e6` → `9cfddcfeb2ffe6`.
- For ASCII addresses the format is the same as in older versions of the module, so previously encoded values still work.

### Restore attributes

```html
<!-- Server output -->
<input type="hidden" name="to" value="[e-mail]" data-ep-value="9cfddcfeb2ffe6" data-ep-attrs="value">

<!-- After the script loads -->
<input type="hidden" name="to" value="a@b.cz">
```

### Module structure

| File | Purpose |
| --- | --- |
| `Services/EmailProtectionService.cs` | Detecting and replacing addresses in HTML (text, links, attributes, title, JSON-LD), settings |
| `Services/EmailRevealService.cs` | Encrypted tokens and rate limit for reveal-on-click mode |
| `Services/EmailProtectionShapeEvents.cs` | Automatic protection of shape output |
| `Controllers/RevealController.cs` | Public endpoint `POST /email-protection/reveal` |
| `Controllers/AdminController.cs` | Module information page |
| `Filters/EmailProtectionResourceFilter.cs` | Registering JS/CSS on public pages |
| `Utilities/EmailProtectionUtility.cs` | Encoding, validation, safe HTML building |
| `Extensions/OrchardHelperExtensions.cs`, `EmailProtectionHtmlExtensions.cs` | Template helpers |
| `Drivers/EmailProtectionSettingsDisplayDriver.cs` | Settings editor in Site Settings |
| `wwwroot/js/email-protection.js` | Decoding, attribute restore and reveal on click in the browser |
| `wwwroot/js/admin-settings.js` | Preview, test and import/export in the settings |

---

## For developers

### Feature and dependencies

| | |
| --- | --- |
| Feature ID | `PV.EmailProtectionModule` (name "Email Protection", category Security) |
| Manifest dependencies | `OrchardCore.Contents`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| NuGet | `HtmlAgilityPack` 1.13.0; `OrchardCore.DisplayManagement`, `Module.Targets`, `Navigation.Core`, `ResourceManagement`, `Settings` (3.0.1) |
| Licensing | Open source under the MIT license. No part of the module requires a license key. |

### Data model

- Settings are the `EmailProtectionSettings` section of the site settings (`ISite`), group `emailprotection`.
  The module has no migrations, content types or indexes.
- Saving the settings calls `IShellReleaseManager.RequestRelease()`, so the tenant is reloaded after saving.
  The editor therefore shows a tenant restart warning (`AddTenantReloadWarningWrapper`). A manual application
  restart is not needed, even though the editor text says so.
- The reveal-on-click rate limit is kept in `IMemoryCache` (key `PV.EmailProtection.Reveal:{tenant}:{ip}:{slot}`).

### Services and registration

| Service | Lifetime | Purpose |
| --- | --- | --- |
| `IEmailProtectionService` → `EmailProtectionService` | scoped | settings, HTML processing, building the protected element |
| `IEmailRevealService` → `EmailRevealService` | scoped | tokens (Data Protection, purpose `PV.EmailProtectionModule.Reveal.v1`) and rate limit |
| `IShapeDisplayEvents` → `EmailProtectionShapeEvents` | scoped | automatic protection of shape output (only with automatic detection on, outside the admin) |
| `EmailProtectionResourceFilter` | scoped, global MVC filter | registering the `EmailProtection` resources on public pages |
| `AdminMenu`, `Permissions`, `EmailProtectionSettingsDisplayDriver`, `Configuration.ResourceManifest` | – | menu, permissions, settings editor, resources |

The module has no background tasks.

### Controllers and routes

| Controller | Route | Access |
| --- | --- | --- |
| `AdminController.EmailProtectionInfo` | `/Admin/EmailProtection/EmailProtectionInfo` (route `EmailProtection`, pattern `Admin/EmailProtection/{action}`) | `[Admin]`, `ManageEmailProtection` |
| `RevealController.Index` | `POST /email-protection/reveal` (route `EmailProtectionReveal`) | anonymous, no antiforgery (see [Endpoint](#reveal-on-click-endpoint)) |
| settings (OrchardCore.Settings) | `/Admin/Settings/emailprotection` | the driver requires `ManageEmailProtection` |

### Permissions and menu

- `ManageEmailProtection` ("Manage Email Protection settings", `isSecurityCritical: true`), default stereotype
  *Administrator*.
- Menu: *Settings → Security → Email Protection → Protection settings* and *→ Information*. Both items require
  `ManageEmailProtection`.

### Resources

| Resource | File |
| --- | --- |
| script `EmailProtection` | `~/PV.EmailProtectionModule/js/email-protection.js` (end of page) |
| style `EmailProtection` | `~/PV.EmailProtectionModule/css/email-protection.css` |

The stylesheet contains no texts or icons (`content: …`). Texts come from the settings and are translated through
`.po` files; the icon is controlled by the **Show email icon** setting and the `showIcon` parameter.

The resources have no `SetVersion` and no minified variants. The settings editor loads
`css/admin-settings.css` and `js/admin-settings.js` directly with `<link>`/`<script>` tags.

`admin-settings.js` adds to the editor:

- validation of the key, CSS class and selectors,
- a configuration preview with sample HTML,
- a *Random Key* button,
- an address encoding test,
- configuration export and import to JSON. Import accepts only known keys with validated values.

### Localization

- UI texts in templates are in English in `T[…]`; field labels are in `[Display(Name = …)]` in the view model.
- The default public texts (`[Email protected from spam bots]`, `Show email`) are localized in `EmailProtectionService`
  (context `PV.EmailProtectionModule.Services.EmailProtectionService`) in the culture of the current request.
- Czech translation: `Localization/cs/PV.EmailProtectionModule.cs.po`. To use it, copy the file to the
  `Localization/cs/` folder of the host application.

### Known code limitations

- Settings fields without implementation (see [Settings that are not implemented yet](#settings-that-are-not-implemented-yet))
  are still shown in the editor. The information page points this out.
- Not all types and public members have XML documentation.

### Publishing to nuget.org

Pushing a tag `v<version>` runs `.github/workflows/publish.yml`, which packs the module and uploads it to nuget.org:

```shell
git tag v3.0.1.1
git push origin v3.0.1.1
```

- The tag must match `<Version>` in the csproj, optionally with a fourth number for the package revision. Only the
  package version uses that number.
- A published version cannot be overwritten. Use a higher fourth number for every further release.
- The package ID is `PatrikVolka.OrchardCore.EmailProtection`, because the `PV.` prefix is reserved on nuget.org. The assembly
  and the feature ID stay `PV.EmailProtectionModule`. `build/PatrikVolka.OrchardCore.EmailProtection.props` registers the module
  in the host application; without it, the module would not appear in Features. Its name must match the package ID.
- Sign-in uses nuget.org Trusted Publishing (workflow file `publish.yml`) and the repository secret `NUGET_USER`
  with the nuget.org profile name.
- `PACKAGE.md` is the readme shown on nuget.org. Its links must be absolute.

---

## License

This module is open source under the [MIT](LICENSE) license. Copyright © 2023–2026 Patrik Volka.
