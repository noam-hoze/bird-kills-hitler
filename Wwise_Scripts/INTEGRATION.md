# Projectile Spatialization Integration

## Overview
The Charlie Parker phrase sounds need to follow the active projectile. This is achieved by posting the `Play_SFX_Parker_Phrases` event once when combat music starts, then continuously updating the sound position to track each new projectile.

## How to Integrate

### In Your Projectile Spawn Code
When you create a new projectile GameObject, call:

```csharp
CombatMusicController controller = FindObjectOfType<CombatMusicController>();
if (controller != null)
{
    controller.UpdatePhraseProjectile(newProjectile);
}
```

### Example Integration
If your projectile spawn looks like this:

```csharp
void ShootProjectile()
{
    GameObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
    // ... other setup code ...
}
```

Update it to:

```csharp
void ShootProjectile()
{
    GameObject projectile = Instantiate(projectilePrefab, spawnPosition, spawnRotation);
    // ... other setup code ...
    
    // Update phrase spatialization to track this projectile
    CombatMusicController controller = FindObjectOfType<CombatMusicController>();
    if (controller != null)
    {
        controller.UpdatePhraseProjectile(projectile);
    }
}
```

## How It Works

1. When the `playPhrases` cue fires in Wwise, `CombatMusicController` posts `Play_SFX_Parker_Phrases` once
2. The event plays continuously (all 75 phrases are looping)
3. Each frame, `CombatMusicController.Update()` calls `SetObjectPosition` to redirect the sound to the current projectile
4. When a new projectile spawns, calling `UpdatePhraseProjectile()` switches tracking to the new projectile
5. The sound seamlessly "jumps" to each new projectile without stopping or restarting

## Benefits

- No audio glitches from stopping/restarting events
- Standard Wwise spatialization pattern using `SetObjectPosition`
- Single event post, continuous position updates
- Phrases continue looping throughout combat

