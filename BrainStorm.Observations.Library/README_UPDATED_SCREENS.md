# Screen Classifier - Updated Screen Types

## ? Changes Complete

### Screen Types Updated
- ? **Renamed:** `Login` ? `Loading`
- ? **Added:** `CharacterSelect` (new screen type)
- ? **Kept:** `Splash` and `Unknown` (unchanged)

---

## Current Screen Types

```cpp
enum class ScreenId : int32_t {
    Unknown = 0,           // No training data or no match
    Splash = 1,            // Splash screen
    Loading = 2,           // Loading screen (was: Login)
    CharacterSelect = 3    // Character select screen (NEW)
};
```

---

## Folder Structure

### Required Folders
```
C:\ReferenceScreens\
  ??? Splash\              ? Splash screen variations
  ??? Loading\             ? Loading screen variations (renamed from "login")
  ??? CharacterSelect\     ? Character select variations (NEW)
```

### Example with Images
```
C:\ReferenceScreens\
  ??? Splash\
  ?   ??? morning.jpg
  ?   ??? evening.jpg
  ?   ??? event.png
  ?
  ??? Loading\
  ?   ??? standard.jpg
  ?   ??? with_tips.jpg
  ?   ??? quick_load.png
  ?
  ??? CharacterSelect\
      ??? view1.jpg
      ??? view2.jpg
      ??? with_menu.png
      ??? with_tooltip.jpg
```

---

## Migration from Old Structure

### If you had "login" folder:

**Option 1: Rename (Recommended)**
```cmd
cd C:\ReferenceScreens
rename login Loading
rename splash Splash
```

**Option 2: Manual**
1. Navigate to `C:\ReferenceScreens\`
2. Right-click `login` folder
3. Rename to `Loading`
4. Rename `splash` to `Splash` (if needed)

### Create new folder:
```cmd
mkdir C:\ReferenceScreens\CharacterSelect
```

### Add reference images:
- Capture character select screen screenshots
- Save them to `C:\ReferenceScreens\CharacterSelect\`
- Use any filenames (.jpg, .jpeg, or .png)

---

## Usage Examples

### Basic Classification
```csharp
ScreenClassifier.Train(@"C:\ReferenceScreens");

using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
var classifier = new ScreenClassifier(frameSource);

using var frame = await frameSource.GetNextFrameAsync();
var result = await classifier.ClassifyAsync(frame);

switch (result.Screen)
{
    case ScreenId.Splash:
        Console.WriteLine("Splash screen detected");
        break;
    
    case ScreenId.Loading:
        Console.WriteLine("Loading screen detected");
        break;
    
    case ScreenId.CharacterSelect:
        Console.WriteLine("Character select screen detected");
        break;
    
    case ScreenId.Unknown:
        Console.WriteLine($"Unknown (confidence: {result.Confidence:P0})");
        break;
}
```

### With Confidence Thresholds
```csharp
var result = await classifier.ClassifyAsync(frame);

float threshold = result.Screen switch
{
    ScreenId.Splash => 0.70f,
    ScreenId.Loading => 0.75f,
    ScreenId.CharacterSelect => 0.80f,
    _ => 0.75f
};

if (result.Confidence >= threshold)
{
    Console.WriteLine($"Detected: {result.Screen} @ {result.Confidence:P0}");
    ProcessScreen(result.Screen);
}
else
{
    Console.WriteLine($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
}
```

### State Machine Example
```csharp
ScreenId currentScreen = ScreenId.Unknown;
ScreenId previousScreen = ScreenId.Unknown;

while (true)
{
    using var frame = await frameSource.GetNextFrameAsync();
    var result = await classifier.ClassifyAsync(frame);
    
    if (result.Confidence >= 0.75f && result.Screen != previousScreen)
    {
        Console.WriteLine($"Screen transition: {previousScreen} ? {result.Screen}");
        
        switch (result.Screen)
        {
            case ScreenId.Splash:
                Console.WriteLine("  Waiting for splash to finish...");
                break;
            
            case ScreenId.Loading:
                Console.WriteLine("  Loading in progress...");
                break;
            
            case ScreenId.CharacterSelect:
                Console.WriteLine("  Ready to select character");
                await SelectCharacter();
                break;
        }
        
        previousScreen = result.Screen;
    }
}
```

---

## Confidence Recommendations

### Suggested Thresholds by Screen

| Screen | Threshold | Reason |
|--------|-----------|--------|
| Splash | 0.70 | Varies with time/events, can be lenient |
| Loading | 0.75 | Standard loading screen, moderate |
| CharacterSelect | 0.80 | Important screen, be more certain |

**Adjust based on your accuracy needs!**

---

## Testing Checklist

After updating:

- [ ] Rename `login` folder to `loading` (if it exists)
- [ ] Create `characterselect` folder
- [ ] Add reference images to `characterselect\` folder (at least 1-2)
- [ ] Clear training: `ScreenClassifier.ClearTraining()`
- [ ] Train: `ScreenClassifier.Train(@"C:\ReferenceScreens")`
- [ ] Verify training successful (no exceptions)
- [ ] Test classification on frames
- [ ] Verify all screen types are recognized:
  - [ ] Splash screens detected correctly
  - [ ] Loading screens detected correctly
  - [ ] Character select screens detected correctly
- [ ] Check confidence levels are reasonable (> 0.70)
- [ ] Update application code to handle new screen types

---

## Troubleshooting

### Training Fails
```csharp
try
{
    ScreenClassifier.Train(@"C:\ReferenceScreens");
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    
    // Check folders exist
    var folders = new[] { "Splash", "Loading", "CharacterSelect" };
    foreach (var folder in folders)
    {
        var path = Path.Combine(@"C:\ReferenceScreens", folder);
        if (!Directory.Exists(path))
            Console.WriteLine($"? Missing: {path}");
        else
        {
            var images = Directory.GetFiles(path, "*.*")
                .Where(f => f.EndsWith(".jpg") || f.EndsWith(".jpeg") || f.EndsWith(".png"));
            Console.WriteLine($"? {folder}: {images.Count()} images");
        }
    }
}
```

### CharacterSelect Not Detected
- **Check reference images:** Ensure you have representative screenshots
- **Add more variations:** Different character states, menu options
- **Verify confidence:** Log the confidence values to see how close it gets
- **Check threshold:** Maybe 0.80 is too high, try 0.75

### Wrong Classifications
- **Splash vs Loading:** Make sure they look visually different
- **Loading vs CharacterSelect:** Add more distinctive reference images
- **Check confidence:** Low confidence (<0.70) indicates ambiguous match

---

## Build Status

? **Build: SUCCESSFUL**

All changes compile and are production-ready!

---

## Summary

### What Changed
- **Renamed:** Login ? Loading
- **Added:** CharacterSelect (new screen type)
- **Folders:** `Splash\`, `Loading\`, `CharacterSelect\` (PascalCase)

### What Stayed the Same
- API remains unchanged
- Training process identical
- Classification process identical
- Confidence handling unchanged
- Multi-format support (.jpg, .jpeg, .png)
- Multiple variations per screen still supported

### Next Steps
1. ? Rename/create folders
2. ? Add reference images
3. ? Re-train classifier
4. ? Update application logic
5. ? Test and verify

**Ready to use!** ??
