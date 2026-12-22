#include "cube/cube.h"
#include "test_utils.h"

#include <gtest/gtest.h>
#include <nlohmann/json.hpp>

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::phys::literals;
using namespace XRD::sample::CSG;
using json = nlohmann::json;

class TestCube : public ::testing::Test {
protected:
  void SetUp() override {
    halfsize = Vector3D(1.0_mm, 1.0_mm, 1.0_mm);
    cs = CoordinateSystem(Matrix3D::identity(), Point3D::zeros());
    cube = std::make_unique<Cube>(halfsize, cs);
  }

  Vector3D halfsize;
  CoordinateSystem cs;
  std::unique_ptr<Cube> cube;
};

TEST_F(TestCube, ContainsPointInside) {
  Photon photon(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(cube->contains(photon));
}

TEST_F(TestCube, ContainsPointOnBoundary) {
  Photon photon(Point3D(1.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(cube->contains(photon));
}

TEST_F(TestCube, ContainsPointOutside) {
  Photon photon(Point3D(2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(cube->contains(photon));
}

TEST_F(TestCube, ContainsPointOutsideCorner) {
  Photon photon(Point3D(1.5_mm, 1.5_mm, 1.5_mm), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_FALSE(cube->contains(photon));
}

TEST_F(TestCube, ContainsPointOnEdge) {
  Photon photon(Point3D(1.0_mm, 1.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(cube->contains(photon));
}

TEST_F(TestCube, EntryIntervalAlongX) {
  Photon photon(Point3D(-2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = cube->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCube, EntryIntervalAlongY) {
  Photon photon(Point3D(0.0, -2.0_mm, 0.0), Vector3D(0.0, 1.0, 0.0), 100.0_keV);
  Interval interval = cube->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCube, EntryIntervalAlongZ) {
  Photon photon(Point3D(0.0, 0.0, -2.0_mm), Vector3D(0.0, 0.0, 1.0), 100.0_keV);
  Interval interval = cube->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCube, EntryIntervalDiagonal) {
  Vector3D dir(1.0, 1.0, 1.0);
  dir.norm();
  Photon photon(Point3D(-2.0_mm, -2.0_mm, -2.0_mm), dir, 100.0_keV);
  Interval interval = cube->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  double expected_t = std::sqrt(3.0) * 1.0_mm;
  EXPECT_NEAR(ranges[0].min_, expected_t, 1e-5);
  EXPECT_NEAR(ranges[0].max_, expected_t * 3, 1e-5);
}

TEST_F(TestCube, EntryIntervalNoIntersection) {
  Photon photon(Point3D(0.0, 3.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = cube->entry_interval(photon);
  EXPECT_TRUE(interval.empty());
}

TEST_F(TestCube, TranslatedCube) {
  Point3D center(5.0_mm, 0.0, 0.0);
  CoordinateSystem translatedCs(Matrix3D::identity(), center);
  Cube translatedCube(halfsize, translatedCs);

  Photon photonInside(center, Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(translatedCube.contains(photonInside));

  Photon photonOutside(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                       100.0_keV);
  EXPECT_FALSE(translatedCube.contains(photonOutside));
}

TEST_F(TestCube, RotatedCube) {
  Matrix3D rotZ = Matrix3D::rotation_matrix(45.0_deg, 'Z');
  CoordinateSystem rotatedCs(rotZ, Point3D(0.0, 0.0, 0.0));
  Cube rotatedCube(halfsize, rotatedCs);

  Photon photon(Point3D(0.707_mm, 0.707_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(rotatedCube.contains(photon));
}

TEST_F(TestCube, FromJson) {
  json j = {{"type", "cube"},
            {"halfsize", {1.0, 1.0, 1.0}},
            {"center", {0.0, 0.0, 0.0}},
            {"orientation",
             {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}};

  auto cubeFromJson = Cube::from_json(j);
  EXPECT_NE(cubeFromJson, nullptr);
}

TEST_F(TestCube, FromJsonWithNonZeroOrientation) {
  json j = {{"type", "cube"},
            {"halfsize", {1.0, 1.0, 1.0}},
            {"center", {0.0, 0.0, 0.0}},
            {"orientation",
             {{"precession", 45.0},
              {"nutation", 30.0},
              {"rotation", 60.0},
              {"convention", "ZXZ"}}}};

  auto cubeFromJson = Cube::from_json(j);
  EXPECT_NE(cubeFromJson, nullptr);
}

TEST_F(TestCube, FromJsonFile) {
  auto j = json::parse(open("cube.json"));
  auto cubeFromJson = Cube::from_json(j);
  EXPECT_NE(cubeFromJson, nullptr);
}
