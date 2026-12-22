#include "interval.h"

#include "const.h"

#include <algorithm>
#include <cmath>

namespace XRD::math {

bool Range::fit(double x) const { return x >= min_ && x <= max_; }

bool Range::operator==(const Range &r) const {
  if (min_ == r.min_ && max_ == r.max_) {
    return true;
  }
  bool close_min = std::fabs(min_ - r.min_) < 1000 * EPS;
  bool close_max = std::fabs(max_ - r.max_) < 1000 * EPS;
  return close_min && close_max;
}

bool Range::operator!=(const Range &r) const { return !(*this == r); }

std::string Range::to_string() const {
  std::string res("[");
  if (min_ != -INF) {
    res += std::to_string(min_);
  } else {
    res += "-\u221E";
  }
  res += ", ";
  if (max_ != INF) {
    res += std::to_string(max_);
  } else {
    res += "\u221E";
  }
  res += "]";
  return res;
}

Interval::Interval() : ranges_() {}

Interval::Interval(std::vector<Range> ranges) : ranges_(ranges) {}

void Interval::sort() {
  if (ranges_.empty()) {
    return;
  }
  auto comp = [](const Range &r1, const Range &r2) {
    return r1.min_ < r2.min_;
  };
  std::sort(ranges_.begin(), ranges_.end(), comp);
}

void Interval::normalize() {
  if (ranges_.empty()) {
    return;
  }
  sort();
  std::vector<Range> merged;
  merged.reserve(ranges_.size());

  Range curr = ranges_[0];
  for (size_t i = 1; i < ranges_.size(); ++i) {
    if (curr.max_ <= curr.min_) {
      curr = ranges_[i];
      continue;
    }
    if (ranges_[i].max_ <= ranges_[i].min_) {
      continue;
    }
    if (ranges_[i].min_ <= curr.max_ + EPS) {
      curr.max_ = std::max(curr.max_, ranges_[i].max_);
    } else {
      merged.push_back(curr);
      curr = ranges_[i];
    }
  }
  if (curr.max_ >= curr.min_) {
    merged.push_back(curr);
  }
  ranges_ = std::move(merged);
}

Interval Interval::operator|(const Interval &other) const {
  Interval res(*this);
  res |= other;
  return res;
}

Interval Interval::operator|(const Range &range) const {
  Interval res(*this);
  res |= range;
  return res;
}

Interval operator|(const Range &range, const Interval &other) {
  return other | range;
}

void Interval::operator|=(const Interval &other) {
  ranges_.reserve(ranges_.size() + other.ranges_.size());
  ranges_.insert(ranges_.end(), other.ranges_.begin(), other.ranges_.end());
  normalize();
}

void Interval::operator|=(const Range &range) {
  ranges_.push_back(range);
  normalize();
}

Interval Interval::operator&(const Interval &other) const {
  Interval res(*this);
  res &= other;
  return res;
}

Interval Interval::operator&(const Range &range) const {
  Interval res(*this);
  res &= range;
  return res;
}

Interval operator&(const Range &range, const Interval &other) {
  return other & range;
}

void Interval::operator&=(const Range &range) {
  Interval add(range);
  *this &= add;
}

void Interval::operator&=(const Interval &other) {
  if (ranges_.empty() || other.empty()) {
    ranges_.clear();
    return;
  }

  std::vector<Range> res;
  res.reserve(std::min(ranges_.size(), other.ranges_.size()));

  auto a = ranges_.begin();
  auto b = other.ranges_.begin();
  while (a != ranges_.end() && b != other.ranges_.end()) {
    auto left = std::max(a->min_, b->min_);
    auto right = std::min(a->max_, b->max_);
    if (right > left + EPS) {
      res.emplace_back(left, right);
    }
    if (a->max_ < b->max_) {
      ++a;
    } else {
      ++b;
    }
  }
  ranges_ = std::move(res);
}

Interval Interval::operator-(const Interval &other) const {
  Interval res(*this);
  res -= other;
  return res;
}

Interval Interval::operator-(const Range &range) const {
  Interval res(*this);
  res -= range;
  return res;
}

Interval operator-(const Range &range, const Interval &other) {
  Interval res(range);
  res -= other;
  return res;
}

void Interval::operator-=(const Interval &other) { *this &= ~other; }

void Interval::operator-=(const Range &range) { *this &= ~(Interval(range)); }

Interval Interval::operator~() const {
  if (ranges_.empty()) {
    return Interval(Range(-INF, INF));
  }
  Interval res(Range(-INF, ranges_[0].min_));
  for (size_t i = 0; i < ranges_.size() - 1; ++i) {
    res |= Range(ranges_[i].max_, ranges_[i + 1].min_);
  }
  res |= Range(ranges_.back().max_, INF);
  return res;
}

bool Interval::operator==(const Interval &other) const {
  if (ranges_.size() != other.ranges_.size()) {
    return false;
  }
  for (size_t i = 0; i < ranges_.size(); ++i) {
    if (ranges_[i] != other.ranges_[i]) {
      return false;
    }
  }
  return true;
}

bool Interval::operator==(const Range &range) const {
  if (ranges_.size() != 1) {
    return false;
  }
  return ranges_[0] == range;
}

bool Interval::operator!=(const Interval &other) const {
  return !(*this == other);
}

bool Interval::operator!=(const Range &range) const {
  return !(*this == range);
}

bool Interval::empty() const { return ranges_.empty(); }

std::vector<Range> Interval::get_ranges() const { return ranges_; }

double Interval::lower_bound() const {
  if (ranges_.empty()) {
    return INF;
  }
  return ranges_[0].min_;
}

double Interval::upper_bound() const {
  if (ranges_.empty()) {
    return -INF;
  }
  return ranges_.back().max_;
}

std::string Interval::to_string() const {
  if (ranges_.empty()) {
    return "[]";
  }
  std::string res;
  for (size_t i = 0; i < ranges_.size() - 1; ++i) {
    res += ranges_[i].to_string();
    res += "\u222A";
  }
  res += ranges_.back().to_string();
  return res;
}

bool Interval::fit(double x) const {
  for (auto &r : ranges_) {
    if (r.fit(x)) {
      return true;
    }
  }
  return false;
}

} // namespace XRD::math
