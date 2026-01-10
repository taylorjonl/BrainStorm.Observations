# Folder Naming - PascalCase Convention

## ? Updated to PascalCase

All folder names now use PascalCase convention for consistency with C# naming standards.

---

## Folder Names

### Current Structure (PascalCase)
```
C:\ReferenceScreens\
  ??? Splash\              ? PascalCase
  ??? Loading\             ? PascalCase
  ??? CharacterSelect\     ? PascalCase
```

### Previous Structure (lowercase)
```
C:\ReferenceScreens\
  ??? splash\              ? Old
  ??? loading\             ? Old
  ??? characterselect\     ? Old
```

---

## Why PascalCase?

**Consistency with C#:**
- Matches C# type naming conventions
- Aligns with `ScreenId` enum values
- More readable and professional

**Example Alignment:**
```csharp
enum ScreenId {
    Splash,           // Folder: Splash\
    Loading,          // Folder: Loading\
    CharacterSelect   // Folder: CharacterSelect\
}
```

---

## Migration

### If You Have Existing Folders (lowercase)

**Windows Command Prompt:**
```cmd
cd C:\ReferenceScreens
rename splash Splash
rename loading Loading
rename characterselect CharacterSelect
```

**PowerShell:**
```powershell
cd C:\ReferenceScreens
Rename-Item "splash" "Splash"
Rename-Item "loading" "Loading"
Rename-Item "characterselect" "CharacterSelect"
```

**Manual:**
1. Navigate to `C:\ReferenceScreens\`
2. Rename each folder:
   - `splash` ? `Splash`
   - `loading` ? `Loading`
   - `characterselect` ? `CharacterSelect`

### Re-train After Renaming

```csharp
ScreenClassifier.ClearTraining();
ScreenClassifier.Train(@"C:\ReferenceScreens");
```

---

## Code Changes

### C++ (ScreenClassifier.cpp)

**Before:**
```cpp
const std::array<std::pair<std::string, ScreenId>, 3> screenFolders = {{
    {"splash", ScreenId::Splash},
    {"loading", ScreenId::Loading},
    {"characterselect", ScreenId::CharacterSelect}
}};
```

**After:**
```cpp
const std::array<std::pair<std::string, ScreenId>, 3> screenFolders = {{
    {"Splash", ScreenId::Splash},
    {"Loading", ScreenId::Loading},
    {"CharacterSelect", ScreenId::CharacterSelect}
}};
```

---

## Complete Example

```
C:\ReferenceScreens\
  ?
  ??? Splash\                    ? PascalCase
  ?   ??? morning.jpg
  ?   ??? evening.jpg
  ?   ??? event.png
  ?
  ??? Loading\                   ? PascalCase
  ?   ??? standard.jpg
  ?   ??? with_tips.jpg
  ?   ??? quick_load.png
  ?
  ??? CharacterSelect\           ? PascalCase
      ??? view1.jpg
      ??? view2.jpg
      ??? with_tooltip.png
```

---

## Troubleshooting

### Case Sensitivity

**Windows:** Folder names are case-insensitive
- `Splash\` and `splash\` refer to the same folder
- However, use PascalCase for consistency

**Linux/Mac:** Folder names are case-sensitive
- Must use exact case: `Splash\` not `splash\`
- Critical if deploying cross-platform

### Checking Your Folders

```csharp
var expectedFolders = new[] { "Splash", "Loading", "CharacterSelect" };
var basePath = @"C:\ReferenceScreens";

foreach (var folder in expectedFolders)
{
    var path = Path.Combine(basePath, folder);
    if (Directory.Exists(path))
    {
        var count = Directory.GetFiles(path, "*.*")
            .Count(f => f.EndsWith(".jpg") || f.EndsWith(".jpeg") || f.EndsWith(".png"));
        Console.WriteLine($"? {folder}: {count} images");
    }
    else
    {
        Console.WriteLine($"? Missing: {path}");
    }
}
```

---

## Benefits

1. **Consistency** - Matches C# conventions
2. **Readability** - Clear visual separation
3. **Professional** - Standard naming pattern
4. **Maintainable** - Easy to understand structure

---

## Summary

? **Folder names now use PascalCase**
? **Matches C# enum values**
? **Build successful**
? **All documentation updated**

**Next steps:**
1. Rename existing folders to PascalCase
2. Re-train classifier
3. Verify training successful

---

## Quick Reference

| Screen Type | Folder Name | C# Enum Value |
|-------------|-------------|---------------|
| Splash | `Splash\` | `ScreenId.Splash` |
| Loading | `Loading\` | `ScreenId.Loading` |
| Character Select | `CharacterSelect\` | `ScreenId.CharacterSelect` |
