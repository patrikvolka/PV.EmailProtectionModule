# PV.EmailProtectionModule – ochrana e-mailových adres

[English](README.md) · **Čeština**

[![Verze na NuGetu](https://img.shields.io/nuget/v/PatrikVolka.OrchardCore.EmailProtection?label=NuGet)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection)
[![Stažení z NuGetu](https://img.shields.io/nuget/dt/PatrikVolka.OrchardCore.EmailProtection?label=NuGet%20downloads)](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection)
[![Licence: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Balíček NuGet:** [`PatrikVolka.OrchardCore.EmailProtection`](https://www.nuget.org/packages/PatrikVolka.OrchardCore.EmailProtection) · **Stránka modulu:** [patrik-volka.cz](https://patrik-volka.cz/portfolio-produktu/email-protection-module)

`PV.EmailProtectionModule` a `PatrikVolka.OrchardCore.EmailProtection` je stejný modul: první je název projektu a ID funkce v Orchard Core, druhý ID balíčku na nuget.org, kde je předpona `PV.` rezervovaná. Modul je zdarma pod licencí MIT a nepotřebuje licenční klíč.

Modul pro **Orchard Core 3.0** chrání e-mailové adresy zveřejněné na webu před automatickým sběrem (harvestingem) spamovými roboty. Nabízí dva režimy:

- **Obfuskace:** adresa je ve stránce zakódovaná a JavaScript ji v prohlížeči automaticky převede na `mailto:` odkaz. Návštěvník nemusí nic dělat.
- **Zobrazit po kliknutí:** adresa ve stránce vůbec není. Je v ní jen šifrovaný token a adresu vydá server až po kliknutí návštěvníka, s omezením počtu požadavků na IP adresu.

> **Důležité:** Žádný režim neskryje adresu před člověkem a žádná ochrana na straně webu není neprolomitelná. Co který režim zastaví, popisuje část [Úroveň ochrany](#úroveň-ochrany). Kde ochrana chybí, popisuje část [Kde modul ochranu neposkytuje](#kde-modul-ochranu-neposkytuje).

Návod pro administrátora bez technických detailů je v [NAVOD.md](NAVOD.md).

---

## Obsah

1. [Jak modul funguje](#jak-modul-funguje)
2. [Instalace a požadavky](#instalace-a-požadavky)
3. [Nastavení v administraci](#nastavení-v-administraci)
4. [Automatická detekce e-mailů](#automatická-detekce-e-mailů)
5. [Použití v šablonách](#použití-v-šablonách)
6. [Klientský skript](#klientský-skript)
7. [Endpoint pro režim „Zobrazit po kliknutí“](#endpoint-pro-režim-zobrazit-po-kliknutí)
8. [Úroveň ochrany](#úroveň-ochrany)
9. [Kde modul ochranu neposkytuje](#kde-modul-ochranu-neposkytuje)
10. [Ověření ochrany na webu](#ověření-ochrany-na-webu)
11. [Bezpečnost samotného modulu](#bezpečnost-samotného-modulu)
12. [Technické podrobnosti](#technické-podrobnosti)
13. [Pro vývojáře](#pro-vývojáře)
14. [Licence](#licence)

---

## Jak modul funguje

### Režim „Obfuskace“

1. **Server** najde adresu ve výstupu stránky a nahradí ji elementem:

   ```html
   <span class="email-protected" data-encoded="9cfddcfeb2ffe6">[Email chráněn před spam boty]</span>
   ```

   Hodnota `data-encoded` je adresa zakódovaná operací XOR. Uvnitř je **náhradní text**, který vidí robot i návštěvník bez JavaScriptu.

2. **Prohlížeč** načte skript `email-protection.js`, hodnotu dekóduje a element nahradí odkazem `<a href="mailto:a@b.cz">a@b.cz</a>`.

### Režim „Zobrazit po kliknutí“

1. **Server** adresu zašifruje (ASP.NET Data Protection, klíče zůstávají na serveru) a vloží jen token:

   ```html
   <span class="email-protected" role="button" tabindex="0"
         data-email-token="CfDJ8…" data-reveal-url="/email-protection/reveal">Zobrazit e-mail</span>
   ```

2. **Návštěvník** klikne (nebo stiskne Enter či mezerník). Skript pošle token na endpoint `POST /email-protection/reveal`.
3. **Server** token dešifruje, započítá požadavek do limitu pro IP adresu a vrátí adresu. Skript element nahradí `mailto:` odkazem. U odkazu s vlastním textem („Napište nám“) rovnou otevře e-mailového klienta.

V obou režimech se **uložený obsah nemění**. Ochrana se uplatňuje jen při vykreslení stránky, takže editace obsahu v administraci zůstává beze změny.

---

## Instalace a požadavky

| Položka | Hodnota |
| --- | --- |
| Platforma | .NET 10, Orchard Core 3.0.x |
| Závislosti modulu | `OrchardCore.Contents`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| NuGet | `HtmlAgilityPack` 1.13.0 |
| Projektové reference | žádné |
| Licence | MIT (soubor [LICENSE](LICENSE)), modul nevyžaduje licenční klíč |
| Prohlížeč | Moderní prohlížeč s podporou `TextDecoder` a `fetch` (všechny současné prohlížeče; Internet Explorer ne) |

Postup:

1. Nainstalujte balíček příkazem `dotnet add package PatrikVolka.OrchardCore.EmailProtection`, nebo přidejte projekt do řešení a referencujte ho z webové aplikace. V jednom webu nepoužívejte obojí.
2. V administraci zapněte feature **Email Protection** (kategorie *Security*).
3. Ověřte, že šablona (theme) vykresluje resources, typicky `<resources type="Stylesheet" />` v `<head>` a `<resources type="FootScript" />` před `</body>`. Bez nich se nenačte skript a návštěvníci uvidí jen náhradní text nebo nefunkční tlačítko.
4. **Pro režim „Zobrazit po kliknutí“ za reverzní proxy** (IIS ARR, nginx, Cloudflare, load balancer) nastavte v aplikaci `ForwardedHeaders`, aby `HttpContext.Connection.RemoteIpAddress` obsahovala skutečnou IP návštěvníka. Jinak všichni návštěvníci sdílí jeden limit (IP proxy).
5. Pro českou administraci zkopírujte `Localization/cs/PV.EmailProtectionModule.cs.po` do složky `Localization/cs/` hostitelské aplikace.

---

## Nastavení v administraci

**Umístění:** *Nastavení → Zabezpečení → Ochrana e-mailů → Nastavení ochrany* (`/Admin/Settings/emailprotection`).
Informační stránka modulu: *… → Ochrana e-mailů → Informace* (`/Admin/EmailProtection/EmailProtectionInfo`).

**Oprávnění:** `ManageEmailProtection`. Ve výchozím stavu ho má jen role *Administrator*. Oprávnění je označené jako **bezpečnostně kritické**, protože nastavení ovlivňuje výstup všech veřejných stránek.

### Základní nastavení

| Nastavení | Výchozí hodnota | Popis |
| --- | --- | --- |
| **Povolit ochranu e-mailů** | zapnuto | Hlavní vypínač. Při vypnutí se nic nekóduje a nenačítá se skript. Pomocná metoda `ProtectedEmailAsync` pak vrací běžný `mailto:` odkaz. |
| **Kódovací klíč** | 156 | Číslo 1–255 pro XOR v režimu obfuskace a pro atributy. **Hodnota úroveň ochrany neovlivňuje**, protože klíč je součástí výstupu. |
| **CSS třída pro chráněné e-maily** | `email-protected` | Další třída přidaná k chráněnému elementu. Třída `email-protected` se přidává vždy, protože podle ní skript elementy hledá. Povolena je jedna třída ve tvaru `^-?[A-Za-z_][A-Za-z0-9_-]{0,99}$`. |
| **Náhradní text** | prázdné | Prázdné pole = výchozí text v jazyce stránky (`[Email protected from spam bots]`, česky `[E-mail chráněn před spam boty]` z `.po`). Text místo adresy v režimu obfuskace, než ji skript dekóduje (a trvale bez JavaScriptu). **Jen prostý text**, HTML se escapuje. Max. 200 znaků. |
| **Automaticky detekovat e-maily v obsahu** | **vypnuto** | Zapíná automatickou ochranu všech adres ve výstupu veřejných stránek, viz [Automatická detekce](#automatická-detekce-e-mailů). **Když je vypnutá, chrání se jen adresy vložené přes pomocné metody v šablonách.** |
| **Zobrazit ikonu e-mailu** | zapnuto | Přidá ikonu `bi bi-envelope` (Bootstrap Icons) před text. Uplatní se **jen** v metodě `ProtectedEmailAsync`. |

### Režim a rozsah ochrany

| Nastavení | Výchozí hodnota | Popis |
| --- | --- | --- |
| **Režim ochrany** | Obfuskace | *Obfuskace* nebo *Zobrazit po kliknutí*. Platí pro viditelné adresy a `mailto:` odkazy (automatická detekce i `ProtectedEmailAsync`). Pro jednotlivou adresu lze režim přepsat parametrem metody. |
| **Text tlačítka pro zobrazení** | prázdné | Prázdné pole = výchozí text v jazyce stránky (`Show email`, česky `Zobrazit e-mail`). Text na místě adresy v režimu „Zobrazit po kliknutí“. Prostý text, max. 100 znaků. |
| **Maximální počet zobrazení na IP adresu** | 20 | Kolik adres může jedna IP adresa odhalit v časovém okně. Další požadavky dostanou HTTP 429. |
| **Časové okno limitu (minuty)** | 10 | Délka okna pro limit výše (1–1440 minut). |
| **Chránit e-maily v atributech** | zapnuto | Zpracuje atributy elementů (`title`, `alt`, `value`, `placeholder`, `aria-*`, `data-*`, `content` …), viz [Atributy](#atributy). |
| **Odstranit e-maily ze strukturovaných dat (JSON-LD)** | zapnuto | Odstraní adresy ze `<script type="application/ld+json">`, viz [Strukturovaná data](#strukturovaná-data-json-ld). |

### Nastavení, která zatím nejsou implementována

Následující pole se ve formuláři zobrazují a ukládají, ale **modul je nikde nepoužívá**. Jejich změna nemá žádný účinek:

- Vyloučené CSS selektory (`ExcludedSelectors`). Pro vyloučení použijte atribut `data-no-email-protection`, viz níže.
- Debug režim, Logování a úroveň logování
- Cache a doba platnosti cache
- Vlastní JavaScript a vlastní CSS
- Whitelist a blacklist domén

---

## Automatická detekce e-mailů

Když jsou zapnuté volby **Povolit ochranu** i **Automaticky detekovat e-maily**, modul zpracuje výstup každého shape na veřejných stránkách (`IShapeDisplayEvents`), včetně celého layoutu s `<head>`.

### Viditelný obsah

Zpracování podle zvoleného režimu (obfuskace / zobrazit po kliknutí):

| Situace | Výsledek |
| --- | --- |
| Adresa ve volném textu (`<p>Pište na info@firma.cz</p>`) | Adresa se nahradí chráněným elementem s náhradním textem / textem tlačítka. |
| Adresa jako text odkazu na jinou stránku (`<a href="https://firma.cz">info@firma.cz</a>`, i relativní odkazy) | Adresa uvnitř odkazu se ochrání. Po dekódování nebo odhalení zůstane jako prostý text uvnitř původního odkazu, aby nevznikl vnořený odkaz. Kliknutí na tlačítko „Zobrazit e-mail“ uvnitř odkazu nespustí navigaci. |
| `mailto:` odkaz, jehož text je adresa | Celý odkaz se nahradí chráněným elementem. CSS třídy odkazu se po dekódování obnoví. |
| `mailto:` odkaz s vlastním obsahem (`<a href="mailto:…"><i class="bi"></i> Napište nám</a>`) | Obsah odkazu **zůstane viditelný**, chrání se jen cíl. V režimu po kliknutí se po kliknutí rovnou otevře e-mailový klient. |
| `mailto:` s parametry (`?subject=…&body=…`) | Parametry se zakódují/zašifrují spolu s adresou a v odkazu zůstanou. Zobrazí se jen adresa. |
| `<a>` bez `href`, jehož jediný obsah je adresa | Nahradí se chráněným elementem. Výsledkem je `mailto:` odkaz. |

### `<title>` a meta tagy

Adresa v `<title>` a v atributech elementů v `<head>` (např. `<meta name="author" content="…">`, OpenGraph) se **trvale nahradí** textem `[e-mail]`. Tyto hodnoty čtou hlavně roboti (vyhledávače, sociální sítě), kteří stránku nespouští jako uživatel, takže obnova skriptem by nedávala smysl.

### Atributy

Atributy elementů v `<body>` (např. `title`, `alt`, `value`, `placeholder`, `aria-label`, `data-*`, `content`):

- Adresa v hodnotě atributu se nahradí textem `[e-mail]`.
- Původní hodnota se uloží zakódovaná (XOR) do atributu `data-ep-{název}` a název do seznamu `data-ep-attrs`.
- Klientský skript hodnoty obnoví hned při svém načtení, takže formuláře (`<input value>`) i skripty pracující s `data-*` dostanou původní hodnotu.

Atributy se v **obou režimech** chrání na úrovni obfuskace, protože hodnotu atributu nelze nechat „na kliknutí“, aniž by se rozbila funkce stránky.

**Nezpracovávají se:** atributy s URL (`href`, `src`, `srcset`, `action`, `formaction`, `poster`, `cite`), `style`, `class`, `id`, `type`, `name`, `rel`, obsluhy událostí `on*` (JavaScript) a atributy s neobvyklým názvem (např. s dvojtečkou).

### Strukturovaná data (JSON-LD)

V `<script type="application/ld+json">`:

- Vlastnosti a položky polí, jejichž hodnotou je **jen adresa** (`"email": "info@firma.cz"`, `"mailto:…"`), se **odstraní**.
- Adresy uvnitř delšího textu (např. v `description`) se nahradí textem `[e-mail]`.
- Ostatní data zůstanou zachovaná. JSON se zapíše znovu s escapováním HTML znaků (`<`, `>`, `&`).
- Nevalidní JSON se nezahodí, adresy se v něm jen nahradí textem.

> **Dopad na SEO:** Vyhledávače adresu ve strukturovaných datech neuvidí. Pokud ji tam chcete mít, vypněte volbu *Odstranit e-maily ze strukturovaných dat*, nebo označte daný `<script>` atributem `data-no-email-protection`.

### Co se záměrně nezpracovává

- Obsah prvků `<script>` (kromě JSON-LD), `<style>`, `<textarea>`, `<noscript>`, `<template>` a `<option>`
- Elementy, které už jsou chráněné (`data-encoded`, `data-email-token`)
- **Celá administrace** (rozpoznává se přes `AdminAttribute`). Editory obsahu tak vždy pracují s původními adresami.

### Vyloučení části stránky

Přidejte elementu atribut `data-no-email-protection`. Element a všichni jeho potomci (text, odkazy, atributy, JSON-LD) se pak nezpracují:

```html
<div data-no-email-protection>
    Tato adresa zůstane beze změny: info@firma.cz
</div>
```

### Limity zpracování

- Výstup shape bez znaku `@` se přeskočí (rychlá předkontrola).
- HTML delší než **5 MB** se nezpracuje a do logu se zapíše varování.
- Regulární výraz má **časový limit 250 ms**. Při překročení zůstane HTML beze změny.
- Zpracování je idempotentní: opakované zpracování již chráněného výstupu ho nemění.

---

## Použití v šablonách

V Razor šabloně nejdřív přidejte namespace:

```razor
@using PV.EmailProtectionModule.Extensions
@using PV.EmailProtectionModule.Models
```

### `Orchard.ProtectedEmailAsync(email, displayText, mode, showIcon)` (doporučeno)

Použije nastavení z administrace: režim, klíč, CSS třídu, texty a ikonu.

```razor
@await Orchard.ProtectedEmailAsync("info@firma.cz")

@* Pro tuto adresu vždy "Zobrazit po kliknutí", bez ohledu na globální režim *@
@await Orchard.ProtectedEmailAsync("reditel@firma.cz", mode: EmailProtectionMode.RevealOnClick)

@* Šablona má vlastní ikonu – ikonu modulu nepřidávat *@
@await Orchard.ProtectedEmailAsync("info@firma.cz", showIcon: false)
```

- `showIcon` přepíše volbu **Zobrazit ikonu e-mailu** pro tuto adresu (`null` = podle nastavení).
- Adresu v šabloně **nekódujte vlastním kódem** (`data-encoded`). Modul už zakódovaný element nezpracovává a skript ho
  vždy dekóduje, takže by se na něj nevztahoval režim „Zobrazit po kliknutí“.
- Když je ochrana **vypnutá** (nebo feature modulu není zapnutá), vrátí běžný `mailto:` odkaz s textem `displayText` (nebo adresou).
- Když je ochrana **zapnutá**, `displayText` se nepoužije. Zobrazí se náhradní text, nebo text tlačítka.

### `Orchard.ProtectedEmailLink(email, linkText, key)`

Chráněný odkaz s **vlastním textem**, který zůstane viditelný i po dekódování (vždy režim obfuskace):

```razor
@Orchard.ProtectedEmailLink("info@firma.cz", "Napište nám")
```

### `Orchard.ProtectedEmail(email, displayText, key)` a `Html.ProtectedEmail(email, displayText, key)`

Statické varianty bez přístupu k nastavení:

```razor
@Orchard.ProtectedEmail("info@firma.cz", "[e-mail]")
@Html.ProtectedEmail("info@firma.cz")
```

Tyto metody **nerespektují** hlavní vypínač ani nastavení z administrace. Kódují vždy, **jen v režimu obfuskace**, a použijí klíč z parametru (výchozí 156). Bez zadaného textu zobrazí nepřeložený anglický text `[Email protected from spam bots]`.

### `Orchard.ProtectEmailsInHtmlAsync(html)`

Ochrání všechny adresy v předaném HTML fragmentu podle nastavení (režim, atributy, JSON-LD). Respektuje hlavní vypínač, ale **ne** volbu automatické detekce:

```razor
@await Orchard.ProtectEmailsInHtmlAsync(Model.Html)
```

> **Pozor:** Vstup se považuje za **důvěryhodné HTML** a vrací se neescapovaný. Nepředávejte do této metody vstup od uživatelů.

### Načtení skriptu a stylů

Na veřejných stránkách obsluhovaných MVC (běžné stránky Orchard Core) se skript i styly zaregistrují automaticky. Jinde je zaregistrujte ručně:

```razor
@Orchard.EmailProtectionScript()
@Orchard.EmailProtectionStyles()
```

Obě metody nic nevypisují. Jen zaregistrují resource `EmailProtection` do resource manageru (bez duplicit, kompatibilní s Content Security Policy).

Metody `EmailProtectionUtility.GetDecodeScript()` a `GetProtectionStyles()` vrací **inline** `<script>`/`<style>` a jsou označené jako `[Obsolete]`. Inline skript umí jen režim obfuskace a neobnovuje atributy.

### Použití z kódu (C#)

```csharp
// Služba (DI) – respektuje nastavení
string html  = await _emailProtectionService.CreateProtectedEmailElementAsync("info@firma.cz");
string html2 = await _emailProtectionService.CreateProtectedEmailElementAsync("info@firma.cz", EmailProtectionMode.RevealOnClick);
string page  = await _emailProtectionService.ProtectEmailsInHtmlAsync(rawHtml);

// Statická utilita – vždy escapovaný výstup (TagBuilder), režim obfuskace
IHtmlContent span = EmailProtectionUtility.CreateProtectedEmailHtml("info@firma.cz");
string encoded   = EmailProtectionUtility.EncodeEmail("info@firma.cz", key: 156);
```

---

## Klientský skript

Soubor: `wwwroot/js/email-protection.js` (resource `EmailProtection`, načítá se na konci stránky).

- **Atributy** (`data-ep-attrs`) obnoví ihned při načtení skriptu, ještě před `DOMContentLoaded`.
- **Režim obfuskace:** po načtení DOM dekóduje elementy `.email-protected[data-encoded]` a nahradí je `mailto:` odkazem.
- **Režim „Zobrazit po kliknutí“:** na kliknutí nebo Enter/mezerník na `.email-protected[data-email-token]` pošle `POST` s tokenem na adresu z `data-reveal-url`. Volá jen relativní cestu na stejném webu, cizí URL ignoruje. Při chybě nebo HTTP 429 ponechá tlačítko a do `title` doplní vysvětlení.
- Pomocí `MutationObserver` zpracuje i obsah přidaný později (AJAX, SPA). Kliknutí řeší delegací, takže funguje i pro nový obsah.
- Na odkaz přenese CSS třídy a ostatní atributy, kromě obsluh událostí `on*` a interních atributů modulu.
- Ke kořenovému elementu `<html>` přidá třídu `js-enabled` a odebere `no-js`.
- Neplatný vstup (ne-hex znaky, lichá délka, neplatné UTF-8, řídicí znaky) ignoruje.

Veřejné API pro vlastní skripty:

```js
window.EmailProtection.decodeEmail('9cfddcfeb2ffe6');        // "a@b.cz"
window.EmailProtection.updateProtectedElements(rootElement); // dekóduje a obnoví atributy v daném kořeni
window.EmailProtection.reveal(element);                      // odhalí adresu (režim po kliknutí)
window.EmailProtection.initialize();
```

---

## Endpoint pro režim „Zobrazit po kliknutí“

`POST {PathBase}/email-protection/reveal`

| Požadavek | Hodnota |
| --- | --- |
| Hlavičky | `Content-Type: application/json`, `X-Email-Protection: 1` |
| Tělo | `{ "token": "CfDJ8…" }` |

| Odpověď | Význam |
| --- | --- |
| `200` `{ "email": "info@firma.cz?subject=…" }` | Platný token |
| `400` | Chybí hlavička, neplatný nebo podvržený token, token delší než 4096 znaků |
| `429` + `Retry-After` | IP adresa překročila limit |

Všechny odpovědi mají `Cache-Control: no-store` a `X-Robots-Tag: noindex, nofollow`.

- **Tokeny** jsou šifrované a autentizované (ASP.NET Data Protection, účel `PV.EmailProtectionModule.Reveal.v1`, klíče oddělené pro každého tenanta). Podvržený nebo upravený token server odmítne. Tokeny **nevyprší**, aby fungovaly i stránky z cache. Platí, dokud se nezmění klíče Data Protection.
- **Antiforgery token se nevyžaduje** záměrně. Endpoint nic nemění a cizí web odpověď kvůli same-origin policy nepřečte: vlastní hlavička a JSON vynutí CORS preflight, který server nepovolí. Vyžadování antiforgery tokenu by navíc rozbilo stránky z cache.
- **Rate limit** je pevné časové okno na IP adresu v `IMemoryCache`, odděleně pro každého tenanta. Překročení se zapíše do logu jako varování.

---

## Úroveň ochrany

| Typ sběrače / situace | Obfuskace | Zobrazit po kliknutí |
| --- | --- | --- |
| Robot stáhne HTML a hledá adresy regulárním výrazem (bez JavaScriptu) | ✅ Chráněno | ✅ Chráněno |
| Robot hledá i obvyklé obfuskace (`[at]`, HTML entity) | ✅ Chráněno | ✅ Chráněno |
| Robot zná formát „klíč v prvním bajtu + XOR“ (stejný jako u Cloudflare `data-cfemail`) | ❌ Nechráněno | ✅ Chráněno (adresa ve stránce není) |
| Robot vykreslí stránku v headless prohlížeči (spustí JavaScript), ale nekliká | ❌ Nechráněno | ✅ Chráněno |
| Robot v headless prohlížeči kliká na prvky nebo volá endpoint s tokeny ze stránky | ❌ Nechráněno | ⚠️ Částečně. Získá adresy, ale jen do limitu na IP adresu. Robot s mnoha IP adresami limit obejde. |
| Člověk (ruční sběr, kopírování) | ❌ Nechráněno | ❌ Nechráněno |
| Adresy v atributech elementů | ⚠️ Úroveň obfuskace | ⚠️ Úroveň obfuskace |

**Shrnutí:**

- **Obfuskace** výrazně snižuje spam z plošného, levného sběru adres a návštěvníka nijak neobtěžuje.
- **Zobrazit po kliknutí** zastaví i roboty, kteří spouštějí JavaScript. Za to návštěvník musí kliknout a bez JavaScriptu adresu nezíská.
- Ani jeden režim není bezpečnostní opatření v kryptografickém smyslu. Adresu, kterou zveřejníte na webu, je třeba považovat za veřejnou.

---

## Kde modul ochranu neposkytuje

Adresy na následujících místech zůstanou čitelné. Zkontrolujte je na svém webu.

### Kvůli nastavení

- **Volba „Automaticky detekovat e-maily“ je vypnutá** (výchozí stav). Chrání se jen adresy vložené přes pomocné metody v šablonách.
- **Ochrana je vypnutá hlavním vypínačem.** Výjimkou jsou statické metody `ProtectedEmail`/`ProtectedEmailLink`, které kódují vždy.
- **Vypnuté volby** *Chránit e-maily v atributech* nebo *Odstranit e-maily ze strukturovaných dat*.
- **Části stránky označené `data-no-email-protection`.**

### Místa v HTML stránky

- **Inline JavaScript** (`<script>` bez typu JSON-LD) a **obsluhy událostí** (`onclick="…"`). Kód se záměrně nemění, aby se nerozbil.
- **Atributy s URL:** např. `<a href="https://…?email=info@firma.cz">`, `<img src>`, `<form action="mailto:…">`.
- **Obsah `<textarea>`, `<noscript>`, `<template>` a `<option>`.**
- **Strukturovaná data v jiném formátu než JSON-LD ve `<script>`** (např. JSON vložený do jiného typu skriptu). Microdata (`itemprop`) se zpracují jako běžný text a atributy.
- **Administrace** se nezpracovává nikdy (adresy vidí jen přihlášení uživatelé).

### Výstupy mimo HTML stránky

Modul zpracovává jen HTML vykreslené přes shapes Orchard Core. Nechráněné zůstávají:

- RSS/Atom feedy a sitemap
- GraphQL, REST API a jiné JSON/XML endpointy
- Nahrané soubory a média (PDF, vCard, dokumenty)
- E-maily odesílané webem (notifikace, newslettery)
- HTML generované mimo shape systém (vlastní middleware, `Content(...)` z controlleru apod.)

### Adresy, které automatická detekce nerozpozná

Automatická detekce používá regulární výraz `\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}\b`. Nerozpozná:

- adresy s **diakritikou** nebo jinými ne-ASCII znaky (`jiří@příklad.cz`)
- adresy, jejichž koncová doména (TLD) obsahuje číslice nebo pomlčku (např. punycode `xn--…`)
- adresy zapsané pomocí HTML entit (`info&#64;firma.cz`), ty ale nenajde ani jednoduchý robot

Tyto adresy lze ochránit ručně přes pomocné metody. Kódování (UTF-8) ne-ASCII znaky podporuje.

### Omezení režimu „Zobrazit po kliknutí“

- **Atributy** (`title`, `value`, `data-*` …) se i v tomto režimu chrání jen obfuskací.
- **Rate limit je jen v paměti jednoho serveru.** Při více instancích (web farm) se limit násobí počtem instancí a po restartu aplikace se vynuluje.
- **Za reverzní proxy** bez nastavených `ForwardedHeaders` sdílí všichni návštěvníci jeden limit (viz [Instalace](#instalace-a-požadavky)).
- **Tokeny nevyprší.** Robot si je může nasbírat a odhalovat postupně v rámci limitu, nebo z více IP adres.
- **Pomocné metody `ProtectedEmail`, `ProtectedEmailLink` a `Html.ProtectedEmail`** tento režim nepodporují (jen obfuskace).

### Další omezení

- **Návštěvníci bez JavaScriptu** uvidí místo adresy jen náhradní text, nebo nefunkční tlačítko „Zobrazit e-mail“. Pro ně zvažte alternativní kontakt, např. kontaktní formulář.
- **Čtečky obrazovky** přečtou náhradní text, dokud skript adresu nedekóduje. V režimu po kliknutí je tlačítko přístupné z klávesnice (`role="button"`, `tabindex="0"`).
- **Vyhledávače** spouštějící JavaScript (Google) v režimu obfuskace adresu uvidí a mohou ji indexovat.
- **Dynamic cache Orchard Core:** interakce ochrany s cachovaným výstupem shapes nebyla ověřena. Po zapnutí cache zkontrolujte výstup postupem níže.
- **Náhradní text a text tlačítka** se vypisují tak, jak jsou zadané. Pokud do nich vložíte e-mailovou adresu, bude čitelná.

---

## Ověření ochrany na webu

Nejspolehlivější test je podívat se na web jako robot, tedy stáhnout HTML bez spuštění JavaScriptu a hledat v něm adresy:

```bash
# Hlavní stránky
for url in / /kontakt /o-nas; do
  echo "== $url"
  curl -s "https://vas-web.cz$url" | grep -oE '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}' | sort -u
done

# Výstupy mimo HTML
curl -s https://vas-web.cz/sitemap.xml | grep -c '@'
curl -s https://vas-web.cz/rss         | grep -c '@'
```

Každá nalezená adresa je adresa, kterou modul nechránil. Ve zdrojovém kódu chráněné stránky by měly být jen elementy s `data-encoded`, nebo `data-email-token`, a atributy s textem `[e-mail]`.

Kontrola v prohlížeči:

- **Obfuskace:** po načtení stránky musí být adresy klikatelné `mailto:` odkazy.
- **Zobrazit po kliknutí:** po kliknutí na tlačítko se musí zobrazit adresa. V nástrojích pro vývojáře (záložka Síť) uvidíte požadavek `POST …/email-protection/reveal` s odpovědí 200.
- Pokud zůstane náhradní text nebo tlačítko nereaguje, nenačetl se skript. Zkontrolujte, že šablona vykresluje `FootScript` resources.

---

## Bezpečnost samotného modulu

Modul zasahuje do výstupu všech veřejných stránek, proto obsahuje tato opatření:

- **Escapování:** veškeré generované HTML se skládá přes `TagBuilder`, nebo s explicitním HTML kódováním. E-mail, texty, CSS třída i hodnoty atributů se vždy escapují. Do atributů ani obsahu nelze vložit HTML nebo skript. JSON-LD se zapisuje s escapováním `<`, `>` a `&`.
- **Validace nastavení:** klíč 1–255, tvar CSS třídy, délky textů, rozsahy limitů a platná hodnota režimu. Neplatné hodnoty se neuloží a při výstupu se nahradí výchozími.
- **Bezpečnostně kritické oprávnění** `ManageEmailProtection`.
- **Bez bufferování odpovědí:** ochrana neprobíhá v middleware, takže se do paměti nenačítají velké soubory ani streamované odpovědi.
- **Ochrana proti ReDoS:** časový limit regulárního výrazu a limit velikosti zpracovávaného HTML.
- **Kompatibilita s CSP:** skript a styly se načítají jako externí soubory přes resource manager.
- **Endpoint:** autentizované šifrované tokeny, omezení délky tokenu, rate limit, `no-store`. Klientský skript volá jen relativní cestu na stejném webu.
- **Klientský skript** obnovuje jen atributy s platným názvem a nikdy nenastavuje obsluhy událostí (`on*`).
- **Administrace:** import konfigurace přijímá jen známé klíče se zkontrolovanými hodnotami. Hodnoty z formuláře se v náhledu escapují.

---

## Technické podrobnosti

### Formát kódování (obfuskace a atributy)

```text
hodnota = HEX(klíč) + HEX(bajt₁ XOR klíč) + HEX(bajt₂ XOR klíč) + …
```

- `klíč` je jeden bajt (1–255), bajty jsou UTF-8 reprezentace hodnoty (adresa včetně případného `?subject=…`, nebo celá původní hodnota atributu).
- Příklad: `a@b.cz`, klíč 156 → `9c` `fd dc fe b2 ff e6` → `9cfddcfeb2ffe6`.
- Pro ASCII adresy je formát shodný se staršími verzemi modulu, takže dříve zakódované hodnoty stále fungují.

### Atributy pro obnovu

```html
<!-- Výstup serveru -->
<input type="hidden" name="to" value="[e-mail]" data-ep-value="9cfddcfeb2ffe6" data-ep-attrs="value">

<!-- Po načtení skriptu -->
<input type="hidden" name="to" value="a@b.cz">
```

### Struktura modulu

| Soubor | Účel |
| --- | --- |
| `Services/EmailProtectionService.cs` | Detekce a nahrazení adres v HTML (text, odkazy, atributy, title, JSON-LD), nastavení |
| `Services/EmailRevealService.cs` | Šifrované tokeny a rate limit pro režim „Zobrazit po kliknutí“ |
| `Services/EmailProtectionShapeEvents.cs` | Automatická ochrana výstupu shapes |
| `Controllers/RevealController.cs` | Veřejný endpoint `POST /email-protection/reveal` |
| `Controllers/AdminController.cs` | Informační stránka modulu |
| `Filters/EmailProtectionResourceFilter.cs` | Registrace JS/CSS na veřejných stránkách |
| `Utilities/EmailProtectionUtility.cs` | Kódování, validace, bezpečné sestavení HTML |
| `Extensions/OrchardHelperExtensions.cs`, `EmailProtectionHtmlExtensions.cs` | Pomocné metody pro šablony |
| `Drivers/EmailProtectionSettingsDisplayDriver.cs` | Editor nastavení v Site Settings |
| `wwwroot/js/email-protection.js` | Dekódování, obnova atributů a odhalení po kliknutí v prohlížeči |
| `wwwroot/js/admin-settings.js` | Náhled, test a import/export v nastavení |

---

## Pro vývojáře

### Feature a závislosti

| | |
| --- | --- |
| Feature ID | `PV.EmailProtectionModule` (název „Email Protection“, kategorie Security) |
| Závislosti v manifestu | `OrchardCore.Contents`, `OrchardCore.Settings`, `OrchardCore.Resources` |
| NuGet | `HtmlAgilityPack` 1.13.0; `OrchardCore.DisplayManagement`, `Module.Targets`, `Navigation.Core`, `ResourceManagement`, `Settings` (3.0.1) |
| Licencování | Open-source pod licencí MIT. Žádná část modulu nevyžaduje licenční klíč. |

### Datový model

- Nastavení je sekce `EmailProtectionSettings` v nastavení webu (`ISite`), skupina `emailprotection`.
  Modul nemá migrace, obsahové typy ani indexy.
- Uložení nastavení zavolá `IShellReleaseManager.RequestRelease()`, takže se tenant po uložení znovu načte.
  Editor proto zobrazuje upozornění na restart tenanta (`AddTenantReloadWarningWrapper`). Ruční restart aplikace
  není potřeba, i když to text v editoru tvrdí.
- Rate limit režimu „Zobrazit po kliknutí“ je v `IMemoryCache` (klíč `PV.EmailProtection.Reveal:{tenant}:{ip}:{slot}`).

### Služby a registrace

| Služba | Životnost | Účel |
| --- | --- | --- |
| `IEmailProtectionService` → `EmailProtectionService` | scoped | nastavení, zpracování HTML, sestavení chráněného elementu |
| `IEmailRevealService` → `EmailRevealService` | scoped | tokeny (Data Protection, účel `PV.EmailProtectionModule.Reveal.v1`) a rate limit |
| `IShapeDisplayEvents` → `EmailProtectionShapeEvents` | scoped | automatická ochrana výstupu shapes (jen se zapnutou automatickou detekcí, mimo administraci) |
| `EmailProtectionResourceFilter` | scoped, globální MVC filtr | registrace resources `EmailProtection` na veřejných stránkách |
| `AdminMenu`, `Permissions`, `EmailProtectionSettingsDisplayDriver`, `Configuration.ResourceManifest` | – | menu, oprávnění, editor nastavení, prostředky |

Background tasky modul nemá.

### Controllery a routy

| Controller | Routa | Přístup |
| --- | --- | --- |
| `AdminController.EmailProtectionInfo` | `/Admin/EmailProtection/EmailProtectionInfo` (route `EmailProtection`, vzor `Admin/EmailProtection/{action}`) | `[Admin]`, `ManageEmailProtection` |
| `RevealController.Index` | `POST /email-protection/reveal` (route `EmailProtectionReveal`) | anonymní, bez antiforgery (kap. [Endpoint](#endpoint-pro-režim-zobrazit-po-kliknutí)) |
| nastavení (OrchardCore.Settings) | `/Admin/Settings/emailprotection` | driver vyžaduje `ManageEmailProtection` |

### Oprávnění a menu

- `ManageEmailProtection` („Manage Email Protection settings“, `isSecurityCritical: true`), výchozí stereotyp
  *Administrator*. Popisek v rolích není přeložený.
- Menu: *Nastavení → Zabezpečení → Ochrana e-mailů → Nastavení ochrany* a *→ Informace*. Obě položky vyžadují
  `ManageEmailProtection`.

### Prostředky

| Resource | Soubor |
| --- | --- |
| skript `EmailProtection` | `~/PV.EmailProtectionModule/js/email-protection.js` (na konci stránky) |
| styl `EmailProtection` | `~/PV.EmailProtectionModule/css/email-protection.css` |

Styl neobsahuje žádné texty ani ikony (`content: …`). Texty se berou z nastavení a překládají se přes `.po`, ikonu
řídí volba **Zobrazit ikonu e-mailu** a parametr `showIcon`.

Resources nemají `SetVersion` ani minifikované varianty. Editor nastavení načítá
`css/admin-settings.css` a `js/admin-settings.js` přímo tagy `<link>`/`<script>`.

`admin-settings.js` přidává do editoru:

- validaci klíče, CSS třídy a selektorů,
- náhled konfigurace s ukázkou HTML,
- tlačítko *Random Key*,
- test kódování adresy,
- export a import konfigurace do JSON. Import přijímá jen známé klíče se zkontrolovanými hodnotami.

### Lokalizace

- Texty v šablonách jsou anglicky v `T[…]`, popisky polí jsou v `[Display(Name = …)]` ve ViewModelu.
- Výchozí veřejné texty (`[Email protected from spam bots]`, `Show email`) překládá `EmailProtectionService`
  (kontext `PV.EmailProtectionModule.Services.EmailProtectionService`) v jazyce aktuálního požadavku.
- Český překlad: `Localization/cs/PV.EmailProtectionModule.cs.po`. Pro použití ho zkopírujte do složky
  `Localization/cs/` hostitelské aplikace.

### Známá omezení kódu

- Pole nastavení bez implementace (část [Nastavení, která zatím nejsou implementována](#nastavení-která-zatím-nejsou-implementována))
  se dál zobrazují v editoru. Informační stránka na to upozorňuje.
- Typy a veřejné členy nemají všude XML dokumentaci.

### Vydání na nuget.org

Pushnutí tagu `v<verze>` spustí `.github/workflows/publish.yml`, který modul zabalí a nahraje na nuget.org:

```shell
git tag v3.0.1.1
git push origin v3.0.1.1
```

- Tag musí odpovídat `<Version>` v csproj, volitelně se čtvrtým číslem pro revizi balíčku. To se použije jen
  pro verzi balíčku.
- Vydanou verzi nelze přepsat. Pro každé další vydání použijte vyšší čtvrté číslo.
- ID balíčku je `PatrikVolka.OrchardCore.EmailProtection`, protože předpona `PV.` je na nuget.org rezervovaná. Název
  sestavení i ID funkce zůstávají `PV.EmailProtectionModule`. Soubor `build/PatrikVolka.OrchardCore.EmailProtection.props`
  registruje modul v hostitelské aplikaci, bez něj by se modul neobjevil ve Funkcích. Jeho název musí odpovídat ID balíčku.
- Přihlášení zajišťuje Trusted Publishing na nuget.org (soubor workflow `publish.yml`) a secret repozitáře
  `NUGET_USER` se jménem profilu na nuget.org.
- `PACKAGE.md` je README zobrazené na nuget.org. Odkazy v něm musí být absolutní.

---

## Licence

Modul je open-source pod licencí [MIT](LICENSE). Copyright © 2023–2026 Patrik Volka.
