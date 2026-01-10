#include "ScreenClassifier.h"
#include "FrameSource.h"
#include <cmath>
#include <algorithm>
#include <filesystem>
#include <fstream>
#include <limits>
#include <unordered_map>

#include "stb_image.h"

namespace fs = std::filesystem;

std::vector<ScreenClassifier::ReferenceHash> ScreenClassifier::referenceHashes_;

ResultCode ScreenClassifier::TrainFromFolder(const char* referenceFolder) {
    if (!referenceFolder) {
        return ResultCode::InvalidParameter;
    }

    fs::path refPath(referenceFolder);
    if (!fs::exists(refPath) || !fs::is_directory(refPath)) {
        return ResultCode::InvalidFolderPath;
    }

    referenceHashes_.clear();

    // Look for subdirectories: Splash/, Loading/, CharacterSelect/
    const std::array<std::pair<std::string, ScreenId>, 3> screenFolders = {{
        {"Splash", ScreenId::Splash},
        {"Loading", ScreenId::Loading},
        {"CharacterSelect", ScreenId::CharacterSelect}
    }};

    for (const auto& [folderName, screenId] : screenFolders) {
        fs::path screenFolder = refPath / folderName;
        
        if (!fs::exists(screenFolder) || !fs::is_directory(screenFolder)) {
            continue; // Skip missing screen folders
        }

        // Iterate through all files in the screen folder
        for (const auto& entry : fs::directory_iterator(screenFolder)) {
            if (!entry.is_regular_file()) {
                continue;
            }

            fs::path filePath = entry.path();
            std::string extension = filePath.extension().string();

            // Convert extension to lowercase for case-insensitive comparison
            std::transform(extension.begin(), extension.end(), 
                         extension.begin(), ::tolower);

            // Accept common image formats: .jpg, .jpeg, .png
            if (extension == ".jpg" || extension == ".jpeg" || extension == ".png") {
                int width, height, channels;
                unsigned char* pixels = stbi_load(filePath.string().c_str(), 
                                                 &width, &height, &channels, 3);
                
                if (!pixels) {
                    continue; // Skip invalid images
                }

                Hash hash = ComputePerceptualHash(pixels, width, height, 3);
                stbi_image_free(pixels);

                std::string filename = filePath.filename().string();
                referenceHashes_.push_back({screenId, hash, filename});
            }
        }
    }

    if (referenceHashes_.empty()) {
        return ResultCode::FrameFileNotFound;
    }

    return ResultCode::Success;
}

ResultCode ScreenClassifier::ClassifyFrame(intptr_t sourceHandle, const Guid* frameId,
                                          ScreenId* outScreenId, float* outConfidence) {
    if (!frameId || !outScreenId || !outConfidence) {
        return ResultCode::InvalidParameter;
    }

    if (referenceHashes_.empty()) {
        *outScreenId = ScreenId::Unknown;
        *outConfidence = 0.0f;
        return ResultCode::Success;
    }

    // Get frame data from the frame source
    uint8_t* frameData = nullptr;
    int32_t width, height, channels;
    
    ResultCode result = FrameSourceInternal::GetFrameData(
        sourceHandle, frameId, &frameData, &width, &height, &channels);
    
    if (result != ResultCode::Success) {
        return result;
    }

    // Compute hash for this frame
    Hash frameHash = ComputePerceptualHash(frameData, width, height, channels);

    // Find best match across all reference variations
    // Group by ScreenId and find the minimum distance for each screen type
    std::unordered_map<ScreenId, int> bestDistancePerScreen;
    
    for (const auto& ref : referenceHashes_) {
        int distance = HammingDistance(frameHash, ref.hash);
        
        auto it = bestDistancePerScreen.find(ref.screenId);
        if (it == bestDistancePerScreen.end() || distance < it->second) {
            bestDistancePerScreen[ref.screenId] = distance;
        }
    }

    // Find the overall best match across all screen types
    int minDistance = std::numeric_limits<int>::max();
    ScreenId bestMatch = ScreenId::Unknown;

    for (const auto& [screenId, distance] : bestDistancePerScreen) {
        if (distance < minDistance) {
            minDistance = distance;
            bestMatch = screenId;
        }
    }

    // Convert Hamming distance to confidence (0-1 range)
    // 64 bits max distance, closer to 0 = more confident
    float confidence = 1.0f - (static_cast<float>(minDistance) / 64.0f);

    // Always return the best match and let caller decide how to handle confidence
    *outScreenId = bestMatch;
    *outConfidence = confidence;

    return ResultCode::Success;
}

void ScreenClassifier::ClearTraining() {
    referenceHashes_.clear();
}

ScreenClassifier::Hash ScreenClassifier::ComputePerceptualHash(
    const uint8_t* imageData, int32_t width, int32_t height, int32_t channels) {
    
    // Convert to grayscale
    std::vector<uint8_t> grayscale;
    RgbToGrayscale(imageData, width, height, channels, grayscale);

    // Resize to 32x32
    const int32_t hashSize = 32;
    std::vector<uint8_t> resized;
    ResizeImage(grayscale, width, height, resized, hashSize, hashSize);

    // Compute DCT
    std::vector<float> dct;
    ComputeDCT(resized, hashSize, dct);

    // Compute median of low frequencies (skip DC component at [0,0])
    std::vector<float> lowFreq;
    const int32_t lowFreqSize = 8; // Use 8x8 DCT coefficients
    lowFreq.reserve(lowFreqSize * lowFreqSize - 1);
    
    for (int y = 0; y < lowFreqSize; y++) {
        for (int x = 0; x < lowFreqSize; x++) {
            if (x == 0 && y == 0) continue; // Skip DC
            lowFreq.push_back(dct[y * hashSize + x]);
        }
    }

    std::sort(lowFreq.begin(), lowFreq.end());
    float median = lowFreq[lowFreq.size() / 2];

    // Generate 64-bit hash from DCT coefficients
    Hash hash = 0;
    int bitIndex = 0;
    
    for (int y = 0; y < lowFreqSize && bitIndex < 64; y++) {
        for (int x = 0; x < lowFreqSize && bitIndex < 64; x++) {
            if (x == 0 && y == 0) continue;
            
            if (dct[y * hashSize + x] > median) {
                hash |= (1ULL << bitIndex);
            }
            bitIndex++;
        }
    }

    return hash;
}

int ScreenClassifier::HammingDistance(Hash h1, Hash h2) {
    Hash xorResult = h1 ^ h2;
    int count = 0;
    
    while (xorResult) {
        count += xorResult & 1;
        xorResult >>= 1;
    }
    
    return count;
}

void ScreenClassifier::RgbToGrayscale(const uint8_t* rgb, int32_t width, int32_t height,
                                      int32_t channels, std::vector<uint8_t>& grayscale) {
    grayscale.resize(width * height);
    
    for (int i = 0; i < width * height; i++) {
        int rgbIndex = i * channels;
        // Standard RGB to grayscale conversion
        grayscale[i] = static_cast<uint8_t>(
            0.299f * rgb[rgbIndex] +      // R
            0.587f * rgb[rgbIndex + 1] +  // G
            0.114f * rgb[rgbIndex + 2]    // B
        );
    }
}

void ScreenClassifier::ResizeImage(const std::vector<uint8_t>& src, int32_t srcWidth, int32_t srcHeight,
                                  std::vector<uint8_t>& dst, int32_t dstWidth, int32_t dstHeight) {
    dst.resize(dstWidth * dstHeight);
    
    float xRatio = static_cast<float>(srcWidth) / dstWidth;
    float yRatio = static_cast<float>(srcHeight) / dstHeight;
    
    for (int y = 0; y < dstHeight; y++) {
        for (int x = 0; x < dstWidth; x++) {
            int srcX = static_cast<int>(x * xRatio);
            int srcY = static_cast<int>(y * yRatio);
            
            // Clamp to prevent out of bounds
            srcX = std::min(srcX, srcWidth - 1);
            srcY = std::min(srcY, srcHeight - 1);
            
            dst[y * dstWidth + x] = src[srcY * srcWidth + srcX];
        }
    }
}

void ScreenClassifier::ComputeDCT(const std::vector<uint8_t>& image, int32_t size,
                                 std::vector<float>& dct) {
    dct.resize(size * size);
    const float pi = 3.14159265358979323846f;
    
    for (int v = 0; v < size; v++) {
        for (int u = 0; u < size; u++) {
            float sum = 0.0f;
            
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float pixel = static_cast<float>(image[y * size + x]);
                    sum += pixel *
                           std::cos((2.0f * x + 1.0f) * u * pi / (2.0f * size)) *
                           std::cos((2.0f * y + 1.0f) * v * pi / (2.0f * size));
                }
            }
            
            float cu = (u == 0) ? 1.0f / std::sqrt(2.0f) : 1.0f;
            float cv = (v == 0) ? 1.0f / std::sqrt(2.0f) : 1.0f;
            dct[v * size + u] = 0.25f * cu * cv * sum;
        }
    }
}
