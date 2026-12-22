#pragma once

#include "math/math.h"
#include "phys/phys.h"

#include <memory>
#include <nlohmann/json.hpp>

using namespace XRD::phys::literals;

namespace XRD::source {

class Source {
public:
  virtual phys::Photon spawn(math::RandomGenerator &rng) const = 0;
  virtual uint64_t exposure_to_count(phys::Time exposure) const = 0;
  virtual const math::CoordinateSystem &get_cs() const = 0;
  static std::unique_ptr<Source> from_json(const nlohmann::json &json);
};

} // namespace XRD::source
