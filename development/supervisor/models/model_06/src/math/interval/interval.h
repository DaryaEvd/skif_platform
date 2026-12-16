#pragma once

#include <string>
#include <vector>

namespace XRD::math {

struct Range {
  double min_, max_;

  Range() {}
  constexpr Range(double a, double b)
      : min_(std::min(a, b)), max_(std::max(a, b)) {}

  bool fit(double x) const;

  bool operator==(const Range &other) const;
  bool operator!=(const Range &other) const;

  std::string to_string() const;
};

class Interval {
private:
  std::vector<Range> ranges_;
  void sort();
  void normalize();

public:
  Interval();
  Interval(std::vector<Range> ranges);
  template <typename... Rngs, typename = std::enable_if_t<
                                  (std::is_convertible_v<Rngs, Range> && ...)>>
  Interval(Rngs &&...rngs) : ranges_{std::forward<Rngs>(rngs)...} {
    normalize();
  }

  Interval operator|(const Interval &other) const;
  Interval operator|(const Range &other) const;
  friend Interval operator|(const Range &range, const Interval &other);
  void operator|=(const Interval &other);
  void operator|=(const Range &range);

  Interval operator&(const Interval &other) const;
  Interval operator&(const Range &range) const;
  friend Interval operator&(const Range &range, const Interval &other);
  void operator&=(const Interval &other);
  void operator&=(const Range &range);

  Interval operator-(const Interval &other) const;
  Interval operator-(const Range &other) const;
  friend Interval operator-(const Range &range, const Interval &other);
  void operator-=(const Interval &other);
  void operator-=(const Range &range);

  Interval operator~() const;

  bool operator==(const Interval &other) const;
  bool operator==(const Range &range) const;
  bool operator!=(const Interval &other) const;
  bool operator!=(const Range &range) const;

  bool empty() const;
  std::vector<Range> get_ranges() const;

  double lower_bound() const;
  double upper_bound() const;
  bool fit(double) const;

  std::string to_string() const;
};

} // namespace XRD::math
