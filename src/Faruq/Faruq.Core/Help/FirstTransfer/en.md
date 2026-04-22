# First Transfer
<!--type:page-->
<!--tags:transfer,quickstart-->
<!--related:GettingStarted,FileTransfer,TransferProtocol-->
----

Starting your first file transfer with Abdul.

## Starting a Transfer

1. Connect to Babel Hub using Caduceus, Dalu, or Emin
2. Navigate to the source file or directory
3. Select the file and initiate a download or upload
4. The transfer is assigned a unique `TransferId` and begins chunk streaming

## Transfer Lifecycle

- **Preparing** — Transfer is being set up, buffer allocated
- **Active** — Chunks are being sent/received
- **Paused** — Transfer paused by user
- **Completed** — All chunks received and verified
- **Failed** — Transfer encountered an error
- **Cancelled** — Transfer cancelled by user

## Chunk Progress

Each file is divided into chunks (default: 256 KB). Progress is tracked per chunk:

- Sequence number indicates position in the file
- A sliding window of 64 chunks is in-flight at any time
- The receiving side sends `BatchAcknowledgement` to confirm received ranges
- Missing sequences are retransmitted with the `RetryMarker` flag

## Resume

If a transfer is interrupted, you can resume from the last acknowledged chunk:

- Send `ResumeTransfer` with `LastAckedChunk` and `Hash`
- The server responds with `TransferReady` containing available chunk range
- Transfer continues from where it left off