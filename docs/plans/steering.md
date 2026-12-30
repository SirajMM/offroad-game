# Three ways to steer

**31 December 2026,** workstream B, for B5. Buttons, slider or a steering wheel on the screen, chosen in one line of the settings under CONTROLS. Buttons stay the usual way. The wheel is not a trial of the
simulation: it hands in the same steering of -1 to 1 as the other two. **It is new, and nobody has judged yet how it feels in the hand.**

## The wheel

- A finger takes hold of it anywhere and nothing jumps. The wheel then turns by as much as the finger goes round the hub, added up from place to place, also over the lowest point.
- It turns 135 degrees to each side (`SteeringWheel.Lock`, one constant). **By judgement:** a thumb gets that far without changing its grip, and 135 degrees at the rim are about two and a half times the way of the
  slider, so small corrections are easier. A real truck has several turns; on a screen the wheel springs back when it is let go, so gripping anew would lose the steering.
- Nearer to the hub than three tenths of the radius the finger holds the wheel but does not turn it. A finger that crosses the hub turns nothing, because which way round it went cannot be told.
- The first finger holds it until it is lifted, also when it slides off. A second one on the wheel changes nothing.
- Let go or taken away by the phone, it runs back to the middle in half a second, by time and not by pictures. Pause, a page, losing the screen, another app, another way to steer or another size let go at once.
- It is as high as the drive pedal on the other side, about 156 points across, and larger or smaller with the size of the controls. Where the screen has no
  other room for the plate with the six wheels, on displays of 16 to 9, it gives way, but never below 104 points, as high as the field of the buttons; elsewhere that plate stands beside the job. Its picture is made by our own code (`WheelDrawing`): 0.8 MB uncompressed, loaded
  only by those who steer with it.

**No second limit.** After the steering value the truck already limits how fast the front wheels follow (`TruckController.steerRate`). Buttons and slider have a rate of their own before that, as ever; the wheel has none.

## The other two

- **Buttons:** the same values as before, to the bit.
- **Slider:** the steering fell back to the middle when the thumb slid 22 points off the field, in the middle of a bend. Now it is held until the thumb is lifted. Pedals still let go when a finger slides off.

## What is stored

The setting keeps its old name, `SteerBySlider`: 0 buttons, 1 slider, 2 wheel. Whoever had the slider keeps it. Anything else gives buttons, also in an older version of the game that reads a 2.

## Tests

`SteeringWheelTests` without Unity: taking hold, the place where the angle begins anew in fine and coarse steps, both ends, the hub, running back, numbers that cannot be. `interface-steer` in the game: made-up fingers
through the real event system, with gas, brake and camera at the same time, for either hand; everything that lets go; the stored choice; buttons and slider; garbage; every shape of the display; pictures.

## Open

- **A person has to judge it on a phone:** the way from end to end, how fast it runs back, its size and its place.
- No short tremble of the phone at the ends.
