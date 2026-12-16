#src/sample/CMakeLists.txt

set(SAMPLE_INCLUDE_DIR ${CMAKE_CURRENT_SOURCE_DIR})
set(SAMPLE_SOURCE_DIR ${CMAKE_CURRENT_SOURCE_DIR})

add_subdirectory(geometry)
add_subdirectory(material)

set(SAMPLE_HEADERS
  ${SAMPLE_INCLUDE_DIR}/sample.h
  ${SAMPLE_INCLUDE_DIR}/XRDsample.h
)
set(SAMPLE_SOURCES
  ${SAMPLE_SOURCE_DIR}/sample.cpp
)

add_library(sample ${SAMPLE_SOURCES} ${SAMPLE_HEADERS})

target_link_libraries(sample
  PUBLIC
    XRD::geometry
    XRD::material
    XRD::phys
    XRD::math
)

target_include_directories(sample
  PUBLIC
    ${SAMPLE_INCLUDE_DIR}
    ${SAMPLE_INCLUDE_DIR}/geometry
    ${SAMPLE_INCLUDE_DIR}/material  
) 

if(ENABLE_COVERAGE)
    target_compile_options(geometry PRIVATE --coverage)
    target_link_options(geometry PRIVATE --coverage)
endif()

add_library(XRD::sample ALIAS sample)

message(STATUS "✅ XRD::sample library is builded successfully.")
