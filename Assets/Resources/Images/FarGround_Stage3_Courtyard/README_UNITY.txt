NightCastle Stage 3 Courtyard FarGround Asset Pack
===================================================

1. 압축 해제 경로 (Unity 프로젝트 루트 기준):
   Assets/Resources/Images/FarGround_Stage3_Courtyard/

2. 포함 에셋 (320x180 네이티브, Point / Uncompressed / No MipMaps):
   - Backgrounds/sky_gradient_{day,evening,night}_320x180.png        (Wrap: Clamp)
   - Backgrounds/mountains_mist_{day,evening,night}_320x180.png      (Wrap: Repeat)
   - Backgrounds/far_outer_walls_{day,evening,night}_320x180.png     (Wrap: Repeat)
   - Backgrounds/mid_castle_facilities_{day,evening,night}_320x180.png (Wrap: Repeat)
   - Backgrounds/near_right_spire_{day,evening,night}_320x180.png    (Wrap: Clamp)
   - farground_stage3_courtyard_metadata.json

3. 기존 공용 에셋 재사용 (중복 포함 안 함):
   - Assets/Resources/Images/FarGround_HighSky/Celestial/*
   - Assets/Resources/Images/FarGround_HighSky/Clouds/LuminanceIndex/*

4. Unity 에디터 자동 설정 메뉴 (지시서 적용 후 실행):
   1) Tools > NightCastle > Setup Stage3 Courtyard FarGround (Textures + Materials + Prefab)
   2) Stage3_1 / Stage3_2 / Stage3_3 씬을 각각 열고:
      Tools > NightCastle > Swap To Stage3 Courtyard In Active Scene (Safe Rollback)
