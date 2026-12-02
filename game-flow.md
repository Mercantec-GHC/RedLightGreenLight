# Game flow

```mermaid
sequenceDiagram
    participant D as Device (MQTT)
    participant MQ as MQTT broker
    participant L as MQTTListenerService
    participant GM as GameManager
    participant GH as GameHandler
    participant WS as WebSocketService
    participant UI as Home

    D->>MQ: rlgl-server/{id}/status "online"
    MQ->>L: message
    L->>GM: AddPlayer(id)
    L->>WS: SendToWebApp(PlayerJoined)
    WS-->>UI: OnSignalR

    D->>MQ: rlgl-server/{id}/events PlayerReady
    MQ->>L: message
    L->>GM: MarkPlayerAsReadyAsync(id)
    GM->>WS: SendToWebApp(PlayerReady)
    Note over GM: All ready → StartGameAsync<br/>(needs ≥2 players)
    GM->>WS: SendToEveryone(GameStarted)
    WS->>MQ: rlgl-arduino/all/events
    WS-->>UI: OnSignalR

    loop GameHandler polls every 250ms, runs while IsGameStarted
        GH->>GM: ChangeLightAsync(Green/Yellow/Red)
        GM->>WS: SendToEveryone(light event)
        WS->>MQ: rlgl-arduino/all/events
        WS-->>UI: OnSignalR
        opt Device reports
            D->>MQ: rlgl-server/{id}/events PlayerMoved + rssi (each new reading, filtered on Arduino)
            MQ->>L: message
            L->>GM: PlayerMovedAsync(id, rssi)
            Note over GM: rssi never eliminates, Arduino filters only increasing signal strength
            GM->>WS: SendToWebApp(PlayerMoved)
            Note over GM: rssi ≤ GoalRssi (15) → PlayerWon → EndGameAsync
            D->>MQ: rlgl-server/{id}/events PlayerMoved (accelerometer, no rssi)
            MQ->>L: message
            L->>GM: PlayerMovedAsync (log only)
            D->>MQ: rlgl-server/{id}/events PlayerEliminated
            MQ->>L: message
            L->>GM: EliminatePlayerAsync(id)
            GM->>WS: SendToDeviceById(PlayerEliminated) + SendToWebApp
            WS->>MQ: rlgl-arduino/{id}/events
        end
    end

    Note over GM: No players Playing → EndGameAsync
    GM->>WS: SendToEveryone(GameOver or PlayerWon)
    WS->>MQ: rlgl-arduino/all/events
    WS-->>UI: OnSignalR

    D->>MQ: rlgl-server/{id}/status "offline"
    MQ->>L: message
    L->>GM: RemovePlayerAsync(id)
    L->>WS: SendToWebApp(PlayerLeft)
```
