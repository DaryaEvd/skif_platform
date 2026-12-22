#include "calculus.h"

#include "const.h"

#include <cmath>

namespace XRD::math {

double linear_interpolate(double x, double x0, double x1, double y0,
                          double y1) {
  if (fabs(x1 - x0) < EPS) {
    return y0;
  }
  return y0 + (x - x0) * (y1 - y0) / (x1 - x0);
}

} // namespace XRD::math