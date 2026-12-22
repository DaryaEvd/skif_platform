#include "sphere/sphere.h"
#include "test_utils.h"

#include <gtest/gtest.h>
#include <nlohmann/json.hpp>

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::phys::literals;
using namespace XRD::sample::CSG;
using json = nlohmann::json;

class TestSphere : public ::testing::Test {
protected:
  void SetUp() override {
    center = Point3D(0.0, 0.0, 0.0);
    radius = 1.0_mm;
    sphere = std::make_unique<Sphere>(center, radius);
  }

  Point3D center;
  Length radius;
  std::unique_ptr<Sphere> sphere;
};

TEST_F(TestSphere, ContainsPointInside) {
  Photon photon(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointInsideNotCenter) {
  Photon photon(Point3D(0.5_mm, 0.5_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointInsideNearSurface) {
  Photon photon(Point3D(0.9_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointOnSurface) {
  Photon photon(Point3D(1.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointOnSurfaceDiagonal) {
  double r = radius / std::sqrt(3.0);
  Photon photon(Point3D(r, r, r), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointOutside) {
  Photon photon(Point3D(2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(sphere->contains(photon));
}

TEST_F(TestSphere, ContainsPointOutsideDiagonal) {
  Photon photon(Point3D(0.8_mm, 0.8_mm, 0.8_mm), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  // sqrt(0.8^2 * 3) = sqrt(1.92) = 1.386 > 1.0
  EXPECT_FALSE(sphere->contains(photon));
}

TEST_F(TestSphere, EntryIntervalAlongX) {
  Photon photon(Point3D(-2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalAlongY) {
  Photon photon(Point3D(0.0, -2.0_mm, 0.0), Vector3D(0.0, 1.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalAlongZ) {
  Photon photon(Point3D(0.0, 0.0, -2.0_mm), Vector3D(0.0, 0.0, 1.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalDiagonal) {
  Vector3D dir(1.0, 1.0, 0.0);
  dir.norm();
  Photon photon(Point3D(-2.0_mm, -2.0_mm, 0.0), dir, 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  double expected_t = (4 / std::sqrt(2.0) - 1) * 1.0_mm;
  EXPECT_NEAR(ranges[0].min_, expected_t, 1e-12);
}

TEST_F(TestSphere, EntryIntervalPhotonInside) {
  Photon photon(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, -1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 1.0_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalPhotonInsideNotCenter) {
  Photon photon(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, -1.5_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 0.5_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalNoIntersection) {
  Photon photon(Point3D(0.0, 3.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);
  EXPECT_TRUE(interval.empty());
}

TEST_F(TestSphere, EntryIntervalTangent) {
  Photon photon(Point3D(0.0, 1.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 0.0, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 0.0, 1e-12);
}

TEST_F(TestSphere, TranslatedSphere) {
  Point3D newCenter(5.0_mm, 0.0, 0.0);
  Sphere translatedSphere(newCenter, radius);

  Photon photonInside(newCenter, Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(translatedSphere.contains(photonInside));

  Photon photonOutside(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                       100.0_keV);
  EXPECT_FALSE(translatedSphere.contains(photonOutside));

  Photon photon(Point3D(3.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = translatedSphere.entry_interval(photon);
  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestSphere, TranslatedSphere2D) {
  Point3D newCenter(2.0_mm, 3.0_mm, 0.0);
  Sphere translatedSphere(newCenter, 2.0_mm);

  Photon inside(Point3D(2.0_mm, 3.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(translatedSphere.contains(inside));

  Photon outside(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(translatedSphere.contains(outside));
}

TEST_F(TestSphere, DifferentRadiuses) {
  Sphere smallSphere(center, 0.5_mm);
  Photon atRadius(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                  100.0_keV);
  EXPECT_TRUE(smallSphere.contains(atRadius));
  Photon outsideSmall(Point3D(0.6_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                      100.0_keV);
  EXPECT_FALSE(smallSphere.contains(outsideSmall));

  Sphere largeSphere(center, 10.0_mm);
  Photon insideLarge(Point3D(5.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                     100.0_keV);
  EXPECT_TRUE(largeSphere.contains(insideLarge));
  Photon outsideLarge(Point3D(11.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                      100.0_keV);
  EXPECT_FALSE(largeSphere.contains(outsideLarge));
}

TEST_F(TestSphere, ZeroRadius) {
  Sphere zeroSphere(center, 0.0_mm);

  Photon atCenter(center, Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(zeroSphere.contains(atCenter));

  Photon offCenter(Point3D(0.0, 0.001_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                   100.0_keV);
  EXPECT_FALSE(zeroSphere.contains(offCenter));
}

TEST_F(TestSphere, EntryIntervalOppositeDirection) {
  Photon photon(Point3D(2.0_mm, 0.0, 0.0), Vector3D(-1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestSphere, EntryIntervalArbitraryDirection) {
  Vector3D dir(1.0, 2.0, 0.0);
  dir.norm();
  Photon photon(Point3D(-2.0_mm, -2.0_mm, 0.0), dir, 100.0_keV);
  Interval interval = sphere->entry_interval(photon);

  EXPECT_FALSE(interval.empty());
  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_GT(ranges[0].min_, 0.0);
}

TEST_F(TestSphere, FromJson) {
  json j = {{"type", "sphere"}, {"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}};

  auto sphereFromJson = Sphere::from_json(j);
  EXPECT_NE(sphereFromJson, nullptr);
}

TEST_F(TestSphere, FromJsonWithCenter) {
  json j = {{"type", "sphere"}, {"radius", 2.0}, {"center", {1.0, 2.0, 3.0}}};

  auto sphereFromJson = Sphere::from_json(j);
  EXPECT_NE(sphereFromJson, nullptr);
}

TEST_F(TestSphere, FromJsonLargeRadius) {
  json j = {{"type", "sphere"}, {"radius", 100.0}, {"center", {0.0, 0.0, 0.0}}};

  auto sphereFromJson = Sphere::from_json(j);
  EXPECT_NE(sphereFromJson, nullptr);

  Photon inside(Point3D(50.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(sphereFromJson->contains(inside));
}

TEST_F(TestSphere, FromJsonFile) {
  auto j = json::parse(open("sphere.json"));
  auto sphereFromJson = Sphere::from_json(j);
  EXPECT_NE(sphereFromJson, nullptr);
}
