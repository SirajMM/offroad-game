# The truck: how the model comes to be

**Proposal of 29 December 2026** for milestones C1, C3, C6 to C8 of the [roadmap](../roadmap.md#c-graphics). Research and planning only: no model was
downloaded, bought or built. **Where the model comes from is the owner's decision.**

**How sure the facts are.** Linked pages were read on 29 December 2026 unless it says *excerpt*, which means only the search result was seen.
Licences were read, not checked by a lawyer.

## The rule above all

**The model follows the simulation, never the other way round.** Axles, wheels, springs, weight and winch stand in
[`Vehicles/Heavy6x6.asset`](../../Assets/Offroad/Vehicles). A model that does not fit is changed, not the truck. The check on the way in compares both:

| | Has to be | At most off by |
|---|---|---|
| Axles, from the middle | 2.70 m, -1.30 m, -2.60 m | 1 cm |
| Track width | 2.10 m | 1 cm |
| Wheels | 0.55 m radius, 0.40 m wide | 1 cm |
| Rope and hook points, cargo bed | As in the asset | 2 cm |
| Room for the wheels | Full spring travel and full steering, without touching | 0 |

## What it has to be able to do

| Part | Moved by | In the simulation today | Milestone |
|---|---|---|---|
| Steering, wheels turning, springs, each wheel on its own | Angle, speed and height of each wheel | Yes | C1 |
| Solid axles that twist, drive shafts, springs that bend | Position of each axle | No, from A7 on | A7 |
| Tyres that go flat at the bottom | Load and pressure | Load and pressure yes, the shape no | A9 |
| Lamps: head, brake, reverse, indicators, work | Switches and pedals | Brake and gear yes, light switches no | C2 |
| Cab: gauges, wheel, levers, pedals | Engine speed, speed, gear, switches | Yes, except fuel and temperatures | C6, A10 |
| Mirrors | Camera of their own, dear, only as a setting | - | C6 |
| Winch: drum, cable, hook | Cable length, pull | Yes | C1 |
| Cargo points | Bed in the asset | Yes | C1 |
| Mud, dust, water on it | Sinking and spray of each wheel | Partly | C8 |
| Damage | Not there yet. Prepared by keeping bumper, doors, wings, lamps and bed as parts of their own | No | A10 |

Paint, metal, glass, rubber, plastic and cloth are materials, not pictures of light: colour, roughness, metal and small bumps are kept apart.
Dirt and wetness are laid over by the shader, so that any truck gets them.

## Budgets

**Proposed, before any model exists.** To be corrected with the first model on a phone. The frame budget they serve is 2.0 ms of the graphics chip
([roadmap](../roadmap.md#12-budgets-on-phones)).

| | Flagship | Mid-range |
|---|---|---|
| Outside, close: body 60,000 and six wheels with axles 60,000 | 120,000 triangles | 60,000 |
| 2nd, 3rd, 4th step | 60,000, 25,000, 8,000 | 30,000, 12,000, 4,000 |
| Cab inside, loaded only for the cab view | 40,000 | 25,000 |
| Materials outside, cab | 4, 3 | 4, 3 |
| Texture sets outside: body, chassis, wheels | 3 of 2,048 px | 3 of 1,024 px |
| Texture sets inside | 1 of 2,048 px, 1 of 1,024 px | 2 of 1,024 px |
| Memory of the textures (ASTC, calculated) | 25 MB outside, 10 MB cab | 6 MB outside, 4 MB cab |
| Memory of the points, all steps and cab (calculated: 0.7 points a triangle, 48 bytes each) | 10 MB | 5 MB |
| Bones or moving parts | 60 | 60 |

- A set is colour, bumps, and one picture for roughness, metal, shadow in corners and dirt. 2,048 px: 8.2 MB with all smaller sizes, bumps at 5x5, the
  rest at 6x6.
- **Where the numbers come from.** Google asks for triangles of [more than 10 pixels, half as many with each step, at most 65,535
  points in a mesh](https://developer.android.com/games/optimize/geometry), and names no figure for a vehicle. The closest example is SnowRunner's
  own maker: body up to 60,000, cab 40,000, the rest with wheels 60,000, on computers and consoles
  ([guide](https://expeditions-guides.saber.games/truck_modding/general_info/fbx_file_structure/truck_meshes/), *excerpt*). That is our ceiling, not a
  promise that a phone can do it.
- 120,000 triangles on 2,316 x 1,080 pixels only pay off when the truck fills the picture. So the first step is for the garage and close
  cameras; the driving camera normally sees the second.

## Where it can come from

| Way | Quality | Licence for a public repository | Cost | Judgement |
|---|---|---|---|---|
| **A truck of our own design, modelled in Blender, given or commissioned under Apache-2.0 or CC0** | As good as the person who makes it | Clean, if the contract says so | A studio names 4,000 to 8,000 dollars and more for a vehicle, [its own advertising](https://rocketbrush.com/blog/3d-weapon-vehicle-art-price-what-studios-should-expect); a cab comes on top | **Recommended** |
| Open models | 16 searches on Sketchfab: no CC0 truck. The CC-BY ones are real brands, have no cab or are rough. One was labelled free and its text says it was taken from a game | Often unproven | 0 | Not as the truck. Single CC0 parts can help |
| Stores: [Unity](https://unity.com/legal/as-terms), [Fab](https://www.fab.com/eula), [TurboSquid](https://www.turbosquid.com/help/en/articles/9937422-royalty-free-license), [CGTrader](https://www.cgtrader.com/pages/terms-and-conditions) | High | **Do not fit:** their standard licences forbid passing on the file | 30 to several hundred dollars (assumed) | No, unless a seller agrees in writing to a public source file |
| Photographs of a real truck turned into a model | Very good for tyres, rust, wood, ground. Paint, glass and chrome fail | Own photographs are ours. The shape of a real make is not | A day with a truck, much work after it | For materials and as a guide, not for the whole truck |
| Made by code, as today | Clean shapes, no life | Ours | 0 | Stays as a stand-in and as a block model with the exact measures |

**No real make.** Shape, grille, badge and name are our own, inspired by a class of heavy 6x6 trucks. In the EU, sharing files that record
a protected design is covered by design law [since May 2025](https://www.jonesday.com/en/insights/2025/05/revolutionizing-eu-design-protection_key-changes-under-new-designs-and-models-regulation).
Whether that reaches models in games was not found.

**What a commission has to contain:** our measures and part list; the Blender file with everything in it; the right to publish it under the chosen
licence, in writing; no parts from stores or games; a list of every source.

## Way of working

1. **Block model from our own data,** by code: exact measures, all moving parts with names and turning points. The maker starts from it.
2. **Model** in [Blender 5.2 LTS](https://digitalproduction.com/2026/07/21/blender-5-2-lts-lands-with-node-physics/), fixed until July 2028. What is made with it
   [belongs to the maker](https://projects.blender.org/blender/blender-manual/raw/branch/main/manual/getting_started/about/license.rst).
3. **To Unity as FBX,** its [main format](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing/importing-model-files). The Blender
   file is the source and is kept as well, outside `Assets`, because Unity would otherwise need Blender on every computer.
4. **Materials** from [ambientCG](https://docs.ambientcg.com/license/) and [Poly Haven](https://polyhaven.com/license), both CC0, and own photographs.
5. **Check on the way in,** automatic, stops the build: measures, triangles for each step, texture sizes and compression, names of the moving
   parts, a row in the [third-party notices](../../THIRD_PARTY_NOTICES.md).
6. **On the phone:** time of the graphics chip with and without the truck, memory, pictures beside photographs.

## Every file has papers

One row for each model, texture and recording: name, maker, where from, date, licence, what was changed, and a copy of the licence text if it asks
for one. No row, no commit. Allowed: own work, CC0, CC-BY with credit. Not allowed: store licences, "non-commercial", "share-alike" for a model we
rework, and anything whose origin is only claimed.

## Steps

| | Step | Done when |
|---|---|---|
| V1 | The owner chooses the way, and the budget if money is needed | Written down as a decision |
| V2 | Block model and check on the way in, by code | The check turns down a model with a wheel 2 cm off |
| V3 | One wheel with tyre, finished | Looks right beside a photograph; measured on the phone; budgets corrected |
| V4 | Outside with all moving parts and steps of detail | Within budget, nothing touches at full travel |
| V5 | Materials, dirt, wetness, lamps | Side by side with photographs |
| V6 | Cab | Gauges show the simulation |

V2 needs no decision and no money. V3 comes before the truck, because one wheel shows quality, speed and the person's work for little.

## The prototype made by our own code

29 December 2026, branch `trial/truck-model`, never merged as it is. A truck of our own design, every shape and texture made by our own code in the Unity editor; nothing bought, nothing
downloaded. **A prototype, not a finished model. Its cost on a phone was not measured.**

| Level of detail | Triangles outside, aim | Draw calls | Inside the cab |
|---|---|---|---|
| Near | 156,627, aim 120,000 | 10 | 18,096 triangles, 4 draw calls |
| Middle | 58,815, aim 40,000 | 10 | 5,000 triangles, 4 draw calls |
| Far | 12,050, aim 10,000 | 9 | None |

- **It follows the simulation:** axles, track and wheel positions 0.0 mm off, steering 0.00 degrees off, wheel radius 0.550 m. With it shown, the scripted drive is the same to the bit
  (`d65aef70`). Springs have no check of their own yet.
- **As good as the [direction](../visual-direction/vehicles.md) asks:** proportions, gaps, hinges, tread, winch, underbody, load bed, dirt that gathers low and in corners.
- **Not yet:** paint is too even, with hardly any chips and dents; mud has colour but no thickness; the cab is plain and dark; lamps light nothing; the far level is crude from near by.
- **State of 31 December 2026,** measured in the editor by `truckmodel-look`:

| Step | Triangles outside, aim | Draw calls | Inside the cab, aim |
|---|---|---|---|
| Near | 125,150, aim 120,000 | 10 | 35,189, aim 40,000; 6 draw calls, 1 material |
| Middle | 38,672, aim 40,000 | 10 | 4,364 |
| Far | 9,174, aim 10,000 | 8 | None |
| Very far, from 400 m | 2,336 | 7 | None |

  Three materials outside. The textures of the truck's own take 20 MB outside and 12 MB in the cab as the editor holds them, not compressed; what they take on a phone is not measured, aims are 25 and 10 MB.
- **Better since then:** the paint differs from panel to panel and is chipped at edges; mud has a relief and is thrown up behind the wheels; the cab has light walls, a dash with dials, a screen and lamps that show only
  what the simulation has, and is lit by its dials at night ([what it shows](../../Assets/Trial/Truck/DESIGN.md#what-the-cab-shows)). Light comes in through the panes and goes from wall to wall, as a
  [stand-in](../results/2026-12-31-road-ends-places-and-cab.md#the-cab); there is a fuel gauge while the tank on trial is on; the far steps begin where nobody sees them change. **Still open:** the outline does not grow
  with mud; the far steps are still crude when looked at from near, where the game does not show them.
- **Before it goes further:** a person has to look whether it resembles a real make too much; a decision about where a file of more than 10 MB is kept; the time and memory on a phone.
