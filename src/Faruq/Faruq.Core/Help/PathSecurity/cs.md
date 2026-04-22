# Zabezpečení PathGuard
<!--type:page-->
<!--tags:security,paths,pathguard-->
<!--related:Configuration,FilePermissions-->
----

PathGuard je 6krokový validační pipeline Abdul, který chrání souborové servery před neoprávněným přístupem.

## Pipeline

Každý požadavek na přístup k souboru na Atlas prochází těmito kroky:

| Krok | Název             | Co děle                                                      |
|------|-------------------|--------------------------------------------------------------|
| 1    | Kanonizace         | Resolvuje `..`, `.` a relativní segmenty přes `Path.GetFullPath()` |
| 2    | Kontrola symlinků  | Resolvuje nebo odmítá symlinky podle nastavení `FollowSymlinks` |
| 3    | Zákázané cesty     | Odmítá přístup k systémovým adresářům a konfigurovaným `DeniedPaths` |
| 4    | Povolené cesty     | Vyžaduje shodu cest s konfigurovanými prefixy `AllowedPaths` |
| 5    | Cross-mount kontrola | Na Linuxu blokuje přístup přes mount body pokud není povoleno |
| 6    | Oprávnění          | Rezervováno pro budoucí vynucování oprávnění                 |

## Zákázané cesty (vestavěné)

- **Linux:** `/bin`, `/sbin`, `/usr`, `/etc`, `/boot`, `/dev`, `/proc`, `/sys`, `/root`, `/var/run`, `/var/log`
- **Windows:** `C:\Windows`, `C:\Program Files`, `C:\ProgramData`, `C:\Users\Administrator`, `C:\$Recycle.Bin`

Další zákázané cesty lze přidat přes `FileSystem.DeniedPaths` v konfiguraci Atlas.

## Povolené cesty

Nakonfigurujte, které adresáře Atlas zpřístupní, v `FileSystem.AllowedPaths`:

```json
"AllowedPaths": [ "/data/projects", "/data/shared" ]
```

Pokud je `AllowedPaths` prázdné, jsou povoleny všechny cesty (nedoporučeno pro produkci).

## Ochrana symlinků

Když je `FollowSymlinks` `false` (výchozí):
- Jakákoliv cesta, která je nebo obsahuje symlink, je **odmítnuta**
- To zabraňuje symlink útokům, které by mohly uniknout z povolených adresářů

Když je `FollowSymlinks` `true`:
- Symlinky jsou resolvovány na jejich skutečné cíle
- Skutečný cíl musí stále projít všemi kontrolami pipeline