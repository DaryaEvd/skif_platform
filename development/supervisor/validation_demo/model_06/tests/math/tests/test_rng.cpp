#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestRNG : public ::testing::Test {
protected:
  void SetUp() override {
    rng1 = RandomGenerator(12345);
    rng2 = RandomGenerator(12345);
    rng3 = RandomGenerator(54321);
  }

  RandomGenerator rng1, rng2, rng3;
};

TEST_F(TestRNG, Constructor) {
  RandomGenerator defaultRng;
  EXPECT_NE(defaultRng.get_init_seed(), 0);
}

TEST_F(TestRNG, SeedConsistency) {
  for (int i = 0; i < 100; ++i) {
    EXPECT_DOUBLE_EQ(rng1.next(), rng2.next());
  }
}

TEST_F(TestRNG, DifferentSeeds) {
  double first1 = rng1.next();
  double first3 = rng3.next();
  EXPECT_GE(first1, 0.0);
  EXPECT_LE(first1, 1.0);
  EXPECT_GE(first3, 0.0);
  EXPECT_LE(first3, 1.0);
}

TEST_F(TestRNG, Range) {
  for (int i = 0; i < 100; ++i) {
    double val = rng1.next();
    EXPECT_GE(val, 0.0);
    EXPECT_LT(val, 1.0);
  }
}

TEST_F(TestRNG, UniformDistribution) {
  const int N = 10000;
  const int bins = 10;
  int counts[bins] = {0};

  RandomGenerator rng(98765);
  for (int i = 0; i < N; ++i) {
    double val = rng.next();
    int bin = static_cast<int>(val * bins);
    if (bin >= bins)
      bin = bins - 1;
    counts[bin]++;
  }

  double expected = N / bins;
  double tolerance = expected * 0.3;
  for (int i = 0; i < bins; ++i) {
    EXPECT_NEAR(counts[i], expected, tolerance);
  }
}

TEST_F(TestRNG, SaveLoadState) {
  rng1.next();
  rng1.next();
  rng1.next();

  std::string state = rng1.save_state();
  rng2.load_state(state);

  for (int i = 0; i < 100; ++i) {
    EXPECT_DOUBLE_EQ(rng1.next(), rng2.next());
  }
}

TEST_F(TestRNG, SetSeed) {
  uint64_t newSeed = 99999;
  rng1.set_seed(newSeed);
  EXPECT_EQ(rng1.get_init_seed(), newSeed);

  RandomGenerator rngNew(newSeed);
  for (int i = 0; i < 50; ++i) {
    EXPECT_DOUBLE_EQ(rng1.next(), rngNew.next());
  }
}

TEST_F(TestRNG, Jump) {
  RandomGenerator rngA(12345);
  RandomGenerator rngB(12345);

  rngA.jump_exp(1);
  rngB.next();

  EXPECT_NE(rngA.next(), rngB.next());

  RandomGenerator rngC(12345);
  RandomGenerator rngD(12345);
  rngC.jump_proc(1);
  rngD.next();
  EXPECT_NE(rngC.next(), rngD.next());
}

TEST_F(TestRNG, MakeJump) {
  RandomGenerator rng(12345);
  uint64_t jump_mult[5] = {1, 1, 1, 1, 1};
  EXPECT_NO_THROW(rng.make_jump(jump_mult));
}

TEST_F(TestRNG, MultipleJumps) {
  RandomGenerator rng(12345);
  double val1 = rng.next();
  rng.jump_exp(2);
  double val2 = rng.next();
  EXPECT_NE(val1, val2);
}

TEST_F(TestRNG, Deterministic) {
  RandomGenerator rngA(42);
  RandomGenerator rngB(42);

  std::vector<double> seqA, seqB;
  for (int i = 0; i < 100; ++i) {
    seqA.push_back(rngA.next());
    seqB.push_back(rngB.next());
  }
  EXPECT_EQ(seqA, seqB);
}