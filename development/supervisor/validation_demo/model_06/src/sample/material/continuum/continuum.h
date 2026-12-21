#pragma once

#include "material.h"

namespace XRD::sample {

class Continuum : public Material {
private:
  double density_;
  phys::CrossSectionTable css_;

  double thomson_scattering_cosine(math::RandomGenerator &rng) const;
  phys::Energy klein_nishina_new_energy(math::RandomGenerator &rng,
                                        phys::Energy energy) const;

public:
  Continuum(double density, const phys::CrossSectionTable &table);
  phys::Length free_trial(math::RandomGenerator &rng,
                          const phys::Photon &photon) const override;
  phys::InteractingEvent event(math::RandomGenerator &rng,
                               const phys::Photon &photon) const override;
  void apply_scattering(phys::InteractingEvent event,
                        math::RandomGenerator &rng,
                        phys::Photon &photon) const override;
  static std::unique_ptr<Continuum> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample
