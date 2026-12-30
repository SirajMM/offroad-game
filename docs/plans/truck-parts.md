# Truck parts: the base for the garage (F3, F1, B7)

**30 December 2026,** for workstream F of the [roadmap](../roadmap.md#f-gameplay-and-content). The rules come first, then the [first parts](#the-first-parts), for a garage
that is **on trial, development builds only, switched off**. Nothing has a price and nothing can be bought: that is the owner's decision.

## What is built

`Core/Parts.cs`:

- **A part is data,** like a truck or a cargo: ID, name, place (engine, gears, tyres, winch), price, weight, the trucks it fits, another part it needs, and what it
  changes: a value of the truck's description times a factor. It has no rating of its own such as "power +2". What it does to the simulation is all it does.
- **`Workshop`** knows what the player owns and what is fitted. Buying, fitting and taking off either work or say why not: how much money is short, which part is
  needed first, that it does not fit this truck. What would make a truck that cannot be built is refused by the check every truck goes through.
- **The truck is always worked out anew** from the factory's description. With all parts off it is the factory's truck to the last digit, after 50 changes too.
- A saved list may come in any order. Parts that are no more are left out and named.

Tested without Unity, 14 checks, with parts made up for the test. One goes through the drivetrain: axles 1.25 times as short give 66 instead of 82 km/h at the top.

## The first parts

`Content/Parts.asset`, checked like cargo and jobs. Three, each held against the heavy 6x6 and offered for no other truck. The factory's own engine, axles, tyres and winch are in no
list: they are what the truck's description says. For the engine there is nothing else, because no source for another one was looked for.

Every value has the page it was read on beside it, or is **set by judgement, for the test**. A part with a judged value is a trial part, and the page says so.

| Part | Value | From the factory | With it | From |
|---|---|---|---|---|
| Axles 7.49 | axle ratio | 6.5 | 7.49 | read: a [6x6 of the same weight](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/) |
| Tyres 395/85 R20 | diameter without load | 1.10 m | 1.176 m | read: [the maker's page](https://business.michelinman.com/tires/michelin-xzl-plus) |
| | width | 0.40 m | 0.389 m | read: 15.3 in, [the maker's page](https://business.michelin.com.au/tyres/michelin-xzl-2) of a tyre with the same size |
| | inertia | 25 kg m² | 31.8 | **judgement**: diameter to the power of four, times width |
| | weight of the truck | 9500 kg | +86 kg | **judgement**: a wheel of 25 kg m² weighs about 130 kg; six of them, 11 % heavier |
| Winch 133 kN | pull, first layer | 100 kN | 133 kN | read: 30 000 lb, [a dealer's page](https://zips.com/parts-detail/ramsey-h-930r-fols-with-dow-lok-h-930) |
| | speed without load | 1.2 m/s | 0.90 | **judgement**: the same power, so a third more pull is a quarter less speed |
| | weight of the truck | 9500 kg | +60 kg | **judgement**: the page gives 234 kg for the winch, but nobody knows what the factory's weighs |

- **The published rope speed was not taken.** The same page gives 3.9 m a minute. Our winch turns eighteen times as fast, which is the game's own choice; one part with the real speed
  beside it would only look broken.
- The weight of the axles is not known and left as it was. Added weight counts at the truck's centre of mass, not where the part sits.
- **Within what was tested:** axles up to 1.25 times as short were driven without Unity before; tyres and winch are tested with these parts.
- 425/85 R21, the size in our [sources](../reference-data.md#tyres), was left out: 1.26 m across, 4 cm short of the 1.30 m between the rear axles, it would sit in the mudguards.

## The garage, on trial

Settings, TRUCK, Garage, in development builds. Off by default. The main menu then has a garage; it opens from nowhere else.

- **The player's own truck,** where it stands, in the middle. A finger turns it. Before a wall or a trunk the camera comes closer.
- **Left the places,** right the parts for the chosen one, its values now and with what is chosen, and one button. Several places can be chosen and are fitted together. Leaving without
  fitting changes nothing.
- **Only values the simulation drives with,** each with its unit (`TruckFigures`). Top speed and climbing are not shown: only a drive tells them, and there is no code in the game that works them out.
- **Fitting** saves the game with the other parts and builds the place anew ([why](../architecture-decisions.md#38-another-part-is-fitted-by-saving-and-building-the-place-anew)). Job, cargo, setup,
  switches and a trailer on the hook come back as after a restart. A truck in the mud stays in the mud.
- **Not now, with the reason:** while the winch is hooked, while the truck rolls, on its side or roof, while nothing can be saved.
- **Switched off,** the truck is the factory's to the last digit from the moment the settings are left in the main menu (while driving: from the next start). The chosen parts stay in the saved game for later.
- **Each map has a truck with parts of its own,** as it has progress of its own (the large map is on trial too).
- **Larger tyres are drawn larger,** on today's truck and on the new model. There the whole wheel grows, the rim too: a stand-in until a size has a model of its own.
- **The trailer keeps its own tyres.** They used to be copied from the truck; now they are the factory's.
- **For the trial every part is there without owning it.** `Workshop` can buy and own, but refuses to sell what has no price, and nothing about owning is saved.

Test: `garage`, and three groups without Unity (parts, reading the save early, the workshop).

## What is missing

| | |
|---|---|
| More parts | Three to begin with. No engine; suspension and paint are not places yet |
| Time | How long the loading page takes after fitting: not measured on a phone |
| Place | It works wherever the truck stands. Whether only at the depot is the owner's choice |
| Saving | Fitted parts are saved, without a new version of the [saved game](../save-system.md). Owned ones are not, as long as nothing can be bought |
| The look | The stronger winch and the axles look like the factory's. Mudguards do not change with the tyres |
| Garage page | Paint, suspension and a choice of trucks. The look is a proposal and not yet agreed |
| Raised air intake | After [water](../roadmap.md#a-simulation-engine) (A16) |

## Decisions of the owner before it goes on

None of them is taken by the trial.

1. Which parts come first. Proposed: axles, tyres and the winch, because they change most how it drives off-road.
2. Prices. A job pays a few hundred dollars today; nothing has been compared.
3. Whether parts can be sold again, and whether they belong to one truck or to all.
4. Whether parts are fitted anywhere, as now, or only at the depot.
