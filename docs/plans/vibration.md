# Vibration that follows the truck

**31 December 2026,** workstream B, for B9. **On trial and switched off:** a line under Settings, CONTROLS in development builds. The pattern is tested; **no hand has felt it yet,** and nothing of it ran on a phone.

## What is felt

`TouchEar` (Core) reads the copy of the truck's state after each step, as display and sound do, and says None, Light, Middle or Hard. It gives nothing back. All limits are **judgement**.

| Cause | Read from | Felt |
|---|---|---|
| A spring strikes its stop | Speed at which it gets there, the same rule as for the sound | Middle, or Hard |
| The truck runs into something | Speed lost or gained in one step: 0.35 m/s, or 1 m/s. Tyres manage about 0.1 | Middle, or Hard |
| Winch at its limit | More than 92 % of its most, as a mean over 0.15 s | Middle, then Light every 1.5 s |
| At least two wheels spin on the spot | Tread 2.5 m/s faster than the ground for 0.4 s | Light every 0.6 s; after 3 s every 2 s |

**Seldom, on purpose.** At least 0.18 s between any two, no more than 5 in 3 s but for hard blows, and nothing weaker right after a blow. Behind a page time stands, so nothing is felt.

## Ways compared

Read on 31 December 2026.

| Way | Judgement |
|---|---|
| **`View.performHapticFeedback` of Android, called from C#** | **Chosen.** [Needs no permission](https://developer.android.com/develop/ui/views/haptics/haptics-apis), is made for each phone by its maker, and is silent where the player switched touch feedback off for the whole phone. Three strengths are there since Android 6, the oldest the game runs on. Price: strength and length are the phone's, not ours |
| `Vibrator` with `VibrationEffect` | Own strengths and lengths, and richer ones from Android 11. Needs the permission `VIBRATE`, and phones without control of the strength play everything at full |
| [`Handheld.Vibrate`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/handheld/vibrate) of Unity | One length, set by the system. Too long for a stone. Unity is known to add the permission by itself when it is in the code (**assumed**, not tried) |
| Input System | Its [rumble](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.18/api/UnityEngine.InputSystem.Android.AndroidGamepad.html) is for the motors of a controller (*excerpt*). Something for B2, when controllers come |
| A package from others | One more thing to keep and to license, for one call |

## Tests

`TouchTests` without Unity: waves, springs, a rock, brakes, being set down, the winch, spinning, everything at once, numbers that are none. `vibration` in the game: standing, dropped, driving, stuck in mud.

## Open

- **For the owner:** shall the game ask for the permission `VIBRATE`? It is given without a question to the player, but is listed in the store. It would allow real strengths. Until then: no.
- On a phone: is it felt at all while driving, is it too much, does the call hold up a picture.
- iPhone: needs a few lines of its own for `UIImpactFeedbackGenerator`. Nothing is there.
