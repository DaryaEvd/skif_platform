#include "probs.h"

#include "const.h"

#include <cmath>
#include <iostream>
#include <stdexcept>

namespace XRD::math {

double exponential(RandomGenerator &rng, double lambda) {
  if (lambda <= 0) {
    throw std::runtime_error("invalid lambda");
  }
  return -std::log(rng.next()) / lambda;
}

double uniform(RandomGenerator &rng, double min, double max) {
  return min + (max - min) * rng.next();
}

double uniform(RandomGenerator &rng, const Range &range) {
  return uniform(rng, range.min_, range.max_);
}

double normal(RandomGenerator &rng, double mean, double std) {
  if (std <= 0) {
    throw std::runtime_error("invalid std");
  }
  return mean + std * std::sqrt(-2. * std::log(rng.next())) *
                    std::cos(2. * PI * rng.next());
}

double clipped_normal(RandomGenerator &rng, double mean, double std, double min,
                      double max) {
  if (min == max) {
    throw std::runtime_error("The probability to get concrete number is zero.");
  }
  double a = normal(rng, mean, std);
  while (a < min || a > max) {
    a = normal(rng, mean, std);
  }
  return a;
}

std::pair<double, double> uniform_cosine_and_sine(RandomGenerator &rng) {
  double k, r;
  double cos, sin;
  while (1) {
    cos = 1 - 2 * rng.next();
    sin = 1 - 2 * rng.next();
    k = cos * cos + sin * sin;
    if (k <= 1) {
      r = std::pow(k, -0.5);
      cos *= r;
      sin *= r;
      break;
    }
  }
  return {cos, sin};
}

} // namespace XRD::math
