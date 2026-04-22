# Demand Queue
<!--type:page-->
<!--tags:demand,cache,ondemand-->
<!--related:FileTransfer,Configuration-->
----

The Demand Queue provides on-demand file caching through Babel Hub.

## How It Works

1. A UserClient requests a file via `RequestFileOnDemand`
2. Babel Hub creates a `DemandItem` and checks if the FileClient (Atlas) is online
3. If Atlas is online, Babel sends `PrepareOnDemandFile` to it
4. Atlas downloads the file and caches it on the Babel Hub server
5. Atlas reports availability via `OnDemandFileAvailable`
6. Babel serves the cached file to the requesting client
7. If `DeleteAfterDelivery` is true, the cache entry is removed

## Demand Status Flow

```
Requested → PendingAvailability → DownloadingToHub → AvailableOnHub → Delivering → Delivered
                                                    ↓
                                                 Expired
```

On failure: `Failed` (with auto-retry up to `MaxRetries`)

## Configuration

Demand Queue settings are in Babel Hub's `appsettings.json` under `Abdul:Hub:Demand`:

| Setting                | Default       | Description                          |
|------------------------|---------------|--------------------------------------|
| CacheDirectory         | ./demand-cache| Where cached files are stored        |
| MaxCacheSizeMb         | 51200         | Maximum total cache size             |
| DefaultTtlMinutes      | 60            | Default time-to-live for cached items|
| DeleteAfterDelivery    | true          | Delete cache after successful delivery|
| AutoRetryOnFailure     | true          | Auto-retry failed demands            |
| MaxRetries             | 3             | Maximum retry attempts               |

## Offline Servers

If the FileClient (Atlas) is offline when a demand is created, the status is set to `PendingAvailability`. When Atlas comes back online, all pending demands are forwarded to it via `PrepareOnDemandFile`.