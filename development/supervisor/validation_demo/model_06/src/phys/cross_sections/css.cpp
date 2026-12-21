#include "css.h"

#include "XRDmath.h"

#include <algorithm>
#include <stdexcept>

namespace XRD::phys {

CrossSectionTable::CrossSectionTable(const std::map<Energy, CrossSections> &css)
    : table(css) {
  if (table.size() < 2) {
    throw std::runtime_error(
        "cross sections table's size should be at least 2");
  }
}

CrossSections CrossSectionTable::find_sections(Energy energy) const {
  auto right_it = table.lower_bound(energy);
  if (right_it == table.end()) {
    throw std::runtime_error("energy is too high");
  }
  Energy right_en = right_it->first;
  CrossSections right_css = right_it->second;
  if (right_en == energy)
    return right_css;

  if (right_it == table.begin()) {
    throw std::runtime_error("energy is too low");
  }
  auto left_it = std::prev(right_it);
  Energy left_en = left_it->first;
  CrossSections left_css = left_it->second;

  CrossSections res =
      math::linear_interpolate(energy, left_en, right_en, left_css, right_css);
  res[3] = res[0] + res[1] + res[2];
  return res;
}

} // namespace XRD::phys
