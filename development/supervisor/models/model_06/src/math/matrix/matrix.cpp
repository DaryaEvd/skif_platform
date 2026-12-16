#include "matrix.h"

#include <cmath>
#include <stdexcept>

namespace XRD::math {

Matrix3D::Matrix3D(const std::array<std::array<double, 3>, 3> &m)
    : data_{m[0][0], m[0][1], m[0][2], m[1][0], m[1][1],
            m[1][2], m[2][0], m[2][1], m[2][2]} {}

Matrix3D Matrix3D::zeros() {
  return Matrix3D({{{0.0, 0.0, 0.0}, {0.0, 0.0, 0.0}, {0.0, 0.0, 0.0}}});
}

Matrix3D Matrix3D::identity() {
  return Matrix3D({{{1.0, 0.0, 0.0}, {0.0, 1.0, 0.0}, {0.0, 0.0, 1.0}}});
}

Matrix3D Matrix3D::rotation_matrix(double angle, char axis) {
  if (axis != 'X' && axis != 'Y' && axis != 'Z') {
    throw std::runtime_error("invalid axis \'" + std::to_string(axis) +
                             "\', use: 'X', 'Y', or 'Z'");
  }
  double c = std::cos(angle);
  double s = std::sin(angle);
  if (axis == 'X') {
    return Matrix3D({{{1., 0., 0.}, {0., c, -s}, {0., s, c}}});
  }
  if (axis == 'Y') {
    return Matrix3D({{{c, 0., s}, {0, 1., 0.}, {-s, 0., c}}});
  }
  return Matrix3D({{{c, -s, 0.}, {s, c, 0.}, {0., 0., 1.}}});
}

Matrix3D Matrix3D::rotation_matrix(double precession, double nutation,
                                   double rotation, const std::string &axes) {
  if (axes.length() != 3) {
    throw std::runtime_error("axes sequence's length should be 3");
  }
  auto m1 = Matrix3D::rotation_matrix(precession, axes[0]);
  auto m2 = Matrix3D::rotation_matrix(nutation, axes[1]);
  auto m3 = Matrix3D::rotation_matrix(rotation, axes[2]);
  return m1 * m2 * m3;
}

double Matrix3D::operator()(size_t row, size_t col) const {
  if (row >= 3 || col >= 3)
    throw std::out_of_range("Matrix indices out of range");
  return data_[row * 3 + col];
}

Matrix3D Matrix3D::operator+(const Matrix3D &other) const {
  Matrix3D res(*this);
  res += other;
  return res;
}

void Matrix3D::operator+=(const Matrix3D &other) {
  for (int i = 0; i < 9; ++i)
    data_[i] += other.data_[i];
}

Matrix3D Matrix3D::operator-() const {
  Matrix3D res(*this);
  return res * (-1);
}

Matrix3D Matrix3D::operator-(const Matrix3D &other) const {
  Matrix3D res(*this);
  res -= other;
  return res;
}

void Matrix3D::operator-=(const Matrix3D &other) {
  for (int i = 0; i < 9; ++i)
    data_[i] -= other.data_[i];
}

Matrix3D Matrix3D::operator*(const Matrix3D &other) const {
  Matrix3D res = zeros();
  for (int i = 0; i < 3; ++i) {
    for (int j = 0; j < 3; ++j) {
      res.data_[i * 3 + j] = data_[i * 3 + 0] * other.data_[0 * 3 + j] +
                             data_[i * 3 + 1] * other.data_[1 * 3 + j] +
                             data_[i * 3 + 2] * other.data_[2 * 3 + j];
    }
  }
  return res;
}

Matrix3D Matrix3D::operator*(double scalar) const {
  Matrix3D res(*this);
  res *= scalar;
  return res;
}

Matrix3D operator*(double scalar, const Matrix3D &other) {
  return other * scalar;
}

Vector3D Matrix3D::operator*(const Vector3D &v) const {
  Vector3D res(0, 0, 0);
  res.x_ = data_[0] * v.x_ + data_[1] * v.y_ + data_[2] * v.z_;
  res.y_ = data_[3] * v.x_ + data_[4] * v.y_ + data_[5] * v.z_;
  res.z_ = data_[6] * v.x_ + data_[7] * v.y_ + data_[8] * v.z_;
  return res;
}

void Matrix3D::operator*=(const Matrix3D &other) { *this = *this * other; }

void Matrix3D::operator*=(double scalar) {
  for (int i = 0; i < 9; ++i)
    data_[i] *= scalar;
}

bool Matrix3D::operator==(const Matrix3D &other) const {
  for (size_t i = 0; i < 9; ++i) {
    if (data_[i] != other.data_[i]) {
      return false;
    }
  }
  return true;
}

bool Matrix3D::operator!=(const Matrix3D &other) const {
  return !(*this == other);
}

Matrix3D Matrix3D::transpose() const {
  Matrix3D result = zeros();
  result.data_[0] = data_[0];
  result.data_[1] = data_[3];
  result.data_[2] = data_[6];
  result.data_[3] = data_[1];
  result.data_[4] = data_[4];
  result.data_[5] = data_[7];
  result.data_[6] = data_[2];
  result.data_[7] = data_[5];
  result.data_[8] = data_[8];
  return result;
}

std::string Matrix3D::to_string() const {
  std::string res("[");
  res += "[" + std::to_string(data_[0]) + ", " + std::to_string(data_[1]) +
         ", " + std::to_string(data_[2]) + "], ";
  res += "[" + std::to_string(data_[3]) + ", " + std::to_string(data_[4]) +
         ", " + std::to_string(data_[5]) + "], ";
  res += "[" + std::to_string(data_[6]) + ", " + std::to_string(data_[7]) +
         ", " + std::to_string(data_[8]) + "]]";
  return res;
}

std::ostream &operator<<(std::ostream &ofs, const Matrix3D &matrix) {
  ofs << matrix.to_string();
  return ofs;
}

} // namespace XRD::math
