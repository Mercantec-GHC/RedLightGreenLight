#pragma once

#include <Arduino.h>
#include <WiFiNINA.h>
#include "config.h"

// Implemented in MqttConnection.h.
inline bool publishEvent(const char* eventName, int data);

// The router is the goal, so the WiFi signal strength tells how close the player is to it.
// Every new reading is sent as PlayerMoved, the server only keeps the strongest one.
int lastSentRssi = 0;
unsigned long lastRssiSample = 0;

// Call while connected to MQTT. Not printed, because it runs many times a second.
inline void reportSignalStrength() {
  const unsigned long now = millis();

  if (now - lastRssiSample < RSSI_SAMPLE_INTERVAL_MS) return;
  lastRssiSample = now;

  int rssi = WiFi.RSSI();

  // The WiFi chip only updates the value now and then, so the same reading isn't sent twice
  if (rssi == lastSentRssi) return;

  if (publishEvent("PlayerMoved", rssi)) {
    lastSentRssi = rssi;
  }
}