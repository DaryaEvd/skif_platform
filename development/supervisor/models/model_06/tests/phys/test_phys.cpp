#include <gtest/gtest.h>

int main(int argc, char **argv) {
  std::cout << "========================================\n";
  std::cout << "    Running XRD::phys Unit Tests\n";
  std::cout << "========================================\n";

  ::testing::InitGoogleTest(&argc, argv);
  return RUN_ALL_TESTS();
}
