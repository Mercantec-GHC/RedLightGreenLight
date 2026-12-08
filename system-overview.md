# System overview

```mermaid
%%{init: {"flowchart": {"wrappingWidth": 450}}}%%
flowchart LR
    subgraph Devices["Arduino MKR WiFi 1010 + IoT Carrier (one per player)"]
        P["Player Arduino<br/>IMU motion detection (only acts during Red Light),<br/>WiFi RSSI to the router (negated, 80 far → 25 goal),<br/>TOUCH2 = ready / unready, LEDs + screen"]
    end

    R{{"Router = goal<br/>WiFi 'RedLightGreenLight'"}}

    MQ[("Public MQTT broker<br/>138.199.155.78:1883 (MQTT 3.1.1)")]

    subgraph Docker["Docker compose (deployed with Dokploy + Traefik)"]
        subgraph Web["webapp (Blazor Server) :8080"]
            L["MQTTListenerService<br/>subscribes rlgl-arduino/+/status<br/>and rlgl-arduino/+/events"]
            GM["GameManager (singleton)<br/>Players, State, Settings<br/>(MaxPlayers, Difficulty, custom durations)"]
            GH["GameHandler<br/>Green → Yellow → Red loop<br/>Yellow: 1s Easy, 0.5s Medium, skipped on Hard"]
            WS["WebSocketService<br/>publishes rlgl-server/... + OnSignalR"]
            LS["LogService (ILoggerProvider)"]
            subgraph Pages["Pages"]
                HP["/ Home<br/>TrafficLight, GameSettings, PlayerList,<br/>Overview (racers only)"]
                LG["/logs"]
            end
        end
    end

    P -- "WiFi.RSSI()" --> R
    P -- "rlgl-arduino/{id}/status<br/>rlgl-arduino/{id}/events" --> MQ
    MQ -- "rlgl-arduino/+/status<br/>rlgl-arduino/+/events" --> L
    L -- "player joined, left, ready,<br/>moved, eliminated" --> GM
    L -- "PlayerJoined / PlayerLeft" --> WS
    GH -- "ChangeLightAsync" --> GM
    GM -- "game events" --> WS
    WS -- "rlgl-server/{id}/events<br/>rlgl-server/all/events" --> MQ
    MQ -- "rlgl-server/{id}/events<br/>rlgl-server/all/events" --> P
    WS -- "OnSignalR" --> Pages
    HP -- "reads state, sets settings" --> GM
    LS --> LG
```

### MQTT messages

| Topic | Sent by | Events |
|---|---|---|
| `rlgl-arduino/{id}/status` | Arduino | `online` when connected, `offline` as retained last will |
| `rlgl-arduino/{id}/events` | Arduino | `PlayerReady`, `PlayerWaiting`, `PlayerMoved` + RSSI, `PlayerEliminated` |
| `rlgl-server/{id}/events` | Server | `PlayerJoined` with name and state, `PlayerEliminated` |
| `rlgl-server/all/events` | Server | `GameStarted`, `GreenLight`, `YellowLight`, `RedLight`, `GameOver`, `PlayerWon` |

A player wins when their RSSI reaches `GoalRssi` (25) or lower.

## Player states

```mermaid
stateDiagram-v2
    [*] --> Waiting: joins while no game is running
    [*] --> Spectating: joins while a game is running
    Waiting --> Ready: TOUCH2
    Ready --> Waiting: TOUCH2
    Ready --> Playing: everyone ready (GameStarted)
    Playing --> Lost: moves during Red Light / another player wins
    Playing --> Won: rssi ≤ GoalRssi (25)
    Won --> Ready: TOUCH2 (rematch, everyone reset to Waiting)
    Lost --> Ready: TOUCH2 (rematch)
    Spectating --> Ready: TOUCH2 after the game ends
```