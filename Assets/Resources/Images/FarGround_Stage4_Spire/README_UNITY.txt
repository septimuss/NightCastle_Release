NightCastle Stage 4 Spire FarGround Asset Package (320x180, PPU=16)
===================================================================
Clear Day (07:30~15:30) -> Gathering Dusk (15:30~18:30) -> Heavy Rain & Lightning Night (20:30~04:30)

1. Target Folder in Unity
   Assets/Resources/Images/FarGround_Stage4_Spire/

2. Texture Importer Settings (Automated via Tools > NightCastle > Setup Stage4 Spire FarGround)
   - Pixels Per Unit : 16
   - Filter Mode     : Point (no filter)
   - Compression     : None
   - Mip Maps        : OFF
   - sRGB            : OFF (Linear) for Clouds/LuminanceIndex/* & Clouds/IndividualSprites_Index/*
   - Wrap Mode       : Repeat for Clouds/* and Weather/rain_* ; Clamp for Backgrounds/* and Weather/lightning_*

3. Cloud 4-Tone Palette Ramp HEX Values
   - Day        : #7C92AE -> #AEC0D6 -> #DEE8F0 -> #FAFAF6
   - Evening    : #382244 -> #70364E -> #BC6052 -> #F6AA68
   - NightStorm : #101624 -> #1C2638 -> #2E3C52 -> #485A72
   - Lightning  : #2A3852 -> #567092 -> #9CC2E0 -> #E8F8FF

4. Celestial Sprites
   Reuse existing Sun/Moon/Stars from Assets/Resources/Images/FarGround_HighSky/Celestial/
