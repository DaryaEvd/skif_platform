#pragma once

#include "units.h"

#include <array>
#include <map>

namespace XRD::phys {

enum InteractingEvent {
  ABSORBTION,
  COHERENT_SCATTERING,
  INCOHERENT_SCATTERING,
  TOTAL
};

using CrossSections = std::array<double, 4>;

class CrossSectionTable {
private:
  std::map<Energy, CrossSections> table;

public:
  CrossSectionTable() {}
  CrossSectionTable(const std::map<Energy, CrossSections> &table);
  CrossSections find_sections(Energy energy) const;
};

} // namespace XRD::phys
