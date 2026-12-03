#include "api/Common.h"
#include "Adafruit_ST77xx.h"
#pragma once

#include <Arduino.h>
#include <ArduinoJson.h>
#include <string.h>

#include "display.h"
#include "signalStrength.h"

enum PlayerState {
  Waiting,
  Ready,
  Playing,
  Lost,
  Won,
  Spectating
};

extern String playerName;
extern PlayerState playerState;
extern bool gameHasStarted;
extern bool redLightActive;

// PlayerMoved is throttled so the broker isn't flooded while the player keeps moving
extern unsigned long lastMovedSentAt;
extern const unsigned long MOVED_INTERVAL_MS;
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

  // Players who weren't ready when the game started can only watch
  playerState = playerState == Ready ? Playing : Spectating;

  resetSignalStrength();
}

inline void onGameOver() {
  gameHasStarted = false;
  redLightActive = false;
  playerState = Lost;

  printEventText("GameOver");
}

inline void onPlayerJoined(JsonVariant data) {
  const char *name = data["name"] | "Unknown";
  PlayerState state = static_cast<PlayerState>(data["state"] | 0);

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
  const char *winnerId = data.is<JsonObject>() ? (data["id"] | "") : "";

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
  if (playerState == Lost) return;

  redLightActive = false;

  showLedAll(0);  // green
  showScreenImage(0);
}

inline void onYellowLight() {
  if (playerState == Lost) return;

  redLightActive = false;

  showLedAll(1);  // yellow
  showScreenImage(1);
}

inline void onRedLight() {
  if (playerState == Lost) return;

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
  if (gameHasStarted) return;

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
