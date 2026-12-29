# Time of day, headlights and rain

**30 December 2026,** workstreams C, D and E. First step of C2, C11, D5 and E4 of the [roadmap](../roadmap.md). **On trial and switched off:** two lines in the settings of development builds. Everything here is
for eye and ear. The truck drives the same, and no other part of the simulation knows what time it is.

## What there is

| | How it is done |
|---|---|
| Day, evening, night | One sun that is moved, coloured and dimmed; the sky picture of today, coloured by a shader; the haze and soft light of the [forest trial](../results/2026-12-30-forest-banks-and-light.md) |
| Headlights | Two dipped beams with a cut-off, worked out in the shaders of ground, plants, trees and truck. Things with Unity's own shader get two spot lights in place of them. No shadows |
| Dials | Light through what is printed and through the needles, and a little on what is near |
| Reflections | Drawn anew once, when the time changes, by the probe that the game has already. Before, mirrors showed the bright sky of the day at night |
| Rain | A cover of cloud, less sun and nearer haze; 2,400 streaks in one mesh round the camera, moved by the shader; rings where drops meet water; darker, wetter ground and paint |
| Its sound | A hiss outside; on the driver's seat single drops on the roof. Worked out, no recordings |

## What was left aside

| Way | Why |
|---|---|
| Lights of Unity on ground and plants | Each adds variants and work to every shader of the forest, and plants are drawn without objects that a light could find |
| A physical sky | The picture we have fits the mountains, and it needs one read |
| Rain as particles | Thousands of drops moved by the processor in every frame |
| Wetness that changes grip | **Not done, on purpose.** Published grip of wet ground exists for earth only, and the earth roads of the game are wet already. For wet rock, gravel, grass and sand a source is missing |

## Judgement, not measured

All light values, the colours, how dark night is (far brighter against the lamps than a real one: an eye gets used to the dark, a screen does not), how many drops, and how loud they are.

## Checked in the editor, on a computer

The part `day` compares pictures: evening is darker than day and night darkest; the lamps light the road ahead and nothing beside the truck; rain takes light away; the day comes back as it was. The part
`interface-changes` presses the lines in the settings.

## Open

- **Cost on a phone: not measured.** The beams cost most where plants are, the rings only on water.
- The four lamps on the roof glow but give no light of their own.
- Shadows of the headlights; drops on the windscreen, and wipers that move; splashes on the truck.
- Time that passes by itself, and weather that comes and goes. For that the saved game has to know them.
- The headlights go with the time of day; the driver has no switch.
