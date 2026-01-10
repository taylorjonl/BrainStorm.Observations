# Migration Guide - Folder-Based Organization

## What Changed?

### Old System (File Prefix)
```
C:\ReferenceScreens\
  ??? splash_morning.jpg
  ??? splash_evening.jpg
  ??? splash_event.jpg
  ??? login_normal.jpg
  ??? login_forgot.jpg
```
? Files needed specific naming pattern: `{screen}_*.jpg`

### New System (Folder-Based) ?
```
C:\ReferenceScreens\
  ??? splash\
  ?   ??? morning.jpg
  ?   ??? evening.jpg
  ?   ??? event.jpg
  ??? login\
      ??? normal.jpg
      ??? forgot.jpg
```
? Any filename works - just put in correct folder!

---

## Benefits of Folder-Based Approach

### ? Cleaner Organization
- Natural grouping by screen type
- Easy to see what's in each category
- No naming conflicts

### ? Simpler Naming
- Use any descriptive names
- No need to remember prefix pattern
- More flexible naming schemes

### ? Easier to Manage
- Drag and drop files into folders
- Clear visual separation
- Easy to add/remove variations

### ? Multi-Format Support
- `.jpg`, `.jpeg`, `.png` all supported
- Mix formats in same folder if needed

---

## Migration Steps

If you have existing references with the old naming pattern:

### Option 1: Create Folders and Move Files

```powershell
# PowerShell commands to migrate
cd C:\ReferenceScreens

# Create folders
mkdir splash
mkdir login

# Move splash files
Move-Item splash_*.jpg splash\
Move-Item splash_*.png splash\

# Move login files
Move-Item login_*.jpg login\
Move-Item login_*.png login\

# Optional: Rename files to remove prefix
cd splash
Get-ChildItem splash_*.* | Rename-Item -NewName {$_.Name -replace '^splash_', ''}

cd ..\login
Get-ChildItem login_*.* | Rename-Item -NewName {$_.Name -replace '^login_', ''}
```

### Option 2: Manual Migration

1. Create folders:
   - `C:\ReferenceScreens\splash\`
   - `C:\ReferenceScreens\login\`

2. Move files:
   - Move all `splash_*.jpg` ? `splash\` folder
   - Move all `login_*.jpg` ? `login\` folder

3. (Optional) Rename files:
   - `splash_morning.jpg` ? `morning.jpg`
   - `splash_evening.jpg` ? `evening.jpg`
   - etc.

---

## Code Changes (None Required!)

The C# API remains **exactly the same**:

```csharp
// Old code - still works!
ScreenClassifier.Train(@"C:\ReferenceScreens");

using var frameSource = new ScreenshotFrameSource(@"C:\GameScreenshots");
var classifier = new ScreenClassifier(frameSource);

using var frame = await frameSource.GetNextFrameAsync();
var result = await classifier.ClassifyAsync(frame);
```

**No code changes needed - just reorganize your files!**

---

## New Workflow Examples

### Adding New Screen Type (Future)

Want to add a new screen type? Just add a new folder:

```cpp
// In ScreenClassifier.cpp, add to screenFolders array:
{"newscreen", ScreenId::NewScreen}
```

```
C:\ReferenceScreens\
  ??? splash\
  ??? login\
  ??? newscreen\  ? New folder
      ??? variation1.jpg
      ??? variation2.jpg
```

### Organizing Variations by Category

You can use descriptive filenames for organization:

```
splash\
  ??? 01_weekday_daytime.jpg
  ??? 02_weekday_nighttime.jpg
  ??? 03_weekend.jpg
  ??? 04_holiday_christmas.jpg
  ??? 05_holiday_halloween.jpg

login\
  ??? state_normal.jpg
  ??? state_maintenance.jpg
  ??? state_forgot_password.jpg
  ??? state_first_time_user.jpg
```

The classifier doesn't care about filenames - just folder!

### Quick Testing Setup

Easy to create test sets:

```
ReferenceScreens_Test\
  ??? splash\
  ?   ??? test_splash.jpg
  ??? login\
      ??? test_login.jpg

ReferenceScreens_Production\
  ??? splash\
  ?   ??? (10 variations)
  ??? login\
      ??? (8 variations)
```

Switch between test and production:
```csharp
#if DEBUG
    ScreenClassifier.Train(@"C:\ReferenceScreens_Test");
#else
    ScreenClassifier.Train(@"C:\ReferenceScreens_Production");
#endif
```

---

## Troubleshooting

### "No valid reference images found"

**Check folder structure:**
```
C:\ReferenceScreens\
  ??? splash\     ? Must exist
  ?   ??? (at least one .jpg/.jpeg/.png)
  ??? login\      ? Must exist
      ??? (at least one .jpg/.jpeg/.png)
```

**Common mistakes:**
- ? Files in root folder (not in subfolders)
- ? Misspelled folder names (`spalsh\`, `logn\`)
- ? Empty folders
- ? Wrong file extensions (.bmp, .gif, .txt)

**Fix:**
```csharp
var splashFolder = @"C:\ReferenceScreens\splash";
var loginFolder = @"C:\ReferenceScreens\login";

if (!Directory.Exists(splashFolder))
    Console.WriteLine($"Missing: {splashFolder}");
if (!Directory.Exists(loginFolder))
    Console.WriteLine($"Missing: {loginFolder}");

var splashImages = Directory.GetFiles(splashFolder, "*.jpg")
    .Concat(Directory.GetFiles(splashFolder, "*.jpeg"))
    .Concat(Directory.GetFiles(splashFolder, "*.png"));
Console.WriteLine($"Splash images: {splashImages.Count()}");

var loginImages = Directory.GetFiles(loginFolder, "*.jpg")
    .Concat(Directory.GetFiles(loginFolder, "*.jpeg"))
    .Concat(Directory.GetFiles(loginFolder, "*.png"));
Console.WriteLine($"Login images: {loginImages.Count()}");
```

---

## Comparison: Old vs New

| Aspect | Old (File Prefix) | New (Folders) |
|--------|------------------|---------------|
| **Organization** | Flat list | Hierarchical |
| **Naming** | Must follow pattern | Any name works |
| **Adding variations** | Must remember prefix | Drop in folder |
| **Visual clarity** | Mixed files | Clear separation |
| **File formats** | .jpg only | .jpg, .jpeg, .png |
| **Scalability** | Gets messy with many files | Stays organized |
| **Ease of use** | ??? | ????? |

---

## Summary

? **Cleaner** - Organized by folders, not prefixes
? **Simpler** - Any filename works
? **Flexible** - Multiple image formats supported
? **Intuitive** - Natural folder structure
? **No code changes** - Same API

Just reorganize your files and you're done! ??
