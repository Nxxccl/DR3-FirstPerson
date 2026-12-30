cmake_minimum_required(VERSION 3.24)
project(DR3FirstPerson VERSION 1.2.0 LANGUAGES C CXX)

if(NOT WIN32 OR NOT MSVC OR NOT CMAKE_SIZEOF_VOID_P EQUAL 8)
    message(FATAL_ERROR "Use a Windows x64 MSVC toolchain.")
endif()

set(CMAKE_MSVC_RUNTIME_LIBRARY "MultiThreaded$<$<CONFIG:Debug>:Debug>")
set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
add_compile_options(/utf-8)
add_compile_definitions(UNICODE _UNICODE)

# Use the add-on headers only. The player installs the ReShade runtime.
include(FetchContent)
FetchContent_Declare(reshade_sdk
    URL https://codeload.github.com/crosire/reshade/zip/refs/tags/v6.8.0
    URL_HASH SHA256=936d3e9cc0506f16e635266299f43a6b9db49023af1573fae572195506e5b764
    TLS_VERIFY ON
    SOURCE_SUBDIR include)
FetchContent_Declare(minhook_src
    URL https://codeload.github.com/TsudaKageyu/minhook/zip/refs/tags/v1.3.4
    URL_HASH SHA256=172708123daa0c98d20d3a980b16a50be14af243dc95dee6f79c24193ad010e4
    TLS_VERIFY ON
    SOURCE_SUBDIR src)
FetchContent_MakeAvailable(reshade_sdk minhook_src)

add_library(minhook STATIC
    ${minhook_src_SOURCE_DIR}/src/buffer.c
    ${minhook_src_SOURCE_DIR}/src/hook.c
    ${minhook_src_SOURCE_DIR}/src/trampoline.c
    ${minhook_src_SOURCE_DIR}/src/hde/hde64.c)
target_include_directories(minhook PUBLIC ${minhook_src_SOURCE_DIR}/include)

add_library(DR3View MODULE FirstPerson.cpp Camera.h Eye.h Optics.h Hide.h Version.rc)
target_include_directories(DR3View SYSTEM PRIVATE ${reshade_sdk_SOURCE_DIR}/include)
target_link_libraries(DR3View PRIVATE minhook user32)
set_target_properties(DR3View PROPERTIES PREFIX "" SUFFIX ".addon64")

include(CTest)
if(BUILD_TESTING)
    add_executable(VerifyLens VerifyLens.cpp)
    add_test(NAME camera COMMAND VerifyLens)
endif()

install(TARGETS DR3View DESTINATION .)
install(FILES README.md README.zh-CN.md LICENSE THIRD-PARTY-NOTICES.txt DESTINATION .)

# Build the standalone installer with the .NET Framework compiler bundled with Windows.
set(CSC "$ENV{WINDIR}/Microsoft.NET/Framework64/v4.0.30319/csc.exe")
set(SETUP_EXE "DR3-FirstPerson-v1.2.0-Setup.exe")
add_custom_command(OUTPUT "${CMAKE_CURRENT_BINARY_DIR}/$<CONFIG>/${SETUP_EXE}"
    COMMAND "${CSC}" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001
        /reference:System.IO.Compression.dll
        "/out:${CMAKE_CURRENT_BINARY_DIR}/$<CONFIG>/${SETUP_EXE}"
        "/resource:$<TARGET_FILE:DR3View>,DR3View.addon64"
        /resource:LICENSE,LICENSE /resource:THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt Setup.cs Languages.cs
    DEPENDS DR3View Setup.cs Languages.cs LICENSE THIRD-PARTY-NOTICES.txt
    WORKING_DIRECTORY "${CMAKE_CURRENT_SOURCE_DIR}" VERBATIM)
add_custom_target(Installer ALL DEPENDS "${CMAKE_CURRENT_BINARY_DIR}/$<CONFIG>/${SETUP_EXE}")
