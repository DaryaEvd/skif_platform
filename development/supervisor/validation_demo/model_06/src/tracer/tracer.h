#pragma once

#include "detector/detector.h"
#include "math/math.h"
#include "phys/phys.h"
#include "sample/sample.h"
#include "source/source.h"

#include <mutex>
#include <nlohmann/json.hpp>
#include <thread>

namespace XRD::tracer {

enum TrackEventType {
  P_SPAWNED,
  P_ENTERED,
  P_EXITED,
  S_ABSORBED,
  S_COH_SCATTERED,
  S_INC_SCATTERED,
  S_LOST_ENERGY,
  D_MISSED,
  D_REJECTED,
  D_OVERFLOW,
  D_THROUGH,
  D_DEADZONE,
  D_HITTED
};
struct TrackPoint {
  std::thread::id tid;
  math::Point3D point;
  phys::Energy energy;
  TrackEventType type;
};
using Track = std::vector<TrackPoint>;

class Tracer {
private:
  std::unique_ptr<source::Source> source;
  std::unique_ptr<sample::Sample> sample;
  std::unique_ptr<detector::Detector> detector;

  Track track;
  std::mutex track_mtx;

public:
  Tracer(std::unique_ptr<source::Source> src,
         std::unique_ptr<sample::Sample> smp,
         std::unique_ptr<detector::Detector> det);
  uint64_t exposure_to_count(phys::Time exposure) const;
  void trace_one(math::RandomGenerator &rng, bool keep_track = false);
  void to_json(nlohmann::ordered_json &json) const;
  static std::unique_ptr<Tracer> from_json(const nlohmann::json &json);
};

} // namespace XRD::tracer