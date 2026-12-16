#pragma once

#include "XRDmath.h"
#include "XRDphys.h"

#include <memory>
#include <nlohmann/json.hpp>

namespace XRD::sample {

class Material {
public:
  virtual ~Material() = default;
  virtual phys::Length free_trial(math::RandomGenerator &rng,
                                  const phys::Photon &photon) const = 0;
  virtual phys::InteractingEvent event(math::RandomGenerator &rng,
                                       const phys::Photon &photon) const = 0;
  virtual void apply_scattering(phys::InteractingEvent event,
                                math::RandomGenerator &rng,
                                phys::Photon &photon) const = 0;
  static std::unique_ptr<Material> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample
