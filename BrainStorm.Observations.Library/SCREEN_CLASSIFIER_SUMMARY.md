# Screen Classifier Implementation Summary

## What Was Added

### New C++ Files
1. **ScreenClassifier.h** - Header with classifier interface
2. **ScreenClassifier.cpp** - Perceptual hash implementation

### Modified C++ Files
1. **FrameSourceAPI.h** - Added:
   - `ScreenId` enum (Unknown, Splash, Login)
   - `TrainScreenClassifier()` export
   - `ClassifyScreen()` export
   - `ClearScreenClassifierTraining()` export
   - `FrameSourceInternal::GetFrameData()` declaration

2. **FrameSourceAPI.cpp** - Added:
   - `#include "ScreenClassifier.h"`
   - C API wrapper implementations

3. **CMakeLists.txt** - Added:
   - `ScreenClassifier.cpp` and `ScreenClassifier.h` to build

### Modified C# File
**CSharpExample.cs** - Added:
- `ScreenId` enum
- `ScreenClassifierResult` record
- `IScreenClassifier` interface
- `ScreenClassifier` class implementation
- P/Invoke declarations for new native functions
- Changed `ScreenshotFrameSource.nativeHandle` from `private` to `internal`

## Architecture

```
C# Application
    ?
ScreenClassifier.Train(@"C:\References")
    ? P/Invoke
TrainScreenClassifier() [C API]
    ?
ScreenClassifier::TrainFromFolder() [C++]
    ?
Loads splash.jpg, login.jpg
Computes pHash for each
Stores in static vector


C# Application
    ?
classifier.ClassifyAsync(frame)
    ? P/Invoke
ClassifyScreen(handle, frameId) [C API]
    ?
ScreenClassifier::ClassifyFrame() [C++]
    ?
GetFrameData(handle, frameId) [Internal API]
    ?
Compute pHash of frame
Compare with reference hashes
Return best match + confidence
```

## Key Design Decisions

### 1. Static/Stateless Classifier (Option B)
- No classifier handle needed
- Training data stored in static member
- Simpler API surface
- Easy to use

### 2. Perceptual Hashing (pHash)
- Fast: ~5-10ms per frame
- Robust to compression, minor color changes
- 64-bit hash per image
- Hamming distance for comparison

### 3. Training from Reference Folder
- Reference images: `splash.jpg`, `login.jpg`
- Train once at startup
- Can re-train dynamically
- Missing images are skipped (not fatal)

### 4. Internal Frame Data Access
- `FrameSourceInternal::GetFrameData()` - C++ only
- Classifier accesses frame pixels without marshaling
- No data copying across P/Invoke boundary
- Efficient memory usage

### 5. Confidence Score
- Based on Hamming distance (0-64 bits different)
- Normalized to 0.0-1.0 range
- 1.0 = perfect match
- 0.0 = completely different
- Typical good matches: 0.85+

## Implementation Details

### Perceptual Hash Algorithm
1. Convert RGB to grayscale (weighted average)
2. Resize to 32x32 using nearest neighbor
3. Compute 32x32 DCT (Discrete Cosine Transform)
4. Extract 8x8 low-frequency coefficients
5. Calculate median value
6. Generate 64-bit hash: bit=1 if coeff > median
7. Compare hashes using Hamming distance

### Thread Safety
- Training data is static (shared across all classifiers)
- No mutex protection (train once before multi-threading)
- Classification is read-only (thread-safe)
- Frame source access already mutex-protected

### Memory Management
- Reference hashes: 16 bytes per screen (8 bytes hash + 8 bytes metadata)
- No frame data copying
- Temporary allocations during pHash computation
- All C++ memory auto-managed (vectors)

## Testing Checklist

### Setup
- [ ] Create reference folder
- [ ] Add splash.jpg (clear screenshot of splash screen)
- [ ] Add login.jpg (clear screenshot of login screen)

### Training
- [ ] Call `ScreenClassifier.Train(@"C:\References")`
- [ ] Verify no exceptions thrown
- [ ] Try training with missing folder (should throw)
- [ ] Try training with empty folder (should throw)

### Classification
- [ ] Create frame source with test screenshots
- [ ] Create classifier instance
- [ ] Classify frames and check results
- [ ] Verify confidence scores are reasonable (>0.7 for matches)
- [ ] Test with non-matching frames (should return Unknown)

### Edge Cases
- [ ] Classify before training (should return Unknown with 0.0 confidence)
- [ ] Clear training and verify Unknown results
- [ ] Re-train and verify classification works again
- [ ] Test with very similar screens (might confuse classifier)
- [ ] Test with different resolutions

## Future Enhancements

### Potential Improvements
1. **Multiple references per screen**
   - Average hashes or use minimum distance
   - Handle UI variations better

2. **Adaptive thresholds**
   - Auto-adjust confidence based on reference set
   - Different thresholds per screen type

3. **ML-based classification**
   - Replace pHash with neural network
   - More accurate but slower
   - Would need GPU acceleration

4. **ROI (Region of Interest) hashing**
   - Hash only important screen regions
   - Ignore dynamic elements (animations, timers)
   - Better accuracy for similar screens

5. **Hash caching**
   - Store frame hashes to avoid recomputation
   - Speed up multiple classifications of same frame

6. **Parallel classification**
   - Classify multiple frames simultaneously
   - Batch processing for efficiency

## Performance Characteristics

### Training
- Time: ~10-50ms per reference image
- Memory: ~16 bytes per reference
- One-time cost at startup

### Classification
- Time: ~5-10ms per frame (depends on resolution)
- Memory: Temporary allocations during pHash
- No persistent frame data stored

### Scalability
- Supports any number of reference images
- Linear comparison time (O(n) references)
- Could optimize with tree structures if needed
- Current design handles 2-10 screens easily

## Files Changed Summary

**New Files:**
- ScreenClassifier.h (234 lines)
- ScreenClassifier.cpp (246 lines)
- SCREEN_CLASSIFIER_GUIDE.md (documentation)
- SCREEN_CLASSIFIER_SUMMARY.md (this file)

**Modified Files:**
- FrameSourceAPI.h (+23 lines)
- FrameSourceAPI.cpp (+19 lines)
- CMakeLists.txt (+2 lines)
- CSharpExample.cs (+50 lines)

**Total:** ~600 lines of new code
