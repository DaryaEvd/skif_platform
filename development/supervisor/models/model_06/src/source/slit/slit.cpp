#include "slit.h"

#include "math/math.h"

#include <iostream>

#include <cmath>
#include <exception>

using namespace XRD::math;
using namespace XRD::phys;

namespace XRD::source {

Slit::Slit(const Range &horiz, const Range &vert, Energy energy_mean,
           Energy energy_std, Angle div, const CoordinateSystem &cs)
    : horiz(horiz), vert(vert), energy_mean(energy_mean),
      energy_std(energy_std), dir_divergence(div), cs(cs) {}

Photon Slit::spawn(RandomGenerator &rng) const {
  Point3D pos(uniform(rng, horiz), 0, uniform(rng, vert));
  Angle divergence_angle = uniform(rng, Range(-dir_divergence, dir_divergence));
  Angle azimuth_angle = uniform(rng, Range(0, 2 * PI));
  Vector3D dir(std::sin(divergence_angle) * std::cos(azimuth_angle),
               std::cos(divergence_angle),
               std::sin(divergence_angle) * std::sin(azimuth_angle));
  dir.norm();
  Energy en = clipped_normal(rng, energy_mean, energy_std, 5_keV, 29_keV);
  return Photon(pos, dir, en);
}

uint64_t Slit::exposure_to_count(phys::Time exposure) const {
  return static_cast<uint64_t>(exposure * flow);
}

const CoordinateSystem &Slit::get_cs() const { return cs; }

using json = nlohmann::json;

std::unique_ptr<Slit> Slit::from_json(const json &json) {
  auto center = json.at("center");
  Vector3D origin(center[0].get<double>() * 1_mm,
                  center[1].get<double>() * 1_mm,
                  center[2].get<double>() * 1_mm);
  auto orient = json.at("orientation");
  Angle prec = orient.at("precession").get<double>() * 1_rad;
  Angle nut = orient.at("nutation").get<double>() * 1_rad;
  Angle rot = orient.at("rotation").get<double>() * 1_rad;
  std::string conv = orient.value("convention", "ZXZ");
  Matrix3D forward = Matrix3D::rotation_matrix(prec, nut, rot, conv);
  CoordinateSystem cs(forward, origin);

  auto hor_range = json.at("horizontal_range");
  Range horiz(hor_range[0].get<double>() * 1_mm,
              hor_range[1].get<double>() * 1_mm);

  auto ver_range = json.at("vertical_range");
  Range vert(ver_range[0].get<double>() * 1_mm,
             ver_range[1].get<double>() * 1_mm);

  auto energy = json.at("energy");
  auto en_mean = energy.at("mean").get<Energy>() * 1_keV;
  auto en_std = energy.at("std").get<Energy>() * 1_keV;

  Angle div = json.value("direction_divergence", 0);

  return std::make_unique<Slit>(horiz, vert, en_mean, en_std, div,
                                std::move(cs));
}

} // namespace XRD::source
