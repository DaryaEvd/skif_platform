#include "tracer.h"

#include <iostream>

using namespace XRD::math;
using namespace XRD::phys;
using namespace XRD::source;
using namespace XRD::sample;
using namespace XRD::detector;
using json = nlohmann::json;
using ordered_json = nlohmann::ordered_json;

namespace XRD::tracer {

Tracer::Tracer(std::unique_ptr<source::Source> src,
               std::unique_ptr<sample::Sample> smp,
               std::unique_ptr<detector::Detector> det)
    : source(std::move(src)), sample(std::move(smp)), detector(std::move(det)) {
}

void Tracer::to_json(ordered_json &json) const {
  if (!track.empty()) {
    auto tracks = json::array;
  }
  detector->to_json(json);
}

std::unique_ptr<Tracer> Tracer::from_json(const json &json) {
  auto equip = json.at("equipment");
  auto source = Source::from_json(equip.at("source"));
  auto sample = Sample::from_json(equip.at("sample"));
  auto detector = Detector::from_json(equip.at("detector"));
  return std::make_unique<Tracer>(std::move(source), std::move(sample),
                                  std::move(detector));
}

uint64_t Tracer::exposure_to_count(phys::Time exposure) const {
  return source->exposure_to_count(exposure);
}

void Tracer::trace_one(RandomGenerator &rng, bool keep_track) {
  Photon photon = source->spawn(rng);

  if (keep_track) {
    std::lock_guard lock(track_mtx);
    track.push_back({std::this_thread::get_id(),
                     from_CS(photon.pos, source->get_cs(), true),
                     TrackEventType::P_SPAWNED});
  }

  photon.change_CS(source->get_cs(), sample->get_cs());

  auto entry_point = sample->entry_point(photon);

  if (entry_point.has_value()) {
    photon.move(entry_point.value());

    if (keep_track) {
      std::lock_guard lock(track_mtx);
      track.push_back({std::this_thread::get_id(),
                       from_CS(photon.pos, sample->get_cs(), true),
                       photon.energy, TrackEventType::P_ENTERED});
    }

    do {
      Length path = sample->free_trial(rng, photon);

      photon.fly(path);

      if (!sample->contains(photon)) {
        if (keep_track) {
          std::lock_guard lock(track_mtx);
          track.push_back({std::this_thread::get_id(),
                           from_CS(photon.pos, sample->get_cs(), true),
                           photon.energy, TrackEventType::P_EXITED});
        }
        break;
      }

      InteractingEvent event = sample->interact(rng, photon);
      if (event == InteractingEvent::ABSORBTION) {
        if (keep_track) {
          std::lock_guard lock(track_mtx);
          track.push_back({std::this_thread::get_id(),
                           from_CS(photon.pos, sample->get_cs(), true),
                           photon.energy, TrackEventType::S_ABSORBED});
        }
        return;
      }

      if (photon.energy < 3.5_keV) {
        if (keep_track) {
          std::lock_guard lock(track_mtx);
          track.push_back({std::this_thread::get_id(),
                           from_CS(photon.pos, sample->get_cs(), true),
                           photon.energy, TrackEventType::S_LOST_ENERGY});
        }
        return;
      }

      if (keep_track) {
        std::lock_guard lock(track_mtx);
        if (event == InteractingEvent::COHERENT_SCATTERING) {
          track.push_back({std::this_thread::get_id(),
                           from_CS(photon.pos, sample->get_cs(), true),
                           photon.energy, TrackEventType::S_COH_SCATTERED});
        } else {
          track.push_back({std::this_thread::get_id(),
                           from_CS(photon.pos, sample->get_cs(), true),
                           photon.energy, TrackEventType::S_INC_SCATTERED});
        }
      }
    } while (true);
  }

  photon.change_CS(sample->get_cs(), detector->get_cs());

  DetectingStatus status = detector->activate(photon, rng);

  if (keep_track) {
    std::lock_guard lock(track_mtx);
    TrackEventType type;
    if (status == MISS) {
      type = D_MISSED;
    } else if (status == REJECT) {
      type = D_REJECTED;
    } else if (status == OVERFLOW) {
      type = D_OVERFLOW;
    } else if (status == THROUGH) {
      type = D_THROUGH;
    } else if (status == DEADZONE) {
      type = D_DEADZONE;
    } else {
      type = D_HITTED;
    }
    track.push_back({std::this_thread::get_id(),
                     from_CS(photon.pos, detector->get_cs(), true),
                     photon.energy, type});
  }

  photon.change_CS(detector->get_cs(), sample->get_cs());
}

} // namespace XRD::tracer