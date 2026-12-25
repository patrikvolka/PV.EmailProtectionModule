# Ochrana e-mailů (PV.EmailProtectionModule) – příručka pro administrátora

[English](GUIDE.md) · **Čeština**

Modul **Email Protection** chrání e-mailové adresy zveřejněné na webu před roboty, kteří je sbírají a pak na ně
posílají spam. Návštěvník adresu normálně uvidí a může na ni kliknout. Robot, který si stránku jen stáhne, místo
ní najde nesrozumitelný kód.

Technické podrobnosti pro vývojáře jsou v [README.cs.md](README.cs.md).

> Žádná ochrana není stoprocentní. Adresu zveřejněnou na webu berte jako veřejnou. Modul ale výrazně sníží
> množství spamu z automatického sběru adres.

---

## 1. Zapnutí modulu

1. Otevřete **Nástroje → Funkce**.
2. Vyhledejte **Email Protection** a klikněte na **Zapnout**.

Po zapnutí přibude v menu **Nastavení → Zabezpečení → Ochrana e-mailů** se dvěma stránkami:

- **Nastavení ochrany**: všechna nastavení modulu,
- **Informace**: přehled aktuálního nastavení (s upozorněním, když je ochrana nebo automatická detekce vypnutá),
  popis obou režimů, místa bez ochrany a postup ověření, že ochrana funguje.

## 2. Dva režimy ochrany

| Režim | Jak funguje | Pro koho je vhodný |
| --- | --- | --- |
| **Obfuskace (automatické dekódování)** | Adresa je ve stránce zakódovaná. Prohlížeč návštěvníka ji hned po načtení převede na klikací odkaz. Návštěvník nic nedělá. | Výchozí a doporučená volba pro většinu webů. Zastaví běžné roboty. |
| **Zobrazit po kliknutí (adresa se načte ze serveru)** | Na místě adresy je tlačítko „Zobrazit e-mail“. Adresu web pošle až po kliknutí, a jen omezený počet adres za čas pro jednoho návštěvníka. | Pokud chodí spam i přes obfuskaci. Zastaví i chytřejší roboty, ale návštěvník musí kliknout. |

## 3. Nastavení krok za krokem

Otevřete **Nastavení → Zabezpečení → Ochrana e-mailů → Nastavení ochrany**.

### Základní nastavení

| Pole | Co zadat |
| --- | --- |
| **Povolit ochranu e-mailů** | Hlavní vypínač modulu. Nechte zapnuté. |
| **Kódovací klíč** | Libovolné číslo 1–255. Na úroveň ochrany nemá vliv, není potřeba ho měnit. |
| **CSS třída pro chráněné e-maily** | Nechte `email-protected`. Mění ji jen vývojář kvůli vzhledu. |
| **Náhradní text** | Text, který se zobrazí místo adresy, než ji prohlížeč dekóduje, nebo trvale, pokud má návštěvník vypnutý JavaScript. Jen prostý text, nikdy ne e-mailová adresa. Necháte-li pole prázdné, použije se výchozí text v jazyce webu („[E-mail chráněn před spam boty]“). |
| **Automaticky detekovat e-maily v obsahu** | **Doporučujeme zapnout.** Modul pak sám najde a ochrání všechny adresy na veřejných stránkách, i ty, které napíšete do textu článku nebo stránky. Když je vypnuté, chrání se jen adresy, které do šablon vložil vývojář. |
| **Zobrazit ikonu e-mailu** | Ikona obálky před adresou. Platí jen pro adresy vložené vývojářem v šablonách. |

### Režim ochrany

| Pole | Co zadat |
| --- | --- |
| **Režim ochrany** | *Obfuskace* nebo *Zobrazit po kliknutí* (kapitola 2). |
| **Text tlačítka pro zobrazení** | Text tlačítka v režimu *Zobrazit po kliknutí*. Necháte-li pole prázdné, použije se výchozí text v jazyce webu („Zobrazit e-mail“). |
| **Maximální počet zobrazení na IP adresu** | Kolik adres smí jeden návštěvník zobrazit v časovém okně. Výchozí hodnota 20 běžnému návštěvníkovi bohatě stačí. |
| **Časové okno limitu (minuty)** | Délka okna pro limit výše. Výchozí 10 minut. |
| **Chránit e-maily v atributech** | Chrání adresy ukryté v popiscích, bublinách a formulářových polích. Nechte zapnuté. |
| **Odstranit e-maily ze strukturovaných dat (JSON-LD)** | Odstraní adresu z údajů, které web předává vyhledávačům. Zapnuto = Google adresu ve strukturovaných datech neuvidí. Chcete-li, aby ji Google znal (například pro kartu firmy), vypněte. |

### Ostatní sekce

Sekce **Pokročilá nastavení**, cache, logování a filtrování domén (whitelist a blacklist) se ukládají, ale **zatím
nemají žádný vliv**. Nemusíte je vyplňovat.

Na konci stránky jsou pomocné nástroje: **náhled konfigurace**, **test kódování** (zadáte adresu a uvidíte, jak bude
vypadat ve stránce), tlačítko pro náhodný klíč a **export / import konfigurace** do souboru. Export se hodí pro
přenos nastavení na jiný web.

Nakonec klikněte na **Uložit**. Web se po uložení sám krátce znovu načte, nastavení platí hned.

## 4. Běžné úlohy

### Ověření, že ochrana funguje

1. Otevřete veřejnou stránku s e-mailovou adresou (například Kontakt).
2. Adresa musí být normálně vidět a po kliknutí otevřít poštovní program (v režimu *Zobrazit po kliknutí* nejdřív
   klikněte na tlačítko).
3. Klikněte pravým tlačítkem do stránky a zvolte **Zobrazit zdrojový kód stránky**. Vyhledejte (Ctrl+F) svou
   adresu. **Ve zdrojovém kódu nesmí být nalezena.** Místo ní uvidíte kód v atributu `data-encoded`, případně
   `data-email-token`.

### Část stránky bez ochrany

Pokud má být někde adresa vidět v původní podobě (například v ukázce kódu), požádejte vývojáře, ať elementu
přidá atribut `data-no-email-protection`.

### Dočasné vypnutí ochrany

Vypněte **Povolit ochranu e-mailů** a uložte. Adresy se pak zobrazí bez ochrany.

## 5. Kde modul adresy nechrání

Adresy na těchto místech zůstanou čitelné. Pokud tam adresy máte, zvažte, zda je tam opravdu potřebujete:

- RSS, mapa webu (sitemap) a jiné výstupy, které nejsou běžnou webovou stránkou,
- nahrané soubory (PDF, dokumenty, vizitky),
- e-maily, které web odesílá,
- administrace (tu vidí jen přihlášení uživatelé, ochrana tam není potřeba),
- adresy s diakritikou (`jiří@příklad.cz`), automatická detekce je nepozná.

Návštěvníci s vypnutým JavaScriptem uvidí jen náhradní text nebo nefunkční tlačítko. Pro ně je dobré mít na webu
i kontaktní formulář.

## 6. Kdo smí modul spravovat

| Oprávnění | Co umožňuje |
| --- | --- |
| **Manage Email Protection settings** | Nastavení ochrany a stránka Informace. Ve výchozím stavu ho má jen role **Administrator**. |

Oprávnění je označené jako bezpečnostně citlivé, protože nastavení ovlivňuje všechny veřejné stránky. Přidělujte ho
jen administrátorům (**Řízení přístupu → Role**).

## 7. Časté problémy

| Problém | Řešení |
| --- | --- |
| Místo adresy je trvale vidět náhradní text (např. „[E-mail chráněn před spam boty]“) | V prohlížeči se nenačetl skript modulu. Zkuste stránku obnovit (Ctrl+F5). Pokud to nepomůže, obraťte se na vývojáře, šablona webu musí načítat skripty modulů. |
| Tlačítko „Zobrazit e-mail“ nereaguje | Stejná příčina jako výše, nebo návštěvník překročil limit zobrazení. Po uplynutí časového okna (výchozí 10 minut) to půjde znovu. |
| Adresa napsaná v textu článku je ve zdrojovém kódu čitelná | Zapněte **Automaticky detekovat e-maily v obsahu** (kapitola 3). |
| V titulku stránky nebo v popisu pro sociální sítě je místo adresy `[e-mail]` | To je záměr. Tato místa čtou hlavně roboti, proto se adresa nahrazuje trvale. |
| Po přepnutí na *Zobrazit po kliknutí* je adresa někde pořád vidět bez kliknutí | To místo nechrání modul, ale vlastní kód šablony. Požádejte vývojáře, ať adresu vloží pomocnou metodou modulu `ProtectedEmailAsync`. Zkontrolujte také, že se stránka nenačetla z mezipaměti prohlížeče (Ctrl+F5). |
| Google neukazuje e-mail v kartě firmy | Vypněte **Odstranit e-maily ze strukturovaných dat (JSON-LD)**. |
| Změna v pokročilých nastaveních nic neudělala | Tyto sekce zatím nemají vliv (kapitola 3, Ostatní sekce). |
| Text tlačítka nebo náhradní text je v jiném jazyce než web | Vymažte pole **Náhradní text** a **Text tlačítka pro zobrazení**. Použije se výchozí text v jazyce webu. Případně zadejte vlastní text (kapitola 3). |
