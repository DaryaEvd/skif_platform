#include "vector.h"

#include <cmath>
#include <stdexcept>

namespace XRD::math {

Vector3D::Vector3D(double x, double y, double z) : x_(x), y_(y), z_(z) {}

Vector3D Vector3D::zeros() { return Vector3D(0.0, 0.0, 0.0); }

double Vector3D::length() const {
  return std::sqrt(x_ * x_ + y_ * y_ + z_ * z_);
}

void Vector3D::norm() {
  double len = length();
  if (len == 0.0)
    return;
  *this /= len;
}

Vector3D Vector3D::operator+(const Vector3D &other) const {
  return Vector3D(x_ + other.x_, y_ + other.y_, z_ + other.z_);
}

void Vector3D::operator+=(const Vector3D &other) {
  x_ += other.x_;
  y_ += other.y_;
  z_ += other.z_;
}

Vector3D Vector3D::operator-() const { return Vector3D(-x_, -y_, -z_); }

Vector3D Vector3D::operator-(const Vector3D &other) const {
  return Vector3D(x_ - other.x_, y_ - other.y_, z_ - other.z_);
}

void Vector3D::operator-=(const Vector3D &other) {
  x_ -= other.x_;
  y_ -= other.y_;
  z_ -= other.z_;
}

Vector3D Vector3D::operator*(double scalar) const {
  return Vector3D(x_ * scalar, y_ * scalar, z_ * scalar);
}

Vector3D operator*(double scalar, const Vector3D &vec) { return vec * scalar; }

void Vector3D::operator*=(double scalar) {
  x_ *= scalar;
  y_ *= scalar;
  z_ *= scalar;
}

Vector3D Vector3D::operator/(double scalar) const {
  if (scalar == 0) {
    throw std::runtime_error("division by zero");
  }
  return Vector3D(x_ / scalar, y_ / scalar, z_ / scalar);
}

void Vector3D::operator/=(double scalar) {
  if (scalar == 0.0) {
    throw std::runtime_error("division by zero");
  }
  x_ /= scalar;
  y_ /= scalar;
  z_ /= scalar;
}

double Vector3D::operator[](size_t idx) {
  if (idx >= 3) {
    throw std::runtime_error("index out of bounds");
  }
  return (idx == 0) ? x_ : (idx == 1) ? y_ : z_;
}

double Vector3D::operator[](size_t idx) const {
  if (idx >= 3) {
    throw std::runtime_error("index out of bounds");
  }
  return (idx == 0) ? x_ : (idx == 1) ? y_ : z_;
}

bool Vector3D::operator==(const Vector3D &other) const {
  return x_ == other.x_ && y_ == other.y_ && z_ == other.z_;
}

bool Vector3D::operator!=(const Vector3D &other) const {
  return !(*this == other);
}

std::string Vector3D::to_string() const {
  std::string str("[");
  str += std::to_string(x_) + ", ";
  str += std::to_string(y_) + ", ";
  str += std::to_string(z_) + "]";
  return str;
}

std::ostream &operator<<(std::ostream &ofs, const Vector3D &vector) {
  ofs << vector.to_string();
  return ofs;
}

Vector3D hadamard(const Vector3D &a, const Vector3D &b) {
  return Vector3D(a.x_ * b.x_, a.y_ * b.y_, a.z_ * b.z_);
}

double dot(const Vector3D &a, const Vector3D &b) {
  return a.x_ * b.x_ + a.y_ * b.y_ + a.z_ * b.z_;
}

Vector3D cross(const Vector3D &a, const Vector3D &b) {
  return Vector3D(a.y_ * b.z_ - a.z_ * b.y_, a.z_ * b.x_ - a.x_ * b.z_,
                  a.x_ * b.y_ - a.y_ * b.x_);
}

double angle_between(const Vector3D &a, const Vector3D &b) {
  double dot_product = dot(a, b);
  double len_product = a.length() * b.length();
  if (len_product == 0.0) {
    throw std::runtime_error("zero vector in angle calculation");
  }
  return std::acos(dot_product / len_product);
}

double dist(const Point3D &a, const Point3D &b) {
  Vector3D r = a - b;
  return r.length();
}

} // namespace XRD::math
