#pragma once

#include "geometry.h"
#include "primitives/primitive.h"

namespace XRD::sample::CSG {

enum NodeType { PRIMITIVE, UNION, INTERSECTION, DIFFERENCE };

class Node {
private:
  NodeType type_;

  std::unique_ptr<Primitive> leaf_;

  std::unique_ptr<Node> left_;
  std::unique_ptr<Node> right_;

public:
  explicit Node(std::unique_ptr<Primitive> prim);
  explicit Node(NodeType type, std::unique_ptr<Node> lhs,
                std::unique_ptr<Node> rhs);
  static std::unique_ptr<Node> make_union(std::unique_ptr<Node> lhs,
                                          std::unique_ptr<Node> rhs);
  static std::unique_ptr<Node> make_intersection(std::unique_ptr<Node> lhs,
                                                 std::unique_ptr<Node> rhs);
  static std::unique_ptr<Node> make_difference(std::unique_ptr<Node> lhs,
                                               std::unique_ptr<Node> rhs);
  static std::unique_ptr<Node> make_leave(std::unique_ptr<Primitive> prim);
  bool contains(const phys::Photon &photon) const;
  math::Interval entry_interval(const phys::Photon &photon) const;
  static std::unique_ptr<Node> from_json(const nlohmann::json &json);
};

class CSG : public Geometry {
private:
  std::unique_ptr<Node> root_;

public:
  CSG(std::unique_ptr<Node> root);
  bool contains(const phys::Photon &photon) const override;
  math::Interval entry_interval(const phys::Photon &photon) const override;
  static std::unique_ptr<CSG> from_json(const nlohmann::json &json);
};

} // namespace XRD::sample::CSG
