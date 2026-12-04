FALSE EXIT - LED SEQUENCE CODE SCREEN / UNITY URP

This shader is linked to your supplied LEDSeq.cs. Your existing LEDButton.cs
and its interaction remain in your project. No replacement puzzle or input
controller is needed. Code digits come from ShowRandomCode() in LEDSeq;
the shader never generates its own random answer.

SETUP
1. Extract this ZIP and import FalseExit_LEDCode_Shader_URP.unitypackage.
   Alternatively, copy its Assets/FalseExit/LEDCode folder into your project.
2. Replace the CONTENTS of your existing LEDSeq.cs with ReplacementScripts/LEDSeq.cs.
   Keep the same filename, location and existing .meta file so scene references
   and existing LED button assignments survive. Do not add a second LEDSeq class.
   The unitypackage intentionally contains only shader/material assets, not LEDSeq.
3. Assign FE_LEDCode_Cyan to the mesh for the small ACCESS CODE screen.
   Use FE_LEDCode_Wide for the long upper screen, or adjust Screen Aspect to
   the screen's physical width divided by its height.
4. On your existing LEDSeq component, set Code Screen Renderer to that screen's
   MeshRenderer. Set Code Screen Material Index to its material slot, usually 0
   for a separate mesh. If the screen is part of a larger mesh, use its screen
   slot index; do not replace the machine body's material.
5. Keep your LED Buttons and round/timing settings. Code digits must be 0..9.
   The shader uses exactly four digits. The old Random Code Digits TMP fields
   are optional: clear them when you want the shader display only.
6. Play. Your existing interaction starts the puzzle, exactly as before.
   Repeat every round correctly. Only the final success reveals the code.

SCREEN STATES
Idle: four dashes, INPUT LOCKED.
Playback: four dashes, WATCH LIGHTS, playback progress.
Player input: four dashes, REPEAT ORDER, input progress.
Wrong order: amber, WRONG ORDER; your existing replay loop then repeats the round.
All rounds solved: the generated digits, CODE UNLOCKED.

The shader never exposes the digits merely because a progress bar reaches 100%.
The displayed 4431 in the preview is an example, not a hardcoded gameplay code.
Leading zeros are preserved. Extra LED presses after success leave the solved
code unchanged. Use LEDSeq.ResetPuzzle() to clear it for a deliberate restart.
ResetPuzzle stops the sequence and waits for a new button press to start again.
Disabling the component during a round returns it to idle. Disabling/re-enabling
after success retains the revealed code until ResetPuzzle or scene reload.

INTEGRATION DETAILS
- ShowRandomCode still uses your minRandomCode / maxRandomCode values.
- It generates four digits even if no TMP references are assigned.
- Existing assigned TMP labels receive the SAME four generated digits.
- IsSolved reports whether the full puzzle was completed.
- GeneratedCode returns the four-digit string (example: "0431"), or an empty
  string before generation/reset. Other systems can read this if needed.
- The script uses a per-material MaterialPropertyBlock on the chosen Renderer,
  leaving the shared material asset and other material slots unchanged.
- No extra camera, collider, player input, Canvas, texture or font is required.

MATERIAL SETTINGS
Shader menu: False Exit > Screens > LED Code Reveal.
Screen Aspect controls layout proportions. Start with 3.2 for the small display,
or 5 for a long strip. Brightness and cyan/code/amber colors are editable.
Show Header and Show Status can be turned off for a smaller, cleaner screen.
Scanlines, noise, flicker, vignette and curvature are adjustable or can be zero.
The state, digits and progress shown in the Material Inspector are only previews;
LEDSeq overrides them on its Renderer while the game runs.

MAPPING
The screen's UV0 should cover 0..1. For a screen using an atlas region, use
UV Scale XY Offset ZW to map it into 0..1. For an atlas rectangle starting at
(u0,v0) with size (w,h), use (1/w, 1/h, -u0/w, -v0/h).
Flip X or Flip Y corrects mirrored or upside-down screen UVs. A separate Quad
slightly in front of the display is an option if the original screen has no
separate material slot. Face its visible side toward the player.

FILES
Assets/FalseExit/LEDCode/Shaders/FalseExit_LEDCodeReveal.shader: self-contained
procedural unlit shader; only Unity's URP Core.hlsl include is required.
Assets/FalseExit/LEDCode/Materials: compact and wide screen materials.
ReplacementScripts/LEDSeq.cs: your updated puzzle script, replace in place.
Preview: images rendered from the actual HLSL outside Unity.
Documentation/Validation.json: compile, rendering and behavior check results.

VALIDATION
HLSL effect compiled, SPIR-V checked, all states rendered, all ten digits checked.
Vertex, forward and depth pass syntax checked with Unity macro substitutes.
43 behavioral checks passed against the actual updated LEDSeq.cs with Unity API
substitutes, including no reveal on playback/wrong/intermediate rounds, exact
digit transfer, leading zeros, optional TMP, success persistence and reset.
The Unity Editor was not available here. Import and scene Play Mode testing
are still needed in your project.

Unity references:
https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@14.0/manual/writing-shaders-urp-basic-unlit-structure.html
https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/renderer/setpropertyblock
