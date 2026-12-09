#pragma once

#include <Arduino.h>
#include <ArduinoJson.h>
#include <string.h>

enum PlayerState {
  Waiting,
  Ready,
  Playing,
  Lost,
  Won,
  Spectating
};

extern PlayerState playerState;

// Same order as the PlayerState enum. The server sends the state as its name.
const char* const playerStateNames[] = {
  "Waiting", "Ready", "Playing", "Lost", "Won", "Spectating"
};

inline PlayerState parsePlayerState(const char *name) {
  for (int i = 0; i <= Spectating; i++) {
    if (strcmp(name, playerStateNames[i]) == 0) return static_cast<PlayerState>(i);
  }

  return Waiting;
}

#include "display.h"
#include "signalStrength.h"

extern String playerName;
extern bool gameHasStarted;
extern bool redLightActive;
extern String deviceId;

unsigned long lastReadyPressed;

inline void sendEvent(const char *event);

inline void eliminate() {
  playerState = Lost;
  redLightActive = false;

  printEventText("PlayerEliminated");

  turnOffLeds();
}

inline void onGameStarted() {
  gameHasStarted = true;
  redLightActive = false;
  playerState = Playing;

  resetSignalStrength();
}

inline void onGameOver() {
  gameHasStarted = false;
  redLightActive = false;

  if (playerState == Spectating) {
    playerState = Lost;
    printEventText("PlayerJoined", playerName.c_str());
  } else {
    playerState = Lost;
    printEventText("GameOver");
  }
}

inline void onPlayerJoined(JsonVariant data) {
  const char *name = data["name"] | "Unknown";
  const PlayerState state = parsePlayerState(data["state"] | "Waiting");

  playerName = name;
  playerState = state;

  Serial.print(deviceId);
  Serial.print(" received name ");
  Serial.print(name);

  printEventText("PlayerJoined", name);
}

inline void onPlayerWon(JsonVariant data) {
  gameHasStarted = false;
  redLightActive = false;

  // The server sends the winning Player object, but a plain name is accepted too
  const char *winnerName = data.is<JsonObject>() ? (data["name"] | "Unknown") : (data | "Unknown");
  const char *winnerId = data.is<JsonObject>() ? (data["deviceId"] | "") : "";

  bool isMe = deviceId == winnerId;

  playerState = isMe ? Won : Lost;

  if (isMe) {
    Serial.println("You won the game!");

    printEventText("PlayerWon");
  } else {
    Serial.print("Game winner: ");
    Serial.println(winnerName);

    printEventText("PlayerWon", winnerName);
  }

  turnOffLeds();
}

inline void onGreenLight() {
  if (playerState != Playing) return;

  redLightActive = false;

  showLedAll(0);  // green
  showScreenImage(0);
}

inline void onYellowLight() {
  if (playerState != Playing) return;

  redLightActive = false;

  showLedAll(1);  // yellow
  showScreenImage(1);
}

inline void onRedLight() {
  if (playerState != Playing) return;

  redLightActive = true;

  showLedAll(2);  // red
  showScreenImage(2);
}

inline void onPlayerEliminated(JsonVariant data) {
  // Events on this device's own topic have no data, broadcasts contain the eliminated device id
  const char *eliminatedId = data | "";

  if (strlen(eliminatedId) > 0 && deviceId != eliminatedId) return;

  if (playerState != Playing) return;

  eliminate();
}

// Call when the 02 button is pressed
inline void onReadyPressed() {
  if (gameHasStarted || playerState == Spectating) return;

  if (millis() - lastReadyPressed < 500) return;

  lastReadyPressed = millis();

  if (playerState == Won || playerState == Lost) {
    printEventText("PlayerJoined", playerName.c_str());
  }

  if (playerState == Ready) {
    playerState = Waiting;
    sendEvent("PlayerWaiting");
    turnOffLeds();
  } else {
    playerState = Ready;
    sendEvent("PlayerReady");
    showLedAll(3);
  }
}


// Call whenever readMotion() detects movement
inline void onMotionDetected() {
  if (playerState != Playing || !redLightActive) return;

  sendEvent("PlayerEliminated");
  eliminate();
}
