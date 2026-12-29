# Releasing PV.EmailProtectionModule

For the maintainer. To install the module, see [README.md](README.md).

**English** · [Čeština](#čeština)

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

## Čeština

Pro správce modulu. Instalaci popisuje [README.cs.md](README.cs.md).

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
