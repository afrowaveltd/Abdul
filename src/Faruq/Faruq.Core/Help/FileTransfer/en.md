# File Transfer
<!--type:page-->
<!--tags:transfer,files-->
<!--related:FirstTransfer,TransferProtocol,BufferManagement-->
----

File transfers in Abdul use the ATP (Abdul Transfer Protocol) binary chunk protocol over SignalR.

## Starting a Transfer

A transfer begins with `InitiateTransfer` on ControlHub:
- Specify direction (Download or Upload)
- Specify the file client ID and file path
- Optionally specify destination path and file size

The hub returns a `TransferReady` response with total chunks, hash, and available chunk range.

## Transfer States

| State      | Description                              |
|------------|------------------------------------------|
| Pending    | Transfer request received                |
| Preparing  | Buffer being allocated, connecting peers |
| Active     | Chunks are flowing                       |
| Paused     | Transfer paused by user                  |
| Completed  | All chunks received and verified         |
| Failed     | Transfer encountered an error           |
| Cancelled  | Transfer cancelled by user               |

## Chunk Visibility

During an active transfer, you can observe:
- Current sequence number
- Total chunks
- Progress percentage
- Buffer mode (MemoryPipe, DiskPipe, DiskOnly)
- Bytes transferred

## Pause and Resume

- **Pause**: Call `PauseTransfer` — the hub marks the transfer as Paused
- **Resume**: Call `ResumeTransfer` with `LastAckedChunk` — transfer continues from that point
- Transfer integrity is verified by hash comparison on resume

## Cancel

Call `CancelTransfer` to abort a transfer. The hub marks it as Cancelled and cleans up resources.