#include "performer.h"

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::source;
using namespace XRD::sample;
using namespace XRD::detector;
using namespace XRD::tracer;
using json = nlohmann::json;
using ordered_json = nlohmann::ordered_json;

namespace XRD::performance {

Performer::Performer(const json &json) {
  input = json;

  start_model = json.at("timestamp").get<Time>();
  initial_random_seed = json.value(
      "random_seed", static_cast<uint64_t>(NOW.time_since_epoch().count()));
  if (initial_random_seed == 0) {
    initial_random_seed = static_cast<uint64_t>(NOW.time_since_epoch().count());
  }
  num_threads = json.value("threads_num", 0);
  if (num_threads == 0) {
    num_threads = std::thread::hardware_concurrency();
  }
  if (json.at("output_type").get<std::string>() == "trace") {
    num_threads = 1;
  }
  tracer = Tracer::from_json(json);
  exposure_time = json.at("exposure_time").get<Time>();
  target_num_photons = tracer->exposure_to_count(exposure_time);
}

void Performer::run(std::ostream *log_os) {
  start_real = NOW;

  uint64_t per_thread = target_num_photons / num_threads;
  uint64_t remainder = target_num_photons % num_threads;
  workers.reserve(num_threads);

  for (uint32_t t = 0; t < num_threads; ++t) {
    uint64_t portion = per_thread + ((t < remainder) ? 1 : 0);

    workers.emplace_back([this, t, portion] {
      RandomGenerator rng(initial_random_seed);
      rng.jump_proc(t);

      for (uint64_t p = 0; p < portion; ++p) {
        spawned++;
        try {
          tracer->trace_one(rng);
        } catch (const std::exception &e) {
          error += "{" + std::string(e.what()) + "}";
          not_spawned.fetch_add(portion - p);
          break;
        }
      }
    });
  }

  if (log_os) {
    double percent =
        100.0 * (spawned.load() + not_spawned.load()) / target_num_photons;
    while (percent < 100) {
      size_t filled = static_cast<size_t>(percent) / 5;
      (*log_os) << "\rProgress: [" << std::string(filled + 1, '=')
                << std::string(20 - filled - 1, ' ') << "] " << percent
                << "%      " << std::flush;
      percent =
          100.0 * (spawned.load() + not_spawned.load()) / target_num_photons;
    }
    (*log_os) << "\rProgress: [====================] 100%      " << std::endl;
  }

  for (auto &w : workers) {
    if (w.joinable()) {
      w.join();
    }
  }

  end_real = NOW;
  end_model =
      start_model + spawned.load() * exposure_time / initial_random_seed;
}

json Performer::get_output() const {
  ordered_json output;
  output["timestamp"] = end_model;
  output["exposure_time"] = input["exposure_time"];
  output["random_seed"] = initial_random_seed;
  output["threads_number"] = num_threads;
  output["equipment"] = input["equipment"];
  if (!error.empty()) {
    output["error"] = error;
  }
  output["calculation_duration"] =
      std::chrono::duration<Time>(end_real - start_real).count();
  tracer->to_json(output);

  return output;
}

} // namespace XRD::performance
