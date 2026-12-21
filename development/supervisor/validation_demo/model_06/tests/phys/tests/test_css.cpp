#include "XRDmath.h"
#include "XRDphys.h"

#include <gtest/gtest.h>

using namespace XRD::phys;
using namespace XRD::phys::literals;

class TestCSS : public ::testing::Test {
protected:
  void SetUp() override {
    table_data = {
        {10.0_keV, CrossSections{1.0, 2.0, 3.0, 6.0}},
        {20.0_keV, CrossSections{2.0, 4.0, 6.0, 12.0}},
        {30.0_keV, CrossSections{3.0, 6.0, 9.0, 18.0}},
    };
    css_table = CrossSectionTable(table_data);
  }

  std::map<Energy, CrossSections> table_data;
  CrossSectionTable css_table;
};

TEST_F(TestCSS, Constructor) {
  EXPECT_NO_THROW({ CrossSectionTable table(table_data); });
}

TEST_F(TestCSS, ConstructorEmptyTable) {
  std::map<Energy, CrossSections> empty;
  EXPECT_THROW({ CrossSectionTable table(empty); }, std::runtime_error);
}

TEST_F(TestCSS, ConstructorSingleEntry) {
  std::map<Energy, CrossSections> single = {
      {10.0_keV, CrossSections{1.0, 2.0, 3.0, 6.0}}};
  EXPECT_THROW({ CrossSectionTable table(single); }, std::runtime_error);
}

TEST_F(TestCSS, FindSectionsExact) {
  auto sections = css_table.find_sections(10.0_keV);

  EXPECT_DOUBLE_EQ(sections[0], 1.0); // Absorption
  EXPECT_DOUBLE_EQ(sections[1], 2.0); // Coherent
  EXPECT_DOUBLE_EQ(sections[2], 3.0); // Incoherent
  EXPECT_DOUBLE_EQ(sections[3], 6.0); // Total
}

TEST_F(TestCSS, FindSectionsInterpolated) {
  auto sections = css_table.find_sections(15.0_keV);

  EXPECT_DOUBLE_EQ(sections[0], 1.5);
  EXPECT_DOUBLE_EQ(sections[1], 3.0);
  EXPECT_DOUBLE_EQ(sections[2], 4.5);
  EXPECT_DOUBLE_EQ(sections[3], 9.0);
}

TEST_F(TestCSS, FindSectionsInterpolated2) {
  auto sections = css_table.find_sections(25.0_keV);

  EXPECT_DOUBLE_EQ(sections[0], 2.5);
  EXPECT_DOUBLE_EQ(sections[1], 5.0);
  EXPECT_DOUBLE_EQ(sections[2], 7.5);
  EXPECT_DOUBLE_EQ(sections[3], 15.0);
}

TEST_F(TestCSS, FindSectionsTotalConsistency) {
  auto sections = css_table.find_sections(25.0_keV);

  double total = sections[0] + sections[1] + sections[2];
  EXPECT_DOUBLE_EQ(sections[3], total);
}

TEST_F(TestCSS, FindSectionsBelowRange) {
  EXPECT_THROW({ css_table.find_sections(5.0_keV); }, std::runtime_error);
}

TEST_F(TestCSS, FindSectionsAboveRange) {
  EXPECT_THROW({ css_table.find_sections(35.0_keV); }, std::runtime_error);
}

TEST_F(TestCSS, FindSectionsAtLowerBound) {
  auto sections = css_table.find_sections(10.0_keV);
  EXPECT_DOUBLE_EQ(sections[0], 1.0);
  EXPECT_DOUBLE_EQ(sections[1], 2.0);
  EXPECT_DOUBLE_EQ(sections[2], 3.0);
}

TEST_F(TestCSS, FindSectionsAtUpperBound) {
  auto sections = css_table.find_sections(30.0_keV);
  EXPECT_DOUBLE_EQ(sections[0], 3.0);
  EXPECT_DOUBLE_EQ(sections[1], 6.0);
  EXPECT_DOUBLE_EQ(sections[2], 9.0);
}

TEST_F(TestCSS, RealisticCSSData) {
  std::map<Energy, CrossSections> si_data = {
      {10.0_keV, CrossSections{0.5, 0.8, 1.2, 2.5}},
      {20.0_keV, CrossSections{0.3, 0.6, 1.0, 1.9}},
      {30.0_keV, CrossSections{0.2, 0.5, 0.8, 1.5}},
      {50.0_keV, CrossSections{0.1, 0.3, 0.5, 0.9}},
      {100.0_keV, CrossSections{0.05, 0.2, 0.3, 0.55}},
  };

  CrossSectionTable si_table(si_data);

  auto sections = si_table.find_sections(25.0_keV);
  EXPECT_GT(sections[0], 0.0);
  EXPECT_GT(sections[1], 0.0);
  EXPECT_GT(sections[2], 0.0);
  EXPECT_GT(sections[3], 0.0);

  EXPECT_DOUBLE_EQ(sections[3], sections[0] + sections[1] + sections[2]);
}

TEST_F(TestCSS, FindSectionsManyTimes) {
  for (int i = 0; i < 100; ++i) {
    double energy = 10.0 + i * 0.2;
    EXPECT_NO_THROW({
      auto sections = css_table.find_sections(energy);
      EXPECT_GT(sections[3], 0.0);
    });
  }
}

TEST_F(TestCSS, EventEnum) {
  EXPECT_EQ(ABSORBTION, 0);
  EXPECT_EQ(COHERENT_SCATTERING, 1);
  EXPECT_EQ(INCOHERENT_SCATTERING, 2);
  EXPECT_EQ(TOTAL, 3);
}
