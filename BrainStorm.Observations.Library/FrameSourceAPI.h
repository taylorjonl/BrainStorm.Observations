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
        NoMoreFrames = -4,
        UnknownError = -5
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

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL GetFrameData(
        intptr_t sourceHandle,
        const Guid* frameId,
        uint8_t** outData,
        int32_t* outWidth,
        int32_t* outHeight,
        int32_t* outChannels);
}
