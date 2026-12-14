# Game flow

```mermaid
sequenceDiagram
    participant D as Arduino
    participant MQ as MQTT broker
    participant L as MQTTListenerService
    participant GM as GameManager
    participant PS as PlayerService
    participant DB as PostgreSQL
    participant GH as GameHandler
    participant WS as WebSocketService
    participant UI as Web app (Home)

    D->>MQ: rlgl-arduino/{id}/status "online"
    MQ->>L: message
    L->>GM: AddPlayer(id)
    Note over GM: Game full or already joined → ignored
    GM->>PS: PreparePlayerAsync(id, names in game)
    PS->>DB: Player with DeviceId = id?
    alt Arduino has a profile
        Note over PS: Reuse it
    else Free profile that has not played yet
        Note over PS: Reuse it
    else
        Note over PS: New profile with a unique random name
    end
    PS->>DB: Save profile
    Note over GM: Game running → Spectating, else Waiting
    GM->>WS: SendToDeviceById(PlayerJoined { name, state })
    WS->>MQ: rlgl-server/{id}/events
    MQ->>D: PlayerJoined → shows name or "Spectating"
    L->>WS: SendToWebApp(PlayerJoined)
    WS-->>UI: OnSignalR

    opt Swap profile before the game
        UI->>GM: SwapPlayerAsync(deviceId, playerId)
        GM->>PS: SwapPlayerAsync(deviceId, playerId)
        alt Old profile has played rounds
            PS->>DB: Keep old profile for stats
        else
            PS->>DB: Delete old profile
        end
        PS->>DB: Link new profile to the Arduino
        GM->>WS: SendToDeviceById(PlayerJoined { name, state })
        WS->>MQ: rlgl-server/{id}/events
        MQ->>D: shows the new name
    end

    opt Rename a profile
        UI->>GM: RenamePlayerAsync(playerId, name)
        GM->>PS: UpdatePlayerAsync
        PS->>DB: Save name
        GM->>WS: SendToDeviceById(PlayerJoined { name, state }) if in the game
        WS->>MQ: rlgl-server/{id}/events
        MQ->>D: shows the new name
    end

    D->>MQ: rlgl-arduino/{id}/events PlayerReady (touch, again = PlayerWaiting)
    MQ->>L: message
    L->>GM: MarkPlayerAsReadyAsync(id)
    Note over GM: After a game → rematch
    GM->>WS: SendToWebApp(PlayerReady)
    WS-->>UI: OnSignalR
    Note over GM: All players ready → StartGameAsync
    GM->>WS: SendToEveryone(GameStarted)
    WS->>MQ: rlgl-server/all/events
    MQ->>D: GameStarted → Playing
    WS-->>UI: OnSignalR

    loop GameHandler while the game is running
        GH->>GM: ChangeLightAsync(Green / Yellow / Red)
        Note over GH: Random durations from the settings
        GM->>WS: SendToEveryone(GreenLight / YellowLight / RedLight)
        WS->>MQ: rlgl-server/all/events
        MQ->>D: LEDs + screen change colour
        WS-->>UI: OnSignalR

        opt Player gets closer to the router
            D->>MQ: rlgl-arduino/{id}/events PlayerMoved + rssi
            MQ->>L: message
            L->>GM: PlayerMovedAsync(id, rssi)
            GM->>WS: SendToWebApp(PlayerMoved)
            WS-->>UI: Overview dot moves
            Note over GM: Close enough → PlayerWon → EndGameAsync
        end

        opt Arduino moves during Red Light
            Note over D: Arduino eliminates itself
            D->>MQ: rlgl-arduino/{id}/events PlayerEliminated
            MQ->>L: message
            L->>GM: EliminatePlayerAsync(id)
            GM->>WS: SendToDeviceById(PlayerEliminated) + SendToWebApp
            WS->>MQ: rlgl-server/{id}/events
            Note over GM: No players Playing → EndGameAsync
        end
    end

    Note over GM: Players still Playing → Lost
    GM->>DB: Save round results, not for spectators (RoundResultService)
    GM->>WS: SendToEveryone(PlayerWon { winner } or GameOver)
    WS->>MQ: rlgl-server/all/events
    MQ->>D: shows winner / "Game over"
    WS-->>UI: OnSignalR

    D--)MQ: disconnects
    MQ->>L: rlgl-arduino/{id}/status "offline"
    L->>GM: RemovePlayerAsync(id)
    Note over GM: Ends or starts the game if needed
    L->>WS: SendToWebApp(PlayerLeft)
    WS-->>UI: OnSignalR
```