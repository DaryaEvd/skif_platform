#include "material.h"

#include "continuum/continuum.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample {

std::unique_ptr<Material> Material::from_json(const json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type").get<std::string>();
    if (type == "continuum") {
      return Continuum::from_json(json);
    }
  }
  throw std::runtime_error("unknown material type");
}

} // namespace XRD::sample
