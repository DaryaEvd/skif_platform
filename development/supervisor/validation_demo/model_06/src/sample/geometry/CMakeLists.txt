#src/sample/geometry/CMakeLists.txt

set(GEOMETRY_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(GEOMETRY_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

set(GEOMETRY_INTERFACE_HEADERS
  ${GEOMETRY_INCLUDE_DIR}/geometry.h
  ${GEOMETRY_INCLUDE_DIR}/XRDgeometry.h
)

add_library(geometry_interface INTERFACE)

target_include_directories(geometry_interface
  INTERFACE
    ${GEOMETRY_INCLUDE_DIR}
)

target_link_libraries(geometry_interface
  INTERFACE
    XRD::phys
    XRD::math
    nlohmann::json
)

add_subdirectory(CSG)

add_library(geometry
  ${GEOMETRY_SOURCE_DIR}/geometry.cpp
  ${GEOMETRY_INCLUDE_DIR}/geometry.h
  ${GEOMETRY_INCLUDE_DIR}/XRDgeometry.h
)

target_link_libraries(geometry
  PUBLIC
    geometry_interface
    XRD::phys
    XRD::math
    nlohmann::json
  PRIVATE
    csg
)

target_include_directories(geometry
  PRIVATE
    ${GEOMETRY_INCLUDE_DIR}/CSG
)

if(ENABLE_COVERAGE)
  target_compile_options(geometry PRIVATE --coverage)
  target_link_options(geometry PRIVATE --coverage)
endif()

add_library(XRD::geometry ALIAS geometry)

message(STATUS " ✅ geometry library is builded successfully.")
