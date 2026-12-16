#include "base.h"

#include "Pilatus3R1M/pilatus.h"

#include <fstream>
#include <stdexcept>

using json = nlohmann::json;

namespace XRD::detector {

std::unique_ptr<Detector> Detector::from_json(const json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type").get<std::string>();
    if (type == "pilatus3r1m") {
      return Pilatus3R1M::from_json(json);
    }
  }
  throw std::runtime_error("unknown detector type");
}

} // namespace XRD::detector
