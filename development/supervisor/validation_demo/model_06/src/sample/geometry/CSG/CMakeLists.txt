#src/sample/geometry/CSG/CMakeLists.txt

set(CSG_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(CSG_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE CSG_HEADERS 
  ${CSG_INCLUDE_DIR}/*.h
  ${CSG_INCLUDE_DIR}/*.hpp
  ${CSG_INCLUDE_DIR}/*.hh
)
file(GLOB_RECURSE CSG_SOURCES
  ${CSG_SOURCE_DIR}/*.cpp
  ${CSG_SOURCE_DIR}/*.cc
)

add_library(csg ${CSG_SOURCES} ${CSG_HEADERS})

target_link_libraries(csg
  PUBLIC
    geometry_interface
    XRD::phys
    XRD::math
    nlohmann::json
)

target_include_directories(csg
  PUBLIC
    ${CSG_INCLUDE_DIR}
    ${CSG_INCLUDE_DIR}/primitives
)

if(ENABLE_COVERAGE)
  target_compile_options(csg PRIVATE --coverage)
  target_link_options(csg PRIVATE --coverage)
endif()

add_library(XRD::csg ALIAS csg)

message(STATUS "  ✅ XRD::csg library is builded successfully.")
