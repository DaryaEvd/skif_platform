#include "base.h"

#include "source/slit/slit.h"

using json = nlohmann::json;

namespace XRD::source {

std::unique_ptr<Source> Source::from_json(const json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type");
    if (type == "slit") {
      return Slit::from_json(json);
    }
  }
  throw std::runtime_error("Unknown source type");
}

} // namespace XRD::source
