#include "sphere.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

#include <iostream>

namespace XRD::sample::CSG {

Sphere::Sphere(const Point3D &center, Length radius)
    : center_(center), radius_(radius) {}

bool Sphere::contains(const Photon &photon) const {
  return dist(center_, photon.pos_) <= radius_;
}

Interval Sphere::entry_interval(const Photon &photon) const {
  Vector3D oc = photon.pos_ - center_;
  double a = dot(photon.dir_, photon.dir_);
  double b = dot(photon.dir_, oc);
  double c = dot(oc, oc) - radius_ * radius_;

  double d = b * b - a * c;
  if (d < 0)
    return Interval();

  double sqrt_d = std::sqrt(d);
  double t1 = (-b + sqrt_d) / a;
  double t2 = (-b - sqrt_d) / a;
  return Interval(Range(t1, t2));
}

std::unique_ptr<Sphere> Sphere::from_json(const json &json) {
  auto c = json.at("center");
  Point3D center(c[0].get<double>() * 1_mm, c[1].get<double>() * 1_mm,
                 c[2].get<double>() * 1_mm);
  Length radius = json.at("radius").get<double>() * 1_mm;
  return std::make_unique<Sphere>(center, radius);
}

} // namespace XRD::sample::CSG