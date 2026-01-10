# Screen Classifier Usage Guide

## Overview
The `ScreenClassifier` uses perceptual hashing (pHash) to identify which screen is currently displayed in a frame. It compares frame images against trained reference images and **supports multiple variations per screen type**.

## Training Phase

### 1. Prepare Reference Images
Create a folder with subfolders for each screen type. **You can provide multiple variations per screen:**

```
C:\ReferenceScreens\
  ??? Splash\
  ?   ??? morning.jpg          (Morning splash screen)
  ?   ??? evening.jpg          (Evening splash screen)  
  ?   ??? special_event.png    (Special event splash)
  ?   ??? weekend.jpg          (Weekend variation)
  ??? Loading\
  ?   ??? standard.jpg         (Standard loading screen)
  ?   ??? with_tips.jpg        (Loading screen with tips)
  ?   ??? quick_load.png       (Quick load variation)
  ??? CharacterSelect\
      ??? view1.jpg            (Character select view 1)
      ??? view2.jpg            (Character select view 2)
      ??? with_tooltip.png     (With tooltip visible)
```

**Important Notes:**
- Create subfolders: `Splash\`, `Loading\`, and `CharacterSelect\`
- Put all splash screen variations in the `Splash\` folder
- Put all loading screen variations in the `Loading\` folder
- Put all character select variations in the `CharacterSelect\` folder
- Supported formats: `.jpg`, `.jpeg`, `.png`
- Filenames don't matter - use any descriptive names you want
- Images can be any resolution (they will be normalized during processing)
- Use clear, representative screenshots without overlays or popups
- The classifier will match against **all images** in each folder and pick the best match

### 2. Train the Classifier (C#)

```csharp
// Train once at application startup - loads ALL images from subfolders
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

This computes perceptual hashes for **each image** in the `Splash\`, `Loading\`, and `CharacterSelect\` folders and stores them in memory.

## Classification Phase

### 3. Create Classifier Instance

```csharp
using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
var classifier = new ScreenClassifier(frameSource);
```

**Note:** The `ScreenClassifier` needs access to the frame source to retrieve frame data.

### 4. Classify Frames

```csharp
using var frame = await frameSource.GetNextFrameAsync();
var result = await classifier.ClassifyAsync(frame);

Console.WriteLine($"Screen: {result.Screen}");
Console.WriteLine($"Confidence: {result.Confidence:F2}");
```

### Example Output
```
Screen: Splash
Confidence: 0.95

Screen: Login
Confidence: 0.87

Screen: Unknown
Confidence: 0.32
```

## Understanding Results

### Screen IDs
- `Unknown = 0` - No training data available (only returned if referenceHashes is empty)
- `Splash = 1` - Best match was a splash screen reference
- `Loading = 2` - Best match was a loading screen reference
- `CharacterSelect = 3` - Best match was a character select screen reference

### Confidence Score
- Range: 0.0 to 1.0
- **> 0.90** - Very high confidence, almost certain match
- **0.75 - 0.90** - High confidence, likely correct
- **0.50 - 0.75** - Medium confidence, possible match
- **< 0.50** - Low confidence, uncertain match

**Important:** The classifier **always returns the best match** it found along with the confidence score. **You decide** in your C# code whether to trust the result based on the confidence level.

The confidence is based on Hamming distance between perceptual hashes:
- Identical images: 1.0
- Very similar images: 0.9+
- Somewhat similar: 0.75-0.9
- Different images: < 0.75

### Handling Confidence in Your Code

```csharp
var result = await classifier.ClassifyAsync(frame;

// Simple threshold approach
const float MIN_CONFIDENCE = 0.75f;
if (result.Confidence >= MIN_CONFIDENCE)
{
    // Trust the result
    ProcessScreen(result.Screen);
}
else
{
    // Low confidence - handle as needed
    Console.WriteLine($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
    HandleLowConfidence();
}
```

See **CONFIDENCE_PATTERNS.md** for more advanced strategies!

### Multiple Variations Per Screen
When you provide multiple reference images per screen type:
- The classifier computes distance to **all images** in each screen's folder
- Uses the **best match** (minimum distance) for each screen type
- Returns the screen type with the overall best match

**Example:**
```
Frame compared against references:
  Images in splash\ folder:
    - morning.jpg:        distance=8  ? confidence=0.88 ? Best splash match
    - evening.jpg:        distance=12 ? confidence=0.81
    - special_event.jpg:  distance=15 ? confidence=0.77
  
  Images in login\ folder:
    - normal.jpg:         distance=20 ? confidence=0.69
    - forgot_password.jpg:distance=18 ? confidence=0.72 ? Best login match

Result: Splash @ 0.88 (splash folder had better match than login)
```

## Complete Example

```csharp
using System;
using System.Threading.Tasks;
using BrainStorm.Observations;

class Program
{
    static async Task Main(string[] args)
    {
        // Step 1: Train classifier with reference images
        Console.WriteLine("Training classifier...");
        ScreenClassifier.Train(@"C:\ReferenceScreens");
        Console.WriteLine("Training complete!");

        // Step 2: Process game screenshots
        using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
        var classifier = new ScreenClassifier(frameSource);

        // Step 3: Classify each frame
        while (true)
        {
            try
            {
                using var frame = await frameSource.GetNextFrameAsync();
                var result = await classifier.ClassifyAsync(frame);

                Console.WriteLine($"Frame {frame.Id}:");
                Console.WriteLine($"  Screen: {result.Screen}");
                Console.WriteLine($"  Confidence: {result.Confidence:P0}");
                Console.WriteLine();
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("no longer available"))
            {
                // End of frames
                break;
            }
        }

        Console.WriteLine("Classification complete!");
    }
}
```

## Tips for Best Results

### 1. Choose Good Reference Images
- Capture references during stable moments (no animations)
- Avoid blur or motion artifacts
- Ensure UI elements are fully loaded
- No popups or overlays visible

### 2. Consistent Game Settings
- Use same resolution for references and test frames
- Same graphics settings (UI scale, quality)
- Same aspect ratio

### 3. Multiple References Per Screen (Easy with Folders!)
Simply add more images to the appropriate folder:
```
splash\
  ??? variation_1.jpg
  ??? variation_2.jpg
  ??? variation_3.jpg  ? Just add more files!
  ??? variation_4.png
```
- Covers different times of day (day/night)
- Covers different UI states (normal/special events)
- Covers different seasonal themes
- Better accuracy across all scenarios

### 4. Re-train When Needed
Re-train if:
- Game UI changes (patches/updates)
- You want to recognize new screens
- Accuracy drops significantly

```csharp
// Clear old training data
ScreenClassifier.ClearTraining();

// Add new images to splash\ or login\ folders, then re-train
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

## How Perceptual Hashing Works

1. **Grayscale Conversion** - Removes color information
2. **Resize to 32x32** - Normalizes size
3. **DCT (Discrete Cosine Transform)** - Extracts frequency patterns
4. **Hash Generation** - Creates 64-bit fingerprint from low frequencies
5. **Comparison** - Measures Hamming distance between hashes

This approach is:
- ? Resistant to minor changes (compression, scaling, slight color shifts)
- ? Fast (milliseconds per frame)
- ? Low memory (just 64 bits per reference)
- ? Not rotation/crop tolerant
- ? May struggle with very similar screens

## Troubleshooting

### "No valid reference images found"
- Check folder path exists: `C:\ReferenceScreens\`
- Ensure subfolders exist: `Splash\`, `Loading\`, and `CharacterSelect\`
- Verify folders contain image files (.jpg, .jpeg, or .png)
- Check file extensions are correct (not .txt renamed to .jpg)

### Low Confidence Scores
- Reference image doesn't match test frames well
- Different resolutions between reference and test
- UI elements changed (game update)
- Try capturing new reference images

### Wrong Classification
- Multiple screens look too similar
- Need more distinctive reference images
- Consider using multiple references per screen type
- Adjust confidence thresholds in your application logic

### High Memory Usage
- Each loaded frame stays in C++ memory until disposed
- Always dispose frames promptly:
  ```csharp
  using var frame = await frameSource.GetNextFrameAsync();
  // ... use frame ...
  // Automatically disposed here
  ```

## API Reference

### Static Methods

```csharp
// Train classifier with reference images
void ScreenClassifier.Train(string referenceFolder)

// Clear all trained data
void ScreenClassifier.ClearTraining()
```

### Instance Methods

```csharp
// Create classifier for a frame source
var classifier = new ScreenClassifier(ScreenshotFrameSource frameSource)

// Classify a frame
ValueTask<ScreenClassifierResult> ClassifyAsync(IFrame frame, CancellationToken cancellationToken = default)
```

### Result Types

```csharp
public enum ScreenId
{
    Unknown = 0,
    Splash = 1,
    Login = 2
}

public sealed record ScreenClassifierResult(ScreenId Screen, float Confidence);
