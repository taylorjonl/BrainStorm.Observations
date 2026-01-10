#pragma once

#include "FrameSourceAPI.h"
#include <memory>
#include <unordered_map>
#include <vector>
#include <string>
#include <functional>
#include <stdexcept>

struct GuidHash {
    std::size_t operator()(const Guid& guid) const noexcept {
        std::size_t h1 = std::hash<uint32_t>{}(guid.data1);
        std::size_t h2 = std::hash<uint16_t>{}(guid.data2);
        std::size_t h3 = std::hash<uint16_t>{}(guid.data3);
        std::size_t h4 = 0;
        for (int i = 0; i < 8; ++i) {
            h4 ^= std::hash<uint8_t>{}(guid.data4[i]) << i;
        }
        return h1 ^ (h2 << 1) ^ (h3 << 2) ^ (h4 << 3);
    }
};

struct GuidEqual {
    bool operator()(const Guid& lhs, const Guid& rhs) const noexcept {
        if (lhs.data1 != rhs.data1 || lhs.data2 != rhs.data2 || lhs.data3 != rhs.data3)
            return false;
        for (int i = 0; i < 8; ++i) {
            if (lhs.data4[i] != rhs.data4[i])
                return false;
        }
        return true;
    }
};

struct FrameData {
    std::vector<uint8_t> data;
    int32_t width;
    int32_t height;
    int32_t channels;
};

struct FrameInfo {
    Guid guid;
    std::string filePath;
};

class FrameSourceException : public std::runtime_error {
public:
    explicit FrameSourceException(ResultCode code, const std::string& message)
        : std::runtime_error(message), code_(code) {}
    
    ResultCode GetCode() const { return code_; }

private:
    ResultCode code_;
};

class IFrameSource {
public:
    virtual ~IFrameSource() = default;

    virtual ResultCode GetNextFrame(Guid* outFrameId) = 0;
    virtual ResultCode DisposeFrame(const Guid* frameId) = 0;
    virtual ResultCode GetFrameData(const Guid* frameId, uint8_t** outData, 
                                     int32_t* outWidth, int32_t* outHeight, 
                                     int32_t* outChannels) = 0;

protected:
    std::unordered_map<Guid, FrameData, GuidHash, GuidEqual> frames_;
};

class ScreenshotFrameSource : public IFrameSource {
public:
    explicit ScreenshotFrameSource(const std::string& folderPath);
    ~ScreenshotFrameSource() override = default;

    ResultCode GetNextFrame(Guid* outFrameId) override;
    ResultCode DisposeFrame(const Guid* frameId) override;
    ResultCode GetFrameData(const Guid* frameId, uint8_t** outData,
                            int32_t* outWidth, int32_t* outHeight,
                            int32_t* outChannels) override;

private:
    std::string folderPath_;
    std::vector<FrameInfo> frameSequence_;
    size_t currentIndex_;

    void LoadFromFramesFile(const std::string& framesFilePath);
    bool ParseGuidFromString(const std::string& guidStr, Guid& guid);
    bool LoadImage(const std::string& filePath, FrameData& frameData);
};
