# Frame Source C++ Library for P/Invoke

This C++ library provides a high-performance frame source implementation designed to be called from C# via P/Invoke.

## Design Overview

### Handle-Based Architecture
The library uses an **opaque handle pattern** to manage C++ object instances across the P/Invoke boundary:
- Each frame source instance is represented by an `intptr_t` handle on the C# side
- The C++ side maintains a thread-safe map of handles to actual C++ objects
- This allows multiple independent frame sources to coexist without global state

### Key Components

#### 1. **FrameSourceAPI.h/cpp** - C API Layer
- Pure C interface for P/Invoke compatibility
- **Strongly-typed factory function**: `CreateScreenshotFrameSource(folderPath, outHandle)`
- All functions use `__stdcall` calling convention for Windows compatibility
- Thread-safe handle management with mutex protection

#### 2. **FrameSource.h/cpp** - C++ Implementation
- Abstract `IFrameSource` interface
- `ScreenshotFrameSource` - loads and decodes frames from JPG files
- Each source maintains its own `unordered_map<Guid, FrameData>` for frame tracking
- Uses **stb_image.h** for JPG decoding

#### 3. **CSharpExample.cs** - C# Integration
- Shows how to properly marshal GUIDs between C# and C++
- `ScreenshotFrameSource` - strongly-typed wrapper for screenshot sources
- Implements handle cleanup in `Dispose()`

### Screenshot Frame Format

Screenshots are loaded from folders containing:
- **JPG files** named after their GUID: `{guid}.jpg`
- **frames.txt** manifest listing GUIDs in processing order

**Frame data is automatically decoded** from JPG to raw RGB pixels ready for vision model inference.

?? **See [FRAMES_FORMAT.md](FRAMES_FORMAT.md) for detailed format specification**

### Frame Data Format

When `GetFrameData()` is called, frames are returned as:
- **Format**: RGB (not BGR, not RGBA)
- **Layout**: Row-major, interleaved (RGBRGBRGB...)
- **Data type**: uint8 (0-255 range)
- **Size**: width × height × 3 bytes

**Ready for direct use with ONNX Runtime or TensorRT** after normalization/preprocessing.

### GUID Handling
The C# `System.Guid` structure is marshaled to/from a C-compatible struct:
```cpp
struct Guid {
    uint32_t data1;   // First 4 bytes
    uint16_t data2;   // Next 2 bytes
    uint16_t data3;   // Next 2 bytes
    uint8_t data4[8]; // Last 8 bytes
};
```

**Frame GUIDs are persistent** - they come from JPG filenames, not generated at runtime.

### Thread Safety
- Global frame source registry is protected by mutex
- Multiple C# threads can safely call into the same or different frame sources
- Each frame source manages its own frame collection independently

### Memory Management
- C++ owns all frame data (decoded pixels)
- Frame data pointers are valid until `DisposeFrame()` is called
- C# never receives the raw pixel data - only GUID references
- Vision models in C++ access pixels directly via GUID
- `DestroyFrameSource()` cleans up the entire frame source and all its frames

## Usage Pattern

### C++ Side (Build as DLL):
```cpp
// P/Invoke exported functions
intptr_t screenshotHandle;
CreateScreenshotFrameSource("C:\\Screenshots", &screenshotHandle);

Guid frameId;
GetNextFrame(screenshotHandle, &frameId);

// Frame data stays in C++ - accessed by model runner
DisposeFrame(screenshotHandle, &frameId);
DestroyFrameSource(screenshotHandle);
```

### C# Side:
```csharp
using var screenshotSource = new ScreenshotFrameSource(@"C:\Screenshots");
var frame = await screenshotSource.GetNextFrameAsync();

// Frame GUID stays in C# for correlation
// Pixel data NEVER crosses to C# - stays in C++ for model inference
Console.WriteLine($"Processing frame: {frame.Id}");

// Pass GUID to C++ model runner (future implementation)
// modelRunner.ProcessFrame(frame.Id);
```

### Vision Model Integration (C++ Internal API):
```cpp
// In your C++ model runner - uses internal namespace
using namespace FrameSourceInternal;

uint8_t* pixels;
int32_t width, height, channels;
GetFrameData(sourceHandle, &frameId, &pixels, &width, &height, &channels);

// Pixels are RGB uint8 - apply model-specific preprocessing
// Format: RGB, uint8, size = width * height * channels
// Feed directly to ONNX/TensorRT - no P/Invoke overhead!
```

## Benefits of Strongly-Typed Factory Functions

? **Type Safety** - Each source type has its own parameters  
? **Better IntelliSense** - Clear what parameters each source needs  
? **Compile-Time Checking** - No need for runtime type validation  
? **Extensible** - Easy to add new source types with different parameters  
? **Self-Documenting** - Function names clearly indicate what they create  

## Building

The project uses CMake and targets C++20:
```bash
cmake --preset x64-release
cmake --build out/build/x64-release
```

This produces `BrainStorm.Observations.Library.dll` that can be referenced from C#.

## Dependencies

- **stb_image.h** - Single-header image loading library (public domain)
  - Automatically decodes JPG/PNG to raw pixels
  - Provides image dimensions
  - Included in the project

## Future Extensions

When you're ready to add GPU buffer capture (e.g., from VM host):
1. Define a new factory function: `CreateGpuBufferFrameSource(...)`
2. Implement the corresponding C++ class
3. GPU frames will likely be in BGRA format - may need conversion to RGB
4. The GUID-based frame tracking pattern will work the same way

## Error Handling

All API functions return `ResultCode`:
- `Success` (0) - Operation succeeded
- `InvalidHandle` (-1) - Frame source handle not found
- `InvalidParameter` (-2) - Null pointer or invalid parameter
- `FrameNotFound` (-3) - Frame ID not in collection
- `SourceClosed` (-4) - Frame source is no longer available (e.g., screenshot folder exhausted, GPU handle closed)
- `FramesFileNotFound` (-5) - frames.txt not found or no valid frames
- `InvalidFolderPath` (-6) - Folder doesn't exist or is not a directory
- `FrameFileNotFound` (-7) - JPG file listed in frames.txt is missing
- `InvalidGuidFormat` (-8) - frames.txt contains invalid GUID format
- `UnknownError` (-99) - Unexpected exception (including JPG decode failure)

**Strict Validation**: The loader fails immediately on the first error (missing JPG, invalid GUID, decode failure, etc.). No silent skipping.

C# code should check return codes and throw appropriate exceptions.
