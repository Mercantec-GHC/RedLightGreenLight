#pragma once

#include <Arduino.h>
#include <ArduinoJson.h>
#include <string.h>
#include <Arduino_MKRIoTCarrier.h>

#include "State.h"
#include "MovementDetectionAccelerometer.h"

extern MKRIoTCarrier carrier;

// Implemented in MqttConnection.h.
inline bool publishEvent(const char* eventName);

inline void sendEvent(const char* event) {
  if (event == nullptr || event[0] == '\0') {
    return;
  }

  publishEvent(event);
}

inline void handleEvent(const char* event) {
  if (event == nullptr) {
    return;
  }

  if (strcmp(event, "GameStarted") == 0) {
    onGameStarted();
  } else if (strcmp(event, "GameOver") == 0) {
    onGameOver();
  } else if (strcmp(event, "PlayerWon") == 0) {
    onGameOver();
  } else if (strcmp(event, "RedLight") == 0) {

    float x, y, z;

    // Wait up to 100 ms for a fresh accelerometer sample
    unsigned long startTime = millis();

    while (!carrier.IMUmodule.accelerationAvailable() && millis() - startTime < 100) {
    }

    if (carrier.IMUmodule.accelerationAvailable()) {

      // Read the actual accelerometer position
      carrier.IMUmodule.readAcceleration(x, y, z);

      // Save the position when Red Light happens
      savePosition(x, y, z);

      // Activate Red Light after saving the baseline
      onRedLight();

    } else {

      Serial.println("ERROR: No accelerometer sample!");

      // Show Red Light, but don't eliminate without a valid baseline
      onRedLight();
      eliminationEnabled = false;
    }
  } else if (strcmp(event, "YellowLight") == 0) {
    onYellowLight();
  } else if (strcmp(event, "GreenLight") == 0) {
    onGreenLight();
  }
}

// Events which carry JSON data, such as PlayerWon and PlayerEliminated.
inline void handleEvent(const char* event, JsonVariant data) {
  if (event == nullptr) {
    return;
  }

  if (strcmp(event, "PlayerNameReceived") == 0) {
    onPlayerNameReceived(data);
  } else if (strcmp(event, "PlayerWon") == 0) {
    onPlayerWon(data);
  } else if (strcmp(event, "PlayerEliminated") == 0) {
    onPlayerEliminated(data);
  } else {
    handleEvent(event);
  }
}