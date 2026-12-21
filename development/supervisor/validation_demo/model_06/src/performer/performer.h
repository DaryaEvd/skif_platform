#pragma once

#include "math/math.h"
#include "phys/phys.h"
#include "tracer/tracer.h"

#include <atomic>
#include <iostream>
#include <nlohmann/json.hpp>
#include <thread>

namespace XRD::performance {

using TimePoint = std::chrono::system_clock::time_point;
using Duration = std::chrono::system_clock::duration;
#define NOW std::chrono::system_clock::now()

class Performer {
private:
  std::unique_ptr<tracer::Tracer> tracer;

  uint64_t initial_random_seed = 42;
  uint64_t num_threads = std::thread::hardware_concurrency();

  TimePoint start_real;
  TimePoint end_real;

  phys::Time start_model;
  phys::Time end_model;
  phys::Time exposure_time;

  std::atomic<uint64_t> spawned{0};
  std::atomic<uint64_t> not_spawned{0};
  uint64_t target_num_photons;

  std::vector<std::thread> workers;

  nlohmann::json input;

  std::string error;

public:
  Performer(const nlohmann::json &json);
  void run(std::ostream *log_os = nullptr);
  nlohmann::json get_output() const;
};

} // namespace XRD::performance
