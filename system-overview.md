# System overview

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 450}}}%%
flowchart LR
    subgraph Devices["Arduino MKR WiFi 1010 + IoT Carrier (one per player)"]
        P["Player Arduino<br/>motion detection during Red Light,<br/>WiFi RSSI to the router,<br/>touch = ready / unready, LEDs + screen"]
    end

    R{{"Router = goal"}}

    MQ[("MQTT broker")]

    subgraph Docker["Docker"]
        subgraph Web["Web app (Blazor Server)"]
            L["MQTTListenerService<br/>subscribes rlgl-arduino/+/status<br/>and rlgl-arduino/+/events"]
            GM["GameManager<br/>players, game state, settings"]
            PS["PlayerService<br/>reuse / create / swap / rename profiles"]
            RS["RoundResultService<br/>round results, leaderboard"]
            GH["GameHandler<br/>Green → Yellow → Red loop"]
            WS["WebSocketService<br/>sends events to Arduinos and pages"]
            LS["LogService"]
            subgraph Pages["Pages"]
                HP["/ Home<br/>game, settings, players,<br/>profile picker, leaderboard"]
                LG["/logs"]
            end
        end
    end

    DB[("PostgreSQL<br/>Players, RoundResults")]

    P -- "signal strength" --> R
    P -- "rlgl-arduino/{id}/status<br/>rlgl-arduino/{id}/events" --> MQ
    MQ -- "rlgl-arduino/+/status<br/>rlgl-arduino/+/events" --> L
    L -- "player joined, left, ready,<br/>moved, eliminated" --> GM
    L -- "PlayerJoined / PlayerLeft" --> WS
    GH -- "ChangeLightAsync" --> GM
    GM -- "game events" --> WS
    WS -- "rlgl-server/{id}/events<br/>rlgl-server/all/events" --> MQ
    MQ -- "rlgl-server/{id}/events<br/>rlgl-server/all/events" --> P
    WS -- "live updates" --> Pages
    HP -- "reads state, sets settings,<br/>swaps / renames players" --> GM
    HP -- "leaderboard" --> RS
    GM -- "prepare, swap, rename" --> PS
    GM -- "round results" --> RS
    PS --> DB
    RS --> DB
    LS --> LG
```

### MQTT messages

| Topic | Sent by | Events |
|---|---|---|
| `rlgl-arduino/{id}/status` | Arduino | `online` when connected, `offline` when disconnected |
| `rlgl-arduino/{id}/events` | Arduino | `PlayerReady`, `PlayerWaiting`, `PlayerMoved` + RSSI, `PlayerEliminated` |
| `rlgl-server/{id}/events` | Server | `PlayerJoined` with name, `PlayerEliminated` |
| `rlgl-server/all/events` | Server | `GameStarted`, `GreenLight`, `YellowLight`, `RedLight`, `GameOver`, `PlayerWon` |

A player wins when their RSSI to the router is strong enough (close to the goal).

## Player states

```mermaid
stateDiagram-v2
    [*] --> Waiting: joins
    [*] --> Spectating: joins during a game
    Waiting --> Ready: touch
    Ready --> Waiting: touch
    Ready --> Playing: everyone ready
    Playing --> Lost: moves during Red Light / another player wins
    Playing --> Won: reaches the goal
    Won --> Ready: touch (rematch)
    Lost --> Ready: touch (rematch)
    Spectating --> Ready: touch after the game
```