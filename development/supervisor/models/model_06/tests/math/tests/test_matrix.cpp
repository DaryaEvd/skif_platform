#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestMatrix3D : public ::testing::Test {
protected:
  void SetUp() override {
    zero = Matrix3D::zeros();
    identity = Matrix3D::identity();
    m1 = Matrix3D({{{{1.0, 2.0, 3.0}, {4.0, 5.0, 6.0}, {7.0, 8.0, 9.0}}}});
    m2 = Matrix3D({{{{9.0, 8.0, 7.0}, {6.0, 5.0, 4.0}, {3.0, 2.0, 1.0}}}});
  }

  Matrix3D zero, identity, m1, m2;
};

TEST_F(TestMatrix3D, Construction) {
  EXPECT_DOUBLE_EQ(m1(0, 0), 1.0);
  EXPECT_DOUBLE_EQ(m1(0, 1), 2.0);
  EXPECT_DOUBLE_EQ(m1(1, 2), 6.0);
  EXPECT_DOUBLE_EQ(m1(2, 2), 9.0);
}

TEST_F(TestMatrix3D, ZerosAndIdentity) {
  for (int i = 0; i < 3; ++i) {
    for (int j = 0; j < 3; ++j) {
      EXPECT_DOUBLE_EQ(zero(i, j), 0.0);
      EXPECT_DOUBLE_EQ(identity(i, j), (i == j) ? 1.0 : 0.0);
    }
  }
}

TEST_F(TestMatrix3D, RotationMatrixAxis) {
  Matrix3D rot = Matrix3D::rotation_matrix(PI, 'X');
  Vector3D v(0.0, 1.0, 0.0);
  Vector3D result = rot * v;
  EXPECT_NEAR(result.x_, 0.0, 1e-15);
  EXPECT_NEAR(result.y_, -1.0, 1e-15);
  EXPECT_NEAR(result.z_, 0.0, 1e-15);

  EXPECT_THROW(Matrix3D::rotation_matrix(0.0, 'A'), std::runtime_error);

  Matrix3D rotY = Matrix3D::rotation_matrix(PI / 2, 'Y');
  Vector3D v2(1.0, 0.0, 0.0);
  Vector3D resultY = rotY * v2;
  EXPECT_NEAR(resultY.x_, 0.0, 1e-15);
  EXPECT_NEAR(resultY.y_, 0.0, 1e-15);
  EXPECT_NEAR(resultY.z_, -1.0, 1e-15);

  Matrix3D rotZ = Matrix3D::rotation_matrix(PI / 2, 'Z');
  Vector3D v3(1.0, 0.0, 0.0);
  Vector3D resultZ = rotZ * v3;
  EXPECT_NEAR(resultZ.x_, 0.0, 1e-15);
  EXPECT_NEAR(resultZ.y_, 1.0, 1e-15);
  EXPECT_NEAR(resultZ.z_, 0.0, 1e-15);
}

TEST_F(TestMatrix3D, RotationMatrixEuler) {
  Matrix3D rot = Matrix3D::rotation_matrix(0.0, 0.0, 0.0);
  EXPECT_EQ(rot, identity);

  EXPECT_THROW(Matrix3D::rotation_matrix(0.0, 0.0, 0.0, "ZX"),
               std::runtime_error);

  Matrix3D rot2 = Matrix3D::rotation_matrix(PI / 2, PI / 2, PI / 2, "ZXZ");
  EXPECT_NO_THROW(Matrix3D::rotation_matrix(PI / 2, PI / 2, PI / 2, "ZXZ"));
}

TEST_F(TestMatrix3D, AccessOperator) {
  EXPECT_DOUBLE_EQ(m1(0, 0), 1.0);
  EXPECT_DOUBLE_EQ(m1(1, 1), 5.0);
  EXPECT_DOUBLE_EQ(m1(2, 2), 9.0);
  EXPECT_THROW(m1(3, 0), std::out_of_range);
  EXPECT_THROW(m1(0, 3), std::out_of_range);
}

TEST_F(TestMatrix3D, Addition) {
  Matrix3D result = m1 + m2;
  EXPECT_DOUBLE_EQ(result(0, 0), 10.0);
  EXPECT_DOUBLE_EQ(result(1, 1), 10.0);
  EXPECT_DOUBLE_EQ(result(2, 2), 10.0);

  Matrix3D m = m1;
  m += m2;
  EXPECT_DOUBLE_EQ(m(0, 0), 10.0);
}

TEST_F(TestMatrix3D, Subtraction) {
  Matrix3D result = m2 - m1;
  EXPECT_DOUBLE_EQ(result(0, 0), 8.0);
  EXPECT_DOUBLE_EQ(result(0, 1), 6.0);
  EXPECT_DOUBLE_EQ(result(2, 2), -8.0);

  Matrix3D m = m2;
  m -= m1;
  EXPECT_DOUBLE_EQ(m(0, 0), 8.0);

  Matrix3D neg = -m1;
  EXPECT_DOUBLE_EQ(neg(0, 0), -1.0);
  EXPECT_DOUBLE_EQ(neg(1, 1), -5.0);
}

TEST_F(TestMatrix3D, Multiplication) {
  Matrix3D result = m1 * m2;
  EXPECT_DOUBLE_EQ(result(0, 0), 1.0 * 9.0 + 2.0 * 6.0 + 3.0 * 3.0);
  EXPECT_DOUBLE_EQ(result(0, 1), 1.0 * 8.0 + 2.0 * 5.0 + 3.0 * 2.0);

  Matrix3D resultId = identity * m1;
  EXPECT_EQ(resultId, m1);
}

TEST_F(TestMatrix3D, ScalarMultiplication) {
  Matrix3D result = m1 * 2.0;
  EXPECT_DOUBLE_EQ(result(0, 0), 2.0);
  EXPECT_DOUBLE_EQ(result(1, 1), 10.0);

  result = 3.0 * m1;
  EXPECT_DOUBLE_EQ(result(0, 0), 3.0);

  Matrix3D m = m1;
  m *= 2.0;
  EXPECT_DOUBLE_EQ(m(0, 0), 2.0);
}

TEST_F(TestMatrix3D, VectorMultiplication) {
  Vector3D v(1.0, 2.0, 3.0);
  Vector3D result = identity * v;
  EXPECT_DOUBLE_EQ(result.x_, 1.0);
  EXPECT_DOUBLE_EQ(result.y_, 2.0);
  EXPECT_DOUBLE_EQ(result.z_, 3.0);

  result = m1 * v;
  EXPECT_DOUBLE_EQ(result.x_, 1.0 * 1.0 + 2.0 * 2.0 + 3.0 * 3.0);
  EXPECT_DOUBLE_EQ(result.y_, 4.0 * 1.0 + 5.0 * 2.0 + 6.0 * 3.0);
  EXPECT_DOUBLE_EQ(result.z_, 7.0 * 1.0 + 8.0 * 2.0 + 9.0 * 3.0);
}

TEST_F(TestMatrix3D, Transpose) {
  Matrix3D trans = m1.transpose();
  EXPECT_DOUBLE_EQ(trans(0, 1), m1(1, 0));
  EXPECT_DOUBLE_EQ(trans(1, 0), m1(0, 1));
  EXPECT_DOUBLE_EQ(trans(0, 2), m1(2, 0));
}

TEST_F(TestMatrix3D, Comparison) {
  Matrix3D m1Copy = m1;
  EXPECT_TRUE(m1 == m1Copy);
  EXPECT_FALSE(m1 != m1Copy);
  EXPECT_TRUE(m1 != m2);
}

TEST_F(TestMatrix3D, ToString) {
  std::string str = m1.to_string();
  EXPECT_FALSE(str.empty());
}

TEST_F(TestMatrix3D, StreamOutput) {
  std::stringstream ss;
  ss << m1;
  EXPECT_FALSE(ss.str().empty());
}
