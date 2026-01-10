# Screenshot Frame Source Format

## Overview

The `ScreenshotFrameSource` loads frames from a folder containing JPG files and a `frames.txt` manifest file. **JPG files are automatically decoded to raw RGB pixels** ready for vision model inference. This ensures **deterministic frame ordering** and **persistent frame identities** for reproducible testing and replay scenarios.

## Folder Structure

```
MyScreenshots/
??? frames.txt
??? 550e8400-e29b-41d4-a716-446655440000.jpg
??? 550e8400-e29b-41d4-a716-446655440001.jpg
??? 550e8400-e29b-41d4-a716-446655440002.jpg
??? ...
```

## Frame Data Format

When frames are loaded via `GetNextFrame()`, JPG files are **decoded to raw pixels**:

- **Format**: RGB (not BGR, not RGBA)
- **Layout**: Row-major, interleaved (RGBRGBRGB...)
- **Data type**: uint8 (0-255 range)  
- **Size**: width × height × 3 bytes
- **Memory**: Contiguous buffer in C++

**Ready for ONNX Runtime / TensorRT** after model-specific preprocessing (normalization, resizing, etc.).

## frames.txt Format

The `frames.txt` file lists the GUIDs of frames in the order they should be processed.

### Format Rules

- **One GUID per line** - Each line contains a single GUID
- **Order matters** - Frames are processed in the order listed
- **Comments** - Lines starting with `#` are ignored
- **Empty lines** - Blank lines are ignored
- **Whitespace** - Leading/trailing whitespace is trimmed

### GUID Format

GUIDs can be specified in multiple formats:
- **With dashes**: `550e8400-e29b-41d4-a716-446655440000`
- **Without dashes**: `550e8400e29b41d4a716446655440000`
- **With braces**: `{550e8400-e29b-41d4-a716-446655440000}`

All formats are normalized internally.

### Example frames.txt

```
# Frame sequence for test scenario A
# Recorded: 2024-01-15

550e8400-e29b-41d4-a716-446655440000
550e8400-e29b-41d4-a716-446655440001
550e8400-e29b-41d4-a716-446655440002

# These frames show the critical transition
550e8400-e29b-41d4-a716-446655440003
550e8400-e29b-41d4-a716-446655440004

# Final state
550e8400-e29b-41d4-a716-446655440005
```

## JPG File Naming

JPG files **must** be named after their GUID:
- Filename: `{GUID}.jpg`
- Example: `550e8400-e29b-41d4-a716-446655440000.jpg`

The GUID in the filename must match the GUID listed in `frames.txt`.

## Pixel Data Access for Vision Models

```cpp
// C++ model runner code
uint8_t* pixels;
int32_t width, height, channels;
GetFrameData(sourceHandle, &frameId, &pixels, &width, &height, &channels);

// pixels points to decoded RGB data
// Size: width * height * channels bytes
// Format: RGBRGBRGB... (interleaved)
// Range: 0-255 (uint8)

// Feed to your vision model (ONNX/TensorRT)
// Note: Most models need normalization (e.g., /255.0 or mean/std)
```

## Error Handling

### Missing frames.txt
If `frames.txt` is not found, `CreateScreenshotFrameSource` returns `ResultCode::FramesFileNotFound`.

**C# Exception:**
```csharp
InvalidOperationException: frames.txt file not found in folder: C:\MyScreenshots
```

### Invalid Folder Path
If the folder doesn't exist or is not a directory, returns `ResultCode::InvalidFolderPath`.

**C# Exception:**
```csharp
InvalidOperationException: Folder path does not exist or is not a directory: C:\MyScreenshots
```

### Missing JPG Files
If a GUID is listed in `frames.txt` but the corresponding JPG file doesn't exist, returns `ResultCode::FrameFileNotFound`.

**C# Exception:**
```csharp
InvalidOperationException: One or more JPG files listed in frames.txt are missing
```

**The error includes the line number and filename** in the C++ exception message for debugging.

### JPG Decode Failure
If a JPG file exists but cannot be decoded (corrupt, unsupported format), returns `ResultCode::UnknownError`.

**C# Exception:**
```csharp
InvalidOperationException: Failed to get next frame: UnknownError
```

### Invalid GUID Format
If a non-comment, non-empty line in `frames.txt` contains an invalid GUID, returns `ResultCode::InvalidGuidFormat`.

**C# Exception:**
```csharp
InvalidOperationException: frames.txt contains invalid GUID format
```

**The error includes the line number and invalid string** in the C++ exception message.

### No Valid Frames
If `frames.txt` exists but contains no valid frame entries (only comments/empty lines), returns `ResultCode::FramesFileNotFound`.

**C# Exception:**
```csharp
InvalidOperationException: No valid frames found in frames.txt
```

### Strict Validation
The loader **fails immediately** on the first error encountered:
- Invalid GUID format ? exception with line number
- Missing JPG file ? exception with filename
- JPG decode failure ? exception
- No silent skipping or fallback behavior

## Why This Design?

### 1. Persistent Frame Identity
- Frame GUIDs are stable across runs
- Vision model results can be correlated with specific frames
- Test scenarios are reproducible

### 2. Deterministic Ordering
- Frames are always processed in the same order
- No dependency on filesystem sorting
- Explicit control over frame sequence

### 3. Replay Capability
- Record a sequence once, replay many times
- Perfect for regression testing
- Can subset frames by editing `frames.txt`

### 4. Debugging Support
- Comments in `frames.txt` document interesting frames
- Easy to create test scenarios with specific frame sequences
- Can manually reorder frames without renaming files

### 5. Vision Model Ready
- Frames automatically decoded to RGB pixels
- No need for image decoding in C# or model code
- Dimensions extracted automatically
- Ready for direct inference (after preprocessing)

## Creating a Frame Sequence

### Manual Creation

1. **Generate GUIDs** (C#):
```csharp
var frameId = Guid.NewGuid();
Console.WriteLine(frameId.ToString()); // Copy to frames.txt
```

2. **Name JPG files** after GUIDs
3. **Create frames.txt** listing GUIDs in order

### Automated Creation

Example C# code to create a frame sequence:

```csharp
public class FrameSequenceRecorder
{
    private readonly string outputFolder;
    private readonly List<Guid> frameIds = new();

    public FrameSequenceRecorder(string outputFolder)
    {
        this.outputFolder = outputFolder;
        Directory.CreateDirectory(outputFolder);
    }

    public Guid CaptureFrame(Bitmap image)
    {
        var frameId = Guid.NewGuid();
        var jpgPath = Path.Combine(outputFolder, $"{frameId}.jpg");
        image.Save(jpgPath, ImageFormat.Jpeg);
        frameIds.Add(frameId);
        return frameId;
    }

    public void WriteManifest()
    {
        var manifestPath = Path.Combine(outputFolder, "frames.txt");
        File.WriteAllLines(manifestPath, new[] 
        { 
            "# Recorded: " + DateTime.Now,
            "" 
        }.Concat(frameIds.Select(id => id.ToString())));
    }
}

// Usage:
var recorder = new FrameSequenceRecorder(@"C:\MyScreenshots");
recorder.CaptureFrame(screenshot1);
recorder.CaptureFrame(screenshot2);
recorder.CaptureFrame(screenshot3);
recorder.WriteManifest();
```

## Frame Lifecycle

```
1. Load frames.txt
   ?
2. Validate folder exists
   ?
3. For each GUID in frames.txt:
   - Parse GUID
   - Check if {GUID}.jpg exists
   - If exists, add to sequence
   ?
4. GetNextFrame() called
   ?
5. JPG decoded to RGB pixels
   ?
6. Pixels + dimensions stored in C++
   ?
7. GUID returned to C#
   ?
8. Model runner uses GUID to get pixels
   ?
9. DisposeFrame() releases memory
```

## Performance Considerations

### Memory Usage
- Decoded frames are larger than JPG files
- Example: 1920×1080 RGB = **~6MB** vs ~200KB JPG
- Keep limited number of frames loaded simultaneously
- Dispose frames promptly after model inference

### Decode Performance
- JPG decoding happens during `GetNextFrame()`
- Typically ~5-20ms per frame (depends on resolution)
- Consider pre-loading frames in background if needed
- stb_image is optimized but not SIMD-accelerated

## Best Practices

### Testing
- Create multiple frame sequences for different scenarios
- Use comments to document what each sequence tests
- Keep sequences small (10-50 frames) for fast iteration
- Monitor memory usage with decoded frames

### Production Replay
- Archive entire folder (frames.txt + JPGs) together
- Version control frames.txt to track sequence changes
- Use meaningful folder names (e.g., `bug-123-repro`)
- Consider frame budget based on available RAM

### Model Integration
- Frames are RGB uint8 - apply model-specific preprocessing
- Most models need normalization (divide by 255 or mean/std)
- Some models need BGR instead of RGB - convert as needed
- Check if model needs specific dimensions - resize accordingly
