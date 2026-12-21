#pragma once

#include "primitive.h"

namespace XRD::sample::CSG {

class Sphere : public Primitive {
private:
  math::Point3D center_;
  phys::Length radius_;

public:
  Sphere(const math::Point3D &center, phys::Length radius);
  bool contains(const phys::Photon &photon) const override;
  math::Interval entry_interval(const phys::Photon &) const override;
  static std::unique_ptr<Sphere> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample::CSG