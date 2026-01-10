#include "FrameSourceAPI.h"
#include "FrameSource.h"
#include "ScreenClassifier.h"
#include <unordered_map>
#include <mutex>
#include <memory>

namespace {
    std::unordered_map<intptr_t, std::unique_ptr<IFrameSource>> g_frameSources;
    std::mutex g_frameSourcesMutex;
    intptr_t g_nextHandle = 1;

    IFrameSource* GetFrameSource(intptr_t handle) {
        std::lock_guard<std::mutex> lock(g_frameSourcesMutex);
        auto it = g_frameSources.find(handle);
        return (it != g_frameSources.end()) ? it->second.get() : nullptr;
    }
}

extern "C" {
    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL CreateScreenshotFrameSource(
        const char* folderPath,
        intptr_t* outHandle) {
        
        if (!outHandle || !folderPath) {
            return ResultCode::InvalidParameter;
        }

        try {
            auto source = std::make_unique<ScreenshotFrameSource>(folderPath);

            std::lock_guard<std::mutex> lock(g_frameSourcesMutex);
            intptr_t handle = g_nextHandle++;
            g_frameSources[handle] = std::move(source);
            *outHandle = handle;
            
            return ResultCode::Success;
        }
        catch (const FrameSourceException& ex) {
            return ex.GetCode();
        }
        catch (...) {
            return ResultCode::UnknownError;
        }
    }

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL DestroyFrameSource(intptr_t handle) {
        std::lock_guard<std::mutex> lock(g_frameSourcesMutex);
        
        auto it = g_frameSources.find(handle);
        if (it == g_frameSources.end()) {
            return ResultCode::InvalidHandle;
        }
        
        g_frameSources.erase(it);
        return ResultCode::Success;
    }

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL GetNextFrame(
        intptr_t sourceHandle,
        Guid* outFrameId) {
        
        IFrameSource* source = GetFrameSource(sourceHandle);
        if (!source) {
            return ResultCode::InvalidHandle;
        }
        
        return source->GetNextFrame(outFrameId);
    }

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL DisposeFrame(
        intptr_t sourceHandle,
        const Guid* frameId) {
        
        IFrameSource* source = GetFrameSource(sourceHandle);
        if (!source) {
            return ResultCode::InvalidHandle;
        }
        
        return source->DisposeFrame(frameId);
    }

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL TrainScreenClassifier(
        const char* referenceFolder) {
        
        return ScreenClassifier::TrainFromFolder(referenceFolder);
    }

    FRAMESOURCE_API ResultCode FRAMESOURCE_CALL ClassifyScreen(
        intptr_t sourceHandle,
        const Guid* frameId,
        ScreenId* outScreenId,
        float* outConfidence) {
        
        return ScreenClassifier::ClassifyFrame(sourceHandle, frameId, outScreenId, outConfidence);
    }

    FRAMESOURCE_API void FRAMESOURCE_CALL ClearScreenClassifierTraining() {
        ScreenClassifier::ClearTraining();
    }
}

// Internal C++ API for model runner - not exposed via P/Invoke
namespace FrameSourceInternal {
    ResultCode GetFrameData(intptr_t sourceHandle, const Guid* frameId,
                           uint8_t** outData, int32_t* outWidth, 
                           int32_t* outHeight, int32_t* outChannels) {
        IFrameSource* source = GetFrameSource(sourceHandle);
        if (!source) {
            return ResultCode::InvalidHandle;
        }
        
        return source->GetFrameData(frameId, outData, outWidth, outHeight, outChannels);
    }
}
