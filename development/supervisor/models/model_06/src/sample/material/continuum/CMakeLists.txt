#src/sample/material/continuum/CMakeLists.txt

set(CONTINUUM_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(CONTINUUM_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

file(GLOB_RECURSE CONTINUUM_HEADERS 
  ${CONTINUUM_INCLUDE_DIR}/*.h
  ${CONTINUUM_INCLUDE_DIR}/*.hpp
  ${CONTINUUM_INCLUDE_DIR}/*.hh
)
file(GLOB_RECURSE CONTINUUM_SOURCES
  ${CONTINUUM_SOURCE_DIR}/*.cpp
  ${CONTINUUM_SOURCE_DIR}/*.cc
)

add_library(continuum ${CONTINUUM_SOURCES} ${CONTINUUM_HEADERS})

target_link_libraries(continuum
  PUBLIC
    material_interface
    XRD::phys
    XRD::math
    nlohmann::json
)

target_include_directories(continuum
  PUBLIC
    ${CONTINUUM_INCLUDE_DIR}
)

if(ENABLE_COVERAGE)
  target_compile_options(continuum PRIVATE --coverage)
  target_link_options(continuum PRIVATE --coverage)
endif()

add_library(XRD::continuum ALIAS continuum)

message(STATUS "  ✅ XRD::continuum library is builded successfully.")
