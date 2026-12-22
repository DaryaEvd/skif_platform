#include "geometry.h"

#include "CSG/csg.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample {

std::unique_ptr<Geometry> Geometry::from_json(const json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type").get<std::string>();
    if (type == "CSG") {
      return CSG::CSG::from_json(json);
    }
  }
  throw std::runtime_error("unknown geometry type");
}

} // namespace XRD::sample
