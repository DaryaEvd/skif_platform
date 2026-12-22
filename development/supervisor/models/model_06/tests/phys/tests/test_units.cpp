#include "XRDmath.h"
#include "XRDphys.h"

#include <gtest/gtest.h>

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::phys::literals;

class TestUnits : public ::testing::Test {
protected:
  void SetUp() override {}
};

TEST_F(TestUnits, LengthConversions) {
  EXPECT_DOUBLE_EQ(1.0_nm, 1.0);
  EXPECT_DOUBLE_EQ(1.0_A, 10.0);
  EXPECT_DOUBLE_EQ(1.0_um, 1000.0);
  EXPECT_DOUBLE_EQ(1.0_mm, 1e6);
  EXPECT_DOUBLE_EQ(1.0_cm, 1e7);
  EXPECT_DOUBLE_EQ(1.0_m, 1e9);

  EXPECT_DOUBLE_EQ(1.0_A, 10.0_nm);
  EXPECT_DOUBLE_EQ(1.0_um, 1000.0_nm);
  EXPECT_DOUBLE_EQ(1.0_mm, 1e6_nm);
  EXPECT_DOUBLE_EQ(1.0_cm, 1e7_nm);
  EXPECT_DOUBLE_EQ(1.0_m, 1e9_nm);
}

TEST_F(TestUnits, LengthArithmetic) {
  Length a = 5.0_nm;
  Length b = 2.0_A;

  Length sum = a + b;
  EXPECT_DOUBLE_EQ(sum, 25.0);

  Length diff = b - a;
  EXPECT_DOUBLE_EQ(diff, 15.0);

  Length mult = a * 3.0;
  EXPECT_DOUBLE_EQ(mult, 15.0);
}

TEST_F(TestUnits, LengthUserDefinedLiterals) {
  Length x = 10.0_nm;
  EXPECT_DOUBLE_EQ(x, 10.0);

  Length y = 10_nm;
  EXPECT_DOUBLE_EQ(y, 10.0);

  Length z = 0.5_A;
  EXPECT_DOUBLE_EQ(z, 5.0);
}

TEST_F(TestUnits, EnergyConversions) {
  EXPECT_DOUBLE_EQ(1.0_keV, 1.0);
  EXPECT_DOUBLE_EQ(1.0_eV, 1e-3);
  EXPECT_DOUBLE_EQ(1.0_MeV, 1000.0);

  EXPECT_DOUBLE_EQ(1.0_MeV, 1000.0_keV);
  EXPECT_DOUBLE_EQ(1.0_keV, 1000.0_eV);
}

TEST_F(TestUnits, EnergyConstants) {
  EXPECT_DOUBLE_EQ(ELECTRON_REST_ENERGY, 511.0_keV);
  EXPECT_DOUBLE_EQ(ELECTRON_REST_ENERGY, 0.511_MeV);
}

TEST_F(TestUnits, EnergyArithmetic) {
  Energy e1 = 10.0_keV;
  Energy e2 = 2.0_MeV;

  Energy sum = e1 + e2;
  EXPECT_DOUBLE_EQ(sum, 2010.0);

  Energy diff = e2 - e1;
  EXPECT_DOUBLE_EQ(diff, 1990.0);
}

TEST_F(TestUnits, AreaConversions) {
  EXPECT_DOUBLE_EQ(1.0_nm2, 1.0);
  EXPECT_DOUBLE_EQ(1.0_A2, 100.0);
  EXPECT_DOUBLE_EQ(1.0_um2, 1e6);

  EXPECT_DOUBLE_EQ(1.0_barn, 1e-24 * CM2);
  EXPECT_DOUBLE_EQ(1.0_barn, 1e-24 * 1e14_nm2);
  EXPECT_DOUBLE_EQ(1.0_barn, 1e-10_nm2);
}

TEST_F(TestUnits, AreaArithmetic) {
  Area a1 = 10.0_nm2;
  Area a2 = 1.0_A2;

  Area sum = a1 + a2;
  EXPECT_DOUBLE_EQ(sum, 110.0);
}

TEST_F(TestUnits, VolumeConversions) {
  EXPECT_DOUBLE_EQ(1.0_nm3, 1.0);
  EXPECT_DOUBLE_EQ(1.0_A3, 1000.0);
  EXPECT_DOUBLE_EQ(1.0_um3, 1e9);
  EXPECT_DOUBLE_EQ(1.0_mm3, 1e18);
}

TEST_F(TestUnits, AngleConversions) {
  EXPECT_DOUBLE_EQ(1.0_rad, 1.0);

  Angle pi_rad = 180.0_deg;
  EXPECT_NEAR(pi_rad, PI, 1e-15);

  Angle deg = PI;
  EXPECT_NEAR(deg, 180.0_deg, 1e-12);
}

TEST_F(TestUnits, AngleArithmetic) {
  Angle a = 90.0_deg;
  Angle b = 1.0_rad;

  Angle sum = a + b;
  EXPECT_NEAR(sum, 90.0_deg + 57.2958_deg, 1e-4);
}

TEST_F(TestUnits, TimeConversions) {
  EXPECT_DOUBLE_EQ(1.0_s, 1.0);
  EXPECT_DOUBLE_EQ(1.0_ms, 1e-3);
  EXPECT_DOUBLE_EQ(1.0_us, 1e-6);
  EXPECT_DOUBLE_EQ(1.0_ns, 1e-9);

  EXPECT_DOUBLE_EQ(1.0_s, 1000.0_ms);
  EXPECT_DOUBLE_EQ(1.0_ms, 1000.0_us);
  EXPECT_DOUBLE_EQ(1.0_us, 1000.0_ns);
}

TEST_F(TestUnits, MixedOperations) {
  Length l = 10.0_nm;
  Area a = l * l;
  EXPECT_DOUBLE_EQ(a, 100.0_nm2);

  Area a2 = 10.0_nm2;
  Length l2 = 5.0_nm;
  Volume v = a2 * l2;
  EXPECT_DOUBLE_EQ(v, 50.0_nm3);

  Energy e = 10.0_keV;
  Length l3 = 1.0_nm;
  double force = e / l3;
  EXPECT_GT(force, 0.0);
}

TEST_F(TestUnits, PhysicalConstants) {
  EXPECT_DOUBLE_EQ(AVOGADRO, 6.02214076e+23);

  EXPECT_DOUBLE_EQ(ELECTRON_REST_ENERGY, 511.0_keV);
}
