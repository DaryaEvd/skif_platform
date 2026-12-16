#include "photon.h"

using namespace XRD::math;

namespace XRD::phys {

Photon::Photon(const Point3D &pos, const Vector3D &dir, Energy en)
    : pos_(pos), dir_(dir), en_(en) {
  this->dir_.norm();
}

void Photon::move(const Point3D &new_pos) { pos_ = new_pos; }

void Photon::fly(Length path_length) { pos_ += path_length * dir_; }

void Photon::change_CS(const CoordinateSystem &from,
                       const CoordinateSystem &to) {
  if (&from == &to) {
    return;
  }
  dir_ = to_CS(from_CS(dir_, from, false), to, false);
  dir_.norm();
  pos_ = to_CS(from_CS(pos_, from, true), to, true);
}

std::string Photon::to_string() const {
  std::string res;
  res += "pos: " + pos_.to_string();
  res += ", dir: " + dir_.to_string();
  res += ", energy: " + std::to_string(en_);
  return res;
}

} // namespace XRD::phys
