# Správa bufferu
<!--type:page-->
<!--tags:buffer,memory,performance-->
<!--related:FileTransfer,TransferProtocol-->
----

Babel Hub používá hybridní strategii bufferu pro řízení toku dat při přenosu souborů.

## Režimy bufferu

| Režim        | Podmínka                                    | Chování                               |
|--------------|---------------------------------------------|---------------------------------------|
| MemoryPipe   | `fileSize ≤ availableRam × MemoryModeThreshold` | Celý přenos bufferován v paměti |
| DiskPipe     | Soubor je velký, ale RAM není kritická      | Hybrid: paměťové okno + diskový spill |
| DiskOnly     | `availableRam < CriticalRamMb`              | Veškeré bufferování přes dočasné soubory |

## Klouzavé okno

Každý přenos používá `SlidingWindowBuffer` s konfigurovatelnou velikostí okna (výchozí: 64 chunků, 256 KB každý):

- **Velikost okna**: Řídí kolik chunků je v letu
- **Volné sloty**: Kolik dalších chunků může přijímat přijímač
- **Událost BufferLow**: Spustí se když volné sloty klesnou pod 25% kapacity
- **Řízení toku**: Odesílatel kontroluje `FreeBufferSlots` z `BatchAcknowledgement` před odesláním více dat

## Konfigurace

V `appsettings.json` Babel Hub pod `Abdul:Hub:Buffer`:

| Nastavení                 | Výchozí | Popis                                  |
|---------------------------|---------|----------------------------------------|
| Strategy                  | Auto    | Auto, MemoryPipe, DiskPipe nebo DiskOnly |
| MemoryModeThreshold       | 0.25    | Podíl RAM pro paměťový režim           |
| CriticalRamMb             | 512     | Prahová hodnota RAM pro režim DiskOnly  |
| MinMemoryBufferChunks     | 4       | Minimální chunky v paměťovém bufferu    |
| DefaultWindowChunks       | 64      | Výchozí velikost klouzavého okna       |
| DiskOnlyWindowChunks      | 4       | Velikost okna v režimu jen disk        |
| TempPath                  | ./temp  | Cesta pro dočasné soubory na disku      |
| RamMonitorIntervalSec     | 10      | Interval kontroly RAM                  |
| GracefulFlushOnCritical   | true    | Pokus o graceful flush při kritické RAM |

## Logika automatického režimu

Když je `Strategy` nastaveno na `Auto`, `BufferManager.DetermineMode()` vyhodnocuje:

1. Pokud `availableRam < CriticalRamMb` → **DiskOnly** (bezpečnost: zachování systémové RAM)
2. Pokud `fileSize ≤ availableRam × MemoryModeThreshold` → **MemoryPipe** (rychlost: malý soubor se vejde do RAM)
3. Jinak → **DiskPipe** (hybridní: velký soubor, mírná RAM)