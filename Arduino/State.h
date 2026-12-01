#include "api/Common.h"
#include "Adafruit_ST77xx.h"
#pragma once

#include <Arduino.h>
#include <ArduinoJson.h>
#include <string.h>

#include "display.h"
#include "signalStrength.h"

extern String playerName;
extern bool gameHasStarted;
extern bool canOverwriteScreen;
extern bool eliminationEnabled;
extern bool playerEliminated;
extern bool redLightActive;
extern bool playerReady;

// PlayerMoved is throttled so the broker isn't flooded while the player keeps moving
extern unsigned long lastMovedSentAt;
extern const unsigned long MOVED_INTERVAL_MS;
extern String deviceId;

unsigned long lastReadyPressed;

inline void sendEvent(const char *event);

inline void eliminate() {
  playerEliminated = true;
  eliminationEnabled = false;
  redLightActive = false;

  printEventText("PlayerEliminated");

  carrier.leds.clear();
  carrier.leds.show();
}

inline void onGameStarted() {
  gameHasStarted = true;
  canOverwriteScreen = false;
  eliminationEnabled = false;
  playerEliminated = false;
  redLightActive = false;
  playerReady = false;
  resetSignalStrength();
}

inline void onGameOver() {
  gameHasStarted = false;
  canOverwriteScreen = true;
  playerEliminated = false;
  eliminationEnabled = false;
  redLightActive = false;

  printEventText("GameOver");
}

inline void onPlayerNameReceived(JsonVariant data) {
  const char *name = data.is<JsonObject>() ? (data["name"] | "Unknown") : (data | "Unknown");

  playerName = name;

  Serial.print(deviceId);
  Serial.print(" received name ");
  Serial.print(name);

  printEventText("PlayerNameReceived", name);
}

inline void onPlayerWon(JsonVariant data) {
  gameHasStarted = false;
  canOverwriteScreen = true;
  playerEliminated = false;
  eliminationEnabled = false;
  redLightActive = false;

  // The server sends the winning Player object, but a plain name is accepted too
  const char *winnerName = data.is<JsonObject>() ? (data["name"] | "Unknown") : (data | "Unknown");
  const char *winnerId = data.is<JsonObject>() ? (data["id"] | "") : "";

  bool isMe = deviceId == winnerId;

  if (isMe) {
    Serial.println("You won the game!");

    printEventText("PlayerWon");
  } else {
    Serial.print("Game winner: ");
    Serial.println(winnerName);

    printEventText("PlayerWon", winnerName);
  }

  carrier.leds.clear();
  carrier.leds.show();
}

inline void onGreenLight() {
  if (!playerEliminated) {
    eliminationEnabled = false;
    redLightActive = false;
    showLedAll(0);  // green
    showScreenImage(0);
  }
}

inline void onYellowLight() {
  if (!playerEliminated) {
    redLightActive = false;
    eliminationEnabled = false;
    showLedAll(1);  // yellow
    showScreenImage(1);
  }
}

inline void onRedLight() {
  if (!playerEliminated) {
    redLightActive = true;
    eliminationEnabled = gameHasStarted && !playerEliminated;
    showLedAll(2);  // red
    showScreenImage(2);
  }
}

inline void onPlayerEliminated(JsonVariant data) {
  // Events on this device's own topic have no data, broadcasts contain the eliminated device id
  const char *eliminatedId = data | "";

  if (strlen(eliminatedId) > 0 && deviceId != eliminatedId) {
    return;
  }

  if (playerEliminated) {
    return;
  }

  eliminate();
}

// Call when the 02 button is pressed
inline void onReadyPressed() {
  if (playerEliminated) return;

  if (gameHasStarted) return;

  if (millis() - lastReadyPressed < 500) return;

  lastReadyPressed = millis();

  if (canOverwriteScreen) {
    printEventText("PlayerNameReceived", playerName.c_str());

    canOverwriteScreen = false;
  }

  if (playerReady) {
    playerReady = false;
    sendEvent("PlayerWaiting");
    carrier.leds.clear();
    carrier.leds.show();
  } else {
    playerReady = true;
    sendEvent("PlayerReady");
    showLedAll(3);
  }
}


// Call whenever readMotion() detects movement
inline void onMotionDetected() {
  if (!gameHasStarted || !eliminationEnabled || playerEliminated) {
    return;
  }

  sendEvent("PlayerEliminated");
  eliminate();
}
