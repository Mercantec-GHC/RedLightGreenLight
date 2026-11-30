#pragma once
#include <stdint.h>

// WiFi of the router, which is also the goal. Players measure their signal strength to it.
const char WIFI_SSID[] = "RedLightGreenLight";
const char WIFI_PASS[] = "RedLight123";

// Game configuration
const bool USE_CASE = false;

// MQTT configuration. MQTT_HOST is the IP of the server on the router's network.
const char MQTT_HOST[] = "192.168.1.138";
const uint16_t MQTT_PORT = 1883;
const uint32_t MQTT_KEEP_ALIVE_MS = 60000;

// How long to wait before trying to connect again
const uint32_t WIFI_RETRY_MS = 2000;
const uint32_t MQTT_RETRY_MS = 2000;

// Signal strength: read every 100 ms and sent when it changes
const uint32_t RSSI_SAMPLE_INTERVAL_MS = 100;