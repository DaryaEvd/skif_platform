#include "csg.h"

using namespace XRD::math;
using namespace XRD::phys;
using json = nlohmann::json;

namespace XRD::sample::CSG {

Node::Node(std::unique_ptr<Primitive> prim)
    : type_(PRIMITIVE), leaf_(std::move(prim)), left_(nullptr),
      right_(nullptr) {}

Node::Node(NodeType type, std::unique_ptr<Node> lhs, std::unique_ptr<Node> rhs)
    : type_(type), leaf_(nullptr), left_(std::move(lhs)),
      right_(std::move(rhs)) {}

std::unique_ptr<Node> Node::make_union(std::unique_ptr<Node> lhs,
                                       std::unique_ptr<Node> rhs) {
  return std::make_unique<Node>(UNION, std::move(lhs), std::move(rhs));
}

std::unique_ptr<Node> Node::make_intersection(std::unique_ptr<Node> lhs,
                                              std::unique_ptr<Node> rhs) {
  return std::make_unique<Node>(INTERSECTION, std::move(lhs), std::move(rhs));
}

std::unique_ptr<Node> Node::make_difference(std::unique_ptr<Node> lhs,
                                            std::unique_ptr<Node> rhs) {
  return std::make_unique<Node>(DIFFERENCE, std::move(lhs), std::move(rhs));
}

std::unique_ptr<Node> Node::make_leave(std::unique_ptr<Primitive> prim) {
  return std::make_unique<Node>(std::move(prim));
}

bool Node::contains(const Photon &photon) const {
  if (type_ == PRIMITIVE)
    return leaf_->contains(photon);
  if (type_ == UNION)
    return left_->contains(photon) || right_->contains(photon);
  if (type_ == INTERSECTION)
    return left_->contains(photon) && right_->contains(photon);
  return left_->contains(photon) && !(right_->contains(photon));
}

Interval Node::entry_interval(const Photon &photon) const {
  if (type_ == PRIMITIVE)
    return leaf_->entry_interval(photon);
  if (type_ == UNION)
    return left_->entry_interval(photon) | right_->entry_interval(photon);
  if (type_ == INTERSECTION)
    return left_->entry_interval(photon) & right_->entry_interval(photon);
  return left_->entry_interval(photon) - right_->entry_interval(photon);
}

CSG::CSG(std::unique_ptr<Node> root) : root_(std::move(root)) {}

bool CSG::contains(const Photon &photon) const {
  return root_->contains(photon);
}

Interval CSG::entry_interval(const Photon &photon) const {
  return root_->entry_interval(photon);
}

std::unique_ptr<Node> Node::from_json(const json &json) {
  if (json.contains("type")) {
    std::string type = json.at("type").get<std::string>();
    if (json.contains("left") && json.contains("right")) {
      auto left = from_json(json.at("left"));
      auto right = from_json(json.at("right"));
      if (type == "union") {
        return Node::make_union(std::move(left), std::move(right));
      }
      if (type == "intersection") {
        return Node::make_intersection(std::move(left), std::move(right));
      }
      if (type == "difference") {
        return Node::make_difference(std::move(left), std::move(right));
      }
    }
    return Node::make_leave(std::move(Primitive::from_json(json)));
  }
  throw std::runtime_error("unknown csg node type");
}

std::unique_ptr<CSG> CSG::from_json(const json &json) {
  return std::make_unique<CSG>(Node::from_json(json.at("elements_tree")));
}

} // namespace XRD::sample::CSG