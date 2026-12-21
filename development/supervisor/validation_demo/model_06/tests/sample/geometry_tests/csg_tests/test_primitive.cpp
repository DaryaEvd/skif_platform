#include "primitive.h"
#include "test_utils.h"

#include <gtest/gtest.h>
#include <nlohmann/json.hpp>

using namespace XRD::sample::CSG;
using json = nlohmann::json;

class TestPrimitive : public ::testing::Test {
protected:
  void SetUp() override {}

  std::unique_ptr<Primitive> primitive;
};

TEST_F(TestPrimitive, TestNoType) {
  json j = {{"radius", 1.0}};

  EXPECT_THROW(Primitive::from_json(j), std::runtime_error);
}

TEST_F(TestPrimitive, TestUnknownType) {
  json j = {{"type", "unknown"}, {"radius", 1.0}};

  EXPECT_THROW(Primitive::from_json(j), std::runtime_error);
}

TEST_F(TestPrimitive, TestSphere) {

  auto j = json::parse(open("sphere.json"));

  primitive = Primitive::from_json(j);
  EXPECT_NE(primitive, nullptr);
}

TEST_F(TestPrimitive, TestCube) {
  auto j = json::parse(open("cube.json"));

  primitive = Primitive::from_json(j);
  EXPECT_NE(primitive, nullptr);
}
