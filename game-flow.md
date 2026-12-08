# Game flow

```mermaid
sequenceDiagram
    participant D as Arduino
    participant MQ as MQTT broker
    participant L as MQTTListenerService
    participant GM as GameManager
    participant GH as GameHandler
    participant WS as WebSocketService
    participant UI as Web app (Home)

    D->>MQ: rlgl-arduino/{id}/status "online" (retained, will = "offline")
    MQ->>L: message
    L->>GM: AddPlayer(id)
    Note over GM: Unique random name<br/>Game running → Spectating, else Waiting
    GM->>WS: SendToDeviceById(PlayerJoined { name, state })
    WS->>MQ: rlgl-server/{id}/events
    MQ->>D: PlayerJoined → shows name or "Spectating"
    L->>WS: SendToWebApp(PlayerJoined)
    WS-->>UI: OnSignalR

    D->>MQ: rlgl-arduino/{id}/events PlayerReady (TOUCH2, again = PlayerWaiting)
    MQ->>L: message
    L->>GM: MarkPlayerAsReadyAsync(id)
    Note over GM: Previous game finished → everyone reset to Waiting (rematch)
    GM->>WS: SendToWebApp(PlayerReady)
    WS-->>UI: OnSignalR
    Note over GM: All players ready → StartGameAsync<br/>(also checked when a player leaves)
    GM->>WS: SendToEveryone(GameStarted)
    WS->>MQ: rlgl-server/all/events
    MQ->>D: GameStarted → Playing
    WS-->>UI: OnSignalR

    loop GameHandler while IsGameStarted (checks every 100 ms)
        GH->>GM: ChangeLightAsync(Green / Yellow / Red)
        Note over GH: Random durations from Settings<br/>Yellow skipped on Hard
        GM->>WS: SendToEveryone(GreenLight / YellowLight / RedLight)
        WS->>MQ: rlgl-server/all/events
        MQ->>D: LEDs + screen change colour
        WS-->>UI: OnSignalR

        opt Player gets closer to the router
            D->>MQ: rlgl-arduino/{id}/events PlayerMoved + rssi<br/>(sampled every 100 ms, only sent when closer)
            MQ->>L: message
            L->>GM: PlayerMovedAsync(id, rssi)
            GM->>WS: SendToWebApp(PlayerMoved)
            WS-->>UI: Overview dot moves
            Note over GM: rssi ≤ GoalRssi (25) → PlayerWon → EndGameAsync
        end

        opt Arduino moves during Red Light (IMU)
            Note over D: Arduino eliminates itself
            D->>MQ: rlgl-arduino/{id}/events PlayerEliminated
            MQ->>L: message
            L->>GM: EliminatePlayerAsync(id)
            GM->>WS: SendToDeviceById(PlayerEliminated) + SendToWebApp
            WS->>MQ: rlgl-server/{id}/events
            Note over GM: No players Playing → EndGameAsync
        end
    end

    Note over GM: State = Finished<br/>Winner → others Lost
    GM->>WS: SendToEveryone(PlayerWon { winner } or GameOver)
    WS->>MQ: rlgl-server/all/events
    MQ->>D: shows winner / "Game over"
    WS-->>UI: OnSignalR

    D--)MQ: disconnects (broker publishes will "offline")
    MQ->>L: rlgl-arduino/{id}/status "offline"
    L->>GM: RemovePlayerAsync(id)
    Note over GM: Ends the game if nobody is Playing,<br/>starts it if everyone left is ready
    L->>WS: SendToWebApp(PlayerLeft)
    WS-->>UI: OnSignalR
```