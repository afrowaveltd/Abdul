# Fronta poptávky
<!--type:page-->
<!--tags:demand,cache,ondemand-->
<!--related:FileTransfer,Configuration-->
----

Fronta poptávky poskytuje cache souborů na vyžádání přes Babel Hub.

## Jak to funguje

1. Uživatelský klient požádá o soubor přes `RequestFileOnDemand`
2. Babel Hub vytvoří `DemandItem` a zkontroluje, zda je FileClient (Atlas) online
3. Pokud je Atlas online, Babel mu odešle `PrepareOnDemandFile`
4. Atlas stáhne soubor a uloží ho do cache na serveru Babel Hub
5. Atlas nahlásí dostupnost přes `OnDemandFileAvailable`
6. Babel poskytne cachovaný soubor žádajícímu klientovi
7. Pokud je `DeleteAfterDelivery` true, záznam v cache je odstraněn

## Tok stavů poptávky

```
Requested → PendingAvailability → DownloadingToHub → AvailableOnHub → Delivering → Delivered
                                                    ↓
                                                 Expired
```

Při selhání: `Failed` (s automatickým opakováním až do `MaxRetries`)

## Konfigurace

Nastavení fronty poptávky jsou v `appsettings.json` Babel Hub pod `Abdul:Hub:Demand`:

| Nastavení              | Výchozí       | Popis                                |
|------------------------|---------------|--------------------------------------|
| CacheDirectory         | ./demand-cache| Kde jsou uloženy cachované soubory    |
| MaxCacheSizeMb         | 51200         | Maximální celková velikost cache     |
| DefaultTtlMinutes      | 60            | Výchozí time-to-live pro cachované položky|
| DeleteAfterDelivery    | true          | Smazat cache po úspěšném doručení   |
| AutoRetryOnFailure     | true          | Automaticky opakovat selhané poptávky|
| MaxRetries             | 3             | Maximální počet pokusů o opakování  |

## Offline servery

Pokud je FileClient (Atlas) offline při vytvoření poptávky, stav je nastaven na `PendingAvailability`. Když se Atlas vrátí online, všechny čekající poptávky jsou mu předány přes `PrepareOnDemandFile`.