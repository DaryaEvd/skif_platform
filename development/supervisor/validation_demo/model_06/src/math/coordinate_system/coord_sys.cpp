#include "coord_sys.h"

namespace XRD::math {

CoordinateSystem::CoordinateSystem(const Matrix3D &from, const Point3D &origin)
    : from_(from), to_(from.transpose()), origin_(origin) {}

Vector3D from_CS(const Vector3D &vector, const CoordinateSystem &cs,
                 bool move) {
  if (move) {
    return cs.from_ * vector + cs.origin_;
  }
  return cs.from_ * vector;
}

Vector3D to_CS(const Vector3D &vector, const CoordinateSystem &cs, bool move) {
  if (move) {
    return cs.to_ * (vector - cs.origin_);
  }
  return cs.to_ * vector;
}

} // namespace XRD::math
