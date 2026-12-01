#include <Arduino_MKRIoTCarrier.h>
#include "Images.h"

extern MKRIoTCarrier carrier;

const uint32_t colors[] = {
  0x004000, 0x404000, 0x400000
};

struct ImageRef {
    const uint16_t* data;
    uint16_t width;
    uint16_t height;
    int scale;
};

enum ImageIndex {
    IMAGE_GREEN,
    IMAGE_YELLOW,
    IMAGE_RED,
    IMAGE_LOGO
};

const ImageRef images[] = {
    { green, 30, 30, 4 },
    { yellow, 30, 30, 4 },
    { red, 30, 30, 4 },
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

void printLine(String text, int y) {
  text = text.substring(0, 14);
  int16_t x1, y1;
  uint16_t w, h;
  carrier.display.getTextBounds(text, 0, y, &x1, &y1, &w, &h);
  carrier.display.setCursor((240 - (int)w) / 2 - x1, y);
  carrier.display.print(text);
}

void showScreenText(String title, String row1, String row2, uint32_t textColor) {
  carrier.display.fillScreen(ST77XX_BLACK);
  carrier.display.setRotation(0);
  carrier.display.setTextSize(3);
  carrier.display.setTextColor(textColor);
  printLine(title, 60);
  carrier.display.setTextSize(2);
  printLine(row1, 120);
  printLine(row2, 160);
}

void showScreenImage(int imageIndex) {
  if (imageIndex < 0 || imageIndex >= 4)
        return;
  
  const ImageRef& img = images[imageIndex];

  carrier.display.setRotation(0);
  carrier.display.fillScreen(ST77XX_BLACK);

  int scaledWidth = img.width * img.scale;
  int scaledHeight = img.height * img.scale;

  int x = (240 - scaledWidth) / 2;
  int y = (240 - scaledHeight) / 2;

  for (int py = 0; py < img.width; py++) {
      for (int px = 0; px < img.height; px++) {

          uint16_t color = pgm_read_word(
              &img.data[py * img.height + px]
          );

          carrier.display.fillRect(
              x + px * img.scale,
              y + py * img.scale,
              img.scale,
              img.scale,
              color
          );
      }
  }
}