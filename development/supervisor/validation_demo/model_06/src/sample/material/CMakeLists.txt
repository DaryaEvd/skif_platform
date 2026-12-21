#src/sample/material/continuum/CMakeLists.txt

set(MATERIAL_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(MATERIAL_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

set(MATERIAL_INTERFACE_HEADERS
  ${MATERIAL_INCLUDE_DIR}/material.h
  ${MATERIAL_INCLUDE_DIR}/XRDmaterial.h
)

add_library(material_interface INTERFACE)

target_include_directories(material_interface
  INTERFACE
    ${MATERIAL_INCLUDE_DIR}
)

target_link_libraries(material_interface
  INTERFACE
    XRD::phys
    XRD::math
    nlohmann::json
)

add_subdirectory(continuum)

add_library(material
  ${MATERIAL_SOURCE_DIR}/material.cpp
  ${MATERIAL_INCLUDE_DIR}/material.h
  ${MATERIAL_INCLUDE_DIR}/XRDmaterial.h
)

target_link_libraries(material
  PUBLIC
    material_interface
    XRD::phys
    XRD::math
    nlohmann::json
  PRIVATE
    continuum
)

target_include_directories(material
  PRIVATE
    ${MATERIAL_INCLUDE_DIR}/continuum
)

if(ENABLE_COVERAGE)
  target_compile_options(material PRIVATE --coverage)
  target_link_options(material PRIVATE --coverage)
endif()

add_library(XRD::material ALIAS material)

message(STATUS " ✅ XRD::material library is builded successfully.")
