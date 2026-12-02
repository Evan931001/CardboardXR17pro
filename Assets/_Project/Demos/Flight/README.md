# Flight Simulator — native source port

This replaces the earlier flight prototype with a C# port of the supplied
`擬真飛行模擬器.html`. The original is preserved unchanged at
`Reference/Flight/original.html`. No browser engine, JavaScript runtime or network
request is used by the flight demo.

## Source mapping

| Original HTML | Unity implementation |
| --- | --- |
| `FS` six-degree-of-freedom model | `SourceFlightPhysics.cs`: original aerodynamic coefficients, mass/fuel, propeller thrust, gyro inertia, stall/buffet, sprung gear, braking, contacts and overload failures; 120 Hz fixed step |
| `AP` control loops and phases | `SourceFlightPilot.cs`: hold, takeoff, climb, enroute, orbit, final, flare, rollout and go-around; commands surfaces and throttle, never moves the plane directly |
| Heightfield, two airfields, scenery, plane | `SourceFlightWorld.cs`: same noise/elevations, airport locations, deterministic trees/houses/clouds, high-wing airplane dimensions and articulated surfaces |
| Start menu, controls and HUD | `SourceFlightSession.cs`, `SourceFlightHud.cs`, `SourceFlightPointer.cs`: runway/air start, all three weather options, assistance, flight instruments, warnings, touchdown grade and destination goal |
| VR cockpit panel and messages | `SourceFlightCockpit.cs`: world-space instruments on the aircraft, rendered through the existing calibrated stereo rig |
| Engine, airflow, stall and crash audio | `SourceFlightSound.cs`: native synthesized audio and filters |

The simulation keeps the HTML's right-handed coordinates internally. Only the
rendering boundary reflects Z. This avoids reversing elevator, rudder or camera
behavior while translating Three.js rotations to Unity.

## Controls

- Phone: left throttle, right pitch/roll stick, rudder below the stick. Each has an
  independent touch ID; throttle, stick and rudder can be held simultaneously.
  Flaps, trim and brake are on the left. Drag the center in cockpit view to look.
- Desktop: arrows pitch/roll, A/D rudder, W/S or wheel throttle, Shift full throttle,
  Ctrl idle, F/R flaps, Q/E trim, Space brakes. Right-drag to look in the cockpit.
- Z toggles hold, X toggles the automatic A-to-B route. J/L changes hold heading,
  I/K altitude, U/O speed. Moving a flight control takes over from autopilot.
- V cycles chase/cockpit/ground views, H assistance, P pause, N restart, M mute,
  ? help, B VR. The menu offers manual flight or automatic VR passenger mode.
- VR: a tap recenters the head reference; two taps leave VR. Flight instruments
  stay in the cockpit instead of being pasted over the two eye images.
- Return to the lobby is available from the start screen, flight toolbar and pause
  screen. Leaving restores the rig, phone settings overlay and prior audio listener.

The app uses the new Input System only. IMGUI draws the phone HUD, while button
presses, held controls and taps are read explicitly through the Input System;
player interaction does not depend on legacy `GUI.Button` events.

## Verification

Run the original, unmodified JavaScript model as the reference:

```sh
node Tools/check-flight-reference.mjs
```

Run Unity 6000.6.11f1 with `-runTests -testPlatform EditMode -testFilter SourceFlight`.
For screenshot evidence run without `-batchmode`; Unity's batch mode does not
capture the Game view's GUI. Results and screenshots belong under `outputs/`,
not in the shipped app.

The checks cover:

- Runway and airborne states after ten seconds against the original HTML values.
- Automatic takeoff after sixty seconds and the complete route to a stop on B.
- Coordinate reflection and airport elevations, crash/reset behavior.
- Loading the actual Core and Flight scenes and all three production cameras.
- Touching Start, Pause and Resume using synthetic Input System touch events.
- Simultaneous throttle/stick/rudder, released controls and autopilot takeover.
- Complete route using the actual terrain, obstacle map and default 6 kt wind.
- The tracked-head/cockpit transform, stereo instrument visibility and cleanup.

## Rendering and device limits

Unity recreates the original geometry and UI layout; it is not pixel-identical to
WebGL. The material lighting, runway paint, cloud texture filtering and synthesized
audio filters are native equivalents. Phone controls include a return-to-lobby
button that the standalone HTML did not need. The keyboard/touch scheme is the
source scheme; the previous prototype's gamepad mapping is not used.

Editor screenshots and simulated touches do not prove iPhone performance, physical
sensor behavior or lens comfort. These still need a test on the user's iPhone and
viewer. An exported Xcode project is not an IPA; the macOS workflow must finish and
its resulting unsigned IPA must be signed before installation.

## Font

Chinese UI uses bundled Noto Sans CJK TC Regular, distributed under SIL OFL 1.1.
The font and license are in `Resources`; see `Reference/Flight/README.md` for
provenance. The app does not rely on Windows-only or device-specific font names.
