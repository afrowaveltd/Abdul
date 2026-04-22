# Přenos souborů
<!--type:page-->
<!--tags:transfer,files-->
<!--related:FirstTransfer,TransferProtocol,BufferManagement-->
----

Přenos souborů v Abdul používá binární chunk protokol ATP (Abdul Transfer Protocol) přes SignalR.

## Zahájení přenosu

Přenos začíná voláním `InitiateTransfer` na ControlHub:
- Zadejte směr (Download nebo Upload)
- Zadejte ID souborového klienta a cestu k souboru
- Volitelně zadejte cílovou cestu a velikost souboru

Hub vrátí odpověď `TransferReady` s celkovým počtem chunků, hashem a dostupným rozsahem chunků.

## Stavy přenosu

| Stav       | Popis                                    |
|------------|------------------------------------------|
| Pending    | Požadavek na přenos přijat               |
| Preparing  | Buffer se alokuje, peerové se připojují |
| Active     | Chunky tečou                             |
| Paused     | Přenos pozastaven uživatelem            |
| Completed  | Všechny chunky přijaty a ověřeny         |
| Failed     | Přenos narazil na chybu                  |
| Cancelled  | Přenos zrušen uživatelem                 |

## Viditelnost chunků

Během aktivního přenosu můžete sledovat:
- Aktuální číslo sekvence
- Celkový počet chunků
- Procenta průběhu
- Režim bufferu (MemoryPipe, DiskPipe, DiskOnly)
- Přenesené bajty

## Pauza a obnovení

- **Pauza**: Zavolejte `PauseTransfer` — hub označí přenos jako Paused
- **Obnovení**: Zavolejte `ResumeTransfer` s `LastAckedChunk` — přenos pokračuje od tohoto bodu
- Integrita přenosu je ověřena porovnáním hashe při obnově

## Zrušení

Zavolejte `CancelTransfer` pro přerušení přenosu. Hub ho označí jako Cancelled a uvolní prostředky.