#pragma once

#include "XRDmath.h"
#include "units.h"

namespace XRD::phys {

struct Photon {
  math::Point3D pos_;
  math::Vector3D dir_;
  Energy en_;

  Photon() {}
  Photon(const math::Point3D &pos, const math::Vector3D &dir, Energy en);
  void move(const math::Point3D &new_pos);
  void fly(phys::Length path_length);
  void change_CS(const math::CoordinateSystem &old_cs,
                 const math::CoordinateSystem &new_cs);
  std::string to_string() const;
};

} // namespace XRD::phys
