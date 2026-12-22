#tests/sample/CMakeLists.txt

set(TEST_SAMPLE_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(TEST_DATA_DIR ${CMAKE_RUNTIME_OUTPUT_DIRECTORY}/data)
file(MAKE_DIRECTORY ${TEST_DATA_DIR})

file(GLOB_RECURSE JSON_FILES
  ${TEST_SAMPLE_SOURCE_DIR}/*.json
)

foreach(JSON ${JSON_FILES})
  get_filename_component(FILE_NAME ${JSON} NAME)
  configure_file(
    ${JSON}
    ${TEST_DATA_DIR}/${FILE_NAME}
    COPYONLY
  )
endforeach()

file(GLOB_RECURSE TEST_SAMPLE_SOURCES
  ${TEST_SAMPLE_SOURCE_DIR}/*_tests/*.cpp
  ${TEST_SAMPLE_SOURCE_DIR}/*_tests/*.cc
)

add_executable(test_sample
  ${TEST_SAMPLE_SOURCE_DIR}/test_sample.cpp
  ${TEST_SAMPLE_SOURCES}
)

target_link_libraries(test_sample
  PRIVATE
    XRD::csg
    XRD::geometry
    XRD::continuum
    XRD::material
    XRD::sample
    XRD::phys
    XRD::math
    nlohmann::json
    GTest::gtest_main
    pthread
    gcov
)

target_include_directories(test_sample
  PRIVATE
    ${TEST_SAMPLE_SOURCE_DIR}/../../src/sample
)

target_compile_definitions(test_sample PRIVATE TEST_DATA_DIR="${TEST_DATA_DIR}")

enable_testing()
add_test(NAME test_sample COMMAND test_sample)

include(GoogleTest)
gtest_discover_tests(test_sample)

foreach(TEST_FILE ${TEST_SAMPLE_SOURCES})
  get_filename_component(TEST_NAME ${TEST_FILE} NAME_WE)
  add_executable(${TEST_NAME} ${TEST_FILE})
  target_link_libraries(${TEST_NAME} 
    PRIVATE 
      XRD::csg
      XRD::geometry
      XRD::continuum
      XRD::material
      XRD::sample
      XRD::phys
      XRD::math
      nlohmann::json
      GTest::gtest_main
      pthread
      gcov
  )
  target_compile_definitions(${TEST_NAME} PRIVATE TEST_DATA_DIR="${TEST_DATA_DIR}")
  target_include_directories(${TEST_NAME} PRIVATE ${TEST_SAMPLE_SOURCE_DIR}/../../src/sample)
  add_test(NAME ${TEST_NAME} COMMAND ${TEST_NAME})
  message(STATUS "  ✅ ${TEST_NAME} target is registered.")
endforeach()

message(STATUS " ✅ test_sample target is registered.")
