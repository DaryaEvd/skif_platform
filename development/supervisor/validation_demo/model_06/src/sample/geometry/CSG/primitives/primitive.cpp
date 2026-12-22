#include "primitive.h"

#include "cube/cube.h"
#include "sphere/sphere.h"

using json = nlohmann::json;

namespace XRD::sample::CSG {

std::unique_ptr<Primitive> Primitive::from_json(const nlohmann::json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type").get<std::string>();
    if (type == "sphere") {
      return Sphere::from_json(json);
    }
    if (type == "cube") {
      return Cube::from_json(json);
    }
  }
  throw std::runtime_error("Unknown primitive type");
}

} // namespace XRD::sample::CSG
