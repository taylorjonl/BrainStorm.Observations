# Screen Classifier - Updated Quick Start

## ?? What's New

? **Multiple variations per screen** - Add as many reference images as you need
? **Folder-based organization** - Clean structure with splash/ and login/ folders
? **Confidence threshold (0.75)** - Automatic filtering of low-confidence matches
? No more 53% false positives!

---

## ?? Setup Reference Folder

```
C:\ReferenceScreens\
  ??? Splash\
  ?   ??? morning.jpg
  ?   ??? evening.jpg
  ?   ??? special_event.jpg
  ?   ??? weekend.png
  ??? Loading\
  ?   ??? standard.jpg
  ?   ??? with_tips.jpg
  ?   ??? quick_load.png
  ??? CharacterSelect\
      ??? view1.jpg
      ??? view2.jpg
      ??? with_tooltip.png
```

**Folder Structure:**
- Create `Splash\` subfolder for all splash screen variations
- Create `Loading\` subfolder for all loading screen variations
- Create `CharacterSelect\` subfolder for all character select screen variations
- Put any number of images in each folder
- Supported formats: `.jpg`, `.jpeg`, `.png`
- Filenames don't matter - all images in folder are loaded

---

## ?? Code Example

```csharp
using BrainStorm.Observations;

// 1. Train with all variations (automatically loads all images from subfolders)
ScreenClassifier.Train(@"C:\ReferenceScreens");

// 2. Setup
using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
var classifier = new ScreenClassifier(frameSource);

// 3. Classify frames
while (true)
{
    try
    {
        using var frame = await frameSource.GetNextFrameAsync();
        var result = await classifier.ClassifyAsync(frame);
        
        // You control confidence threshold
        if (result.Confidence >= 0.75f)
        {
            Console.WriteLine($"? {result.Screen} (conf: {result.Confidence:P0})");
        }
        else
        {
            Console.WriteLine($"? {result.Screen}? (conf: {result.Confidence:P0})");
        }
    }
    catch (InvalidOperationException) { break; }
}
```

---

## ?? Understanding Results

### Confidence Values

| Confidence | Interpretation | Recommendation |
|------------|----------------|----------------|
| 0.90 - 1.00 | Very High | Automate with confidence |
| 0.75 - 0.89 | High | Generally safe to trust |
| 0.50 - 0.74 | Medium | Be cautious, log for review |
| 0.00 - 0.49 | Low | Likely incorrect |

**Key Point:** Classifier **always returns best match + confidence**. You control the threshold!

### Example: Simple Threshold

```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.75f)
{
    // Trust this
    Console.WriteLine($"? {result.Screen} (conf: {result.Confidence:P0})");
    ProcessScreen(result.Screen);
}
else
{
    // Don't trust - too uncertain
    Console.WriteLine($"? {result.Screen}? (conf: {result.Confidence:P0})");
    HandleLowConfidence();
}
```

**See CONFIDENCE_PATTERNS.md for advanced confidence handling strategies!**

---

## ?? How Multiple Variations Work

```
Your Frame: splash_screen_at_2pm.jpg
                    ?
Compare against ALL images in splash\ folder:
  - morning.jpg:        distance=8  ? confidence=0.88 ? Best!
  - evening.jpg:        distance=12 ? confidence=0.81
  - special_event.jpg:  distance=15 ? confidence=0.77

Compare against ALL images in login\ folder:
  - normal.jpg:         distance=25 ? confidence=0.61 ? Best
  - forgot_password.jpg:distance=28 ? confidence=0.56

Best overall: Splash @ 0.88 ?
```

**Classifier picks the best match across ALL variations automatically!**

---

## ?? Common Tasks

### Add More Variations
Just drop files in the appropriate folder:
```
C:\ReferenceScreens\splash\
  ??? morning.jpg        (Existing)
  ??? evening.jpg        (Existing)
  ??? new_variation.png  ? Add this file (any name works!)
```
Then re-train:
```csharp
ScreenClassifier.ClearTraining();
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

### Organize by Scenario (Optional)
You can use descriptive filenames for your own reference:
```
splash\
  ??? 01_weekday_morning.jpg
  ??? 02_weekday_evening.jpg
  ??? 03_weekend.jpg
  ??? 04_holiday_special.jpg

login\
  ??? state_normal.jpg
  ??? state_forgot_password.jpg
  ??? state_maintenance_mode.jpg
```
The classifier doesn't care about filenames - just folder location!

### Check Why Something Was Unknown
```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Screen == ScreenId.Unknown)
{
    if (result.Confidence >= 0.70f)
    {
        // Close to threshold - might need new variation
        Console.WriteLine("?? Near-miss - consider adding reference");
    }
    else
    {
        // Truly unknown screen
        Console.WriteLine("? Completely different screen");
    }
}
```

### Filter by Confidence
```csharp
var result = await classifier.ClassifyAsync(frame);

// Threshold already applied, but can be stricter
if (result.Screen != ScreenId.Unknown && result.Confidence > 0.90f)
{
    // Extra high confidence for critical operations
    PerformImportantAction();
}
```

---

## ? Performance

| Metric | Value |
|--------|-------|
| Training | ~20ms per variation |
| Classification | ~5-10ms per frame |
| Memory | ~16 bytes per variation |

**Example:** 10 variations = ~200ms training, 80 bytes memory

---

## ?? Troubleshooting

### Problem: Many frames classified as Unknown

**Possible causes:**
1. Reference images don't match actual game screens
2. Game UI changed (update/patch)
3. Need more variations to cover cases

**Solution:**
- Capture new reference screenshots
- Add more variations for different states
- Check confidence values in Unknown results

### Problem: Training fails

**Check:**
```csharp
try
{
    ScreenClassifier.Train(@"C:\ReferenceScreens");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    // Check: 
    // - C:\ReferenceScreens\ folder exists
    // - C:\ReferenceScreens\splash\ subfolder exists with images
    // - C:\ReferenceScreens\login\ subfolder exists with images
}
```

### Problem: Wrong classifications

**Debug:**
```csharp
// Log all results
var result = await classifier.ClassifyAsync(frame);
Console.WriteLine($"Frame: {frame.Id}");
Console.WriteLine($"  Screen: {result.Screen}");
Console.WriteLine($"  Confidence: {result.Confidence:F4}");

// If confidence is borderline (0.75-0.78), might need better references
```

---

## ?? More Information

- **SCREEN_CLASSIFIER_GUIDE.md** - Full detailed guide
- **UPDATES_MULTI_VARIATION.md** - Technical details on changes
- **QUICK_REFERENCE.md** - Complete API reference
- **ScreenClassifierExamples.cs** - Code examples

---

## ?? Ready to Use!

1. ? Create folder structure: `C:\ReferenceScreens\splash\` and `C:\ReferenceScreens\login\`
2. ? Add reference images to each folder (any names, .jpg/.jpeg/.png)
3. ? Train: `ScreenClassifier.Train(@"C:\ReferenceScreens")`
4. ? Classify: `await classifier.ClassifyAsync(frame)`
5. ? Check result (Unknown if confidence < 0.75)

**That's it!** The classifier handles the rest automatically. ??
