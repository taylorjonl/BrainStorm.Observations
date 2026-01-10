#pragma once

#include <cstdint>

#ifdef _WIN32
    #ifdef FRAMESOURCE_EXPORTS
        #define FRAMESOURCE_API __declspec(dllexport)
    #else
        #define FRAMESOURCE_API __declspec(dllimport)
    #endif
    #define FRAMESOURCE_CALL __stdcall
#else
    #define FRAMESOURCE_API
    #define FRAMESOURCE_CALL
#endif

extern "C" {
    struct Guid {
        uint32_t data1;
        uint16_t data2;
        uint16_t data3;
        uint8_t data4[8];
    };

    enum class ResultCode : int32_t {
        Success = 0,
        InvalidHandle = -1,
        InvalidParameter = -2,
        FrameNotFound = -3,
        SourceClosed = -4,
        FramesFileNotFound = -5,
        InvalidFolderPath = -6,
        FrameFileNotFound = -7,
        InvalidGuidFormat = -8,
        UnknownError = -99
    };

    enum class ScreenId : int32_t {
        Unknown = 0,
        Splash = 1,
        Loading = 2,
        CharacterSelect = 3
    };

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL CreateScreenshotFrameSource(
        const char* folderPath,
        intptr_t* outHandle);

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL DestroyFrameSource(
        intptr_t handle);

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL GetNextFrame(
        intptr_t sourceHandle,
        Guid* outFrameId);

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL DisposeFrame(
        intptr_t sourceHandle,
        const Guid* frameId);

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL TrainScreenClassifier(
        const char* referenceFolder);

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL ClassifyScreen(
        intptr_t sourceHandle,
        const Guid* frameId,
        ScreenId* outScreenId,
        float* outConfidence);

    FRAMESOURCE_API void FRAMESOURCE_CALL ClearScreenClassifierTraining();
}

// Internal C++ API for classifier - not exposed via P/Invoke
namespace FrameSourceInternal {
    ResultCode GetFrameData(intptr_t sourceHandle, const Guid* frameId,
                           uint8_t** outData, int32_t* outWidth, 
                           int32_t* outHeight, int32_t* outChannels);
}
