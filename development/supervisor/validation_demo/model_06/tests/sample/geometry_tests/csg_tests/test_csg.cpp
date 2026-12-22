#include "csg.h"
#include "cube/cube.h"
#include "sphere/sphere.h"
#include "test_utils.h"

#include <gtest/gtest.h>
#include <nlohmann/json.hpp>

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::phys::literals;
using namespace XRD::sample::CSG;
using json = nlohmann::json;

std::pair<std::unique_ptr<Node>, std::unique_ptr<Node>> make_leafs() {
  auto cube = std::make_unique<Cube>(
      Vector3D(1.0_mm, 1.0_mm, 1.0_mm),
      CoordinateSystem(Matrix3D::identity(), Point3D(0.0, 0.0, 0.0)));

  auto sphere = std::make_unique<Sphere>(Point3D(1.5_mm, 0.0, 0.0), 1.0_mm);

  auto leaf1 = Node::make_leave(std::move(cube));
  auto leaf2 = Node::make_leave(std::move(sphere));

  return {std::move(leaf1), std::move(leaf2)};
}

class TestCSG : public ::testing::Test {
protected:
  void SetUp() override {
    auto [leaf1_u, leaf2_u] = make_leafs();
    auto root_u = Node::make_union(std::move(leaf1_u), std::move(leaf2_u));
    csg_union = std::make_unique<CSG>(std::move(root_u));

    auto [leaf1_i, leaf2_i] = make_leafs();
    auto root_i =
        Node::make_intersection(std::move(leaf1_i), std::move(leaf2_i));
    csg_intersection = std::make_unique<CSG>(std::move(root_i));

    auto [leaf1_d, leaf2_d] = make_leafs();
    auto root_d = Node::make_difference(std::move(leaf1_d), std::move(leaf2_d));
    csg_difference = std::make_unique<CSG>(std::move(root_d));
  }

  std::unique_ptr<CSG> csg_union;
  std::unique_ptr<CSG> csg_intersection;
  std::unique_ptr<CSG> csg_difference;
};

TEST_F(TestCSG, ContainsPointInCube) {
  Photon photon(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csg_union->contains(photon));
  EXPECT_FALSE(csg_intersection->contains(photon));
  EXPECT_TRUE(csg_difference->contains(photon));
}

TEST_F(TestCSG, ContainsPointInSphere) {
  Photon photon(Point3D(1.5_mm, 0.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(csg_union->contains(photon));
  EXPECT_FALSE(csg_intersection->contains(photon));
  EXPECT_FALSE(csg_difference->contains(photon));
}

TEST_F(TestCSG, ContainsPointInBoth) {
  Photon photon(Point3D(0.75_mm, 0.5_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_TRUE(csg_union->contains(photon));
  EXPECT_TRUE(csg_intersection->contains(photon));
  EXPECT_FALSE(csg_difference->contains(photon));
}

TEST_F(TestCSG, ContainsPointOutside) {
  Photon photon(Point3D(4.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(csg_union->contains(photon));
  EXPECT_FALSE(csg_intersection->contains(photon));
  EXPECT_FALSE(csg_difference->contains(photon));
}

TEST_F(TestCSG, ContainsPointBetween) {
  Photon photon(Point3D(1.1_mm, 1.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                100.0_keV);
  EXPECT_FALSE(csg_union->contains(photon));
  EXPECT_FALSE(csg_intersection->contains(photon));
  EXPECT_FALSE(csg_difference->contains(photon));
}

TEST_F(TestCSG, EntryIntervalUnionAlongX) {
  Photon photon(Point3D(-2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = csg_union->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 4.5_mm, 1e-12);
}

TEST_F(TestCSG, TestCSG_EntryIntervalUnionAlongX) {
  Photon photon(Point3D(-2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = csg_intersection->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 2.5_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCSG, EntryIntervalDifferenceAlongX) {
  Photon photon(Point3D(-2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  Interval interval = csg_difference->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 2.5_mm, 1e-12);
}

TEST_F(TestCSG, EntryIntervalUnionAlongY) {
  Photon photon(Point3D(1.0_mm, -2.0_mm, 0.0), Vector3D(0.0, 1.0, 0.0),
                100.0_keV);
  Interval interval = csg_union->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCSG, EntryIntervalIntersectionAlongY) {
  Photon photon(Point3D(1.0_mm, -2.0_mm, 0.0), Vector3D(0.0, 1.0, 0.0),
                100.0_keV);
  Interval interval = csg_intersection->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 1);
  EXPECT_NEAR(ranges[0].min_, 2.0_mm - std::sqrt(0.75) * 1_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 2.0_mm + std::sqrt(0.75) * 1_mm, 1e-12);
}

TEST_F(TestCSG, EntryIntervalDifferenceAlongY) {
  Photon photon(Point3D(1.0_mm, -2.0_mm, 0.0), Vector3D(0.0, 1.0, 0.0),
                100.0_keV);
  Interval interval = csg_difference->entry_interval(photon);

  auto ranges = interval.get_ranges();
  ASSERT_EQ(ranges.size(), 2);
  EXPECT_NEAR(ranges[0].min_, 1.0_mm, 1e-12);
  EXPECT_NEAR(ranges[0].max_, 2.0_mm - std::sqrt(0.75) * 1_mm, 1e-12);
  EXPECT_NEAR(ranges[1].min_, 2.0_mm + std::sqrt(0.75) * 1_mm, 1e-12);
  EXPECT_NEAR(ranges[1].max_, 3.0_mm, 1e-12);
}

TEST_F(TestCSG, NodeMakeLeave) {
  auto cube = std::make_unique<Cube>(
      Vector3D(1.0_mm, 1.0_mm, 1.0_mm),
      CoordinateSystem(Matrix3D::identity(), Point3D(0.0, 0.0, 0.0)));

  auto node = Node::make_leave(std::move(cube));
  EXPECT_NE(node, nullptr);
}

TEST_F(TestCSG, NodeMakeUnion) {
  auto cube = std::make_unique<Cube>(
      Vector3D(1.0_mm, 1.0_mm, 1.0_mm),
      CoordinateSystem(Matrix3D::identity(), Point3D(0.0, 0.0, 0.0)));
  auto sphere = std::make_unique<Sphere>(Point3D(2.0_mm, 0.0, 0.0), 1.0_mm);

  auto leaf1 = Node::make_leave(std::move(cube));
  auto leaf2 = Node::make_leave(std::move(sphere));
  auto node = Node::make_union(std::move(leaf1), std::move(leaf2));

  EXPECT_NE(node, nullptr);

  Photon inside(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(node->contains(inside));

  Photon outside(Point3D(3.0_mm, 3.0_mm, 0.0), Vector3D(1.0, 0.0, 0.0),
                 100.0_keV);
  EXPECT_FALSE(node->contains(outside));
}

TEST_F(TestCSG, NodeMakeIntersection) {
  auto sphere = std::make_unique<Sphere>(Point3D(0.0, 0.0, 0.0), 2.0_mm);
  auto cube = std::make_unique<Cube>(
      Vector3D(1.0_mm, 1.0_mm, 1.0_mm),
      CoordinateSystem(Matrix3D::identity(), Point3D(0.0, 0.0, 0.0)));

  auto leaf1 = Node::make_leave(std::move(sphere));
  auto leaf2 = Node::make_leave(std::move(cube));
  auto node = Node::make_intersection(std::move(leaf1), std::move(leaf2));

  EXPECT_NE(node, nullptr);

  Photon inside(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(node->contains(inside));

  Photon outside(Point3D(1.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(node->contains(outside));
}

TEST_F(TestCSG, NodeMakeDifference) {
  auto sphere = std::make_unique<Sphere>(Point3D(0.0, 0.0, 0.0), 2.0_mm);
  auto cube = std::make_unique<Cube>(
      Vector3D(1.0_mm, 1.0_mm, 1.0_mm),
      CoordinateSystem(Matrix3D::identity(), Point3D(0.0, 0.0, 0.0)));

  auto leaf1 = Node::make_leave(std::move(sphere));
  auto leaf2 = Node::make_leave(std::move(cube));
  auto node = Node::make_difference(std::move(leaf1), std::move(leaf2));

  EXPECT_NE(node, nullptr);

  Photon inside(Point3D(1.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(node->contains(inside));

  Photon insideCube(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                    100.0_keV);
  EXPECT_FALSE(node->contains(insideCube));
}

TEST_F(TestCSG, FromJsonSphereOnly) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "sphere"}, {"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);

  Photon center(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(center));

  Photon outside(Point3D(2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_FALSE(csgFromJson->contains(outside));
}

TEST_F(TestCSG, FromJsonCubeOnly) {
  json j = {{"type", "CSG"},
            {"elements_tree",
             {{"type", "cube"},
              {"halfsize", {1.0, 1.0, 1.0}},
              {"center", {0.0, 0.0, 0.0}},
              {"orientation",
               {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);

  Photon center(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(center));
}

TEST_F(TestCSG, FromJsonUnion) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "union"},
        {"left",
         {{"type", "sphere"}, {"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}}},
        {"right",
         {{"type", "cube"},
          {"halfsize", {1.0, 1.0, 1.0}},
          {"center", {2.0, 0.0, 0.0}},
          {"orientation",
           {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);

  Photon inSphere(Point3D(0.0, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(inSphere));

  Photon inCube(Point3D(2.0_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(inCube));
}

TEST_F(TestCSG, FromJsonIntersection) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "intersection"},
        {"left",
         {{"type", "sphere"}, {"radius", 2.0}, {"center", {0.0, 0.0, 0.0}}}},
        {"right",
         {{"type", "cube"},
          {"halfsize", {1.0, 1.0, 1.0}},
          {"center", {0.0, 0.0, 0.0}},
          {"orientation",
           {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);

  Photon inside(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0), 100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(inside));
}

TEST_F(TestCSG, FromJsonDifference) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "difference"},
        {"left",
         {{"type", "sphere"}, {"radius", 2.0}, {"center", {0.0, 0.0, 0.0}}}},
        {"right",
         {{"type", "cube"},
          {"halfsize", {1.0, 1.0, 1.0}},
          {"center", {0.0, 0.0, 0.0}},
          {"orientation",
           {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);

  Photon outsideCube(Point3D(1.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                     100.0_keV);
  EXPECT_TRUE(csgFromJson->contains(outsideCube));

  Photon insideCube(Point3D(0.5_mm, 0.0, 0.0), Vector3D(1.0, 0.0, 0.0),
                    100.0_keV);
  EXPECT_FALSE(csgFromJson->contains(insideCube));
}

TEST_F(TestCSG, FromJsonNested) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "union"},
        {"left",
         {{"type", "sphere"}, {"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}}},
        {"right",
         {{"type", "intersection"},
          {"left",
           {{"type", "cube"},
            {"halfsize", {1.0, 1.0, 1.0}},
            {"center", {2.0, 0.0, 0.0}},
            {"orientation",
             {{"precession", 0.0}, {"nutation", 0.0}, {"rotation", 0.0}}}}},
          {"right",
           {{"type", "sphere"},
            {"radius", 1.0},
            {"center", {2.0, 0.0, 0.0}}}}}}}}};

  auto csgFromJson = CSG::from_json(j);
  EXPECT_NE(csgFromJson, nullptr);
}

TEST_F(TestCSG, FromJsonInvalid) {
  json j = {
      {"type", "CSG"},
      {"elements_tree",
       {{"type", "unknown"},
        {"left",
         {{"type", "sphere"}, {"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}}}}}};

  EXPECT_THROW({ CSG::from_json(j); }, std::runtime_error);
}

TEST_F(TestCSG, FromJsonMissingType) {
  json j = {{"elements_tree", {{"radius", 1.0}, {"center", {0.0, 0.0, 0.0}}}}};

  EXPECT_THROW({ CSG::from_json(j); }, std::runtime_error);
}

// //
// ============================================================================
// // Тесты загрузки из JSON файлов
// //
// ============================================================================

// TEST_F(TestCSG, FromJsonFileUnion) {
// #ifndef TEST_DATA_DIR
//   FAIL() << "TEST_DATA_DIR is not defined!";
// #endif

//   auto j = json::parse(open("csg_union.json"));
//   auto csgFromJson = CSG::from_json(j);
//   EXPECT_NE(csgFromJson, nullptr);
// }

// TEST_F(TestCSG, FromJsonFileIntersection) {
// #ifndef TEST_DATA_DIR
//   FAIL() << "TEST_DATA_DIR is not defined!";
// #endif

//   auto j = json::parse(open("csg_intersection.json"));
//   auto csgFromJson = CSG::from_json(j);
//   EXPECT_NE(csgFromJson, nullptr);
// }

// TEST_F(TestCSG, FromJsonFileDifference) {
// #ifndef TEST_DATA_DIR
//   FAIL() << "TEST_DATA_DIR is not defined!";
// #endif

//   auto j = json::parse(open("csg_difference.json"));
//   auto csgFromJson = CSG::from_json(j);
//   EXPECT_NE(csgFromJson, nullptr);
// }

// TEST_F(TestCSG, FromJsonFileNested) {
// #ifndef TEST_DATA_DIR
//   FAIL() << "TEST_DATA_DIR is not defined!";
// #endif

//   auto j = json::parse(open("csg_nested.json"));
//   auto csgFromJson = CSG::from_json(j);
//   EXPECT_NE(csgFromJson, nullptr);
// }