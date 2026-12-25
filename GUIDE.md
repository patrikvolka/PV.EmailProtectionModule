# Email Protection (PV.EmailProtectionModule) – administrator guide

**English** · [Čeština](NAVOD.md)

The **Email Protection** module protects email addresses published on your website from bots that collect them
and then send spam to them. Visitors see the address as usual and can click it. A bot that only downloads the page
finds an unreadable code instead.

Technical details for developers are in [README.md](README.md).

> No protection is 100 %. Treat any address published on the web as public. The module does, however, greatly
> reduce the amount of spam from automated address harvesting.

---

## 1. Enabling the module

1. Open **Tools → Features**.
2. Find **Email Protection** and click **Enable**.

After enabling, the menu **Settings → Security → Email Protection** appears with two pages:

- **Protection settings**: all module settings,
- **Information**: an overview of the current settings (with a warning when protection or automatic detection is
  off), a description of both modes, places without protection and how to check that protection works.

## 2. Two protection modes

| Mode | How it works | Who it is for |
| --- | --- | --- |
| **Obfuscation (automatic decoding)** | The address is encoded in the page. The visitor's browser turns it into a clickable link right after the page loads. The visitor does nothing. | The default and recommended choice for most sites. Stops common bots. |
| **Reveal on click (address loaded from server)** | A "Show email" button is shown in place of the address. The site sends the address only after a click, and only a limited number of addresses per visitor over time. | When spam keeps coming despite obfuscation. Stops smarter bots too, but the visitor has to click. |

## 3. Settings step by step

Open **Settings → Security → Email Protection → Protection settings**.

### Basic Settings

| Field | What to enter |
| --- | --- |
| **Enable Email Protection** | The main switch of the module. Keep it on. |
| **Encoding Key** | Any number 1–255. It does not affect the protection level; there is no need to change it. |
| **CSS class for protected emails** | Keep `email-protected`. Only a developer changes it, for styling. |
| **Alternative text** | Text shown instead of the address until the browser decodes it, or permanently if the visitor has JavaScript turned off. Plain text only, never an email address. If you leave the field empty, the default text in the language of the site is used ("[Email protected from spam bots]"). |
| **Automatically detect emails in content** | **We recommend turning this on.** The module then finds and protects all addresses on public pages by itself, including those you type into the text of an article or page. When off, only addresses a developer inserted into the templates are protected. |
| **Show email icon** | An envelope icon before the address. Applies only to addresses inserted by a developer in templates. |

### Protection mode

| Field | What to enter |
| --- | --- |
| **Protection mode** | *Obfuscation* or *Reveal on click* (chapter 2). |
| **Reveal button text** | The button text in *Reveal on click* mode. If you leave the field empty, the default text in the language of the site is used ("Show email"). |
| **Maximum reveals per IP address** | How many addresses one visitor may reveal within the time window. The default of 20 is plenty for a regular visitor. |
| **Rate limit window (minutes)** | The length of the window for the limit above. Default 10 minutes. |
| **Protect emails in attributes** | Protects addresses hidden in labels, tooltips and form fields. Keep it on. |
| **Remove emails from structured data (JSON-LD)** | Removes the address from the data the site provides to search engines. On = Google will not see the address in the structured data. If you want Google to know it (e.g. for a business profile), turn it off. |

### Other sections

The **Advanced Settings**, **Cache and Performance**, **Logging and Monitoring** and **Domain filtering
(Whitelist/Blacklist)** sections are saved but **have no effect yet**. You do not need to fill them in.

At the end of the page there are helper tools: **Configuration Preview**, **Test Encoding** (enter an address and
see how it will look in the page), a **Random Key** button and **Export / Import configuration** to a file. Export
is useful for moving the settings to another site.

Finally, click **Save**. After saving, the site briefly reloads by itself; the settings apply right away.

## 4. Common tasks

### Checking that protection works

1. Open a public page with an email address (e.g. Contact).
2. The address must be visible as usual and open the email program when clicked (in *Reveal on click* mode,
   click the button first).
3. Right-click the page and choose **View page source**. Search (Ctrl+F) for your address. **It must not be
   found in the source.** Instead you will see a code in the `data-encoded` attribute, or `data-email-token`.

### Part of a page without protection

If an address should be shown in its original form somewhere (e.g. in a code sample), ask your developer to add
the `data-no-email-protection` attribute to that element.

### Temporarily turning protection off

Turn off **Enable Email Protection** and save. Addresses are then shown without protection.

## 5. Where the module does not protect addresses

Addresses in these places stay readable. If you have addresses there, consider whether you really need them:

- RSS, the sitemap and other output that is not a regular web page,
- uploaded files (PDF, documents, business cards),
- emails the site sends,
- the admin (only signed-in users see it; protection is not needed there),
- addresses with diacritics (`jiří@příklad.cz`); automatic detection does not recognize them.

Visitors with JavaScript turned off see only the alternative text or a non-working button. It is a good idea to
also have a contact form on the site for them.

## 6. Who can manage the module

| Permission | What it allows |
| --- | --- |
| **Manage Email Protection settings** | Protection settings and the Information page. By default only the **Administrator** role has it. |

The permission is marked as security sensitive because the settings affect every public page. Grant it only to
administrators (**Access Control → Roles**).

## 7. Troubleshooting

| Problem | Solution |
| --- | --- |
| The alternative text (e.g. "[Email protected from spam bots]") is shown permanently instead of the address | The module's script was not loaded in the browser. Try reloading the page (Ctrl+F5). If that does not help, contact your developer; the site theme must load module scripts. |
| The "Show email" button does not respond | Same cause as above, or the visitor exceeded the reveal limit. It will work again after the time window passes (default 10 minutes). |
| The button or alternative text is in a different language than the site | Clear **Alternative text** and **Reveal button text** to use the default text in the language of the site, or enter your own text (chapter 3). |
| An address typed in an article is readable in the page source | Turn on **Automatically detect emails in content** (chapter 3). |
| `[e-mail]` appears instead of the address in the page title or in the social media description | This is intentional. Mostly bots read these places, so the address is replaced permanently. |
| After switching to *Reveal on click*, an address is still visible somewhere without a click | That place is not protected by the module but by the template's own code. Ask your developer to insert the address with the module's `ProtectedEmailAsync` helper. Also make sure the page was not loaded from the browser cache (Ctrl+F5). |
| Google does not show the email in the business profile | Turn off **Remove emails from structured data (JSON-LD)**. |
| A change in the advanced settings did nothing | These sections have no effect yet (chapter 3, Other sections). |
