# System overview

```mermaid
flowchart LR
    subgraph Devices["Arduino MKR WiFi 1010"]
        P["Player Arduino<br/>WiFi RSSI (negated, positive 15–70),<br/>Motion detection (IMU), Status LEDs"]
    end

    R{{"Router = goal<br/>WiFi for players, server and viewers"}}

    subgraph Docker["docker-compose"]
        MQ[("Public MQTT broker<br/>138.199.155.78:1883")]

        subgraph Web["webapp (Blazor Server) :8080"]
            L["MQTTListenerService<br/>rlgl-arduino/+/status<br/>rlgl-arduino/+/events"]
            GM["GameManager (singleton)<br/>Players (Rssi: 70–15 positive), State,<br/>MaxPlayers, Difficulty"]
            GH["GameHandler<br/>Green → Yellow 1s → Red<br/>durations by Difficulty"]
            WS["WebSocketService<br/>PublishAsync + OnSignalR"]
            HP["Home (BasePage)<br/>TrafficLight, GameSettings,<br/>PlayerList, Overview"]
        end
    end

    P -- "WiFi.RSSI() to the router" --> R
    P -. "rlgl-server/{id}/status, rlgl-server/{id}/events<br/>(not in sketch yet)" .-> MQ
    MQ -- "rlgl-server/{id}/status, rlgl-server/{id}/events" --> L
    L -- "AddPlayer / RemovePlayer /<br/>MarkReady / MarkWaiting /<br/>PlayerMoved (rssi, wins at GoalRssi) /<br/>Eliminate" --> GM
    L -- "PlayerJoined / PlayerLeft" --> WS
    GH -- "IsGameStarted, ChangeLightAsync" --> GM
    GM -- "SendToDeviceById / SendToEveryone / SendToWebApp" --> WS
    WS -- "rlgl-arduino/{id}/events, rlgl-arduino/all/events" --> MQ
    MQ -. "rlgl-arduino/{id}/events, rlgl-arduino/all/events<br/>(not in sketch yet)" .-> P
    WS -- "OnSignalR → StateHasChanged" --> HP
    HP -- "reads Players, State" --> GM
    HP -- "GameSettings sets MaxPlayers, Difficulty" --> GM
```
