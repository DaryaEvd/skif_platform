#pragma once

#include "primitive.h"

namespace XRD::sample::CSG {

class Cube : public Primitive {
private:
  math::Vector3D halfsize_;
  math::CoordinateSystem cs_;

public:
  Cube(const math::Vector3D &halfsize, const math::CoordinateSystem &cs);
  bool contains(const phys::Photon &photon) const override;
  math::Interval entry_interval(const phys::Photon &photon) const override;
  static std::unique_ptr<Cube> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample::CSG
