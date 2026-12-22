#pragma once

#include "matrix/matrix.h"
#include "vector/vector.h"

namespace XRD::math {

struct CoordinateSystem {
  Matrix3D from_;
  Matrix3D to_;
  Point3D origin_;

  CoordinateSystem() {}
  CoordinateSystem(const Matrix3D &from, const Point3D &origin);
};

Vector3D from_CS(const Vector3D &vector, const CoordinateSystem &cs, bool move);
Vector3D to_CS(const Vector3D &vector, const CoordinateSystem &cs, bool move);

} // namespace XRD::math
