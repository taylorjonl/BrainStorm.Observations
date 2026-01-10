# Screen Classifier Quick Reference

## Setup (One-time)

### 1. Prepare Reference Images
```
C:\ReferenceScreens\
  ??? Splash\
  ?   ??? variation_1.jpg
  ?   ??? variation_2.jpg
  ?   ??? variation_3.png
  ??? Loading\
  ?   ??? standard.jpg
  ?   ??? with_tips.jpg
  ??? CharacterSelect\
      ??? view1.jpg
      ??? view2.png
```

**Folder Structure:**
- Create `Splash\` subfolder for all splash screen variations
- Create `Loading\` subfolder for all loading screen variations
- Create `CharacterSelect\` subfolder for all character select variations
- Supported formats: `.jpg`, `.jpeg`, `.png`
- Filenames don't matter

### 2. Train Classifier
```csharp
// Loads ALL images from Splash\, Loading\, and CharacterSelect\ folders
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

## Usage

### Basic Classification
```csharp
using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
var classifier = new ScreenClassifier(frameSource);

using var frame = await frameSource.GetNextFrameAsync();
var result = await classifier.ClassifyAsync(frame);

Console.WriteLine($"{result.Screen} @ {result.Confidence:P0}");
```

### Process All Frames
```csharp
while (true)
{
    try
    {
        using var frame = await frameSource.GetNextFrameAsync();
        var result = await classifier.ClassifyAsync(frame);
        
        // Your logic here
    }
    catch (InvalidOperationException) 
    { 
        break; // No more frames
    }
}
```

### Check Confidence
```csharp
var result = await classifier.ClassifyAsync(frame);

// You control what confidence level to trust
const float MIN_CONFIDENCE = 0.75f;

if (result.Confidence >= MIN_CONFIDENCE)
{
    // Trust this result
    ProcessScreen(result.Screen);
}
else
{
    // Low confidence - handle as needed
    Console.WriteLine($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
}
```

### Tiered Confidence Handling
```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.90f)
{
    // Very high confidence - automate
    AutomateScreen(result.Screen);
}
else if (result.Confidence >= 0.75f)
{
    // Medium confidence - proceed with caution
    ProcessScreen(result.Screen);
}
else
{
    // Low confidence - manual verification or skip
    RequestManualVerification(result.Screen, result.Confidence);
}
```

### Per-Screen Thresholds
```csharp
var result = await classifier.ClassifyAsync(frame);

float threshold = result.Screen switch
{
    ScreenId.Splash => 0.70f,           // Splash can be more lenient
    ScreenId.Loading => 0.75f,          // Standard threshold
    ScreenId.CharacterSelect => 0.80f,  // Character select more strict
    _ => 0.75f
};

if (result.Confidence >= threshold)
{
    ProcessScreen(result.Screen);
}
```

**See CONFIDENCE_PATTERNS.md for more advanced strategies!**

## Result Types

### ScreenId Enum
```csharp
ScreenId.Unknown         // No training data (only if empty)
ScreenId.Splash          // Best match was splash reference
ScreenId.Loading         // Best match was loading reference
ScreenId.CharacterSelect // Best match was character select reference
```

### Confidence Score
- **0.90 - 1.00**: Very high confidence
- **0.75 - 0.90**: High confidence (recommended minimum for automation)
- **0.50 - 0.75**: Medium confidence (be cautious)
- **0.00 - 0.50**: Low confidence (likely incorrect)

**Important:** The classifier **always returns its best match** along with confidence. You control the threshold in your C# code!

### Example: Confidence-Based Logic
```csharp
var result = await classifier.ClassifyAsync(frame);

// You decide what to trust
if (result.Confidence >= 0.75f)
{
    ProcessScreen(result.Screen);
}
else
{
    Console.WriteLine($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
    HandleLowConfidence();
}
```

## Common Patterns

### State Machine
```csharp
ScreenId current = ScreenId.Unknown;
ScreenId previous = ScreenId.Unknown;

foreach (var result in ClassifyAllFrames())
{
    if (result.Screen != previous && result.Confidence > 0.8f)
    {
        Console.WriteLine($"Transitioned: {previous} ? {result.Screen}");
        HandleStateChange(result.Screen);
        previous = result.Screen;
    }
}
```

### Filter by Screen
```csharp
var loginFrames = new List<IFrame>();

while (true)
{
    try
    {
        var frame = await frameSource.GetNextFrameAsync();
        var result = await classifier.ClassifyAsync(frame);
        
        if (result.Screen == ScreenId.Login && result.Confidence > 0.85f)
        {
            loginFrames.Add(frame);
        }
        else
        {
            frame.Dispose();
        }
    }
    catch (InvalidOperationException) { break; }
}
```

### Statistics Collection
```csharp
var stats = new Dictionary<ScreenId, int>();

foreach (var result in ClassifyAllFrames())
{
    if (!stats.ContainsKey(result.Screen))
        stats[result.Screen] = 0;
    stats[result.Screen]++;
}

foreach (var kvp in stats)
{
    Console.WriteLine($"{kvp.Key}: {kvp.Value} frames");
}
```

## Maintenance

### Re-train (Game Updates)
```csharp
// Clear old training
ScreenClassifier.ClearTraining();

// Train with new references
ScreenClassifier.Train(@"C:\UpdatedReferences");
```

### Diagnose Low Accuracy
```csharp
var lowConfidence = results.Where(r => r.Confidence < 0.75f);

if (lowConfidence.Any())
{
    Console.WriteLine("Low confidence results detected:");
    Console.WriteLine("Consider:");
    Console.WriteLine("- Capturing new reference images");
    Console.WriteLine("- Checking for game UI changes");
    Console.WriteLine("- Verifying reference image quality");
}
```

## Error Handling

### Training Errors
```csharp
try
{
    ScreenClassifier.Train(@"C:\References");
}
catch (InvalidOperationException ex)
{
    // Folder doesn't exist or no valid references found
    Console.WriteLine($"Training failed: {ex.Message}");
}
```

### Classification Errors
```csharp
try
{
    var result = await classifier.ClassifyAsync(frame);
}
catch (ArgumentNullException)
{
    // Frame was null
}
catch (InvalidOperationException)
{
    // Frame not found in source or other internal error
}
```

## Tips

? **DO:**
- Train once at startup
- Use reference images from stable UI moments
- Check confidence before making decisions
- Dispose frames promptly

? **DON'T:**
- Train inside hot loops (performance hit)
- Trust low confidence results (<0.75)
- Use blurry or partial reference images
- Keep frames loaded longer than needed

## Performance

| Operation | Time | Memory |
|-----------|------|--------|
| Training (per image) | 10-50 ms | 16 bytes |
| Classification | 5-10 ms | Temporary only |
| Reference storage | N/A | 16 bytes per screen |

## Next Steps

1. **Test with your data**: Capture reference images and test screenshots
2. **Tune thresholds**: Adjust confidence thresholds based on your accuracy needs
3. **Monitor accuracy**: Log misclassifications to identify problem cases
4. **Iterate references**: Update reference images if accuracy drops
