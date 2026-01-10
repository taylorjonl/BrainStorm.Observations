#include "FrameSource.h"
#include <filesystem>
#include <algorithm>
#include <fstream>
#include <cctype>

#define STB_IMAGE_IMPLEMENTATION
#include "stb_image.h"

namespace fs = std::filesystem;

ScreenshotFrameSource::ScreenshotFrameSource(const std::string& folderPath)
    : folderPath_(folderPath), currentIndex_(0) {
    
    // Validate folder exists
    if (!fs::exists(folderPath_) || !fs::is_directory(folderPath_)) {
        throw FrameSourceException(ResultCode::InvalidFolderPath, 
            "Folder path does not exist or is not a directory: " + folderPath_);
    }

    // Check for frames.txt file - it is required
    fs::path framesFile = fs::path(folderPath_) / "frames.txt";
    if (!fs::exists(framesFile)) {
        throw FrameSourceException(ResultCode::FramesFileNotFound,
            "frames.txt file not found in folder: " + folderPath_);
    }

    LoadFromFramesFile(framesFile.string());
    
    if (frameSequence_.empty()) {
        throw FrameSourceException(ResultCode::FramesFileNotFound,
            "No valid frames found in frames.txt");
    }
}

void ScreenshotFrameSource::LoadFromFramesFile(const std::string& framesFilePath) {
    std::ifstream framesFile(framesFilePath);
    if (!framesFile) {
        throw FrameSourceException(ResultCode::FramesFileNotFound,
            "Failed to open frames.txt file: " + framesFilePath);
    }

    std::string line;
    int lineNumber = 0;
    
    while (std::getline(framesFile, line)) {
        lineNumber++;
        
        // Trim whitespace
        line.erase(0, line.find_first_not_of(" \t\r\n"));
        line.erase(line.find_last_not_of(" \t\r\n") + 1);
        
        // Skip empty lines and comments
        if (line.empty() || line[0] == '#') {
            continue;
        }

        // Parse GUID from line
        Guid guid;
        if (!ParseGuidFromString(line, guid)) {
            throw FrameSourceException(ResultCode::InvalidGuidFormat,
                "Invalid GUID format on line " + std::to_string(lineNumber) + ": " + line);
        }

        // Verify corresponding JPG file exists
        std::string jpgFileName = line + ".jpg";
        fs::path jpgPath = fs::path(folderPath_) / jpgFileName;
        
        if (!fs::exists(jpgPath)) {
            throw FrameSourceException(ResultCode::FrameFileNotFound,
                "JPG file not found for GUID on line " + std::to_string(lineNumber) + ": " + jpgFileName);
        }
        
        // Store both GUID and file path
        frameSequence_.push_back({guid, jpgPath.string()});
    }
}

bool ScreenshotFrameSource::ParseGuidFromString(const std::string& guidStr, Guid& guid) {
    // Expected format: XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX
    // or without dashes: XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX
    
    std::string cleaned = guidStr;
    cleaned.erase(std::remove(cleaned.begin(), cleaned.end(), '-'), cleaned.end());
    cleaned.erase(std::remove(cleaned.begin(), cleaned.end(), '{'), cleaned.end());
    cleaned.erase(std::remove(cleaned.begin(), cleaned.end(), '}'), cleaned.end());
    
    if (cleaned.length() != 32) {
        return false;
    }
    
    // Check all characters are hex digits
    for (char c : cleaned) {
        if (!std::isxdigit(static_cast<unsigned char>(c))) {
            return false;
        }
    }
    
    try {
        guid.data1 = std::stoul(cleaned.substr(0, 8), nullptr, 16);
        guid.data2 = static_cast<uint16_t>(std::stoul(cleaned.substr(8, 4), nullptr, 16));
        guid.data3 = static_cast<uint16_t>(std::stoul(cleaned.substr(12, 4), nullptr, 16));
        
        for (int i = 0; i < 8; ++i) {
            guid.data4[i] = static_cast<uint8_t>(std::stoul(cleaned.substr(16 + i * 2, 2), nullptr, 16));
        }
        
        return true;
    }
    catch (...) {
        return false;
    }
}

bool ScreenshotFrameSource::LoadImage(const std::string& filePath, FrameData& frameData) {
    int width, height, channels;
    
    // Decode JPG to raw RGB pixels
    // stbi_load returns RGB format (3 channels) by default
    unsigned char* pixels = stbi_load(filePath.c_str(), &width, &height, &channels, 3);
    
    if (!pixels) {
        return false;
    }
    
    // Calculate size and copy data
    size_t dataSize = width * height * 3; // Force RGB (3 channels)
    frameData.data.resize(dataSize);
    std::memcpy(frameData.data.data(), pixels, dataSize);
    
    // Free stb_image allocated memory
    stbi_image_free(pixels);
    
    // Store actual dimensions
    frameData.width = width;
    frameData.height = height;
    frameData.channels = 3; // RGB
    
    return true;
}

ResultCode ScreenshotFrameSource::GetNextFrame(Guid* outFrameId) {
    if (!outFrameId) {
        return ResultCode::InvalidParameter;
    }
    
    if (frameSequence_.empty() || currentIndex_ >= frameSequence_.size()) {
        return ResultCode::SourceClosed;
    }
    
    const FrameInfo& frameInfo = frameSequence_[currentIndex_];
    FrameData frameData;
    
    if (!LoadImage(frameInfo.filePath, frameData)) {
        return ResultCode::UnknownError;
    }
    
    frames_[frameInfo.guid] = std::move(frameData);
    *outFrameId = frameInfo.guid;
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
