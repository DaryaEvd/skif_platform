#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestVector3D : public ::testing::Test {
protected:
  void SetUp() override {
    v1 = Vector3D(1.0, 2.0, 3.0);
    v2 = Vector3D(4.0, 5.0, 6.0);
    zero = Vector3D::zeros();
  }

  Vector3D v1, v2, zero;
};

TEST_F(TestVector3D, ConstructorAndZeros) {
  Vector3D v(1.5, 2.5, 3.5);
  EXPECT_DOUBLE_EQ(v.x_, 1.5);
  EXPECT_DOUBLE_EQ(v.y_, 2.5);
  EXPECT_DOUBLE_EQ(v.z_, 3.5);

  EXPECT_DOUBLE_EQ(zero.x_, 0.0);
  EXPECT_DOUBLE_EQ(zero.y_, 0.0);
  EXPECT_DOUBLE_EQ(zero.z_, 0.0);
}

TEST_F(TestVector3D, Length) {
  Vector3D v(3.0, 4.0, 0.0);
  EXPECT_DOUBLE_EQ(v.length(), 5.0);

  EXPECT_DOUBLE_EQ(zero.length(), 0.0);
}

TEST_F(TestVector3D, Norm) {
  Vector3D v(3.0, 4.0, 0.0);
  v.norm();
  EXPECT_NEAR(v.length(), 1.0, 1e-15);

  Vector3D z = zero;
  z.norm();
  EXPECT_DOUBLE_EQ(z.x_, 0.0);
  EXPECT_DOUBLE_EQ(z.y_, 0.0);
  EXPECT_DOUBLE_EQ(z.z_, 0.0);
}

TEST_F(TestVector3D, Addition) {
  Vector3D result = v1 + v2;
  EXPECT_DOUBLE_EQ(result.x_, 5.0);
  EXPECT_DOUBLE_EQ(result.y_, 7.0);
  EXPECT_DOUBLE_EQ(result.z_, 9.0);

  Vector3D v = v1;
  v += v2;
  EXPECT_DOUBLE_EQ(v.x_, 5.0);
  EXPECT_DOUBLE_EQ(v.y_, 7.0);
  EXPECT_DOUBLE_EQ(v.z_, 9.0);
}

TEST_F(TestVector3D, Subtraction) {
  Vector3D result = v1 - v2;
  EXPECT_DOUBLE_EQ(result.x_, -3.0);
  EXPECT_DOUBLE_EQ(result.y_, -3.0);
  EXPECT_DOUBLE_EQ(result.z_, -3.0);

  Vector3D v = v1;
  v -= v2;
  EXPECT_DOUBLE_EQ(v.x_, -3.0);
  EXPECT_DOUBLE_EQ(v.y_, -3.0);
  EXPECT_DOUBLE_EQ(v.z_, -3.0);

  Vector3D neg = -v1;
  EXPECT_DOUBLE_EQ(neg.x_, -1.0);
  EXPECT_DOUBLE_EQ(neg.y_, -2.0);
  EXPECT_DOUBLE_EQ(neg.z_, -3.0);
}

TEST_F(TestVector3D, ScalarMultiplication) {
  Vector3D result = v1 * 2.0;
  EXPECT_DOUBLE_EQ(result.x_, 2.0);
  EXPECT_DOUBLE_EQ(result.y_, 4.0);
  EXPECT_DOUBLE_EQ(result.z_, 6.0);

  result = 3.0 * v1;
  EXPECT_DOUBLE_EQ(result.x_, 3.0);
  EXPECT_DOUBLE_EQ(result.y_, 6.0);
  EXPECT_DOUBLE_EQ(result.z_, 9.0);

  Vector3D v = v1;
  v *= 2.0;
  EXPECT_DOUBLE_EQ(v.x_, 2.0);
  EXPECT_DOUBLE_EQ(v.y_, 4.0);
  EXPECT_DOUBLE_EQ(v.z_, 6.0);
}

TEST_F(TestVector3D, ScalarDivision) {
  Vector3D result = v1 / 2.0;
  EXPECT_DOUBLE_EQ(result.x_, 0.5);
  EXPECT_DOUBLE_EQ(result.y_, 1.0);
  EXPECT_DOUBLE_EQ(result.z_, 1.5);

  Vector3D v = v1;
  v /= 2.0;
  EXPECT_DOUBLE_EQ(v.x_, 0.5);
  EXPECT_DOUBLE_EQ(v.y_, 1.0);
  EXPECT_DOUBLE_EQ(v.z_, 1.5);

  EXPECT_THROW(v1 / 0.0, std::runtime_error);
}

TEST_F(TestVector3D, IndexOperator) {
  EXPECT_DOUBLE_EQ(v1[0], 1.0);
  EXPECT_DOUBLE_EQ(v1[1], 2.0);
  EXPECT_DOUBLE_EQ(v1[2], 3.0);

  const Vector3D cv(1.0, 2.0, 3.0);
  EXPECT_DOUBLE_EQ(cv[0], 1.0);
  EXPECT_DOUBLE_EQ(cv[1], 2.0);
  EXPECT_DOUBLE_EQ(cv[2], 3.0);

  EXPECT_THROW(v1[3], std::runtime_error);
}

TEST_F(TestVector3D, ComparisonOperators) {
  Vector3D v(1.0, 2.0, 3.0);
  EXPECT_TRUE(v1 == v);
  EXPECT_FALSE(v1 != v);
  EXPECT_TRUE(v1 != v2);
}

TEST_F(TestVector3D, HadamardProduct) {
  Vector3D result = hadamard(v1, v2);
  EXPECT_DOUBLE_EQ(result.x_, 4.0);
  EXPECT_DOUBLE_EQ(result.y_, 10.0);
  EXPECT_DOUBLE_EQ(result.z_, 18.0);
}

TEST_F(TestVector3D, DotProduct) {
  EXPECT_DOUBLE_EQ(dot(v1, v2), 4.0 + 10.0 + 18.0);
  EXPECT_DOUBLE_EQ(dot(v1, zero), 0.0);
}

TEST_F(TestVector3D, CrossProduct) {
  Vector3D result = cross(v1, v2);
  EXPECT_DOUBLE_EQ(result.x_, 2.0 * 6.0 - 3.0 * 5.0);
  EXPECT_DOUBLE_EQ(result.y_, 3.0 * 4.0 - 1.0 * 6.0);
  EXPECT_DOUBLE_EQ(result.z_, 1.0 * 5.0 - 2.0 * 4.0);

  Vector3D self = cross(v1, v1);
  EXPECT_DOUBLE_EQ(self.x_, 0.0);
  EXPECT_DOUBLE_EQ(self.y_, 0.0);
  EXPECT_DOUBLE_EQ(self.z_, 0.0);
}

TEST_F(TestVector3D, AngleBetween) {
  Vector3D a(1.0, 0.0, 0.0);
  Vector3D b(0.0, 1.0, 0.0);
  EXPECT_DOUBLE_EQ(angle_between(a, b), PI / 2.0);

  Vector3D c(1.0, 0.0, 0.0);
  EXPECT_DOUBLE_EQ(angle_between(a, c), 0.0);

  EXPECT_THROW(angle_between(zero, v1), std::runtime_error);
}

TEST_F(TestVector3D, Distance) {
  Point3D p1(0.0, 0.0, 0.0);
  Point3D p2(3.0, 4.0, 0.0);
  EXPECT_DOUBLE_EQ(dist(p1, p2), 5.0);
}

TEST_F(TestVector3D, ToString) {
  std::string str = v1.to_string();
  EXPECT_FALSE(str.empty());
}

TEST_F(TestVector3D, StreamOutput) {
  std::stringstream ss;
  ss << v1;
  EXPECT_FALSE(ss.str().empty());
}
