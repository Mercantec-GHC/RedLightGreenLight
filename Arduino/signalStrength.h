#pragma once

#include <Arduino.h>
#include <WiFiNINA.h>
#include "config.h"

inline bool publishEvent(const char* eventName, int data);

int lastSentRssi = 70;
unsigned long lastRssiSample = 0;

inline void resetSignalStrength() {
  lastSentRssi = 70;
}

inline void reportSignalStrength() {
  const unsigned long now = millis();

  if (now - lastRssiSample < RSSI_SAMPLE_INTERVAL_MS) return;
  lastRssiSample = now;

  int rssi = -WiFi.RSSI();

  if (rssi >= lastSentRssi) return;

  if (publishEvent("PlayerMoved", rssi)) {
    lastSentRssi = rssi;
  }
}