#tests/phys/CMakeLists.txt

set(TEST_PHYS_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE TEST_PHYS_SOURCES
  ${TEST_PHYS_SOURCE_DIR}/tests/*.cpp
  ${TEST_PHYS_SOURCE_DIR}/tests/*.cc
)

add_executable(test_phys
  ${TEST_PHYS_SOURCE_DIR}/test_phys.cpp
  ${TEST_PHYS_SOURCES}
)

target_link_libraries(test_phys
  PRIVATE
    XRD::phys
    XRD::math
    GTest::gtest_main
    pthread
    gcov
)

target_include_directories(test_phys
  PRIVATE
    ${TEST_PHYS_SOURCE_DIR}/../../src/phys
)

enable_testing()
add_test(NAME test_phys COMMAND test_phys)

include(GoogleTest)
gtest_discover_tests(test_phys)

foreach(TEST_FILE ${TEST_PHYS_SOURCES})
  get_filename_component(TEST_NAME ${TEST_FILE} NAME_WE)
  add_executable(${TEST_NAME} ${TEST_FILE})
  target_link_libraries(${TEST_NAME} PRIVATE XRD::phys XRD::math GTest::gtest_main pthread gcov)
  target_include_directories(${TEST_NAME} PRIVATE ${TEST_PHYS_SOURCE_DIR}/../../src/phys)
  add_test(NAME ${TEST_NAME} COMMAND ${TEST_NAME})
  message(STATUS "  ✅ ${TEST_NAME} target is registered.")
endforeach()

message(STATUS " ✅ test_phys target is registered.")
