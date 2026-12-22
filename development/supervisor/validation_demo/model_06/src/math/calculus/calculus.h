#pragma once

#include <array>
#include <cstddef>
#include <functional>

namespace XRD::math {

double linear_interpolate(double x, double x0, double x1, double y0, double y1);

template <size_t N>
std::array<double, N> linear_interpolate(double x, double x0, double x1,
                                         std::array<double, N> y0,
                                         std::array<double, N> y1) {
  std::array<double, N> res;
  for (size_t i = 0; i < N; ++i) {
    res[i] = linear_interpolate(x, x0, x1, y0[i], y1[i]);
  }
  return res;
}

template <size_t N>
auto lagrange_interpolate(std::array<double, N> args,
                          std::array<double, N> vals) {
  std::array<double, N> coefs;
  for (size_t i = 0; i < N; ++i) {
    coefs[i] = vals[i];
    for (size_t j = 0; j < N; ++j) {
      if (i == j) {
        continue;
      }
      coefs[i] /= (args[i] - args[j]);
    }
  }
  auto lambda = [args, coefs](double x) {
    double res = 0;
    for (size_t i = 0; i < N; ++i) {
      double prod = 1;
      for (size_t j = 0; j < N; ++j) {
        if (i == j) {
          continue;
        }
        prod *= (x - args[j]);
      }
      res += coefs[i] * prod;
    }
    return res;
  };
  return lambda;
}

} // namespace XRD::math
