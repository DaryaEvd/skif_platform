#include "sample.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample {

Sample::Sample(std::unique_ptr<Geometry> geom, std::unique_ptr<Material> mat,
               const CoordinateSystem &cs)
    : geometry_(std::move(geom)), material_(std::move(mat)), cs_(cs) {}

bool Sample::contains(const Photon &photon) const {
  return geometry_->contains(photon);
}

std::optional<Point3D> Sample::entry_point(const Photon &photon) const {
  Interval entry_interval = geometry_->entry_interval(photon);
  if (entry_interval.empty()) {
    return std::nullopt;
  }
  return photon.dir_ * entry_interval.lower_bound() + photon.pos_;
}

Length Sample::free_trial(RandomGenerator &rng, const Photon &photon) const {
  return material_->free_trial(rng, photon);
}

InteractingEvent Sample::interact(RandomGenerator &rng, Photon &photon) const {
  InteractingEvent event = material_->event(rng, photon);
  if (event != ABSORBTION) {
    material_->apply_scattering(event, rng, photon);
  }
  return event;
}

const CoordinateSystem &Sample::get_cs() const { return cs_; }

std::unique_ptr<Sample> Sample::from_json(const json &json) {
  auto arr = json.at("center");
  Point3D origin(arr[0].get<double>() * 1_mm, arr[1].get<double>() * 1_mm,
                 arr[2].get<double>() * 1_mm);
  auto orient = json.at("orientation");
  Matrix3D mat =
      Matrix3D::rotation_matrix(orient.at("precession").get<double>() * 1_rad,
                                orient.at("nutation").get<double>() * 1_rad,
                                orient.at("rotation").get<double>() * 1_rad,
                                orient.value("convention", "ZXZ"));
  CoordinateSystem cs(mat, origin);
  auto geom = Geometry::from_json(json.at("geometry"));
  auto material = Material::from_json(json.at("material"));
  return std::make_unique<Sample>(std::move(geom), std::move(material), cs);
}

} // namespace XRD::sample
