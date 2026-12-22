#include "rnd_gen.h"

#include <ctime>

namespace XRD::math {

RandomGenerator::RandomGenerator()
    : RandomGenerator(static_cast<uint64_t>(time(nullptr))) {}

RandomGenerator::RandomGenerator(uint64_t fig) : state_{0}, initial_seed_(fig) {
  set_seed(fig);
}

double RandomGenerator::next() {
  c0_ = multipliers_[0] * state_[0];
  c1_ = multipliers_[0] * state_[1] + multipliers_[1] * state_[0];
  c2_ = multipliers_[0] * state_[2] + multipliers_[1] * state_[1] +
        multipliers_[2] * state_[0];
  c3_ = multipliers_[0] * state_[3] + multipliers_[1] * state_[2] +
        multipliers_[2] * state_[1] + multipliers_[3] * state_[0];
  c4_ = multipliers_[0] * state_[4] + multipliers_[1] * state_[3] +
        multipliers_[2] * state_[2] + multipliers_[3] * state_[1] +
        multipliers_[4] * state_[0];
  state_[0] = c0_ - ((c0_ >> 26) << 26);
  aux_ = c1_ + (c0_ >> 26);
  state_[1] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c2_ + (aux_ >> 26);
  state_[2] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c3_ + (aux_ >> 26);
  state_[3] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c4_ + (aux_ >> 26);
  state_[4] = aux_ - ((aux_ >> 24) << 24);
  return state_[0] * digit_[0] + state_[1] * digit_[1] + state_[2] * digit_[2] +
         state_[3] * digit_[3] + state_[4] * digit_[4];
}

std::string RandomGenerator::save_state() const {
  char buf[128];
  snprintf(buf, sizeof(buf), "%lu:%lu:%lu:%lu:%lu", state_[0], state_[1],
           state_[2], state_[3], state_[4]);
  return std::string(buf);
}

void RandomGenerator::load_state(const std::string &str) {
  sscanf(str.c_str(), "%lu:%lu:%lu:%lu:%lu", &state_[0], &state_[1], &state_[2],
         &state_[3], &state_[4]);
}

void RandomGenerator::set_seed(uint64_t fig) {
  initial_seed_ = fig;
  state_[0] = fig & 0x3FFFFFF | 1;
  state_[1] = (fig >> 26) & 0x3FFFFFF;
  state_[2] = (fig >> 52) & 0x3FFFFFF;
  state_[3] = 0;
  state_[4] = 0;
}

uint64_t RandomGenerator::get_init_seed() const { return initial_seed_; }

void RandomGenerator::make_jump(const uint64_t mult[]) {
  c0_ = mult[0] * state_[0];
  c1_ = mult[0] * state_[1] + mult[1] * state_[0];
  c2_ = mult[0] * state_[2] + mult[1] * state_[1] + mult[2] * state_[0];
  c3_ = mult[0] * state_[3] + mult[1] * state_[2] + mult[2] * state_[1] +
        mult[3] * state_[0];
  c4_ = mult[0] * state_[4] + mult[1] * state_[3] + mult[2] * state_[2] +
        mult[3] * state_[1] + mult[4] * state_[0];
  state_[0] = c0_ - ((c0_ >> 26) << 26);
  aux_ = c1_ + (c0_ >> 26);
  state_[1] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c2_ + (aux_ >> 26);
  state_[2] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c3_ + (aux_ >> 26);
  state_[3] = aux_ - ((aux_ >> 26) << 26);
  aux_ = c4_ + (aux_ >> 26);
  state_[4] = aux_ - ((aux_ >> 24) << 24);
}

void RandomGenerator::jump_exp(size_t exp_id) {
  for (size_t i = 0; i < exp_id; ++i)
    make_jump(JUMP_EXP_);
}

void RandomGenerator::jump_proc(size_t thread_id) {
  for (size_t i = 0; i < thread_id; ++i)
    make_jump(JUMP_PROC_);
}

} // namespace XRD::math
