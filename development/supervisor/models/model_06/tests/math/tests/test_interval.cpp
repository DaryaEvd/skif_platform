#include "XRDmath.h"

#include <gtest/gtest.h>

using namespace XRD::math;

class TestInterval : public ::testing::Test {
protected:
  void SetUp() override {
    range1 = Range(0.0, 1.0);
    range2 = Range(2.0, 3.0);
    range3 = Range(4.0, 5.0);
    interval1 = Interval(range1, range2, range3);
    interval2 = Interval(Range(0.5, 2.5));
    interval3 = Interval(Range(1.5, 4.5));
    overlapping = Interval(Range(0.0, 2.0), Range(1.0, 3.0));
  }

  Range range1, range2, range3;
  Interval interval1, interval2, interval3, overlapping;
};

TEST_F(TestInterval, RangeConstructor) {
  Range r(1.0, 2.0);
  EXPECT_DOUBLE_EQ(r.min_, 1.0);
  EXPECT_DOUBLE_EQ(r.max_, 2.0);

  Range rReversed(2.0, 1.0);
  EXPECT_DOUBLE_EQ(rReversed.min_, 1.0);
  EXPECT_DOUBLE_EQ(rReversed.max_, 2.0);
}

TEST_F(TestInterval, RangeFit) {
  Range r(1.0, 3.0);
  EXPECT_TRUE(r.fit(2.0));
  EXPECT_TRUE(r.fit(1.0));
  EXPECT_TRUE(r.fit(3.0));
  EXPECT_FALSE(r.fit(0.9));
  EXPECT_FALSE(r.fit(3.1));
}

TEST_F(TestInterval, RangeComparison) {
  Range r1(1.0, 2.0);
  Range r2(1.0, 2.0);
  Range r3(1.0, 3.0);
  EXPECT_TRUE(r1 == r2);
  EXPECT_FALSE(r1 != r2);
  EXPECT_TRUE(r1 != r3);
}

TEST_F(TestInterval, Constructor) {
  Interval i(Range(0.0, 1.0), Range(2.0, 3.0));
  auto ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 2);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 1.0);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 2.0);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 3.0);
}

TEST_F(TestInterval, ConstructorWithOverlap) {
  Interval i(Range(0.0, 2.0), Range(1.0, 3.0));
  auto ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 1);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 3.0);
}

TEST_F(TestInterval, ConstructorWithTouchingRanges) {
  Interval i(Range(0.0, 1.0), Range(1.0 + EPS / 2, 2.0));
  auto ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 1);
}

TEST_F(TestInterval, EmptyInterval) {
  Interval empty;
  EXPECT_TRUE(empty.empty());
  EXPECT_DOUBLE_EQ(empty.lower_bound(), INF);
  EXPECT_DOUBLE_EQ(empty.upper_bound(), -INF);
}

TEST_F(TestInterval, Union) {
  Interval result = interval1 | interval2;
  auto ranges = result.get_ranges();
  EXPECT_EQ(ranges.size(), 2);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 3.0);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 4.0);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 5.0);

  Interval i1(Range(0.0, 2.0));
  Interval i2(Range(1.0, 3.0));
  Interval result2 = i1 | i2;
  ranges = result2.get_ranges();
  EXPECT_EQ(ranges.size(), 1);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 3.0);

  Interval result3 = interval1 | Range(1.5, 2.5);
  ranges = result3.get_ranges();
  EXPECT_EQ(ranges.size(), 3);
}

TEST_F(TestInterval, Intersection) {
  Interval result = interval2 & interval3;
  auto ranges = result.get_ranges();
  EXPECT_EQ(ranges.size(), 1);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 1.5);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 2.5);

  Interval result2 = interval1 & interval2;
  ranges = result2.get_ranges();
  EXPECT_EQ(ranges.size(), 2);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.5);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 1.0);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 2.0);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 2.5);

  Interval result3 = interval1 & Range(0.5, 4.5);
  ranges = result3.get_ranges();
  EXPECT_EQ(ranges.size(), 3);
}

TEST_F(TestInterval, Complement) {
  Interval comp = ~interval1;
  auto ranges = comp.get_ranges();
  EXPECT_EQ(ranges.size(), 4);
  EXPECT_DOUBLE_EQ(ranges[0].min_, -INF);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 1.0);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 2.0);
  EXPECT_DOUBLE_EQ(ranges[2].min_, 3.0);
  EXPECT_DOUBLE_EQ(ranges[2].max_, 4.0);
  EXPECT_DOUBLE_EQ(ranges[3].min_, 5.0);
  EXPECT_DOUBLE_EQ(ranges[3].max_, INF);

  Interval empty;
  Interval compEmpty = ~empty;
  auto rangesEmpty = compEmpty.get_ranges();
  EXPECT_EQ(rangesEmpty.size(), 1);
  EXPECT_DOUBLE_EQ(rangesEmpty[0].min_, -INF);
  EXPECT_DOUBLE_EQ(rangesEmpty[0].max_, INF);
}

TEST_F(TestInterval, Difference) {
  Interval result = interval1 - interval2;
  auto ranges = result.get_ranges();
  EXPECT_EQ(ranges.size(), 3);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 0.5);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 2.5);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 3.0);
  EXPECT_DOUBLE_EQ(ranges[2].min_, 4.0);
  EXPECT_DOUBLE_EQ(ranges[2].max_, 5.0);

  Interval result2 = interval1 - Range(0.5, 4.5);
  ranges = result2.get_ranges();
  EXPECT_EQ(ranges.size(), 2);
  EXPECT_DOUBLE_EQ(ranges[0].min_, 0.0);
  EXPECT_DOUBLE_EQ(ranges[0].max_, 0.5);
  EXPECT_DOUBLE_EQ(ranges[1].min_, 4.5);
  EXPECT_DOUBLE_EQ(ranges[1].max_, 5.0);
}

TEST_F(TestInterval, Fit) {
  EXPECT_TRUE(interval1.fit(0.5));
  EXPECT_TRUE(interval1.fit(2.5));
  EXPECT_TRUE(interval1.fit(4.5));
  EXPECT_FALSE(interval1.fit(1.5));
  EXPECT_FALSE(interval1.fit(3.5));
  EXPECT_FALSE(interval1.fit(5.5));
}

TEST_F(TestInterval, Bounds) {
  EXPECT_DOUBLE_EQ(interval1.lower_bound(), 0.0);
  EXPECT_DOUBLE_EQ(interval1.upper_bound(), 5.0);

  Interval i(Range(2.0, 3.0), Range(5.0, 6.0));
  EXPECT_DOUBLE_EQ(i.lower_bound(), 2.0);
  EXPECT_DOUBLE_EQ(i.upper_bound(), 6.0);
}

TEST_F(TestInterval, Comparison) {
  Interval i1(Range(0.0, 1.0));
  Interval i2(Range(0.0, 1.0));
  Interval i3(Range(0.0, 2.0));
  EXPECT_TRUE(i1 == i2);
  EXPECT_FALSE(i1 != i2);
  EXPECT_TRUE(i1 != i3);

  EXPECT_TRUE(i1 == Range(0.0, 1.0));
  EXPECT_FALSE(i1 == Range(0.0, 2.0));
  EXPECT_TRUE(i1 != Range(0.0, 2.0));
}

TEST_F(TestInterval, InPlaceOperators) {
  Interval i = interval1;
  i |= Range(1.5, 2.5);
  auto ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 3);

  i = interval1;
  i &= Range(0.5, 4.5);
  ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 3);

  i = interval1;
  i -= Range(0.5, 4.5);
  ranges = i.get_ranges();
  EXPECT_EQ(ranges.size(), 2);
}

TEST_F(TestInterval, ToString) {
  std::string str = interval1.to_string();
  EXPECT_FALSE(str.empty());
}

TEST_F(TestInterval, RangeToString) {
  std::string str = range1.to_string();
  EXPECT_FALSE(str.empty());
}
