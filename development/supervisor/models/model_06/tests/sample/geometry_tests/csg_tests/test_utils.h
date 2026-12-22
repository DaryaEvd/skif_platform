#pragma once

#include <fstream>
#include <stdexcept>
#include <string>

#ifndef TEST_DATA_DIR
#error "TEST_DATA_DIR is not defined. Please define it in your CMakeLists.txt."
#endif

inline std::ifstream &open(const std::string &filename) {
  static std::ifstream file;
  if (file.is_open()) {
    file.close();
  }
  file.open(std::string(TEST_DATA_DIR) + "/" + filename);
  if (!file.is_open()) {
    throw std::runtime_error("Failed to open file: " + filename);
  }
  return file;
}
