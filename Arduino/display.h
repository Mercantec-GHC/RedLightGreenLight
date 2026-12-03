#include "Adafruit_ST77xx.h"
#include <string.h>
#include <Arduino_MKRIoTCarrier.h>
#include "Images.h"

extern MKRIoTCarrier carrier;

int textSize = 2;
uint32_t textColor = ST77XX_WHITE;
int lineStart = 120;

const uint32_t colors[] = {
  0x004000, 0x404000, 0x400000, 0x000040
};

struct ImageRef {
  const uint16_t* data;
  uint16_t width;
  uint16_t height;
  int scale;
};

const ImageRef images[] = {
  { green, 30, 30, 5 },
  { yellow, 30, 30, 5 },
  { red, 30, 30, 5 },
  { logo, 128, 128, 2 }
};

void showLedAll(int colorIndex) {
  carrier.leds.clear();

  for (int i = 0; i < 5; i++) {
    carrier.leds.setPixelColor(
      i, colors[colorIndex]);
  }

  carrier.leds.show();
}

void turnOffLeds() {
  carrier.leds.clear();
  carrier.leds.show();
}

void clearScreen() {
  carrier.display.fillScreen(ST77XX_BLACK);
}

void printLine(String text, int y = lineStart, int size = textSize, uint32_t color = textColor) {
  text = text.substring(0, 20);

  int16_t x1, y1;
  uint16_t w, h;

  lineStart = y,
  textSize = size;
  textColor = color;

  carrier.display.setTextSize(textSize);
  carrier.display.setTextColor(textColor);

  carrier.display.getTextBounds(text, 0, y, &x1, &y1, &w, &h);
  carrier.display.setCursor((240 - (int)w) / 2 - x1, y);

  carrier.display.print(text);

  lineStart += textSize * 11;
}

void drawButtonArrow(const char* label, uint32_t color = 0x7BEF) {
  carrier.display.fillTriangle(120, 6, 108, 20, 132, 20, color);
  carrier.display.fillRect(116, 20, 9, 12, color);

  printLine(label, 38, 2, color);
}

void showScreenImage(int imageIndex, bool withOffset = false) {
  if (imageIndex < 0 || imageIndex >= 4)
    return;

  const ImageRef& img = images[imageIndex];

  carrier.display.fillScreen(ST77XX_BLACK);

  int scaledWidth = img.width * img.scale;
  int scaledHeight = img.height * img.scale;

  int x = (240 - scaledWidth) / 2;
  int y = ((240 - scaledHeight) / 2) - (withOffset ? 25 : 0);

  for (int py = 0; py < img.width; py++) {
    for (int px = 0; px < img.height; px++) {

      uint16_t color = pgm_read_word(
        &img.data[py * img.height + px]);

      carrier.display.fillRect(
        x + px * img.scale,
        y + py * img.scale,
        img.scale,
        img.scale,
        color);
    }
  }
}


void printEventText(const char* event, const char* data = nullptr) {
  clearScreen();

  if (strcmp(event, "GameOver") == 0) {
    printLine("Game Over", 84, 3, ST77XX_RED);
    printLine("No winner", 117, 2, ST77XX_WHITE);
    printLine("was found");

    drawButtonArrow("Start over");
  } else if (strcmp(event, "PlayerWon") == 0) {
    if (data == nullptr) {
      printLine("You won!", 104, 4, ST77XX_GREEN);
    } else {
      printLine("Game Over", 84, 3, ST77XX_RED);
      printLine("Winner", 117, 2, 0x7BEF);
      printLine(data, 139, 2, ST77XX_WHITE);
    }

    drawButtonArrow("Start over");
  } else if (strcmp(event, "PlayerJoined") == 0) {
    showScreenImage(3, true);

    printLine("Name", 138, 2, 0x7BEF);
    printLine(data, 160, 2, ST77XX_WHITE);

    if (playerState == Spectating) {
      printLine("Spectating", 30, 2, 0x7BEF);
    } else {
      drawButtonArrow("Ready up");
    }
  } else if (strcmp(event, "PlayerEliminated") == 0) {
    printLine("Eliminated", 84, 3, ST77XX_RED);
    printLine("You moved during", 117, 2, ST77XX_WHITE);
    printLine("red light");
  }
}