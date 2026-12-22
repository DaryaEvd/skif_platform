#pragma once

#include "XRDgeometry.h"
#include "XRDmaterial.h"
#include "XRDmath.h"
#include "XRDphys.h"

#include <memory>
#include <nlohmann/json.hpp>

namespace XRD::sample {

class Sample {
private:
  std::unique_ptr<Geometry> geometry_;
  std::unique_ptr<Material> material_;
  math::CoordinateSystem cs_;

public:
  Sample(std::unique_ptr<Geometry> geom, std::unique_ptr<Material> mat,
         const math::CoordinateSystem &cs);
  bool contains(const phys::Photon &photon) const;
  std::optional<math::Point3D> entry_point(const phys::Photon &photon) const;
  phys::Length free_trial(math::RandomGenerator &rng,
                          const phys::Photon &photon) const;
  phys::InteractingEvent interact(math::RandomGenerator &rng,
                                  phys::Photon &photon) const;
  const math::CoordinateSystem &get_cs() const;
  static std::unique_ptr<Sample> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample
