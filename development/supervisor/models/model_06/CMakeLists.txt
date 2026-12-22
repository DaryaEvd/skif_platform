#CMakeLists.txt

cmake_minimum_required(VERSION 3.10) 
project(XRD VERSION 1.0.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20) 
set(CMAKE_CXX_STANDARD_REQUIRED ON) 
set(CMAKE_CXX_EXTENSIONS OFF)

set(CMAKE_ARCHIVE_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/lib) 
set(CMAKE_LIBRARY_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/lib) 
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/bin)

set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

option(BUILD_TESTS "Build unit tests" ON) 
option(BUILD_EXAMPLES "Build examples" OFF) 
option(ENABLE_COVERAGE "Enable code coverage" ON)
option(ENABLE_SANITIZERS "Enable sanitizers" OFF) 
option(XRD_VERBOSE "Show verbose build information" OFF)

add_library(nlohmann_json INTERFACE)
target_include_directories(nlohmann_json INTERFACE ${CMAKE_CURRENT_SOURCE_DIR}/include)
add_library(nlohmann::json ALIAS nlohmann_json)

add_subdirectory(src/math) 
add_subdirectory(src/phys)
add_subdirectory(src/sample)

if (BUILD_TESTS) 
	enable_testing() 
	add_subdirectory(tests) 
endif()

if (ENABLE_COVERAGE) 
	target_compile_options(math PRIVATE --coverage)
	target_link_options(math PRIVATE --coverage)

	target_compile_options(phys PRIVATE --coverage)
	target_link_options(phys PRIVATE --coverage)
	
	target_compile_options(sample PRIVATE --coverage)
	target_link_options(sample PRIVATE --coverage)
endif()

message(STATUS "") 
message(STATUS "╔═══════════════════════════════════════════════════════════╗") 
message(STATUS "║                XRD Project Configuration                  ║")
message(STATUS "╚═══════════════════════════════════════════════════════════╝") 
message(STATUS "") 
message(STATUS "  Build type:         ${CMAKE_BUILD_TYPE}")
message(STATUS "  C++ Standard:       ${CMAKE_CXX_STANDARD}") 
message(STATUS "  Tests:              ${BUILD_TESTS}") 
message(STATUS "  Examples:           ${BUILD_EXAMPLES}")
message(STATUS "  Coverage:           ${ENABLE_COVERAGE}")
message(STATUS "  Sanitizers:         ${ENABLE_SANITIZERS}")
message(STATUS "")
message(STATUS "  Build directory:    ${CMAKE_BINARY_DIR}")
message(STATUS "  Install prefix:     ${CMAKE_INSTALL_PREFIX}")
message(STATUS "")
