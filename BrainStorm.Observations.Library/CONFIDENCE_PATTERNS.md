# Confidence-Based Classification Patterns

## Overview

The classifier **always returns the best match** along with its confidence score. You decide in your C# code how to handle low confidence results using various strategies.

---

## Pattern 1: Simple Threshold

Trust results only above a certain confidence level:

```csharp
var result = await classifier.ClassifyAsync(frame);

const float MIN_CONFIDENCE = 0.75f;

if (result.Confidence >= MIN_CONFIDENCE)
{
    // High confidence - trust the result
    ProcessScreen(result.Screen);
}
else
{
    // Low confidence - treat as unknown
    Console.WriteLine($"Uncertain: {result.Screen} @ {result.Confidence:P0}");
    HandleUnknownScreen();
}
```

---

## Pattern 2: Tiered Confidence Levels

Different actions based on confidence tiers:

```csharp
var result = await classifier.ClassifyAsync(frame);

if (result.Confidence >= 0.90f)
{
    // Very high confidence - proceed with automation
    AutomateScreen(result.Screen);
}
else if (result.Confidence >= 0.75f)
{
    // Medium confidence - log and proceed cautiously
    Log.Info($"Medium confidence: {result.Screen} @ {result.Confidence:P0}");
    ProcessScreen(result.Screen);
}
else if (result.Confidence >= 0.50f)
{
    // Low confidence - log warning
    Log.Warning($"Low confidence: {result.Screen} @ {result.Confidence:P0}");
    // Maybe request manual verification
}
else
{
    // Very low confidence - likely wrong
    Log.Error($"Very low confidence: {result.Screen} @ {result.Confidence:P0}");
    HandleUnknownScreen();
}
```

---

## Pattern 3: Per-Screen Thresholds

Different thresholds for different screens:

```csharp
var result = await classifier.ClassifyAsync(frame);

float threshold = result.Screen switch
{
    ScreenId.Splash => 0.70f,  // Splash screens vary more
    ScreenId.Login => 0.85f,   // Login screen must be certain
    _ => 0.75f
};

if (result.Confidence >= threshold)
{
    ProcessScreen(result.Screen);
}
else
{
    HandleLowConfidence(result.Screen, result.Confidence);
}
```

---

## Pattern 4: Confidence-Based Retry Logic

Retry or wait for better frame if confidence is low:

```csharp
async Task<ScreenId> GetScreenWithRetry(int maxRetries = 3, float minConfidence = 0.75f)
{
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        using var frame = await frameSource.GetNextFrameAsync();
        var result = await classifier.ClassifyAsync(frame);
        
        if (result.Confidence >= minConfidence)
        {
            return result.Screen;
        }
        
        Console.WriteLine($"Attempt {attempt}: Low confidence {result.Confidence:P0}, retrying...");
        await Task.Delay(100); // Wait a bit for screen to stabilize
    }
    
    return ScreenId.Unknown;
}
```

---

## Pattern 5: Consensus-Based Classification

Classify multiple frames and use majority vote:

```csharp
async Task<ScreenId> ClassifyWithConsensus(int sampleSize = 5, float minConfidence = 0.70f)
{
    var results = new Dictionary<ScreenId, int>();
    var confidences = new Dictionary<ScreenId, List<float>>();
    
    for (int i = 0; i < sampleSize; i++)
    {
        using var frame = await frameSource.GetNextFrameAsync();
        var result = await classifier.ClassifyAsync(frame);
        
        // Only count results above minimum confidence
        if (result.Confidence >= minConfidence)
        {
            if (!results.ContainsKey(result.Screen))
            {
                results[result.Screen] = 0;
                confidences[result.Screen] = new List<float>();
            }
            results[result.Screen]++;
            confidences[result.Screen].Add(result.Confidence);
        }
    }
    
    if (results.Count == 0)
        return ScreenId.Unknown;
    
    // Return screen with most votes and highest average confidence
    var winner = results.OrderByDescending(kvp => kvp.Value)
                        .ThenByDescending(kvp => confidences[kvp.Key].Average())
                        .First();
    
    Console.WriteLine($"Consensus: {winner.Key} ({winner.Value}/{sampleSize} votes, " +
                     $"avg confidence: {confidences[winner.Key].Average():P0})");
    
    return winner.Key;
}
```

---

## Pattern 6: Failover Chain

Try primary classification, then fallback methods:

```csharp
async Task<ScreenId> ClassifyWithFailover(IFrame frame)
{
    // Primary: ML-based classifier
    var result = await classifier.ClassifyAsync(frame);
    
    if (result.Confidence >= 0.85f)
    {
        return result.Screen; // High confidence - trust it
    }
    
    // Failover 1: Check for specific UI elements (OCR, template matching, etc.)
    var elementCheck = await CheckForKnownUIElements(frame);
    if (elementCheck != ScreenId.Unknown)
    {
        Console.WriteLine($"Failover: Detected via UI elements ({result.Screen} @ {result.Confidence:P0} was uncertain)");
        return elementCheck;
    }
    
    // Failover 2: Use game state tracking
    var stateBasedGuess = GetExpectedScreenFromGameState();
    if (stateBasedGuess != ScreenId.Unknown && result.Screen == stateBasedGuess)
    {
        Console.WriteLine($"Failover: Confirmed by game state ({result.Confidence:P0} confidence)");
        return result.Screen;
    }
    
    // Failover 3: Return best guess with warning
    Console.WriteLine($"?? Using low-confidence result: {result.Screen} @ {result.Confidence:P0}");
    return result.Screen;
}
```

---

## Pattern 7: Confidence History Tracking

Track confidence over time to detect issues:

```csharp
class ScreenClassificationMonitor
{
    private readonly Queue<(ScreenId, float, DateTime)> history = new();
    private const int HistorySize = 100;
    
    public void RecordClassification(ScreenId screen, float confidence)
    {
        history.Enqueue((screen, confidence, DateTime.Now));
        if (history.Count > HistorySize)
            history.Dequeue();
        
        // Check for concerning patterns
        var recentLowConfidence = history.TakeLast(10)
            .Count(h => h.Item2 < 0.75f);
        
        if (recentLowConfidence >= 7)
        {
            Console.WriteLine("?? Alert: Many recent low-confidence classifications!");
            Console.WriteLine("Consider updating reference images or checking game state.");
        }
    }
    
    public void PrintStats()
    {
        if (!history.Any()) return;
        
        var avgConfidence = history.Average(h => h.Item2);
        var byScreen = history.GroupBy(h => h.Item1);
        
        Console.WriteLine($"Classification Stats (last {history.Count} frames):");
        Console.WriteLine($"  Average confidence: {avgConfidence:P1}");
        
        foreach (var group in byScreen)
        {
            var avg = group.Average(g => g.Item2);
            Console.WriteLine($"  {group.Key}: {group.Count()} frames, avg {avg:P1}");
        }
    }
}

// Usage
var monitor = new ScreenClassificationMonitor();

var result = await classifier.ClassifyAsync(frame);
monitor.RecordClassification(result.Screen, result.Confidence);

if (result.Confidence >= 0.75f)
{
    ProcessScreen(result.Screen);
}
```

---

## Pattern 8: Adaptive Threshold

Adjust threshold dynamically based on accuracy:

```csharp
class AdaptiveClassifier
{
    private float currentThreshold = 0.75f;
    private int correctPredictions = 0;
    private int totalPredictions = 0;
    
    public async Task<(ScreenId Screen, bool Trusted)> ClassifyAdaptive(IFrame frame)
    {
        var result = await classifier.ClassifyAsync(frame);
        totalPredictions++;
        
        bool trusted = result.Confidence >= currentThreshold;
        
        // Adjust threshold based on accuracy
        if (totalPredictions >= 100)
        {
            float accuracy = (float)correctPredictions / totalPredictions;
            
            if (accuracy < 0.80f)
            {
                // Low accuracy - increase threshold to be more selective
                currentThreshold = Math.Min(0.90f, currentThreshold + 0.05f);
                Console.WriteLine($"Accuracy {accuracy:P0} - raising threshold to {currentThreshold:P0}");
            }
            else if (accuracy > 0.95f)
            {
                // High accuracy - can lower threshold
                currentThreshold = Math.Max(0.60f, currentThreshold - 0.05f);
                Console.WriteLine($"Accuracy {accuracy:P0} - lowering threshold to {currentThreshold:P0}");
            }
            
            // Reset counters
            correctPredictions = 0;
            totalPredictions = 0;
        }
        
        return (result.Screen, trusted);
    }
    
    public void ReportCorrect(bool wasCorrect)
    {
        if (wasCorrect)
            correctPredictions++;
    }
}
```

---

## Pattern 9: Screen-Specific Confidence Bands

Different confidence interpretations per screen:

```csharp
class ScreenConfidenceBands
{
    private static readonly Dictionary<ScreenId, (float High, float Medium, float Low)> Bands = new()
    {
        { ScreenId.Splash, (0.85f, 0.70f, 0.50f) },  // Splash varies more
        { ScreenId.Login, (0.90f, 0.80f, 0.65f) }    // Login should be consistent
    };
    
    public static string GetConfidenceLevel(ScreenId screen, float confidence)
    {
        if (!Bands.TryGetValue(screen, out var bands))
            return "Unknown";
        
        if (confidence >= bands.High) return "High";
        if (confidence >= bands.Medium) return "Medium";
        if (confidence >= bands.Low) return "Low";
        return "VeryLow";
    }
    
    public static bool ShouldTrust(ScreenId screen, float confidence, string requiredLevel = "Medium")
    {
        var level = GetConfidenceLevel(screen, confidence);
        
        return requiredLevel switch
        {
            "High" => level == "High",
            "Medium" => level is "High" or "Medium",
            "Low" => level is "High" or "Medium" or "Low",
            _ => false
        };
    }
}

// Usage
var result = await classifier.ClassifyAsync(frame);
var level = ScreenConfidenceBands.GetConfidenceLevel(result.Screen, result.Confidence);

if (ScreenConfidenceBands.ShouldTrust(result.Screen, result.Confidence, "Medium"))
{
    Console.WriteLine($"Processing {result.Screen} with {level} confidence");
    ProcessScreen(result.Screen);
}
else
{
    Console.WriteLine($"Skipping {result.Screen} - {level} confidence is too low");
}
```

---

## Recommended Approach

Start simple and add complexity as needed:

### Step 1: Basic Threshold
```csharp
const float THRESHOLD = 0.75f;
if (result.Confidence >= THRESHOLD)
    ProcessScreen(result.Screen);
```

### Step 2: Add Logging
```csharp
if (result.Confidence >= 0.75f)
{
    ProcessScreen(result.Screen);
}
else
{
    Log.Warning($"Low confidence: {result.Screen} @ {result.Confidence:P0}");
}
```

### Step 3: Add Monitoring
```csharp
monitor.RecordClassification(result.Screen, result.Confidence);
monitor.PrintStats(); // Periodically
```

### Step 4: Add Failover (if needed)
```csharp
if (result.Confidence < 0.75f)
{
    // Try alternative detection methods
}
```

---

## Summary

? **Classifier always returns best match + confidence**
? **You control trust threshold in C# code**
? **Multiple strategies available for different needs**
? **Can combine multiple patterns**

**Key Insight:** Raw confidence values give you maximum flexibility to implement the right strategy for your use case!
