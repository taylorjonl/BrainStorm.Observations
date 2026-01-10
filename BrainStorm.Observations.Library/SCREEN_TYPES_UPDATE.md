# Screen Types Update - Migration Guide

## Changes Made

### Screen Types
- ? **Renamed:** `Login` ? `Loading`
- ? **Added:** `CharacterSelect` (new screen type)

### Updated Enums

**C++ (FrameSourceAPI.h):**
```cpp
enum class ScreenId : int32_t {
    Unknown = 0,
    Splash = 1,
    Loading = 2,           // Was: Login
    CharacterSelect = 3    // NEW
};
```

**C# (CSharpExample.cs):**
```csharp
public enum ScreenId
{
    Unknown = 0,
    Splash = 1,
    Loading = 2,           // Was: Login
    CharacterSelect = 3    // NEW
}
```

---

## Folder Structure Changes

### Old Structure
```
C:\ReferenceScreens\
  ??? splash\
  ?   ??? (images)
  ??? login\              ? Old name
      ??? (images)
```

### New Structure
```
C:\ReferenceScreens\
  ??? Splash\             ? PascalCase
  ?   ??? (images)
  ??? Loading\            ? Renamed from "login", PascalCase
  ?   ??? (images)
  ??? CharacterSelect\    ? NEW folder, PascalCase
      ??? (images)
```

---

## Migration Steps

### Step 1: Rename Existing Folder

**Windows Command Prompt:**
```cmd
cd C:\ReferenceScreens
rename login Loading
rename splash Splash
```

**PowerShell:**
```powershell
cd C:\ReferenceScreens
Rename-Item -Path "login" -NewName "Loading"
Rename-Item -Path "splash" -NewName "Splash"
```

**Manual:**
- Navigate to `C:\ReferenceScreens\`
- Right-click `login` folder ? Rename to `Loading`
- Right-click `splash` folder ? Rename to `Splash` (if lowercase)

### Step 2: Create New Folder

```cmd
mkdir C:\ReferenceScreens\CharacterSelect
```

### Step 3: Add Reference Images

Add character select screen variations to the new folder:
```
C:\ReferenceScreens\CharacterSelect\
  ??? character1.jpg
  ??? character2.jpg
  ??? character3.png
  ??? (add more variations as needed)
```

### Step 4: Re-train Classifier

```csharp
// Clear old training data
ScreenClassifier.ClearTraining();

// Train with new structure (automatically finds all 3 folders)
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

---

## Code Updates Needed

### ? No Breaking Changes!

The C# API remains the same - just update your handling logic:

**Before:**
```csharp
var result = await classifier.ClassifyAsync(frame);

switch (result.Screen)
{
    case ScreenId.Splash:
        HandleSplash();
        break;
    case ScreenId.Login:    // Old name
        HandleLogin();
        break;
}
```

**After:**
```csharp
var result = await classifier.ClassifyAsync(frame);

switch (result.Screen)
{
    case ScreenId.Splash:
        HandleSplash();
        break;
    case ScreenId.Loading:  // New name
        HandleLoading();
        break;
    case ScreenId.CharacterSelect:  // NEW
        HandleCharacterSelect();
        break;
}
```

---

## Updated Folder Summary

| Screen Type | Folder Name | Description |
|-------------|-------------|-------------|
| Splash | `Splash\` | Splash screen variations |
| Loading | `Loading\` | Loading screen variations (was "login") |
| CharacterSelect | `CharacterSelect\` | Character selection screen variations (new) |

---

## Example: Complete Setup

```
C:\ReferenceScreens\
  ??? Splash\
  ?   ??? morning.jpg
  ?   ??? evening.jpg
  ?   ??? weekend.png
  ?
  ??? Loading\
  ?   ??? standard.jpg
  ?   ??? with_tips.jpg
  ?   ??? quick_load.png
  ?
  ??? CharacterSelect\
      ??? view1.jpg
      ??? view2.jpg
      ??? view3.png
      ??? with_tooltip.jpg
```

---

## Testing Checklist

After migration:

- [ ] Rename `login` folder to `loading`
- [ ] Create `characterselect` folder
- [ ] Add reference images to `characterselect\` folder
- [ ] Call `ScreenClassifier.ClearTraining()`
- [ ] Call `ScreenClassifier.Train(@"C:\ReferenceScreens")`
- [ ] Verify no exceptions thrown
- [ ] Test classification on frames
- [ ] Verify all three screen types are recognized
- [ ] Update application code to handle new screen types

---

## Confidence Thresholds (Optional)

You may want different thresholds for the new screen:

```csharp
float threshold = result.Screen switch
{
    ScreenId.Splash => 0.70f,
    ScreenId.Loading => 0.75f,
    ScreenId.CharacterSelect => 0.80f,  // NEW - adjust as needed
    _ => 0.75f
};

if (result.Confidence >= threshold)
{
    ProcessScreen(result.Screen);
}
```

---

## Summary

? **Login ? Loading** (renamed)
? **CharacterSelect** (added)
? **Build successful**
? **API unchanged** (just enum values)
? **Folder structure updated**

**Next steps:**
1. Rename `login` folder to `loading`
2. Create `characterselect` folder with reference images
3. Re-train classifier
4. Update your application logic to handle new screen types
