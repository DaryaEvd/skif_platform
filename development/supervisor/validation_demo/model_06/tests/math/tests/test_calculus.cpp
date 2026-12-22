#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestCalculus : public ::testing::Test {
protected:
  void SetUp() override {
    x0 = 0.0;
    x1 = 1.0;
    y0 = 0.0;
    y1 = 2.0;
    arr0 = {0.0, 1.0, 2.0};
    arr1 = {2.0, 3.0, 4.0};
  }

  double x0, x1, y0, y1;
  std::array<double, 3> arr0, arr1;
};

TEST_F(TestCalculus, LinearInterpolate) {
  EXPECT_DOUBLE_EQ(linear_interpolate(x0, x0, x1, y0, y1), y0);
  EXPECT_DOUBLE_EQ(linear_interpolate(x1, x0, x1, y0, y1), y1);
  EXPECT_DOUBLE_EQ(linear_interpolate(0.5, x0, x1, y0, y1), 1.0);
  EXPECT_DOUBLE_EQ(linear_interpolate(2.0, x0, x1, y0, y1), 4.0);
}

TEST_F(TestCalculus, LinearInterpolateZeroInterval) {
  EXPECT_DOUBLE_EQ(linear_interpolate(0.5, 1.0, 1.0, y0, y1), y0);
}

TEST_F(TestCalculus, LinearInterpolateArray) {
  auto result = linear_interpolate<3>(0.5, x0, x1, arr0, arr1);
  EXPECT_DOUBLE_EQ(result[0], 1.0);
  EXPECT_DOUBLE_EQ(result[1], 2.0);
  EXPECT_DOUBLE_EQ(result[2], 3.0);
}

TEST_F(TestCalculus, LagrangeInterpolate) {
  std::array<double, 2> args = {0.0, 1.0};
  std::array<double, 2> vals = {0.0, 2.0};
  auto f = lagrange_interpolate<2>(args, vals);
  EXPECT_DOUBLE_EQ(f(0.0), 0.0);
  EXPECT_DOUBLE_EQ(f(0.5), 1.0);
  EXPECT_DOUBLE_EQ(f(1.0), 2.0);

  std::array<double, 3> args3 = {0.0, 1.0, 2.0};
  std::array<double, 3> vals3 = {0.0, 1.0, 4.0};
  auto f2 = lagrange_interpolate<3>(args3, vals3);
  EXPECT_DOUBLE_EQ(f2(0.0), 0.0);
  EXPECT_DOUBLE_EQ(f2(0.5), 0.25);
  EXPECT_DOUBLE_EQ(f2(1.0), 1.0);
  EXPECT_DOUBLE_EQ(f2(1.5), 2.25);
  EXPECT_DOUBLE_EQ(f2(2.0), 4.0);

  std::array<double, 4> args4 = {0.0, 1.0, 2.0, 3.0};
  std::array<double, 4> vals4 = {0.0, 1.0, 8.0, 27.0};
  auto f3 = lagrange_interpolate<4>(args4, vals4);
  EXPECT_DOUBLE_EQ(f3(0.0), 0.0);
  EXPECT_DOUBLE_EQ(f3(0.5), 0.125);
  EXPECT_DOUBLE_EQ(f3(1.0), 1.0);
  EXPECT_DOUBLE_EQ(f3(2.0), 8.0);
  EXPECT_DOUBLE_EQ(f3(2.5), 15.625);
  EXPECT_DOUBLE_EQ(f3(3.0), 27.0);
}

TEST_F(TestCalculus, LagrangeInterpolateWithRepeatedArgs) {
  std::array<double, 2> args = {0.0, 0.0};
  std::array<double, 2> vals = {0.0, 2.0};
  auto f = lagrange_interpolate<2>(args, vals);

  EXPECT_NO_THROW(f(0.5));
}
