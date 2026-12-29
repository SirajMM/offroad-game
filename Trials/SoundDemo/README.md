# The sound of the truck, to listen to

The real simulation core drives the 6x6 without Unity, and the voice of the game (`Assets/Offroad/Core/Sound`) makes the sound from its state. No
recordings. Only the body is simpler than in the game: it goes along a line, up and down, and nods.

    dotnet run -c Release --project Trials/SoundDemo -- outside.wav states.csv cab.wav engine.wav

writes 62 seconds three times: from outside, from the cab, and the engine alone to compare. It prints for each second what the truck does, how loud each part is and
what struck, and checks that the engine stays in front, nothing clicks or is overdriven, and the same drive always sounds the same.

| From | What |
|---|---|
| 0 s | Idling |
| 2.5 s | Gravel: through the gears up to 46 km/h |
| 16 s | Off the pedal, then braking |
| 21 s | Mud |
| 26 s | Deep mud: stuck, wheels spinning |
| 32 s | The winch pulls it out; from 37 s on the wheels help |
| 41 s | A climb on earth |
| 50 s | Rock: slowly over boulders |
| 56 s | Rock: too fast, a spring hits its stop, wheels drop out |
| 60 s | Idling |

**Whether it sounds good is for ears to decide.**
