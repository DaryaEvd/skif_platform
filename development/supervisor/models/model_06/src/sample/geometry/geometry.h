#pragma once

#include "XRDmath.h"
#include "XRDphys.h"

#include <nlohmann/json.hpp>

namespace XRD::sample {

class Geometry {
public:
  virtual ~Geometry() = default;
  virtual bool contains(const phys::Photon &photon) const = 0;
  virtual math::Interval entry_interval(const phys::Photon &photon) const = 0;
  static std::unique_ptr<Geometry> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample
