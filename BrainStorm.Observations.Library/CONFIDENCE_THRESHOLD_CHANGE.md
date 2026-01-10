# Confidence Threshold Change - Summary

## What Changed

### Before (Automatic Threshold)
```cpp
// C++ automatically returned Unknown for confidence < 0.75
if (confidence < MinimumConfidenceThreshold) {
    *outScreenId = ScreenId::Unknown;
    *outConfidence = confidence;
} else {
    *outScreenId = bestMatch;
    *outConfidence = confidence;
}
```

? **Problem:** Inflexible - couldn't get best guess for low confidence cases
? **Problem:** Couldn't implement custom failover logic
? **Problem:** One-size-fits-all threshold doesn't work for all scenarios

### After (User-Controlled Threshold) ?
```cpp
// C++ always returns best match + confidence
*outScreenId = bestMatch;
*outConfidence = confidence;
```

? **Benefit:** Always get best match, even if confidence is low
? **Benefit:** Implement any threshold strategy in C# code
? **Benefit:** Different thresholds for different screens
? **Benefit:** Advanced strategies like consensus, retry, failover

---

## How to Use

### C# Code Examples

#### Basic Threshold (Simple)
```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.75f)
{
    ProcessScreen(result.Screen);
}
else
{
    // Low confidence - you decide what to do
    HandleUncertain(result.Screen, result.Confidence);
}
```

#### Per-Screen Thresholds
```csharp
float threshold = result.Screen switch
{
    ScreenId.Splash => 0.70f,  // More lenient
    ScreenId.Login => 0.85f,   // More strict
    _ => 0.75f
};

if (result.Confidence >= threshold)
{
    ProcessScreen(result.Screen);
}
```

#### Failover Logic
```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.85f)
{
    // High confidence - trust it
    return result.Screen;
}
else if (result.Confidence >= 0.60f)
{
    // Medium confidence - verify with other method
    if (ConfirmWithUIElementCheck(result.Screen))
        return result.Screen;
}

// Fall back to best guess
return result.Screen; // Still have the best match!
```

---

## Benefits of User-Controlled Thresholds

### 1. Maximum Flexibility
```csharp
// Can implement any strategy:
// - Fixed thresholds
// - Adaptive thresholds
// - Per-screen thresholds
// - Tiered confidence levels
// - Consensus-based
// - Retry logic
// - Failover chains
```

### 2. Better Debugging
```csharp
// Always see what classifier thinks
Console.WriteLine($"Best match: {result.Screen} @ {result.Confidence:P0}");

// Even if confidence is low, you know what it was closest to
if (result.Confidence < 0.50f)
{
    Console.WriteLine($"Very uncertain - closest to {result.Screen} but probably wrong");
}
```

### 3. Graceful Degradation
```csharp
// High confidence: Automate fully
if (result.Confidence >= 0.90f)
    FullAutomation(result.Screen);

// Medium confidence: Automate with safeguards
else if (result.Confidence >= 0.75f)
    AutomateWithVerification(result.Screen);

// Low confidence: Use best guess with manual override
else
    SuggestToUser(result.Screen, result.Confidence);
```

### 4. Context-Aware Decisions
```csharp
// Adjust trust based on game state
var result = await classifier.ClassifyAsync(frame);

if (GameStateMatchesScreen(result.Screen))
{
    // Game state confirms classifier - lower threshold OK
    if (result.Confidence >= 0.65f)
        ProcessScreen(result.Screen);
}
else
{
    // Game state conflicts - require higher confidence
    if (result.Confidence >= 0.90f)
        ProcessScreen(result.Screen);
}
```

---

## Migration Guide

### If You Were Using the Automatic Threshold

**Old code (conceptual - this was in C++):**
```
Classifier returned Unknown if confidence < 0.75
You got filtered results
```

**New code (implement in C#):**
```csharp
var result = await classifier.ClassifyAsync(frame);

// Replicate old behavior
if (result.Confidence < 0.75f)
{
    // Treat as unknown
    ProcessAsUnknown();
}
else
{
    // Trust the result
    ProcessScreen(result.Screen);
}
```

### Or Implement Better Logic

```csharp
// More sophisticated than automatic threshold
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.75f)
{
    // High confidence - trust it
    ProcessScreen(result.Screen);
}
else if (result.Confidence >= 0.60f)
{
    // Medium confidence - try failover
    var verified = await VerifyWithAlternativeMethod(result.Screen);
    if (verified)
        ProcessScreen(result.Screen);
}
else
{
    // Low confidence - use best guess with warning
    Log.Warning($"Low confidence classification: {result.Screen}");
    ProcessScreen(result.Screen); // Still have the info!
}
```

---

## Code Changes Summary

### C++ Changes
- **ScreenClassifier.h**: Removed `MinimumConfidenceThreshold` constant
- **ScreenClassifier.cpp**: Removed automatic threshold check - always return best match

### C# Changes
- **None required!** - API stays the same
- **Optional:** Implement threshold logic in your application code

---

## Recommended Patterns

### Start Simple
```csharp
const float THRESHOLD = 0.75f;
if (result.Confidence >= THRESHOLD)
    ProcessScreen(result.Screen);
```

### Add Logging
```csharp
if (result.Confidence >= 0.75f)
{
    Log.Info($"Detected: {result.Screen} @ {result.Confidence:P0}");
    ProcessScreen(result.Screen);
}
else
{
    Log.Warning($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
}
```

### Add Monitoring
```csharp
var result = await classifier.ClassifyAsync(frame);
monitor.RecordConfidence(result.Screen, result.Confidence);

if (result.Confidence >= 0.75f)
    ProcessScreen(result.Screen);

// Periodically check stats
if (monitor.RecentAverageConfidence < 0.70f)
{
    Log.Warning("Confidence dropping - update references?");
}
```

### Advanced: Multiple Strategies
See **CONFIDENCE_PATTERNS.md** for:
- Consensus-based classification
- Retry logic
- Failover chains
- Adaptive thresholds
- Per-screen bands
- Confidence history tracking
- And more!

---

## Summary

? **Classifier always returns best match + confidence**
? **You control thresholds in C# code**
? **Maximum flexibility for your use case**
? **Can implement sophisticated strategies**
? **Better debugging and monitoring**
? **Graceful degradation possible**

**Key Insight:** Raw confidence values + best match give you all the information. You decide what to do with it!

**See Also:**
- **CONFIDENCE_PATTERNS.md** - 9 different confidence handling strategies
- **SCREEN_CLASSIFIER_GUIDE.md** - Updated with user-controlled examples
- **QUICK_REFERENCE.md** - API reference with confidence examples
