# The sound of the truck, to listen to

The real simulation core drives the 6x6 without Unity, and the voice of the game (`Assets/Offroad/Core/Sound`) makes the sound from its state. No
recordings.

    dotnet run -c Release --project Trials/SoundDemo -- outside.wav states.csv cab.wav

writes 66 seconds twice, from outside and from the cab, and checks the outside one: the right note for the engine speed, louder when pulling, no clicks, the same
drive always the same. **Whether it sounds good is for ears to decide.**
