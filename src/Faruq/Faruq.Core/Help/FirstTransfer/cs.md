# První přenos
<!--type:page-->
<!--tags:transfer,quickstart-->
<!--related:GettingStarted,FileTransfer,TransferProtocol-->
----

Spuštění prvního přenosu souborů s Abdul.

## Zahájení přenosu

1. Připojte se k Babel Hub pomocí Caduceus, Dalu nebo Emin
2. Přejděte na zdrojový soubor nebo adresář
3. Vyberte soubor a zahajte stahování nebo nahrávání
4. Přenos je přiřazen unikátní `TransferId` a začne streamování chunků

## Životní cyklus přenosu

- **Preparing** — Přenos se připravuje, alokuje se buffer
- **Active** — Chunky se odesílají/přijímají
- **Paused** — Přenos pozastaven uživatelem
- **Completed** — Všechny chunky přijaty a ověřeny
- **Failed** — Přenos narazil na chybu
- **Cancelled** — Přenos zrušen uživatelem

## Průběh chunků

Každý soubor je rozdělen na chunky (výchozí: 256 KB). Průběh se sleduje po chunku:

- Číslo sekvence určuje pozici v souboru
- Klouzavé okno 64 chunků je v letu kdykoliv
- Příjemce odesílá `BatchAcknowledgement` pro potvrzení přijatých rozsahů
- Chybějící sekvence jsou retransmitovány s příznakem `RetryMarker`

## Obnovení

Pokud je přenos přerušen, můžete obnovit od posledního potvrzeného chunku:

- Odešlete `ResumeTransfer` s `LastAckedChunk` a `Hash`
- Server odpoví `TransferReady` s dostupným rozsahem chunků
- Přenos pokračuje od místa přerušení