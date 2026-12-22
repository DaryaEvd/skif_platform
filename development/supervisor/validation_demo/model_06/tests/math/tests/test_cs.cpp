#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestCoordSys : public ::testing::Test {
protected:
  void SetUp() override {
    forward = Matrix3D::identity();
    origin = Point3D(1.0, 2.0, 3.0);
    cs = CoordinateSystem(forward, origin);
  }

  Matrix3D forward;
  Point3D origin;
  CoordinateSystem cs;
};

TEST_F(TestCoordSys, Constructor) {
  EXPECT_EQ(cs.from_, forward);
  EXPECT_EQ(cs.to_, forward.transpose());
  EXPECT_EQ(cs.origin_, origin);
}

TEST_F(TestCoordSys, FromCS) {
  Vector3D v(2.0, 3.0, 4.0);
  Vector3D result = from_CS(v, cs, true);
  EXPECT_DOUBLE_EQ(result.x_, 3.0);
  EXPECT_DOUBLE_EQ(result.y_, 5.0);
  EXPECT_DOUBLE_EQ(result.z_, 7.0);

  result = from_CS(v, cs, false);
  EXPECT_DOUBLE_EQ(result.x_, 2.0);
  EXPECT_DOUBLE_EQ(result.y_, 3.0);
  EXPECT_DOUBLE_EQ(result.z_, 4.0);
}

TEST_F(TestCoordSys, ToCS) {
  Vector3D v(3.0, 5.0, 7.0);
  Vector3D result = to_CS(v, cs, true);
  EXPECT_DOUBLE_EQ(result.x_, 2.0);
  EXPECT_DOUBLE_EQ(result.y_, 3.0);
  EXPECT_DOUBLE_EQ(result.z_, 4.0);

  result = to_CS(v, cs, false);
  EXPECT_DOUBLE_EQ(result.x_, 3.0);
  EXPECT_DOUBLE_EQ(result.y_, 5.0);
  EXPECT_DOUBLE_EQ(result.z_, 7.0);
}

TEST_F(TestCoordSys, RoundTrip) {
  Vector3D v(2.0, 3.0, 4.0);
  Vector3D result = to_CS(from_CS(v, cs, true), cs, true);
  EXPECT_DOUBLE_EQ(result.x_, v.x_);
  EXPECT_DOUBLE_EQ(result.y_, v.y_);
  EXPECT_DOUBLE_EQ(result.z_, v.z_);
}

TEST_F(TestCoordSys, NonIdentityForward) {
  Matrix3D rotZ = Matrix3D::rotation_matrix(PI / 2, 'Z');
  CoordinateSystem csRot(rotZ, origin);

  Vector3D v(1.0, 0.0, 0.0);
  Vector3D result = from_CS(v, csRot, false);
  EXPECT_NEAR(result.x_, 0.0, 1e-15);
  EXPECT_NEAR(result.y_, 1.0, 1e-15);
  EXPECT_NEAR(result.z_, 0.0, 1e-15);

  Vector3D roundtrip = to_CS(from_CS(v, csRot, false), csRot, false);
  EXPECT_NEAR(roundtrip.x_, v.x_, 1e-15);
  EXPECT_NEAR(roundtrip.y_, v.y_, 1e-15);
  EXPECT_NEAR(roundtrip.z_, v.z_, 1e-15);
}
