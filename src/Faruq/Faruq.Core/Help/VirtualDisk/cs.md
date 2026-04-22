# Virtuální disk (Emin)
<!--type:contextual-->
<!--tags:emin,vfs,mount-->
<!--related:Configuration,GettingStarted-->
----

Emin připojuje vzdálené soubory jako lokální virtuální souborový systém, takže síťové soubory vypadají jako místní disk.

## Jak to funguje

Emin poskytuje virtuální souborový systém (VFS), který se zobrazuje jako:
- **Windows**: Písmeno disku (výchozí: `Z:`) pomocí Dokany
- **Linux**: Přípojný bod (výchozí: `/mnt/abdul`) pomocí FUSE

Všechny operace se soubory prochází přes VFS provider, který stahuje data z Babel Hub na vyžádání.

## Připojení

Emin se automaticky připojí při spuštění na základě konfigurace:

```
Windows: Z:\ → Babel Hub → Souborové servery Atlas
Linux: /mnt/abdul/ → Babel Hub → Souborové servery Atlas
```

## Úrovně cache

| Velikost souboru | Strategie |
|------------------|-----------|
| Malý (< 10 MB) | Cachován celý při prvním přístupu |
| Střední (10–500 MB) | Prefetch čtení-napřed v 64 KB chunkách |
| Velký (> 500 MB) | Na vyžádání, bez prefetch |

Metadata (výpisy adresářů, atributy) je cachováno po dobu 30 sekund ve výchozím nastavení.

## Konfigurace

Klíčová nastavení v sekci `Abdul:Emin`:
- `DriveLetter` / `MountPoint` — Kde připojit
- `Cache.MaxContentCacheMb` — Celková velikost cache (výchozí: 2048 MB)
- `Cache.PrefetchEnabled` — Povolit prefetch čtení-napřed
- `FileSystem.ReadOnly` — Připojit jako jen pro čtení