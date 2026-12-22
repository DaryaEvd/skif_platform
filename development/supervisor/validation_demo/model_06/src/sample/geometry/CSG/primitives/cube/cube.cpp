#include "cube.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample::CSG {

Cube::Cube(const Vector3D &halfsize, const CoordinateSystem &cs)
    : halfsize_(halfsize), cs_(cs) {}

bool Cube::contains(const phys::Photon &photon) const {
  Point3D local_pos = to_CS(photon.pos_, cs_, true);
  bool x_contains = (std::fabs(local_pos.x_) <= halfsize_.x_);
  bool y_contains = (std::fabs(local_pos.y_) <= halfsize_.y_);
  bool z_contains = (std::fabs(local_pos.z_) <= halfsize_.z_);
  return x_contains && y_contains && z_contains;
}

Interval Cube::entry_interval(const Photon &photon) const {
  Point3D local_pos = to_CS(photon.pos_, cs_, true);
  Vector3D local_dir = to_CS(photon.dir_, cs_, false);

  Interval t(Range(-INF, INF));
  for (size_t axis = 0; axis < 3; ++axis) {
    double ax_dir = local_dir[axis];
    double ax_pos = local_pos[axis];
    double ax_halfsize = halfsize_[axis];
    if (std::fabs(ax_dir) < EPS) {
      if (std::fabs(ax_pos) > ax_halfsize) {
        return Interval();
      }
      continue;
    }
    double t1 = (-ax_halfsize - ax_pos) / ax_dir;
    double t2 = (ax_halfsize - ax_pos) / ax_dir;

    t &= Interval(Range(std::min(t1, t2), std::max(t1, t2)));
    if (t.empty()) {
      return t;
    }
  }
  return t;
}

std::unique_ptr<Cube> Cube::from_json(const json &json) {
  auto hs = json.at("halfsize");
  Vector3D halfsize(hs[0].get<double>() * 1_mm, hs[1].get<double>() * 1_mm,
                    hs[2].get<double>() * 1_mm);
  auto c = json.at("center");
  Point3D origin(c[0].get<double>() * 1_mm, c[1].get<double>() * 1_mm,
                 c[2].get<double>() * 1_mm);
  auto orient = json.at("orientation");
  Matrix3D m =
      Matrix3D::rotation_matrix(orient.at("precession").get<Angle>() * 1_rad,
                                orient.at("nutation").get<Angle>() * 1_rad,
                                orient.at("rotation").get<Angle>() * 1_rad,
                                orient.value("convention", "ZXZ"));
  CoordinateSystem cs(m, origin);
  return std::make_unique<Cube>(halfsize, cs);
}

} // namespace XRD::sample::CSG
