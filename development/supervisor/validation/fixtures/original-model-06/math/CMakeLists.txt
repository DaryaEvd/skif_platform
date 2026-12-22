#src/math/CMakeLists.txt

set(MATH_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(MATH_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE MATH_HEADERS 
  ${MATH_INCLUDE_DIR}/*.h
  ${MATH_INCLUDE_DIR}/*.hpp
  ${MATH_INCLUDE_DIR}/*.hh
)
file(GLOB_RECURSE MATH_SOURCES
  ${MATH_SOURCE_DIR}/*.cpp
  ${MATH_SOURCE_DIR}/*.cc
)

add_library(math ${MATH_SOURCES} ${MATH_HEADERS})
target_include_directories(math
  PUBLIC
    ${MATH_INCLUDE_DIR}
    ${MATH_INCLUDE_DIR}/..
)

if(ENABLE_COVERAGE)
  target_compile_options(math PRIVATE --coverage)
  target_link_options(math PRIVATE --coverage)
endif()

add_library(XRD::math ALIAS math)

message(STATUS "✅ XRD::math library is builded successfully.")
