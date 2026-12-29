NightCastle High-Altitude FarGround Asset Package (320x180, PPU=16)
================================================================

1. Unity Texture Importer Settings (ALL PNGs)
   - Pixels Per Unit: 16
   - Filter Mode: Point (no filter)
   - Compression: None
   - Generate Mip Maps: OFF
   - Wrap Mode:
       * Clouds/LuminanceIndex/* & Clouds/Preset_*/* : Repeat (seamless horizontal wrap!)
       * Backgrounds/* & Celestial/* : Clamp

2. Folder Structure
   - Backgrounds/
       * bg_highsky_{day,evening,night}_320x180.png   : Full composite sky + mountains + mist (reference/fallback)
       * sky_gradient_{day,evening,night}_320x180.png : Sky-only gradient (render behind celestial & clouds)
       * mountains_mist_{day,evening,night}_320x180.png : Transparent mountain + sea-of-mist cutout (render in front of clouds)
   - Clouds/
       * LuminanceIndex/ : 4-tone grayscale maps (64, 128, 192, 255) for URP 2D Palette-Remap Shader
       * Preset_Day / Preset_Evening / Preset_Night : Ready-to-use colored seamless 320x180 cloud tiers
       * IndividualSprites_Index/ : 6 intact separated cloud sprites (3 wispy + 3 cumulus) for custom placement
   - Celestial/
       * sun_disc_16x16.png, sun_glow_32x32.png
       * moon_full_16x16.png, moon_crescent_16x16.png, moon_glow_32x32.png
       * stars_phase_a_320x100.png, stars_phase_b_320x100.png

3. Recommended Sorting Order & Parallax (see farground_metadata.json)
   - -50 : Sky Gradient (0.00)
   - -45 : Stars Phase A/B (0.02)
   - -40 : Sun / Moon + Glow (0.02)
   - -35 : Clouds Tier 1 Upper Wispy (parallax 0.06, drift 0.6 px/s)
   - -30 : Clouds Tier 2 Mid Cumulus (parallax 0.12, drift 1.2 px/s)
   - -25 : Clouds Tier 3 Low Horizon (parallax 0.18, drift 1.8 px/s)
   - -20 : Mountains + Sea of Mist (0.20)

4. Cloud 4-Tone Palette Ramp HEX Values
   - Day     : #6C7E98 -> #9CAEC4 -> #D0DAE4 -> #F4F4EE
   - Evening : #482A52 -> #86445C -> #D0705C -> #FCB874
   - Night   : #18223C -> #283656 -> #44567A -> #6C80A4
