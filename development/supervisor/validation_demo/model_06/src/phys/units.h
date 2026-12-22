#pragma once

#include "XRDmath.h"

namespace XRD::phys {

// ====================
// |   Length units   |
// ====================

using Length = double;

inline constexpr Length NM = 1.0;  // nanometer (base unit)
inline constexpr Length A = 10.0;  // angstrom
inline constexpr Length UM = 1e+3; // micrometer
inline constexpr Length MM = 1e+6; // millimeter
inline constexpr Length CM = 1e+7; // centimeter
inline constexpr Length M = 1e+9;  // meter

inline namespace literals {

constexpr Length operator"" _nm(long double x) { return x * NM; }
constexpr Length operator"" _nm(unsigned long long x) { return x * NM; }

constexpr Length operator"" _A(long double x) { return x * A; }
constexpr Length operator"" _A(unsigned long long x) { return x * A; }

constexpr Length operator"" _um(long double x) { return x * UM; }
constexpr Length operator"" _um(unsigned long long x) { return x * UM; }

constexpr Length operator"" _mm(long double x) { return x * MM; }
constexpr Length operator"" _mm(unsigned long long x) { return x * MM; }

constexpr Length operator"" _cm(long double x) { return x * CM; }
constexpr Length operator"" _cm(unsigned long long x) { return x * CM; }

constexpr Length operator"" _m(long double x) { return x * M; }
constexpr Length operator"" _m(unsigned long long x) { return x * M; }

} // namespace literals

// ====================
// |   Energy units   |
// ====================

using Energy = double;

inline constexpr Energy KEV = 1.0;         // kiloelectronvolt (base unit)
inline constexpr Energy EV = 1e-3;         // electronvolt
inline constexpr Energy MEV = 1e3;         // megaelectronvolt
inline constexpr Energy JOULE = 6.242e+15; // joule → keV (approximate)

inline namespace literals {

constexpr Energy operator"" _keV(long double x) { return x * KEV; }
constexpr Energy operator"" _keV(unsigned long long x) { return x * KEV; }

constexpr Energy operator"" _eV(long double x) { return x * EV; }
constexpr Energy operator"" _eV(unsigned long long x) { return x * EV; }

constexpr Energy operator"" _MeV(long double x) { return x * MEV; }
constexpr Energy operator"" _MeV(unsigned long long x) { return x * MEV; }

constexpr Energy operator"" _J(long double x) { return x * JOULE; }
constexpr Energy operator"" _J(unsigned long long x) { return x * JOULE; }

} // namespace literals

// ==================
// |   Area units   |
// ==================

using Area = double;

inline constexpr Area NM2 = 1.0;          // squared nanometer (base unit)
inline constexpr Area A2 = A * A;         // squared angstrom
inline constexpr Area UM2 = UM * UM;      // squared micrometer
inline constexpr Area MM2 = MM * MM;      // squared millimeter
inline constexpr Area CM2 = CM * CM;      // squared centimeter
inline constexpr Area M2 = M * M;         // squared meter
inline constexpr Area BARN = 1e-24 * CM2; // squared barn

inline namespace literals {

constexpr Area operator"" _nm2(long double x) { return x * NM2; }
constexpr Area operator"" _nm2(unsigned long long x) { return x * NM2; }

constexpr Area operator"" _A2(long double x) { return x * A2; }
constexpr Area operator"" _A2(unsigned long long x) { return x * A2; }

constexpr Area operator"" _um2(long double x) { return x * UM2; }
constexpr Area operator"" _um2(unsigned long long x) { return x * UM2; }

constexpr Area operator"" _mm2(long double x) { return x * MM2; }
constexpr Area operator"" _mm2(unsigned long long x) { return x * MM2; }

constexpr Area operator"" _cm2(long double x) { return x * CM2; }
constexpr Area operator"" _cm2(unsigned long long x) { return x * CM2; }

constexpr Area operator"" _m2(long double x) { return x * M2; }
constexpr Area operator"" _m2(unsigned long long x) { return x * M2; }

constexpr Area operator"" _barn(long double x) { return x * BARN; }
constexpr Area operator"" _barn(unsigned long long x) { return x * BARN; }

} // namespace literals

// ====================
// |   Volume units   |
// ====================

using Volume = double;

inline constexpr Volume NM3 = 1.0;          // cubed nanometer (base unit)
inline constexpr Volume A3 = A * A * A;     // cubed angstrom
inline constexpr Volume UM3 = UM * UM * UM; // cubed micrometer
inline constexpr Volume MM3 = MM * MM * MM; // cubed millimeter
inline constexpr Volume CM3 = CM * CM * CM; // cubed centimeter
inline constexpr Volume M3 = M * M * M;     // cubed meter

inline namespace literals {

constexpr Volume operator"" _nm3(long double x) { return x * NM3; }
constexpr Volume operator"" _nm3(unsigned long long x) { return x * NM3; }

constexpr Volume operator"" _A3(long double x) { return x * A3; }
constexpr Volume operator"" _A3(unsigned long long x) { return x * A3; }

constexpr Volume operator"" _um3(long double x) { return x * UM3; }
constexpr Volume operator"" _um3(unsigned long long x) { return x * UM3; }

constexpr Volume operator"" _mm3(long double x) { return x * MM3; }
constexpr Volume operator"" _mm3(unsigned long long x) { return x * MM3; }

constexpr Volume operator"" _cm3(long double x) { return x * CM3; }
constexpr Volume operator"" _cm3(unsigned long long x) { return x * CM3; }

constexpr Volume operator"" _m3(long double x) { return x * M3; }
constexpr Volume operator"" _m3(unsigned long long x) { return x * M3; }

} // namespace literals

// ===================
// |   Angle units   |
// ===================

using Angle = double;

inline constexpr double RAD = 1.0;              // radian (base unit)
inline constexpr double DEG = math::PI / 180.0; // degree

inline namespace literals {

constexpr Angle operator"" _rad(long double x) { return x * RAD; }
constexpr Angle operator"" _rad(unsigned long long x) { return x * RAD; }

constexpr Angle operator"" _deg(long double x) { return x * DEG; }
constexpr Angle operator"" _deg(unsigned long long x) { return x * DEG; }

} // namespace literals

// ==================
// |   Time units   |
// ==================

using Time = double;

inline constexpr Time S = 1.0;   // second (base unit)
inline constexpr Time MS = 1e-3; // millisecond
inline constexpr Time US = 1e-6; // microsecond
inline constexpr Time NS = 1e-9; // nanosecond

inline namespace litersals {

constexpr Time operator"" _s(long double x) { return x * S; }
constexpr Time operator"" _s(unsigned long long x) { return x * S; }

constexpr Time operator"" _ms(long double x) { return x * MS; }
constexpr Time operator"" _ms(unsigned long long x) { return x * MS; }

constexpr Time operator"" _us(long double x) { return x * US; }
constexpr Time operator"" _us(unsigned long long x) { return x * US; }

constexpr Time operator"" _ns(long double x) { return x * NS; }
constexpr Time operator"" _ns(unsigned long long x) { return x * NS; }

} // namespace litersals

} // namespace XRD::phys
