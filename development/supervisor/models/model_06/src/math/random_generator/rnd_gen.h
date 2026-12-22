#pragma once

#include <cstdint>
#include <string>

namespace XRD::math {

class RandomGenerator {
private:
  uint64_t initial_seed_;
  uint64_t state_[5];
  uint64_t aux_, c0_, c1_, c2_, c3_, c4_;
  static constexpr uint64_t multipliers_[5] = {14919573, 10735332, 23806020,
                                               21375263, 16382667};
  static constexpr uint64_t JUMP_EXP_[5] = {1, 60592896, 57337963, 47442725,
                                            8189638};
  static constexpr uint64_t JUMP_PROC_[5] = {1, 55459564, 59269041, 41087022,
                                             12504559};
  static constexpr double digit_[5] = {0x1p-128, 0x1p-102, 0x1p-76, 0x1p-50,
                                       0x1p-24};

public:
  RandomGenerator();
  RandomGenerator(uint64_t);
  double next();

  std::string save_state() const;
  void load_state(const std::string &);

  void set_seed(uint64_t);
  uint64_t get_init_seed() const;

  void make_jump(const uint64_t mult[]);
  void jump_exp(size_t exp_id);
  void jump_proc(size_t proc_id);
};

} // namespace XRD::math
