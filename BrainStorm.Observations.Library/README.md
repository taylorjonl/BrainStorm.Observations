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
- `ScreenshotFrameSource` - loads frames from a folder of images
- Each source maintains its own `unordered_map<Guid, FrameData>` for frame tracking

#### 3. **CSharpExample.cs** - C# Integration
- Shows how to properly marshal GUIDs between C# and C++
- `ScreenshotFrameSource` - strongly-typed wrapper for screenshot sources
- Implements handle cleanup in `Dispose()`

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

### Thread Safety
- Global frame source registry is protected by mutex
- Multiple C# threads can safely call into the same or different frame sources
- Each frame source manages its own frame collection independently

### Memory Management
- C++ owns all frame data
- Frame data pointers are valid until `DisposeFrame()` is called
- C# should copy data immediately if needed beyond the frame's lifetime
- `DestroyFrameSource()` cleans up the entire frame source and all its frames

## Usage Pattern

### C++ Side (Build as DLL):
```cpp
intptr_t screenshotHandle;
CreateScreenshotFrameSource("C:\\Screenshots", &screenshotHandle);

Guid frameId;
GetNextFrame(screenshotHandle, &frameId);

uint8_t* data;
int32_t width, height, channels;
GetFrameData(screenshotHandle, &frameId, &data, &width, &height, &channels);

DisposeFrame(screenshotHandle, &frameId);
DestroyFrameSource(screenshotHandle);
```

### C# Side:
```csharp
using var screenshotSource = new ScreenshotFrameSource(@"C:\Screenshots");
var frame = await screenshotSource.GetNextFrameAsync();
// Frame is automatically disposed when out of scope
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

## Future Extensions

When you're ready to add GPU buffer capture (e.g., from VM host):
1. Define a new factory function: `CreateGpuBufferFrameSource(...)`
2. Implement the corresponding C++ class
3. Create matching C# wrapper class
4. The GUID-based frame tracking pattern will work the same way

## Error Handling

All API functions return `ResultCode`:
- `Success` (0) - Operation succeeded
- `InvalidHandle` (-1) - Frame source handle not found
- `InvalidParameter` (-2) - Null pointer or invalid parameter
- `FrameNotFound` (-3) - Frame ID not in collection
- `NoMoreFrames` (-4) - Screenshot folder exhausted
- `UnknownError` (-5) - Exception caught

C# code should check return codes and throw appropriate exceptions.
