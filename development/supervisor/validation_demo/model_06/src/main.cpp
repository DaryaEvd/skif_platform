#include "performer/performer.h"

#include <fstream>
#include <nlohmann/json.hpp>

int main(int argc, char **argv) {
  std::ifstream ifs(argv[1]);
  auto input = nlohmann::json::parse(ifs);

  XRD::performance::Performer performer(input);
  performer.run(&std::cout);

  auto output = performer.get_output();

  std::ofstream ofs(argv[2]);
  ofs << output.dump(2) << std::endl;

  return 0;
}