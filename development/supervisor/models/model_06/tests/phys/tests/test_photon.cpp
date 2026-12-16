#include "XRDmath.h"
#include "XRDphys.h"

#include <cmath>
#include <gtest/gtest.h>

using namespace XRD::phys;
using namespace XRD::phys::literals;
using namespace XRD::math;

class TestPhoton : public ::testing::Test {
protected:
  void SetUp() override {
    pos = Point3D(0.0, 0.0, 0.0);
    dir = Vector3D(1.0, 0.0, 0.0);
    energy = 100.0_keV;
    photon = Photon(pos, dir, energy);
  }

  Point3D pos;
  Vector3D dir;
  Energy energy;
  Photon photon;
};

TEST_F(TestPhoton, Constructor) {
  EXPECT_NEAR(photon.pos_.length(), 0.0, 1e-10);

  EXPECT_DOUBLE_EQ(photon.dir_.x_, 1.0);
  EXPECT_DOUBLE_EQ(photon.dir_.y_, 0.0);
  EXPECT_DOUBLE_EQ(photon.dir_.z_, 0.0);

  EXPECT_DOUBLE_EQ(photon.en_, 100.0);

  EXPECT_NEAR(photon.dir_.length(), 1.0, 1e-15);
}

TEST_F(TestPhoton, ConstructorWithNonUnitDir) {
  Vector3D nonUnitDir(2.0, 0.0, 0.0);
  Photon p(pos, nonUnitDir, energy);

  EXPECT_NEAR(p.dir_.length(), 1.0, 1e-15);
  EXPECT_DOUBLE_EQ(p.dir_.x_, 1.0);
  EXPECT_DOUBLE_EQ(p.dir_.y_, 0.0);
  EXPECT_DOUBLE_EQ(p.dir_.z_, 0.0);
}

TEST_F(TestPhoton, ConstructorWithRandomDir) {
  Vector3D randomDir(1.0, 2.0, 3.0);
  Photon p(pos, randomDir, energy);

  EXPECT_NEAR(p.dir_.length(), 1.0, 1e-15);

  Vector3D normalized = randomDir;
  normalized.norm();
  EXPECT_EQ(p.dir_, normalized);
}

TEST_F(TestPhoton, Move) {
  Point3D newPos(10.0_nm, 5.0_nm, 0.0);
  photon.move(newPos);

  EXPECT_DOUBLE_EQ(photon.pos_.x_, 10.0);
  EXPECT_DOUBLE_EQ(photon.pos_.y_, 5.0);
  EXPECT_DOUBLE_EQ(photon.pos_.z_, 0.0);

  EXPECT_DOUBLE_EQ(photon.dir_.x_, 1.0);
  EXPECT_DOUBLE_EQ(photon.dir_.y_, 0.0);
  EXPECT_DOUBLE_EQ(photon.dir_.z_, 0.0);

  EXPECT_DOUBLE_EQ(photon.en_, 100.0);
}

TEST_F(TestPhoton, FlyAlongX) {
  Length path = 10.0_nm;
  photon.fly(path);

  EXPECT_DOUBLE_EQ(photon.pos_.x_, 10.0);
  EXPECT_DOUBLE_EQ(photon.pos_.y_, 0.0);
  EXPECT_DOUBLE_EQ(photon.pos_.z_, 0.0);
}

TEST_F(TestPhoton, FlyAlongY) {
  Photon p(pos, Vector3D(0.0, 1.0, 0.0), energy);
  Length path = 5.0_nm;
  p.fly(path);

  EXPECT_DOUBLE_EQ(p.pos_.x_, 0.0);
  EXPECT_DOUBLE_EQ(p.pos_.y_, 5.0);
  EXPECT_DOUBLE_EQ(p.pos_.z_, 0.0);
}

TEST_F(TestPhoton, FlyAlongZ) {
  Photon p(pos, Vector3D(0.0, 0.0, 1.0), energy);
  Length path = 7.0_nm;
  p.fly(path);

  EXPECT_DOUBLE_EQ(p.pos_.x_, 0.0);
  EXPECT_DOUBLE_EQ(p.pos_.y_, 0.0);
  EXPECT_DOUBLE_EQ(p.pos_.z_, 7.0);
}

TEST_F(TestPhoton, FlyDiagonal) {
  Vector3D dir(1.0, 1.0, 0.0);
  dir.norm();
  Photon p(pos, dir, energy);

  Length path = 10.0_nm;
  p.fly(path);

  double expected = path / std::sqrt(2.0);
  EXPECT_NEAR(p.pos_.x_, expected, 1e-12);
  EXPECT_NEAR(p.pos_.y_, expected, 1e-12);
  EXPECT_DOUBLE_EQ(p.pos_.z_, 0.0);
}

TEST_F(TestPhoton, FlyZeroDistance) {
  Length path = 0.0_nm;
  photon.fly(path);

  EXPECT_DOUBLE_EQ(photon.pos_.x_, 0.0);
  EXPECT_DOUBLE_EQ(photon.pos_.y_, 0.0);
  EXPECT_DOUBLE_EQ(photon.pos_.z_, 0.0);
}

TEST_F(TestPhoton, ChangeCSIdentity) {
  CoordinateSystem cs(Matrix3D::identity(), Point3D::zeros());

  Photon p = photon;
  p.change_CS(cs, cs);

  EXPECT_DOUBLE_EQ(p.pos_.x_, photon.pos_.x_);
  EXPECT_DOUBLE_EQ(p.pos_.y_, photon.pos_.y_);
  EXPECT_DOUBLE_EQ(p.pos_.z_, photon.pos_.z_);
  EXPECT_DOUBLE_EQ(p.dir_.x_, photon.dir_.x_);
  EXPECT_DOUBLE_EQ(p.dir_.y_, photon.dir_.y_);
  EXPECT_DOUBLE_EQ(p.dir_.z_, photon.dir_.z_);
}

TEST_F(TestPhoton, ChangeCSWithTranslation) {
  Point3D origin(10.0_nm, 0.0, 0.0);
  CoordinateSystem cs(Matrix3D::identity(), origin);
  CoordinateSystem csIdentity(Matrix3D::identity(), Point3D::zeros());

  Photon p = photon;
  p.change_CS(csIdentity, cs);

  EXPECT_DOUBLE_EQ(p.pos_.x_, -10.0);
  EXPECT_DOUBLE_EQ(p.pos_.y_, 0.0);
  EXPECT_DOUBLE_EQ(p.pos_.z_, 0.0);
}

TEST_F(TestPhoton, ChangeCSWithRotation) {
  Matrix3D rotZ = Matrix3D::rotation_matrix(PI / 2, 'Z');
  CoordinateSystem csRot(rotZ, Point3D::zeros());
  CoordinateSystem csIdentity(Matrix3D::identity(), Point3D::zeros());

  Photon p(Point3D(1.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), energy);
  p.change_CS(csRot, csIdentity);

  EXPECT_NEAR(p.dir_.x_, 0.0, 1e-15);
  EXPECT_NEAR(p.dir_.y_, 1.0, 1e-15);
  EXPECT_NEAR(p.dir_.z_, 0.0, 1e-15);
}

TEST_F(TestPhoton, ChangeCSWithTranslationAndRotation) {
  Point3D origin(5.0, 5.0, 0.0);
  Matrix3D rotZ = Matrix3D::rotation_matrix(PI / 2, 'Z');
  CoordinateSystem cs(rotZ, origin);
  CoordinateSystem csIdentity(Matrix3D::identity(), Point3D::zeros());

  Photon p(Point3D(1.0, 2.0, 0.0), Vector3D(1.0, 0.0, 0.0), energy);
  p.change_CS(csIdentity, cs);

  EXPECT_NEAR(dist(p.pos_, Point3D(-3.0, 4.0, 0.0)), 0, 1e-12);
  EXPECT_NEAR(dist(p.dir_, Vector3D(0.0, -1.0, 0.0)), 0, 1e-12);
}

TEST_F(TestPhoton, ToString) {
  std::string str = photon.to_string();
  EXPECT_FALSE(str.empty());

  EXPECT_NE(str.find("pos"), std::string::npos);
  EXPECT_NE(str.find("dir"), std::string::npos);
  EXPECT_NE(str.find("energy"), std::string::npos);
}

TEST_F(TestPhoton, EnergyValues) {
  Photon p1(pos, dir, 10.0_keV);
  EXPECT_DOUBLE_EQ(p1.en_, 10.0);

  Photon p2(pos, dir, 0.5_MeV);
  EXPECT_DOUBLE_EQ(p2.en_, 500.0);
}

TEST_F(TestPhoton, CopyConstructor) {
  Photon p2 = photon;

  EXPECT_DOUBLE_EQ(p2.pos_.x_, photon.pos_.x_);
  EXPECT_DOUBLE_EQ(p2.pos_.y_, photon.pos_.y_);
  EXPECT_DOUBLE_EQ(p2.pos_.z_, photon.pos_.z_);
  EXPECT_DOUBLE_EQ(p2.dir_.x_, photon.dir_.x_);
  EXPECT_DOUBLE_EQ(p2.dir_.y_, photon.dir_.y_);
  EXPECT_DOUBLE_EQ(p2.dir_.z_, photon.dir_.z_);
  EXPECT_DOUBLE_EQ(p2.en_, photon.en_);
}

TEST_F(TestPhoton, Assignment) {
  Photon p2(pos, Vector3D(0.0, 1.0, 0.0), 50.0_keV);
  p2 = photon;

  EXPECT_DOUBLE_EQ(p2.pos_.x_, photon.pos_.x_);
  EXPECT_DOUBLE_EQ(p2.pos_.y_, photon.pos_.y_);
  EXPECT_DOUBLE_EQ(p2.pos_.z_, photon.pos_.z_);
  EXPECT_DOUBLE_EQ(p2.dir_.x_, photon.dir_.x_);
  EXPECT_DOUBLE_EQ(p2.dir_.y_, photon.dir_.y_);
  EXPECT_DOUBLE_EQ(p2.dir_.z_, photon.dir_.z_);
  EXPECT_DOUBLE_EQ(p2.en_, photon.en_);
}
