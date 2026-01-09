#include "FrameSource.h"
#include <random>
#include <chrono>
#include <filesystem>
#include <algorithm>
#include <fstream>

namespace fs = std::filesystem;

ScreenshotFrameSource::ScreenshotFrameSource(const std::string& folderPath)
    : folderPath_(folderPath), currentIndex_(0) {
    ScanFolder();
}

void ScreenshotFrameSource::ScanFolder() {
    imageFiles_.clear();
    
    if (!fs::exists(folderPath_) || !fs::is_directory(folderPath_)) {
        return;
    }

    for (const auto& entry : fs::directory_iterator(folderPath_)) {
        if (!entry.is_regular_file()) continue;
        
        auto ext = entry.path().extension().string();
        std::transform(ext.begin(), ext.end(), ext.begin(), ::tolower);
        
        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp") {
            imageFiles_.push_back(entry.path().string());
        }
    }
    
    std::sort(imageFiles_.begin(), imageFiles_.end());
}

Guid ScreenshotFrameSource::GenerateGuid() {
    static std::mt19937_64 rng(std::chrono::steady_clock::now().time_since_epoch().count());
    std::uniform_int_distribution<uint64_t> dist;
    
    Guid guid;
    uint64_t part1 = dist(rng);
    uint64_t part2 = dist(rng);
    
    guid.data1 = static_cast<uint32_t>(part1 & 0xFFFFFFFF);
    guid.data2 = static_cast<uint16_t>((part1 >> 32) & 0xFFFF);
    guid.data3 = static_cast<uint16_t>((part1 >> 48) & 0xFFFF);
    
    for (int i = 0; i < 8; ++i) {
        guid.data4[i] = static_cast<uint8_t>((part2 >> (i * 8)) & 0xFF);
    }
    
    return guid;
}

bool ScreenshotFrameSource::LoadImage(const std::string& filePath, FrameData& frameData) {
    std::ifstream file(filePath, std::ios::binary);
    if (!file) {
        return false;
    }
    
    file.seekg(0, std::ios::end);
    size_t size = file.tellg();
    file.seekg(0, std::ios::beg);
    
    frameData.data.resize(size);
    file.read(reinterpret_cast<char*>(frameData.data.data()), size);
    
    frameData.width = 1920;
    frameData.height = 1080;
    frameData.channels = 3;
    
    return true;
}

ResultCode ScreenshotFrameSource::GetNextFrame(Guid* outFrameId) {
    if (!outFrameId) {
        return ResultCode::InvalidParameter;
    }
    
    if (imageFiles_.empty() || currentIndex_ >= imageFiles_.size()) {
        return ResultCode::NoMoreFrames;
    }
    
    Guid frameId = GenerateGuid();
    FrameData frameData;
    
    if (!LoadImage(imageFiles_[currentIndex_], frameData)) {
        return ResultCode::UnknownError;
    }
    
    frames_[frameId] = std::move(frameData);
    *outFrameId = frameId;
    currentIndex_++;
    
    return ResultCode::Success;
}

ResultCode ScreenshotFrameSource::DisposeFrame(const Guid* frameId) {
    if (!frameId) {
        return ResultCode::InvalidParameter;
    }
    
    auto it = frames_.find(*frameId);
    if (it == frames_.end()) {
        return ResultCode::FrameNotFound;
    }
    
    frames_.erase(it);
    return ResultCode::Success;
}

ResultCode ScreenshotFrameSource::GetFrameData(const Guid* frameId, uint8_t** outData,
                                               int32_t* outWidth, int32_t* outHeight,
                                               int32_t* outChannels) {
    if (!frameId || !outData || !outWidth || !outHeight || !outChannels) {
        return ResultCode::InvalidParameter;
    }
    
    auto it = frames_.find(*frameId);
    if (it == frames_.end()) {
        return ResultCode::FrameNotFound;
    }
    
    *outData = it->second.data.data();
    *outWidth = it->second.width;
    *outHeight = it->second.height;
    *outChannels = it->second.channels;
    
    return ResultCode::Success;
}
