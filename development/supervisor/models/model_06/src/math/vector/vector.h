#pragma once

#include <cstddef>
#include <fstream>
#include <string>

namespace XRD::math {

struct Vector3D {
  double x_, y_, z_;

  Vector3D() {}
  Vector3D(double x, double y, double z);
  static Vector3D zeros();

  double length() const;
  void norm();

  Vector3D operator+(const Vector3D &other) const;
  void operator+=(const Vector3D &other);

  Vector3D operator-() const;
  Vector3D operator-(const Vector3D &other) const;
  void operator-=(const Vector3D &other);

  Vector3D operator*(double scalar) const;
  friend Vector3D operator*(double scalar, const Vector3D &other);
  void operator*=(double scalar);

  Vector3D operator/(double scalar) const;
  void operator/=(double scalar);

  double operator[](size_t idx);
  double operator[](size_t idx) const;

  bool operator==(const Vector3D &other) const;
  bool operator!=(const Vector3D &other) const;

  std::string to_string() const;
  friend std::ostream &operator<<(std::ostream &ofs, const Vector3D &vector);
};

Vector3D hadamard(const Vector3D &a, const Vector3D &b);
double dot(const Vector3D &a, const Vector3D &b);
Vector3D cross(const Vector3D &a, const Vector3D &b);
double angle_between(const Vector3D &a, const Vector3D &b);

using Point3D = Vector3D;
double dist(const Point3D &a, const Point3D &b);

} // namespace XRD::math