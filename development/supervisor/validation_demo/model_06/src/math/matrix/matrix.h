#pragma once

#include "vector/vector.h"

#include <array>
#include <fstream>
#include <string>

namespace XRD::math {

class Matrix3D {
private:
  double data_[9];

public:
  Matrix3D() {}
  Matrix3D(const std::array<std::array<double, 3>, 3> &);

  static Matrix3D zeros();
  static Matrix3D identity();
  static Matrix3D rotation_matrix(double angle, char axis);
  static Matrix3D rotation_matrix(double precession, double nutation,
                                  double rotation,
                                  const std::string &convetion = "ZXZ");

  double operator()(size_t row, size_t col) const;

  Matrix3D operator+(const Matrix3D &other) const;
  void operator+=(const Matrix3D &other);

  Matrix3D operator-() const;
  Matrix3D operator-(const Matrix3D &other) const;
  void operator-=(const Matrix3D &other);

  Matrix3D operator*(const Matrix3D &other) const;
  Matrix3D operator*(double scalar) const;
  friend Matrix3D operator*(double scalar, const Matrix3D &other);
  Vector3D operator*(const Vector3D &vec) const;
  void operator*=(const Matrix3D &other);
  void operator*=(double scalar);

  bool operator==(const Matrix3D &other) const;
  bool operator!=(const Matrix3D &other) const;

  Matrix3D transpose() const;

  std::string to_string() const;
  friend std::ostream &operator<<(std::ostream &ofs, const Matrix3D &matrix);
};

} // namespace XRD::math
