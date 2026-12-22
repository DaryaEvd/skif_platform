#include "continuum.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample {

Continuum::Continuum(double density, const phys::CrossSectionTable &table)
    : density_(density), css_(table) {}

double Continuum::thomson_scattering_cosine(RandomGenerator &rng) const {
  double a = rng.next();
  if (a <= 0.75)
    return (8. * a) / 3. - 1.;
  if (8. * a <= 7.)
    return -pow(7. - 8. * a, 1. / 3.);
  return pow(8. * a - 7., 1. / 3.);
}

Energy Continuum::klein_nishina_new_energy(RandomGenerator &rng,
                                           Energy en) const {
  double norm_en = en / ELECTRON_REST_ENERGY;
  double new_en, reject_criteria, threshold;
  while (true) {
    new_en = norm_en * (1 + 2 * norm_en * rng.next()) / (1 + 2 * norm_en);
    reject_criteria = new_en / en + en / new_en +
                      (1 / norm_en - (ELECTRON_REST_ENERGY / new_en)) *
                          (2 + 1 / norm_en - (ELECTRON_REST_ENERGY / new_en));
    threshold = 1 + 2 * norm_en + 1 / (1 + 2 * norm_en);
    if (rng.next() * threshold <= reject_criteria)
      return new_en * ELECTRON_REST_ENERGY;
  }
}

Length Continuum::free_trial(RandomGenerator &rng, const Photon &photon) const {
  CrossSections cs = css_.find_sections(photon.en_);
  double linear_absorbtion_coef = cs[InteractingEvent::TOTAL] * density_ / CM;
  auto res = exponential(rng, linear_absorbtion_coef);
  return res;
}

InteractingEvent Continuum::event(RandomGenerator &rng,
                                  const Photon &photon) const {
  CrossSections cs = css_.find_sections(photon.en_);
  double a = rng.next() * cs[InteractingEvent::TOTAL];
  if (a < cs[InteractingEvent::ABSORBTION]) {
    return InteractingEvent::ABSORBTION;
  }
  if (a < cs[InteractingEvent::ABSORBTION] +
              cs[InteractingEvent::COHERENT_SCATTERING]) {
    return InteractingEvent::COHERENT_SCATTERING;
  }
  return InteractingEvent::INCOHERENT_SCATTERING;
}

void Continuum::apply_scattering(InteractingEvent type, RandomGenerator &rng,
                                 Photon &photon) const {
  double mu;
  if (type == InteractingEvent::COHERENT_SCATTERING) {
    mu = thomson_scattering_cosine(rng);
  } else if (type == InteractingEvent::INCOHERENT_SCATTERING) {
    Energy new_en = klein_nishina_new_energy(rng, photon.en_);
    mu = 1 - (ELECTRON_REST_ENERGY / new_en) +
         (ELECTRON_REST_ENERGY / photon.en_);
    photon.en_ = new_en;
  }

  auto [c, s] = uniform_cosine_and_sine(rng);
  double k = std::sqrt(1 - c * c);
  double d = (photon.dir_.y_ >= 0) ? 1 : -1;
  double d1 = k * c;
  double d2 = k * s;
  double b = photon.dir_.x_ * d1 + photon.dir_.z_ * d2;
  double y = 1 + std::fabs(photon.dir_.y_);
  Vector3D p(c - b / y, c, c - b / y);
  Vector3D q(d1, -d * b, d2);
  photon.dir_ = hadamard(photon.dir_, p) + q;
}

std::unique_ptr<Continuum> Continuum::from_json(const json &json) {
  double density = json.at("density").get<double>();
  std::map<Energy, CrossSections> map;
  auto rows = json.at("cross_sections");
  for (auto &row : rows) {
    Energy en = row[0].get<double>() * 1_MeV;
    map[en] = CrossSections(
        {row[3].get<double>(), row[1].get<double>(), row[2].get<double>(), 0});
    map[en][3] = map[en][0] + map[en][1] + map[en][2];
  }
  CrossSectionTable table(map);
  return std::make_unique<Continuum>(density, table);
}

} // namespace XRD::sample
