#pragma once

#include "detector/base.h"
#include "math/math.h"
#include "phys/phys.h"

#include <atomic>

using namespace XRD::phys::literals;
using json = nlohmann::json;

namespace XRD::detector {

struct Pilatus3R1MConfig {
  static constexpr size_t MODULES_HORIZ = 2;
  static constexpr size_t MODULES_VERT = 5;

  static constexpr size_t MODULE_WIDTH_PX = 487;
  static constexpr size_t MODULE_HEIGHT_PX = 195;

  static constexpr size_t HORIZ_GAP_PX = 7;
  static constexpr size_t VERT_GAP_PX = 17;

  static constexpr size_t WIDTH_PX = 981;
  static constexpr size_t HEIGHT_PX = 1043;

  static constexpr phys::Length PIXEL_SIZE = 172_um;

  static constexpr phys::Length HALF_WIDTH_MM = 84.366_mm;
  static constexpr phys::Length HALF_HEIGHT_MM = 89.698_mm;

  static constexpr size_t COUNTER_OVERFLOW_STATE = 1'048'575;

  static constexpr math::Range ENERGY_RANGE{4.5_keV, 36_keV};
  static constexpr math::Range ADJUSTABLE_THRESHOLD_RANGE{2.7_keV, 18_keV};

  static constexpr phys::Rate MAXIMUM_FRAME_RATE = 5_Hz;

  struct QuantumEfficient {
    static constexpr std::array<phys::Energy, 3> energies{5.4_keV, 8_keV,
                                                          17.5_keV};
    static constexpr std::array<double, 3> probs{0.94, 0.98, 0.47};
  };
};

struct PixelState {
  std::atomic<uint32_t> count = 0;
  std::atomic<bool> overflow = false;
  bool is_gap = false;
};

class Pilatus3R1M : public Detector {
private:
  phys::Energy threshold;
  std::vector<PixelState> sensor;
  math::CoordinateSystem cs;
  std::function<double(double)> intersecting_prob_func;
  math::Interval good_energy;

  DetectingStatus activate_pixel(size_t row, size_t col);

public:
  Pilatus3R1M(phys::Energy threshold, const math::CoordinateSystem &cs);
  DetectingStatus activate(phys::Photon &photon,
                           math::RandomGenerator &rng) override;
  const math::CoordinateSystem &get_cs() const override;
  void to_json(nlohmann::ordered_json &json) const override;
  static std::unique_ptr<Pilatus3R1M> from_json(const json &json);
};

} // namespace XRD::detector
