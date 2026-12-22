#pragma once

#include "XRDmath.h"
#include "XRDphys.h"

#include <memory>
#include <nlohmann/json.hpp>

namespace XRD::sample::CSG {

class Primitive {
public:
  virtual ~Primitive() = default;
  virtual bool contains(const phys::Photon &photon) const = 0;
  virtual math::Interval entry_interval(const phys::Photon &) const = 0;
  static std::unique_ptr<Primitive> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample::CSG
