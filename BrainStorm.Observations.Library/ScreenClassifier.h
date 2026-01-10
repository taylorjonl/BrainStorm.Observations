#pragma once

#include "FrameSourceAPI.h"
#include <cstdint>
#include <vector>
#include <array>
#include <string>

struct ScreenClassificationResult {
    ScreenId screenId;
    float confidence;
};

class ScreenClassifier {
public:
    using Hash = uint64_t;

    static ResultCode TrainFromFolder(const char* referenceFolder);
    static ResultCode ClassifyFrame(intptr_t sourceHandle, const Guid* frameId, 
                                     ScreenId* outScreenId, float* outConfidence);
    static void ClearTraining();

private:
    struct ReferenceHash {
        ScreenId screenId;
        Hash hash;
        std::string filename;  // For debugging/logging
    };

    static std::vector<ReferenceHash> referenceHashes_;
    
    static Hash ComputePerceptualHash(const uint8_t* imageData, int32_t width, 
                                      int32_t height, int32_t channels);
    static int HammingDistance(Hash h1, Hash h2);
    static void RgbToGrayscale(const uint8_t* rgb, int32_t width, int32_t height, 
                               int32_t channels, std::vector<uint8_t>& grayscale);
    static void ResizeImage(const std::vector<uint8_t>& src, int32_t srcWidth, int32_t srcHeight,
                           std::vector<uint8_t>& dst, int32_t dstWidth, int32_t dstHeight);
    static void ComputeDCT(const std::vector<uint8_t>& image, int32_t size, 
                          std::vector<float>& dct);
};
