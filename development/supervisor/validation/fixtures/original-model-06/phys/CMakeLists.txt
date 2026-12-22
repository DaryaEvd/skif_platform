#src/phys/CMakeLists.txt

set(PHYS_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(PHYS_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE PHYS_HEADERS
  ${PHYS_INCLUDE_DIR}/*.h
  ${PHYS_INCLUDE_DIR}/*.hpp
  ${PHYS_INCLUDE_DIR}/*.hh
)
file(GLOB_RECURSE PHYS_SOURCES
  ${PHYS_SOURCE_DIR}/*.cpp
  ${PHYS_SOURCE_DIR}/*.cc
)

add_library(phys ${PHYS_SOURCES} ${PHYS_HEADERS})
target_link_libraries(phys PUBLIC XRD::math)
target_include_directories(phys
  PUBLIC
    ${PHYS_INCLUDE_DIR}
    ${PHYS_INCLUDE_DIR}/..
)

if (ENABLE_COVERAGE)
  target_compile_options(phys PRIVATE --coverage)
  target_link_options(phys PRIVATE --coverage)
endif()

add_library(XRD::phys ALIAS phys)

message(STATUS "✅ XRD::phys library is builded successfully.")
