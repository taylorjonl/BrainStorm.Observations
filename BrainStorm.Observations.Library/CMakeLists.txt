# CMakeList.txt : CMake project for BrainStorm.Observations.Library, include source and define
# project specific logic here.
#
cmake_minimum_required (VERSION 3.10)

# Enable Hot Reload for MSVC compilers if supported.
if (POLICY CMP0141)
  cmake_policy(SET CMP0141 NEW)
  set(CMAKE_MSVC_DEBUG_INFORMATION_FORMAT "$<IF:$<AND:$<C_COMPILER_ID:MSVC>,$<CXX_COMPILER_ID:MSVC>>,$<$<CONFIG:Debug,RelWithDebInfo>:EditAndContinue>,$<$<CONFIG:Debug,RelWithDebInfo>:ProgramDatabase>>")
endif()

project ("BrainStorm.Observations.Library")

add_library (BrainStorm.Observations.Library SHARED 
    "FrameSourceAPI.cpp" 
    "FrameSourceAPI.h"
    "FrameSource.cpp"
    "FrameSource.h"
    "ScreenClassifier.cpp"
    "ScreenClassifier.h")

target_compile_definitions(BrainStorm.Observations.Library PRIVATE FRAMESOURCE_EXPORTS)

if (CMAKE_VERSION VERSION_GREATER 3.12)
  set_property(TARGET BrainStorm.Observations.Library PROPERTY CXX_STANDARD 20)
endif()
