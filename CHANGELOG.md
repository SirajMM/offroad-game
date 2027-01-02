# Changelog

Newest first. Tags in brackets.

## Not released

- **Fixed, on trial: with the trailer hooked, a change of the tyres in the pause menu no longer saves a wrong pull on the hook.** Time stands still there, so the new pull is not known yet; the file held none, or that of the last start. Now it holds what the hook carried before the change. [Figures](docs/results/2027-01-02-computer-giving-pulls.md#the-pull-that-is-saved).
- **The check that listens for cracks now finds one that comes in one direction only,** such as when one looks out of the cab but not back in. Only the check was changed, not the sound. [What it finds and what not](docs/results/2027-01-01-computer-echo-check.md#each-direction-by-itself).
- **The trailer's check gives the same number in every run,** so one run now shows whether a change has altered how the trailer drives. Only the check was changed, not the game. [What it was](docs/results/2027-01-01-computer-trailer-wheels.md#todays-trailer-to-the-bit).
- **Tyres that give way, on trial and switched off: a game saved on today's tyres keeps its winch cable, and the trailer's small wheel holds back less in deep mud.** The truck is let down where it stood instead of being set down anew beside it: its wheels are then up to 6 mm from where they stood, before up to 29, and a truck that hangs on its cable no longer drops 2 cm. The small wheel took 92 % of what presses on it instead of 60; in deep mud the cable now
  pulls 4.0 instead of 5.7 kN. Run in Unity on a computer, not on a phone. [What it was](docs/results/2027-01-02-computer-jockey-and-saves.md).
- **On trial: a self-driving test that is cut off no longer switches off the new forest the player chose.** The mark that guards the start of the forest had one name for both.
- **Tyres that give way, on trial and switched off: a wheel now feels when the truck nods or leans over it.** Over a crest at 30 km/h each wheel pressed about 1 kN too hard on the ground. Truck, trailer, solid axles and rear pair. Drives on these tyres change.
  [Figures](docs/results/2027-01-02-computer-giving-turn.md).
- **Tyres that give way, on trial and switched off: truck and trailer turn round the right middle.** Their wheels now weigh where they are and not in the middle of the body, which makes the truck a little slower to lean and to turn. In the game their free fall on one cable is right in all directions. [Figures](docs/results/2027-01-02-computer-giving-body.md).
- **Tyres that give way, on trial and switched off: winch and trailer hook now nod the truck as hard as they pull,** also when they pull level. Worked out without Unity; in the game one check still fails, the full trailer parked on 20 degrees. [Figures](docs/results/2027-01-02-computer-giving-pulls.md).
- **Fixed, on trial: on tyres that give way a trailer with its nose up is pushed back down as it should be.** The ground pushed in the line of the wheel's middle instead of where the tyre touches. Parked on a slope, the full trailer nods about a quarter less, worked out without Unity. [Figures](docs/results/2027-01-02-computer-giving-pulls.md#what-was-wrong-under-the-trailer).
- **Tyres that give way, on trial and switched off: the wheels of the truck no longer jump in deep mud, and the winch cable presses and lifts as hard as it pulls.** From about 15 to 20 km/h in deep mud a wheel pressed by up to 20 kN harder and lighter in turn, and the truck stood too high. Now it
  stands deeper and is held back more, as it should be. On solid axles and with the rear axles as a pair too, since 2 January. Worked out without Unity; in the game only short parts were run. [Figures](docs/results/2027-01-01-computer-giving-loads.md).
- **The trailer stands in the same mud as the truck, on trial and switched off:** with measured soils or the new tyres under the truck, the trailer's wheels now sink, roll and give way by the same laws. Behind the truck, in its track, a full trailer holds back half as much in mud as before; where its wheels tread untouched ground, much more. Today's trailer
  is the same to the bit. Run in Unity on a computer, not on a phone. [Figures](docs/results/2027-01-01-computer-trailer-wheels.md), [how](docs/plans/trailer-wheels.md), [question](docs/plans/open-decisions.md#110-the-trailer-follows-the-trucks-trials).
- **Recovering and carrying logs can be heard, on trial and switched off:** Settings, SOUND, "Recovery". The cable strikes when it comes tight and falls when it goes loose, the brake of the drum rubs when the truck is let down on it, logs knock against their stakes and creak, the play of the
  drivetrain is taken up when the load comes back, joined axles click, loaded springs rub. Everything follows the simulation; how loud and how high is judgement, and nobody has listened yet. Off, the sound is the same to the bit.
  [What follows what](docs/plans/sound-and-environment.md#recovering-and-carrying), [question](docs/plans/open-decisions.md#90-the-sound-of-recovery).
- **Tyres that give way, on trial: when a saved game no longer fits the ground, the truck is set down with a much shorter pause.** With the rear axles as a pair 76 ms became 12 on average and 444 became about 30 at the worst of 60 rough places, in the editor; no phone was measured. It stands in balance within the same limits as before, and no longer slides aside by up to 21 mm while it is set down; only where it finds no balance exactly there it may still stand a little aside. Set down twice in the same place it now stands the same to the bit, wherever it was before. Today's wheels are untouched. [Figures](docs/results/2027-01-01-computer-quick-rest.md).
- **Tyres that bend to the side, on trial and switched off:** Settings, TRUCK, "Tyres that bend", only together with the new tyres. The side gives as much as that of a measured off-road tyre, and the load moves with it: across a slope the truck leans further and tips about 3 degrees sooner. Less
  air costs less speed on a road than before, by a measured law. [Figures, sources and what is open](docs/plans/bending-tyres.md), [questions](docs/plans/open-decisions.md#81-tyres-that-bend).
- **Fuel that weighs and can run out, on trial and switched off:** Settings, LOADS, "Fuel tank", WEIGHS. What is burned no longer presses on the wheels, up to 250 kg, most of it on the right. An empty tank stops the engine as a stall does, and the starter turns it in vain. Nobody can fill it
  yet. COUNTS stays as it was. [Figures](docs/plans/engine-stall.md#fuel-that-weighs), [question](docs/plans/open-decisions.md#80-out-of-fuel).
- **Consumption is compared with published figures:** 26 l for 100 km at 60 km/h and 38 l with a stop each kilometre, against 24 to 34 and 35.8. Nothing was changed for it. [What it proves](docs/plans/engine-stall.md#consumption).
- **Fixed: the way shown no longer leads back through the mud one just came out of.** It took the shortest way and did not ask where the truck looks, on roads where none can turn round. Now it goes on the way the truck looks; backing up counts three times as long, so whoever drove past a place by
  40 m is still led back. Time and pay of the jobs are as they were. [Why so](docs/architecture-decisions.md#61-the-way-shown-asks-where-the-truck-looks).
- **Fixed: the winch panel no longer calls a cable loose that pulls.** The pull of the simulation comes and goes from step to step, and the panel read single steps: half of the time "Cable loose" while it pulled 1 to 4 t. It now shows the mean, on the panel, in the new cab and in the picture of the
  cable, which no longer trembles. New word: "Tight, no pull", when the truck drives as fast as the drum turns. The pull itself is the same.
- **Whoever takes a job is told that the practice logs were taken off the truck.** They vanished without a word, and at the logging camp the same ones seemed to be loaded again.
- **The calm driving display, on trial:** LOAD and UNLOAD stand in the place of the speed, not over the rear of the truck; the pin over the goal is only shown where the goal is; and a sign shows where the winch cable is hooked, whose far end is drawn thick enough to be seen.
- **Fixed: a truck that is put down between two physics steps of one picture is no longer thrown up.** For one step its wheels were looked for where it stood before, deep in the ground, and pushed with up to 395 kN each. RECOVER by a player always came after the steps
  and was never hit (0 of 100 tries at four frame rates); tests were, by chance, and gave different ends for the same drive. Driving is the same to the bit. [What it was](docs/results/2027-01-01-computer-put-down.md).
- **New ground and truck, on trial: a better picture of the logging route.** Spruces have boughs of many small twigs, dark inside and light at the tips. Steep banks are no longer smeared into streaks. The mirrors of the cab show land and trees
  behind the truck, as an outline, where they showed empty sky. Same triangles and draw calls; phone not measured. [What changed and what did not get better](docs/results/2027-01-01-logging-route-picture.md).
- **A drive recorded on a phone is held against the limits by a script:** frame rate, graphics chip, main thread, physics step, worst frame, memory and its growth, heat, and the last five minutes against the first. Each is kept, broken or not
  measured ([how](docs/testing.md#the-session-for-picture-and-heat)). Tried on two drives of 30 December; the drive of 20 minutes without a cable has not been done yet.
- **Fixed, on trial: tyres that give way are no longer thrown out of deep mud,** and no longer pushed aside by the drop beside a rock. A rear wheel was pressed with up to 209 kN for a few steps, where its share is 20. Today's wheels are the same to the bit; for them [it is a question](docs/plans/open-decisions.md#59-out-of-deep-mud-with-todays-wheels).
  [What it was](docs/plans/tyre-contact.md#hits-that-no-ground-gave).
- **Tipping on solid axles, on trial, is worked out properly:** with axles that do not lean with the body and tyres that give. On a slope to the side these tyres now meet the ground where it is. [Figures](docs/results/2026-12-31-computer-weight-and-tipping.md#on-solid-axles).
- **Setting the truck down takes less time with the wheels on trial.** [Figures](docs/plans/rear-axles.md#setting-it-down).
- **A calmer driving display, on trial and switched off:** Settings, READING, "Driving display". On the way there is only what one drives with; standing, stuck or on its side the winch and the way back onto the wheels come as well. The wheels are
  shown while one sinks or spins, nothing is said twice, and in the cab the strip goes. The display of today stays beside it. [What was seen, and the rule](docs/plans/driving-display.md).
- **The two rear axles share their load, on trial and switched off:** Settings, "Rear axles as a pair", only together with the solid axles. Over a bump both carry alike, and over logs and humps wheels are in the air for less time, except with the heaviest load. No road is driven faster. Setting the truck down
  takes longer than it should. [Sources, figures and what is open](docs/plans/rear-axles.md).
- **Fixed, on trial: with the hardest setup an empty truck trembled while it stood,** on solid axles by 1 to 2 mm and on tyres that give way by 3. Both stand still now. Today's wheels were not concerned.
- **A stuck truck to find and pull out, on trial and switched off:** one truck without a driver beside the Forest Track, on the usual and on the large map. Both maps show it, the winch brings it onto the road. No job, no money.
  It is saved: the game can end in the middle of pulling it out and goes on there, [with the cable](docs/plans/recovery-and-progress.md#r4-the-stuck-truck-is-saved). [What is a stand-in, and what is to be decided](docs/plans/stuck-truck.md).
- **The trailer on trial has a small wheel under its drawbar:** down when it is let go, up on the hook. It rolls along when the winch pulls the trailer, so an empty one is now let down on gentle slopes too
  ([how](docs/plans/trailer.md#the-small-wheel)); that was D38. Its brakes hold it as before.
- **On trial: UPRIGHT brings a fallen trailer back onto the hook** also when it slid up to 2.5 m away from the truck in front of it. Before, only up to 1 m, and it could
  be set into the truck: both were thrown apart, which could cost the cargo.
- **Waves on water, in tests only, cost a tenth of what they did,** and nothing once the water is smooth. They look the same. Fixed on the way: waves that reached the edge of their square never ended. [Figures](docs/plans/water.md#what-the-waves-cost).
- **On trial: ruts on the routes make no garbage any more,** on fresh ground neither, and a step that puts old ruts away takes a third of the time. Saved ruts are the same to the byte and load as before.
  [Figures](docs/plans/route-ruts.md#no-garbage-while-driving).
- **The land takes less memory:** 4.2 MB less on the large map on trial and 0.9 MB less on the usual one. Heights and grounds are the same to the bit, and finding the ground under the wheels is a little cheaper.
  [Figures](docs/plans/step-cost.md#what-was-taken-out).
- **On trial: tyres in measured soils lie as flat as printed footprints say.** They sink deeper than before, most of all in mud, and letting air out helps in sand and wet earth but hardly in mud. The truck still gets over all roads that were tried. Whether mud
  shall be like that is open. Today's driving is the same to the bit. [Figures](docs/plans/soil-pressure.md#changed-on-31-december-the-printed-footprint).
- **On trial: the new ground shows snow where the truck really slides as on snow.** Before, it showed snow on 319 m² of road that grips as gravel. Today's ground is as it was; how it could follow is [described](docs/plans/snow.md).
- **On trial: working out how deep a wheel stands in measured soil costs a fifth of what it did,** with the same result within a hundredth of a millimetre while a load is on the wheel.
- **A cooler phone, on trial and switched off:** the picture gets a little softer before the phone gets hot, and sharp again once it is cool. Driving is the same. Not tried on a phone yet.
  [When and how far](docs/plans/picture-and-heat.md#what-to-do-with-it).
- **The trailer can be used on the large map,** both on trial. Wherever it is left, or rolls to, the ground stays under it while the truck is far away. [How](docs/architecture-decisions.md#55-on-the-large-map-every-body-that-may-leave-the-player-keeps-ground-of-its-own).
- **Releases no longer carry what is on trial.** Its models, textures and shaders went into every build, although nothing of it can be chosen in a release; now only development builds have them. [What a build holds](docs/performance.md#what-a-build-holds), [how](docs/architecture-decisions.md#53-what-is-on-trial-is-packed-through-the-scene-of-a-development-build-not-through-resources).
- **The large map on trial starts sooner:** its heights come from a file, to the bit the same land, and all cores draw the picture of the map, on the usual map too. [Figures](docs/plans/map-cells.md#m2-measured).
- **The next session on a phone is prepared:** its script gives each run its settings, reads the clock of the graphics chip and the heat beside the times, and goes on without the cable. Not tried on a phone yet. [Steps](docs/testing.md#the-session-for-picture-and-heat).
- **Each kind of content has a proposed limit for memory,** and a test that names what is above it. [Limits and figures](docs/performance.md#limits-for-each-kind).
- **New places, on trial: logs on the truck and the trailer have sawn ends with year rings,** as in the pile they come from. They weigh and fall as before.
- **Fixed, in test builds only: white glare at the edge of mud** on the new ground, from the start place too. Since the road ends of 31 December single points there were not a number, and the glow made them into
  large white balls. The app on the phone, 23, is older than that. [Where it came from](docs/testing.md#points-that-are-not-a-number).
- **Fixed, on trial: steady sinking stood on two pages of the settings.**
- **On trial: when the winch lets the trailer down, the drum waits for it.** Before, a trailer that came to rest stood on its brakes above a metre of loose cable.
  Nothing changes at trees and posts.
- **A step of the physics is cheaper on the routes and in mud,** and drives the same to the bit: 10 % less time on two routes, about half in mud, on a computer. Not measured on a phone yet. [What a step costs](docs/plans/step-cost.md).
- **Fixed, on trial: larger tyres sank deeper in measured soils than small ones.** The spring answered to the sinking one step late, and its blows drove the wheel in. Both are worked out together now. Today's sinking is as it was.
  [Cause and figures](docs/plans/soil-pressure.md#changed-on-31-december-a-wheel-sinks-together-with-its-spring).
- **Measured: cross ruts,** blocks half a metre high, left and right in turn. The one place where parts tell trucks apart, though not clearly. [Table](docs/plans/parts-and-roads.md).
- **Measured: which part gets over which road** ([table](docs/plans/parts-and-roads.md)). Today's truck gets over all of them, so no part opens a road yet; larger tyres save time and fuel in sand. Nothing in the driving changed.
- **On trial, for tests: a truck without a driver can have its parking brake on.** It opens while a cable pulls, and stops the truck when the pull ends.
- **The winch pulls the trailer, on trial** with the trailer of development builds: hook to its ring or its tail and winch it out of the mud or up a slope. The truck holds itself with its brakes, and slides when the ground does
  not hold. Hooked to trees and posts the winch pulls as before. [How](docs/plans/winch-moving.md).
- **A truck without a driver exists in a test:** it rolls, sinks, sleeps far from the player and wakes when somebody comes near, touches or pulls it. [What it is for](docs/plans/driverless-truck.md).
- **Damage of the truck, on trial and switched off** (A10): blows, falls, an engine turned too fast, a clutch that slips for long and water in the engine break engine, clutch, springs and tyres, and the truck drives accordingly.
  No prices. A line in the settings of development builds; switching it off repairs all. [What breaks when](docs/plans/damage.md).
- **Tyres that give way can be cut,** on trial with damage: when a stone or the ground presses one in as far as its rim, sooner with little air. It then stands lower and drives as a flat one.
  Springs do not break there yet. [How](docs/plans/damage.md#tyres-that-give-way).
- **Setting the truck down takes a quarter to a third less time** with the tyres and axles on trial, and it stands the same to the bit. In the editor, not on a phone.
- **Water on trial is truer** (A16): rear wheels run in the wake of the front ones, water goes along with the truck, the cab fills, and the place of the air intake is data. There is still no water in the game.
  [What is missing](docs/plans/water.md).
- **Differentials can be tried** in the settings of development builds: today's, plates, or torque sensing with a middle differential.
- **Fixed, on trial: the trailer's tyres follow the pressure set for the truck** at once. They kept the pressure from when the trailer was built, until the next start.
- **Fixed, on trial: a trailer that is switched on in the settings while the truck rolls** rolls along on its hook. It was locked to the truck standing still, which was a blow for both.
- **Several kinds of differential, on trial and switched off** (A11): open, locked, with friction plates, torque sensing, and a transfer case with a middle differential, as data of the truck. No truck has them; the usual one
  drives as before. [What each does](docs/plans/differentials.md).
- **Buttons that can be moved, on trial:** steering, pedals, switches and winch are dragged to where the thumbs are, for either hand, phones and tablets apart. None can be put over another one or off the screen. [How](docs/plans/movable-buttons.md).
- **One line for all new looks, on trial:** truck, forest, trees that give way and echo together. It changes nothing of how the truck drives.
- **Vibration that follows the truck, on trial and switched off:** hard blows, the winch at its limit, wheels that spin on the spot; seldom, and without a permission. Not felt on a phone yet. [What and when](docs/plans/vibration.md).
- **A page for sound in the settings, on trial with the sound itself:** all of it, truck, surroundings, and a tick for buttons that is off until somebody wants it. As loud as before for whoever changes nothing.
  The sound goes on when headphones come or go. [What Unity does at a call or with music](docs/plans/sound-and-environment.md#the-page-for-sound).
- **Ruts in the mud stay, on trial and switched off:** closed and opened again, the truck stands in the ruts it made. They lie in a file of their own, so nothing about them can harm the progress.
  [The ways compared](docs/architecture-decisions.md#50-ruts-are-kept-in-a-file-beside-the-progress-copied-in-the-frame-and-packed-outside-it).
- **Ruts along the routes, on trial, are copied a few at a time and packed and written on another thread,** instead of holding up the picture every 30 s.
- **Settings with more lines than fit can be moved with a finger.**
- **Fixed, trials that do not go together are refused with a word:** the tyres that give way on the large map, from either side, and switching the trailer off there while the cargo of a job lies on it on the usual map.
- **Less memory for the land:** a second copy of its heights, for the tyres on trial only, is made where such a tyre comes, not for all of the land in every build.
- **Fixed, on trial: the haze of the new forest, of the evening and of rain does not stay behind** when the game goes on in another place, such as the large map.
- **Fixed: what is on trial cannot act in a release,** also when an earlier development build stored the choice. Loose cargo and the bent winch cable would have. An option counts as on trial until it is written down as released.
- **Fixed, garage on trial: switching it on or off with a full storage loses nothing.** The place was built anew from the last save that had worked. Now it stays as it is, and the player reads why.
- **New ground, on trial: roads begin on the field without a line.** The last metres of the field are painted as the land behind it. [What made the line](docs/results/2026-12-31-road-ends-places-and-cab.md).
- **New ground, on trial: huts, logs, drums, crates and boards of the loading places** in a design of our own, with a lamp and a lit window in the evening. They stand where they stood, and what one bumps into is the same.
- **The truck on trial:** a fuel gauge while the tank on trial is switched on, light in the cab that comes in through the panes, and far steps that begin where they are not seen to change.
- **Echo, on trial and switched off:** rock beside the road throws the sound of the truck back after the time it needs for the way, a forest a little from everywhere, open country not at all. With it, wheels that go through
  water and clods of mud against the mudguards. A line in the settings of development builds, to be judged by ear. [How](docs/plans/sound-and-environment.md#echo-water-and-clods).
- **Fixed: the sound of the truck took twice as long to work out a few seconds after the last load,** and calm air 13 times as long, measured on a computer. What is heard is the same.
- **The trailer on trial can be heard:** its ring knocks in the hook when the truck goes from pulling to braking, empty boards rattle over bumps and are quiet under a load, and its tyres sound like the ground they are on.
  To be judged by ear. [What follows what](docs/plans/sound-and-environment.md#the-trailer).
- **The cab on trial sounds like a cab from the seat:** the room between its walls sings along with the engine, high tones stay outside, and it is one to nine decibels quieter than behind the truck. Outside nothing changed.
  To be judged by ear. [Figures](docs/plans/sound-and-environment.md#from-the-seat).
- **An engine that stalls is heard doing so,** in the stall trial of development builds: it is dragged down, shudders, dies and is silent; then the starter and the first uneven ignitions. Meanwhile wind and forest are heard better.
  Without the trial the sound is the same to the bit. To be judged by ear. [What follows what](docs/plans/sound-and-environment.md#the-engine-that-stalls).
- **A steering wheel on the screen, as a third way to steer** beside buttons and slider, in the settings under CONTROLS. It is turned with the thumb, 135 degrees to each side, and runs back when it is let go. Buttons
  stay the usual way, and whoever chose the slider keeps it. New: nobody has judged yet how it feels on a phone. [How it works](docs/plans/steering.md).
- **The slider for the steering is held until the thumb is lifted.** Before, the wheels went straight when the thumb slid a little off it in a bend.
- **The menu shows the truck and not the branches before it.** The camera of the main menu now knows how far the boughs of each tree reach, on the large map and in the new forest too, looks at wheels and frame as well,
  and finds a side, a distance and a height from which the truck is free. In the garage, on trial, trees between the camera and the truck give way while it is turned. [How it chooses](docs/plans/menu-camera.md).
- **A cab worth looking out of, in the truck on trial:** light walls, a dash with dials and warning lamps, and a screen that shows how steep the truck stands, diesel an hour, load, air in the tyres, and the
  cable while the winch is hooked. Everything on it is a value of the simulation; what the simulation does not have, such as a tank, is not shown. The dials light the cab at night.
- **The truck on trial is dirtier in a better way:** mud has a relief and is thrown up behind the wheels, and no two panels have quite the same paint.
- **New ground, on trial: the yard of the depot** is pressed and dark where trucks turn, with bark, damp patches and no ferns. The ground is as firm and flat as before.
- **New forest, on trial: less work for the same picture.** Far trees are painted only where they are and not on a whole empty sheet, and near trees before far ones. On a computer this saves no time that can
  be measured; on a phone it is not measured yet.
- **Trees give way on the large map too,** with the line "Trees in the way" of development builds.
- **The truck's wheels press evenly in sand and mud, on trial and switched off** (D35). Today their loads jump with every step there from about 3 m/s; with the trial they stay on the ground. A line in the settings of
  development builds. It changes how the truck drives in soft ground, so it waits for the owner. [Before and after](docs/plans/steady-sinking.md).
- **Fixed, on trial: the loaded trailer does not hop over humps in sand any more.** The rocker between its axles comes to a stop, as a real one does.
- **The engine stalls when one starts off in too high a gear on a hill,** in the stall trial. Before, the clutch slipped for as long as one liked. [When it goes and when it dies](docs/plans/engine-stall.md).
- **Measured soils, on trial: deep mud holds the truck more as it should.** The firm ground below it gives grip only to lugs that stand in it. [Figures](docs/plans/soil-pressure.md).
- **Weight on each wheel and tipping checked for every cargo,** on the truck and on the trailer, against a calculation (A13). Nothing changed. [Figures](docs/results/2026-12-31-computer-weight-and-tipping.md).
- **Fixed, on trial: the loaded trailer no longer trembles in sand.** It jumped from side to side with every step, 0.77 g to and fro; now 0.013 g while its wheels stay on the ground. They sank by a load that answered one step late.
  The truck was not changed. [How it was found](docs/results/2026-12-30-computer-trailer-trembling.md), and why the truck has a little of the same.
- **The engine can stall, on trial and switched off** (part of A10). Third choice for the gears in the settings of development builds: too slow for the gear one holds, the engine dies. Let go of the pedal, change down, press again.
- **A fuel tank, on trial and switched off** (part of A10). It counts what the engine burns, 300 l when full, and is kept in the saved game. An empty one stops nothing, and nobody can fill it: not decided.
  [Both](docs/plans/engine-stall.md).
- **Tyres that lose a little grip for each kilo under a heavy load can be tried** (A8), by a line in the settings of development builds; off as before. [What it changes](docs/plans/tyres.md#a8-grip-that-depends-on-load).
- **More of the truck compared with published figures** (A1, A2): 51 figures instead of 37, and for every value of truck and grounds the [reference data](docs/reference-data.md) say whether it has a source or is judged. No value changed.
- **Fixed: a truck that is put back up where its lost cargo lies stands on the ground, not on the crates.** Pieces under it go away; those beside it stay.
- **Fixed: a job given up while it is being loaded leaves nothing on the truck.** Before, what was loaded so far stayed there, with its weight.
- **A large map to play on, on trial and switched off** (part of D6 and D8). A line in the settings of development builds, under Place, starts the game on 2 by 2 km. The truck begins at a depot, all roads are
  connected, trees stand along them, and there is one delivery of 1.5 km. Ground and forest come and go round the truck, with little garbage. The large map has progress of its own; that of the usual map stays as it is.
  The trailer and the new forest are not there. Not measured on a phone. [What works and what is open](docs/plans/large-map-play.md).
- **A garage, on trial and switched off** (first step of B7, F1 and F3). With a line in the settings of development builds the main menu has a garage: the player's own truck, turned with a finger, what it has in
  four places, and three other parts: shorter axles, larger tyres, a stronger winch. It shows what each changes before it is fitted, and the truck then drives with it, also after a restart. Nothing has a price: that
  is not decided. Values without a published source are named as judged. Without it the truck is the factory's, to the last digit.
- **Fixed on phones: the game keeps adapting its resolution after "New game",** instead of staying at one until the app is started again. Loading is no longer counted as slow, so a new game does not begin
  less sharp than the last one ended.
- **Fixed on phones: no white ball under the truck in the menu.** Behind the loading page each effect sends out one grain, so that the phone has drawn it once; now it is taken away again.
- **New look, on trial: the ground is drawn after truck, plants and trees,** its depth before them, so that nothing is worked out that something else covers. The picture is the same. On a computer 5 to 9 % less time
  a picture on open ground and roads, nothing in dense forest and canyon; on a phone no clear gain.
- **Fixed, in test builds only: white points on the new ground and the new truck** that the glow made into balls of light. They came from pixels at the edge of flat triangles, up to 30,000 times as bright as they
  should be, and from the sun mirrored in rivets, handles and lamp glasses. On a real phone a few points of level rock and wood were not a number at all; corrected as well, and checked on the Galaxy S23 Ultra.
- **Trees give way where they hide the truck, on trial and switched off** (part of C10). A line in the settings of development builds. Only the picture changes: the tree keeps its body, its shadow and its use for
  the winch. Trunks no longer pull the camera close. Not measured on a phone.
- **Fixed, in test builds only:** truck and air were heard twice since two branches were joined on 30 December. Not in `main`.
- **Evening, night, headlights and rain, on trial and switched off** (first step of C2, C11, D5 and E4). Two lines in the settings of development builds. At night the beams light the road and the
  dials are lit from behind; rain falls round the truck, wets ground and paint, and is heard on the roof of the cab. For eye and ear only, the truck drives the same. Not measured on a phone.
- **Sinking by load and air pressure, on trial and switched off** (first step of A14, rest of A9). In sand, wet earth, grass and mud the wheels sink as published measurements of soils say; less air
  spreads the load and sinks less, and each further wheel presses the track a little deeper. Grip in
  sand, wet earth and mud follows from their strength. Deep mud does not yet hold the truck as it should. Third choice of the ruts line in the settings of development builds. Without it the truck drives as before.
- **Ruts along the routes, on trial and switched off** (first step of D1 and D2). On wet earth, grass, sand and snow the wheels leave ruts as deep as they sank, see them drawn on the ground, and roll
  more easily in them the second time. They are kept in a file beside the progress. A line under Settings in development builds. Not measured on a phone. Without it the truck drives as before, to the last bit.
- **Less air makes the new tyres softer** (A9, on trial and switched off). The loaded truck sits 5 cm into its tyres at 1 bar instead of 3, after published figures.
- **Solid axles, on trial and switched off** (first step of A7). Left and right wheel sit on one beam: a stone under one lifts its side, and both lean with it. Springs are 1.0 m apart, with a
  bar that keeps the truck as stiff against leaning as before. Third choice under Tyres in the settings of development builds. Without it the truck drives as before, to the last bit.
  Not yet measured on a phone.
- **Tyres that give way, on trial and switched off** (A6, first part of A9). The whole tread feels the ground instead of one point below the wheel, and tyre and wheel move for themselves between
  ground and spring. Development builds have a line for it in the settings, under Picture. Without it the truck drives as before, to the last bit. Not yet measured on a phone.
- **Wheels throw up what they drive on, on trial and switched off** (part of C5): clods of damp earth, clouds of sand and snow, instead of dry dust everywhere outside mud. For the picture only.
- **Three levels of picture quality on phones, on trial in development builds** (G1): saving, usual and fine. They change sharpness, edges, shadows and how early distant things get simpler;
  nothing is taken out of the world, and the truck drives the same to the bit on each (A3). "Usual" is the picture as it was. Not measured on a phone yet.
- **A second camera, low beside the front wheel,** in development builds (part of C10): settings, or two quick taps on the free picture, or V on a computer. A camera in the driver's eyes is
  prepared for a truck that has a cab inside; today's has none.
- The simulation tells how much diesel the engine burns, compared with published figures. Nothing in the game shows it yet, there is no tank, and the truck drives the same.
- **On trial, off:** gears by hand. In development builds a line in the settings adds two buttons, one gear up and one down. A gear that would turn the engine too fast goes in step by step while the truck slows. The
  clutch still works by itself and the engine cannot stall. As long as it is off the truck drives the same to the bit.
- **A trailer, on trial and switched off** (first part of A12): a body of its own with four wheels, springs, brakes and a coupling that turns like a real one. It can be hooked up, let go and set upright with a button, and is still there at the next start. The truck drives as before.
  What is missing is in [the plan](docs/plans/trailer.md).
- **A trailer left somewhere is found again, on trial with it:** a sign on the small map and the map page, yellow with cargo on it, and the way leads there first. With the trailer the way shown never turns round
  on a road. Before a job is taken, and before loading, the game says when it is not for the trailer: too heavy, or too steep in the sand. A loaded trailer is not let go where it would tip over.
  All eight jobs and four roads were driven with it ([figures](docs/plans/trailer-delivery.md#where-there-is-room)). Not tried on a phone.
- **Fixed, with the trailer on trial: opening and closing the game without driving no longer forgets how the trailer pulls on the hook.** It is needed so that both stand still at the next start.
- **Jobs with the trailer, on trial and switched off:** the third choice of Trailer in the settings of development builds. The cargo goes onto the trailer on the hook, and the card of the job says where
  the trailer has to stand ([plan](docs/plans/trailer-delivery.md)). Not tried on a phone.
- **Fixed:** giving up a job while it is being loaded left what was loaded so far on the truck, with its weight.
- **Cargo that slides on the bed, on trial and switched off** (part of A12): when friction and lashings are not enough it slides to the boards and takes the balance with it. Where it lies is kept in the saved game, and a hard knock against a board harms it.
  What is missing is in [the plan](docs/plans/loose-cargo.md).
- **Water that lifts and holds back a truck, on trial, not in the game** (first step of A16): only tests have some. In one the truck drives through a brook with waves, foam and spray. [Plan](docs/plans/water.md).
- **A winch cable that lies against trunks, on trial and switched off** (part of A12). A line in the settings of development builds. A saved game keeps which trunks it lies against. With it on, the pull no longer flutters from step to step. [What it does and what is missing](docs/plans/winch-path.md).
- **A map of 2 by 2 km, on trial and only in tests** (towards D8 and A17): the ground comes and goes in squares round the truck, and it drives the same to the bit as with all of it there.
  Bare ground, not on a phone yet. [What was measured](docs/plans/large-map.md).
- **On trial, only in tests:** trees and rocks along 900 m of road on that map, which come and go with the ground, can be hit and winched to, and leave every drive the same.
  They cost a lot to draw, a fifth to a third less since trees far away have a simpler shape. [What was measured](docs/plans/forest-stream.md).
- **Rules for truck parts** (base of F3), with tests: a part is data and changes the values the simulation uses. There are no parts in the game yet. [Plan](docs/plans/truck-parts.md).
- **The app is called WILDGRADE and has an icon of its own,** a ridge with a tyre track, drawn for this project. The app ID stays, so an update keeps the progress.
- **Less garbage while driving, and a steady look at lost cargo** (0.12). The way to the goal, worked out twice a second, is written into lists that are used again, and so are the triangles of mud that
  changes between near and far (D29, part of D20). The ways are the same as before. The camera no longer jumps into the truck when lost cargo lies in front of it (D30); walls and ground still hold it back.
- **New interface, second step, in development builds only:** map, jobs, routes, truck setup and receipt are now in the new look too, so with it no old page is left. The map
  is moved with one finger and made larger with two; a job or route chosen in the list is shown on the map, and a place or road touched on the map is chosen in the list. What cannot
  be done now says why, such as "Unload first". Giving up a job asks once more. The truck setup says in one line what each value does. A new best result is named on the receipt.
  Releases keep the old pages. Not yet measured on a phone.
- **A test run that checks nothing fails now.** Before, a misspelled part, or two parts together that only run alone, ended with "passed" without having tested anything. The part `timing` only measured and
  therefore always failed; it has checks of its own now.
- **Wind and forest can be heard,** in development builds, still to be judged by ear. The wind comes in gusts, grows with height and with one's own speed; needles rustle where
  trees stand. Without recordings, and no wind pushes the truck. The sound can move into the cab and out again without a crack, and does with the view from the seat.
- **The drive can be heard, not only the engine,** in development builds, still to be judged by ear. Gears whine at the pitch at which their teeth meet and knock when the
  load changes direction; tyres sound different on gravel, earth, mud, sand, snow and rock, by speed, load, slip and depth of each wheel; the winch sinks in pitch
  the harder it pulls; springs are heard at their stops. All of it follows the simulation and changes nothing in it.
- **The truck can be heard,** in development builds for now. Engine, exhaust, turbocharger, gears, tyres on stones and in mud, brake air and winch are worked out from
  the simulation, without recordings. It does not change how the truck drives.
- **A new interface, first step, in development builds only:** main menu, new game that asks first and keeps a copy of the old progress, settings, a loading page that says what is
  being done, pause, a driving display, pedals that show how far they are pressed. For phones and tablets, left-handed too, with larger text and controls. Everything it shows comes
  from the simulation. Releases keep the old interface, and development builds can switch back to it. Not yet measured on a phone.
- **One place to read the truck, one check for every command** (0.12). Displays, effects and the coming sound read a copy of the truck's state and cannot change how it
  drives. Pedals, steering, winch, load and "Go to start" are checked where they arrive. The scripted drive is the same to the bit.
- **How the game shall look is written down:** standards, interface, vehicles, landscapes, ground, light, budgets and checks for every larger change of the
  picture, from the owner's reference boards ([visual direction](docs/visual-direction/README.md)). The boards themselves are not in the repository.
- **Tried on a branch, not part of the game:** a prototype of richer ground and forest, in six parts that can each be switched off: plants, stones and twigs
  round the camera, mud that crumbles and holds water, haze by height and distance, broken rocks, firs with light in them, and land that keeps its
  detail far away. The shape that wheels touch is the same, and so is the drive.
- **Plan, agreed by the owner:** a master roadmap with seven workstreams side by side, rules for working like that, a first full-quality delivery as
  the measure, and the look of the interface. Nothing of it is built. All earlier milestones stay.
- **Tried, not part of the game:** Unity 6000.3, the interface in three technologies, an engine sound made from the simulation. Written down: what a
  truck model has to bring, and new limits for memory for each class of phone.
- Measured: the benchmark drive of phase 1.4 on the Galaxy S23 Ultra, as fast as before. "Go to start" with cargo on board, with a real mouse click.
- **The map, the jobs and the start of the scene are taken apart** into parts with one job each, connected in one place. Players see no
  difference: the built scene, the map picture and a played session with its saved file are the same to the bit. A test keeps classes
  from knowing each other in a circle.
- Fixed: starting the scene again with the map open left the game standing still. No player could reach this.
- **Jobs, cargo, places and ground are data.** They stand in three lists in assets instead of in the code, and name each other by ID.
  Nothing changes for players: every distance, time, pay, weight and grip is the same to the bit, and so is the drive. A list that
  cannot be is refused with the reason. Renaming a place no longer loses its buildings.
- A saved running job goes on when jobs, cargo and places stand in another order or have other names on the screen (tested).
- **Trucks are data.** Every value of the truck is in one asset instead of in the code. The truck drives exactly as before: a drive
  of 4000 physics steps gives the same bits. A truck that cannot be is refused with a list of what is wrong.
- A permanent rule for choosing technology: compare modern Unity technology with what exists, write the choice down, and
  adopt only what is ready for production.
- **Saved games** in one checked file with a backup instead of single settings. New in it: the running job with its cargo and
  damage, the truck's place, switches and winch, and the chosen route. Money and results of version 0.1 are taken over. Damaged,
  unreachable and newer files are told apart, and none of them is ever overwritten by an empty game.
- After a start the truck stands exactly as it stood, on slopes, in mud, on rocks, loaded and on the winch cable.
- A saved truck whose springs, load or ground have changed since is set down gently in balance instead of jumping or rolling
  away. A rock or wall at its place moves it a few metres. A truck lying on its side still lies there: a restart is no recovery.
- Best results belong to a job's ID, not to its place in the list.
- Fixed: cargo lost while unloading was still paid.
- Fixed: the picture could turn less sharp for half a minute after coming back from another app.
- A game that cannot start shows a page with the reason instead of an empty sky, and builds stop when a material is missing.
- New tests: restarts, broken starts, changed vehicles and ground, killing the app while it saves, and measurements of
  saving, physics, frames and memory. `tools/phone-check.sh` runs them on a phone, after a backup of the player's progress.

## 28 December 2026 (`foundation-complete`)

- Documents: architecture, roadmap, testing, performance, Android build, instructions for AI assistants. The README now
  names the exact Unity version and points to them.
- First phone speed results kept in `docs/results`.
- Development protocol for people and AI sessions in `CLAUDE.md` and `.claude/rules`.
- Lists of technical debt and of architecture decisions. The Android document names the exact tool versions Unity asks
  for and proposes development and release builds. The performance document explains the phone settings and has test
  scenarios.
- Licence: Apache-2.0. The Poly Haven files stay under CC0.
- GitHub runs the physics, assembly and repository checks for every pull request.
- A permanent vision for the game, and a roadmap compared with it.
- The repository is online and public, with files for contributors, a new README and third-party notices.
- Test code is in an assembly of its own and no longer in release builds. The rest of the game has assemblies too, and
  the physics tests check who may use what.
- Two Android builds: development, and a release check that is not for distribution. They put project settings back.
- Android builds use the tools Unity Hub installs. The way around them, with another JDK and NDK, is gone.
- Tested again on a Galaxy S23 Ultra: all routes at 60 frames a second, winch, cargo and driving pass. The
  owner's ten checks by hand pass too.
- A plan for phase 1.1: saving, start, and physics after a slow frame. Nothing of it is built yet.

## 28 December 2026 (`phase0-baseline`)

- Phones: simpler trees and mud far away, resolution that adapts, everything drawn once behind a loading screen, buttons
  that work while other fingers drive, larger panels.
- Rock on the hills is worked out only where it shows.
- Speed test on the phone, and an Android test build from the Offroad menu.

## 28 December 2026 (`audit-baseline`)

First version under version control:

- A 6x6 truck with simulated tyres, engine, gearbox, differentials and suspension, and a setup panel
- Mud that keeps ruts; sand, snow, rock, gravel, grass and wet earth
- Four routes through generated hills, a map, a winch
- Eight delivery jobs with cargo that can be damaged or lost
- 86 physics checks without Unity, and self-driving checks in Unity
