#tests/math/CMakeLists.txt

enable_testing()

find_package(GTest REQUIRED)

add_subdirectory(math)
add_subdirectory(phys)
add_subdirectory(sample)
  
message(STATUS "✅ Unit-Tests are builded successfully.")
