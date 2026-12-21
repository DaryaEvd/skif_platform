#tests/math/CMakeLists.txt

set(TEST_MATH_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE TEST_MATH_SOURCES
  ${TEST_MATH_SOURCE_DIR}/tests/*.cpp
  ${TEST_MATH_SOURCE_DIR}/tests/*.cc
)

add_executable(test_math
  ${TEST_MATH_SOURCE_DIR}/test_math.cpp
  ${TEST_MATH_SOURCES}
)

target_link_libraries(test_math
  PRIVATE
    XRD::math
    GTest::gtest_main
    pthread
    gcov
)

target_include_directories(test_math
  PRIVATE
    ${TEST_MATH_SOURCE_DIR}/../../src/math
)

enable_testing()
add_test(NAME test_math COMMAND test_math)

include(GoogleTest)
gtest_discover_tests(test_math)

foreach(TEST_FILE ${TEST_MATH_SOURCES})
  get_filename_component(TEST_NAME ${TEST_FILE} NAME_WE)
  add_executable(${TEST_NAME} ${TEST_FILE})
  target_link_libraries(${TEST_NAME} PRIVATE XRD::math GTest::gtest_main pthread gcov)
  target_include_directories(${TEST_NAME} PRIVATE ${TEST_MATH_SOURCE_DIR}/../../src/math)
  add_test(NAME ${TEST_NAME} COMMAND ${TEST_NAME})
  message(STATUS "  ✅ ${TEST_NAME} target is registered.")
endforeach()

message(STATUS " ✅ test_math target is registered.")
