# Trial: new forest and truck on a phone

29 December 2026, Galaxy S23 Ultra, development build, truck standing on the forest road (route 0 at 122 m), 85 % resolution, 2x MSAA, limit of 60 pictures a second, 3.5 s each.
**Work** is the time of the graphics chip times its clock, read four times a second; the time alone misleads, because the phone picks a slower clock when it can.

| Shown | Graphics chip | Clock | Work, million cycles | Main thread |
|---|---|---|---|---|
| Today (3 times) | 12.5 to 12.6 ms | 295 MHz | 3.7 | 7.8 to 7.9 ms |
| Cover | 13.5 ms | 348 MHz | 4.7 | 8.6 ms |
| Floor | 13.1 ms | 401 MHz | 5.2 | 8.8 ms |
| Trees | 13.6 ms | 220 MHz | 3.0 | 7.8 ms |
| Land / road / shade | 13.4 / 13.8 / 13.6 ms | 295 MHz | 4.0 / 4.1 / 4.0 | 7.9 to 8.0 ms |
| Mud / air / rocks / firs | 12.4 to 12.9 ms | 295 MHz | 3.7 to 3.8 | 7.8 to 8.1 ms |
| **All (twice)** | **16.4 to 16.5 ms** | **348 MHz** | **5.7** | 9.5 to 9.7 ms |
| Truck of the trial, land of today (once) | 13.4 ms | 295 MHz | 3.95 | 8.1 ms |

- 60 pictures a second were kept with everything on, **with nothing left**: the chip was 98 to 99 % busy.
- The phone lowered its highest allowed clock during the run from 615 to 348 MHz, with thermal status 0. One step lower (295 MHz) would give about 19 ms, near 50 pictures a second. That is worked out, not measured.
- Preparing took 0.43 s on the phone.
- **Not measured:** driving, the canyon, truck and forest together, a long run.
