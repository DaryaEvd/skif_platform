#include "pilatus.h"

#include <cmath>
#include <stdexcept>

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;
using ordered_json = nlohmann::ordered_json;

namespace XRD::detector {

using conf = Pilatus3R1MConfig;

Pilatus3R1M::Pilatus3R1M(Energy threshold, const CoordinateSystem &cs)
    : threshold(threshold), sensor(conf::WIDTH_PX * conf::HEIGHT_PX), cs(cs) {
  if (!conf::ADJUSTABLE_THRESHOLD_RANGE.fit(threshold)) {
    throw std::invalid_argument("invalid threshold");
  }
  size_t width_with_gap = conf::MODULE_WIDTH_PX + conf::HORIZ_GAP_PX;
  size_t height_with_gap = conf::MODULE_HEIGHT_PX + conf::VERT_GAP_PX;
  for (size_t row = 0; row < conf::HEIGHT_PX; ++row) {
    for (size_t col = 0; col < conf::WIDTH_PX; ++col) {
      if (col % width_with_gap >= conf::MODULE_WIDTH_PX ||
          row % height_with_gap >= conf::MODULE_HEIGHT_PX) {
        sensor[row * conf::WIDTH_PX + col].is_gap = true;
      }
    }
  }
  intersecting_prob_func = lagrange_interpolate<3>(
      conf::QuantumEfficient::energies, conf::QuantumEfficient::probs);
  good_energy = Interval(conf::ENERGY_RANGE);
  good_energy &= Range(threshold, INF);
}

DetectingStatus Pilatus3R1M::activate_pixel(size_t row, size_t col) {
  PixelState &pix = sensor[row * conf::WIDTH_PX + col];
  if (pix.is_gap) {
    return DEADZONE;
  }
  if (pix.overflow.load()) {
    return OVERFLOW;
  }
  uint32_t old_count = pix.count.fetch_add(1, std::memory_order_acq_rel);
  if (old_count + 1 > conf::COUNTER_OVERFLOW_STATE) {
    pix.overflow.store(true);
    return OVERFLOW;
  }
  return HIT;
}

DetectingStatus Pilatus3R1M::activate(Photon &photon, RandomGenerator &rng) {
  double t = -photon.pos.y_ / photon.dir.y_;
  photon.fly(t);
  double x = photon.pos.x_;
  double z = photon.pos.z_;
  if (x < -conf::HALF_WIDTH_MM || z > conf::HALF_HEIGHT_MM) {
    return MISS;
  }
  if (x > conf::HALF_WIDTH_MM || z < -conf::HALF_HEIGHT_MM) {
    return MISS;
  }
  size_t pixel_row = static_cast<size_t>(
      std::floor((conf::HALF_HEIGHT_MM - z) / conf::PIXEL_SIZE));
  size_t pixel_col = static_cast<size_t>(
      std::floor((x + conf::HALF_WIDTH_MM) / conf::PIXEL_SIZE));
  if (!(rng.next() <= intersecting_prob_func(photon.energy))) {
    return THROUGH;
  }
  if (!good_energy.fit(photon.energy)) {
    return REJECT;
  }
  auto status = activate_pixel(pixel_row, pixel_col);
  static std::atomic<uint64_t> hit_count{0};
  return status;
}

const CoordinateSystem &Pilatus3R1M::get_cs() const { return cs; }

void Pilatus3R1M::to_json(ordered_json &output) const {
  json csr;
  csr["width"] = conf::WIDTH_PX;
  csr["height"] = conf::HEIGHT_PX;
  csr["max_val"] = conf::COUNTER_OVERFLOW_STATE;
  csr["rows"] = json::array();
  csr["cols"] = json::array();
  csr["vals"] = json::array();
  for (size_t row = 0; row < conf::HEIGHT_PX; ++row) {
    for (size_t col = 0; col < conf::WIDTH_PX; ++col) {
      auto val = sensor[row * conf::WIDTH_PX + col].count.load();
      if (val != 0) {
        csr["rows"].push_back(row);
        csr["cols"].push_back(col);
        csr["vals"].push_back(sensor[row * conf::WIDTH_PX + col].count.load());
      }
    }
  }
  output["image_CSR"] = csr;
}

std::unique_ptr<Pilatus3R1M> Pilatus3R1M::from_json(const json &json) {
  Energy threshold = json.at("energy_threshold").get<double>();
  auto arr = json.at("center");
  Point3D origin(arr[0].get<double>() * 1_mm, arr[1].get<double>() * 1_mm,
                 arr[2].get<double>() * 1_mm);
  auto orient = json.at("orientation");
  Matrix3D mat = Matrix3D::rotation_matrix(
      orient.at("precession").get<double>(),
      orient.at("nutation").get<double>(), orient.at("rotation").get<double>(),
      orient.value("convention", "ZXZ"));
  CoordinateSystem cs(mat, origin);
  return std::make_unique<Pilatus3R1M>(threshold, std::move(cs));
}

} // namespace XRD::detector
