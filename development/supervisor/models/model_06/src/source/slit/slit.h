#pragma once

#include "source/base.h"

namespace XRD::source {

class Slit : public Source {
private:
  math::Range horiz;
  math::Range vert;
  phys::Energy energy_mean;
  phys::Energy energy_std;
  phys::Angle dir_divergence;
  math::CoordinateSystem cs;

  double flow = 1e12;

public:
  Slit(const math::Range &horiz, const math::Range &vert,
       phys::Energy energy_mean, phys::Energy energy_std, phys::Angle div,
       const math::CoordinateSystem &cs);
  phys::Photon spawn(math::RandomGenerator &rng) const override;
  uint64_t exposure_to_count(phys::Time exposure) const override;
  const math::CoordinateSystem &get_cs() const override;
  static std::unique_ptr<Slit> from_json(const nlohmann::json &json);
};

} // namespace XRD::source