#pragma once

#include "math/math.h"
#include "phys/phys.h"

#include <memory>
#include <nlohmann/json.hpp>

namespace XRD::detector {

enum DetectingStatus { MISS, REJECT, OVERFLOW, THROUGH, DEADZONE, HIT };

class Detector {
public:
  virtual DetectingStatus activate(phys::Photon &photon,
                                   math::RandomGenerator &rng) = 0;
  virtual const math::CoordinateSystem &get_cs() const = 0;
  virtual void
  to_json(nlohmann::ordered_json &json) const = 0; // Compressed Sparce Rows
  static std::unique_ptr<Detector> from_json(const nlohmann::json &json);
};

} // namespace XRD::detector
