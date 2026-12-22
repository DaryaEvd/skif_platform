#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestProbs : public ::testing::Test {
protected:
  void SetUp() override { rng = RandomGenerator(12345); }

  RandomGenerator rng;
};

TEST_F(TestProbs, Exponential) {
  double lambda = 2.0;
  double val = exponential(rng, lambda);
  EXPECT_GE(val, 0.0);

  EXPECT_THROW(exponential(rng, 0.0), std::runtime_error);
  EXPECT_THROW(exponential(rng, -1.0), std::runtime_error);

  const int N = 100000;
  RandomGenerator rng2(98765);
  double sum = 0.0;
  for (int i = 0; i < N; ++i) {
    sum += exponential(rng2, lambda);
  }
  double mean = sum / N;
  EXPECT_NEAR(mean, 1.0 / lambda, 0.01);
}

TEST_F(TestProbs, Uniform) {
  double min = 0.0, max = 10.0;
  double val = uniform(rng, min, max);
  EXPECT_GE(val, min);
  EXPECT_LE(val, max);

  Range range(0.0, 10.0);
  val = uniform(rng, range);
  EXPECT_GE(val, range.min_);
  EXPECT_LE(val, range.max_);

  const int N = 100000;
  RandomGenerator rng2(98765);
  double sum = 0.0;
  for (int i = 0; i < N; ++i) {
    sum += uniform(rng2, min, max);
  }
  double mean = sum / N;
  EXPECT_NEAR(mean, (min + max) / 2.0, 0.01);
}

TEST_F(TestProbs, Normal) {
  double mean = 0.0, std = 1.0;
  double val = normal(rng, mean, std);
  EXPECT_GT(std::abs(val), 0.0);

  EXPECT_THROW(normal(rng, mean, 0.0), std::runtime_error);
  EXPECT_THROW(normal(rng, mean, -1.0), std::runtime_error);

  const int N = 100000;
  RandomGenerator rng2(98765);
  double sum = 0.0, sumSq = 0.0;
  for (int i = 0; i < N; ++i) {
    double val2 = normal(rng2, mean, std);
    sum += val2;
    sumSq += val2 * val2;
  }
  double sampleMean = sum / N;
  double sampleVar = sumSq / N - sampleMean * sampleMean;
  EXPECT_NEAR(sampleMean, mean, 0.01);
  EXPECT_NEAR(sampleVar, std * std, 0.01);
}

TEST_F(TestProbs, ClippedNormal) {
  double mean = 0.0, std = 1.0;
  double min = -1.0, max = 1.0;

  const int N = 10000;
  RandomGenerator rng2(98765);
  for (int i = 0; i < N; ++i) {
    double val = clipped_normal(rng2, mean, std, min, max);
    EXPECT_GE(val, min);
    EXPECT_LE(val, max);
  }

  double minNarrow = 0.0, maxNarrow = 0.1;
  double valNarrow = clipped_normal(rng, mean, std, minNarrow, maxNarrow);
  EXPECT_GE(valNarrow, minNarrow);
  EXPECT_LE(valNarrow, maxNarrow);

  EXPECT_NO_THROW(clipped_normal(rng, mean, 1.0, -1.0, 1.0));
}

TEST_F(TestProbs, UniformCosineAndSine) {
  auto [cos_val, sin_val] = uniform_cosine_and_sine(rng);

  EXPECT_NEAR(cos_val * cos_val + sin_val * sin_val, 1.0, 1e-12);

  EXPECT_GE(cos_val, -1.0);
  EXPECT_LE(cos_val, 1.0);
  EXPECT_GE(sin_val, -1.0);
  EXPECT_LE(sin_val, 1.0);

  const int N = 10000;
  RandomGenerator rng2(98765);
  int quadrants[4] = {0, 0, 0, 0};
  for (int i = 0; i < N; ++i) {
    auto [c, s] = uniform_cosine_and_sine(rng2);
    int quadrant = 0;
    if (c >= 0)
      quadrant += 1;
    if (s >= 0)
      quadrant += 2;
    quadrants[quadrant]++;
  }
  for (int i = 0; i < 4; ++i) {
    EXPECT_NEAR(quadrants[i], N / 4, N * 0.05);
  }
}

TEST_F(TestProbs, ExponentialLargeLambda) {
  double lambda = 100.0;
  double val = exponential(rng, lambda);
  EXPECT_GE(val, 0.0);
  EXPECT_LE(val, 0.1);

  EXPECT_THROW(exponential(rng, -5.0), std::runtime_error);
}

TEST_F(TestProbs, UniformEdgeCases) {
  double val = uniform(rng, 5.0, 5.0);
  EXPECT_DOUBLE_EQ(val, 5.0);

  val = uniform(rng, -10.0, -5.0);
  EXPECT_GE(val, -10.0);
  EXPECT_LE(val, -5.0);
}

TEST_F(TestProbs, NormalEdgeCases) {
  double val = normal(rng, 0.0, 0.001);
  EXPECT_NEAR(val, 0.0, 0.01);

  val = normal(rng, 0.0, 1000.0);
  EXPECT_GT(std::abs(val), 0.0);
}

TEST_F(TestProbs, ClippedNormalEdgeCases) {
  double val = clipped_normal(rng, 0.0, 1.0, 1.9, 2.0);
  EXPECT_TRUE(1.9 <= val && val <= 2.0);

  val = clipped_normal(rng, 0.0, 1.0, 0.5, 0.500001);
  EXPECT_GE(val, 0.5);
  EXPECT_LE(val, 0.500001);
}

TEST_F(TestProbs, UniformCosineAndSineConsistency) {
  auto [c1, s1] = uniform_cosine_and_sine(rng);
  auto [c2, s2] = uniform_cosine_and_sine(rng);
  bool different = (c1 != c2) || (s1 != s2);
  EXPECT_TRUE(different);
}
