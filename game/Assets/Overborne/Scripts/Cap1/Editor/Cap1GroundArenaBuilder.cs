using UnityEditor;
using UnityEngine;

/// <summary>
/// Construye el complejo circular de 5 salas y pasillos para los niveles a pie del Capítulo I,
/// con adornos de pared (tuberías, columnas, cajas apiladas) y sin solapamiento de texturas en el suelo.
/// </summary>
public static class Cap1GroundArenaBuilder
{
    const float WallHeight = 3.2f;
    const float WallThickness = 1.0f;

    public static void BuildCircularComplex(
        Material floorRoomMat,
        Material floorCorridorMat,
        Material wallMat,
        Material trimMat,
        Material pipeMat,
        Material crateMat)
    {
        var layoutRoot = new GameObject("CircularComplex_5Rooms");

        // 1. Pisos no solapados (top en Y = 0.0)
        // Sala 1 (Aterrizaje SW): X [-28..-10], Z [-28..-10]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala1_Aterrizaje", -28f, -10f, -28f, -10f, floorRoomMat);
        // Pasillo 1->2 (Sur): X [-10..10], Z [-22..-14]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_1_2", -10f, 10f, -22f, -14f, floorCorridorMat);
        // Sala 2 (Bahía SE): X [10..28], Z [-28..-10]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala2_Bahia", 10f, 28f, -28f, -10f, floorRoomMat);
        // Pasillo 2->3 (Este): X [15..23], Z [-10..10]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_2_3", 15f, 23f, -10f, 10f, floorCorridorMat);
        // Sala 3 (Reactor NE): X [10..28], Z [10..28]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala3_Reactor", 10f, 28f, 10f, 28f, floorRoomMat);
        // Pasillo 3->4 (Norte-Este): X [7..10], Z [15..23]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_3_4", 7f, 10f, 15f, 23f, floorCorridorMat);
        // Sala 4 (Núcleo Norte): X [-7..7], Z [12..26]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala4_Nucleo", -7f, 7f, 12f, 26f, floorRoomMat);
        // Pasillo 4->5 (Norte-Oeste): X [-10..-7], Z [15..23]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_4_5", -10f, -7f, 15f, 23f, floorCorridorMat);
        // Sala 5 (Arsenal NW): X [-28..-10], Z [10..28]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala5_Arsenal", -28f, -10f, 10f, 28f, floorRoomMat);
        // Pasillo 5->1 (Oeste): X [-23..-15], Z [-10..10]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_5_1", -23f, -15f, -10f, 10f, floorCorridorMat);

        // 2. Muros perimetrales de cada sala (dejando huecos exactos para los pasillos)
        var wallsRoot = new GameObject("WallsAndDecor");
        wallsRoot.transform.SetParent(layoutRoot.transform, false);

        // Sala 1: abierta al Este [-22..-14] y al Norte [-23..-15]
        BuildRoomWalls(wallsRoot.transform, "Sala1", -28f, -10f, -28f, -10f,
            openSouth: null, openNorth: (-23f, -15f), openWest: null, openEast: (-22f, -14f),
            wallMat, trimMat, pipeMat);

        // Sala 2: abierta al Oeste [-22..-14] y al Norte [15..23]
        BuildRoomWalls(wallsRoot.transform, "Sala2", 10f, 28f, -28f, -10f,
            openSouth: null, openNorth: (15f, 23f), openWest: (-22f, -14f), openEast: null,
            wallMat, trimMat, pipeMat);

        // Sala 3: abierta al Sur [15..23] y al Oeste [15..23]
        BuildRoomWalls(wallsRoot.transform, "Sala3", 10f, 28f, 10f, 28f,
            openSouth: (15f, 23f), openNorth: null, openWest: (15f, 23f), openEast: null,
            wallMat, trimMat, pipeMat);

        // Sala 4: abierta al Este [15..23] y al Oeste [15..23]
        BuildRoomWalls(wallsRoot.transform, "Sala4", -7f, 7f, 12f, 26f,
            openSouth: null, openNorth: null, openWest: (15f, 23f), openEast: (15f, 23f),
            wallMat, trimMat, pipeMat);

        // Sala 5: abierta al Este [15..23] y al Sur [-23..-15]
        BuildRoomWalls(wallsRoot.transform, "Sala5", -28f, -10f, 10f, 28f,
            openSouth: (-23f, -15f), openNorth: null, openWest: null, openEast: (15f, 23f),
            wallMat, trimMat, pipeMat);

        // 3. Muros de los pasillos
        // Pasillo 1->2 (horizontal Z=-14 y Z=-22, X [-10..10])
        BuildWallSegment(wallsRoot.transform, "P12_N", new Vector3(-10f, 0f, -13.5f), new Vector3(10f, 0f, -13.5f), true, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P12_S", new Vector3(-10f, 0f, -22.5f), new Vector3(10f, 0f, -22.5f), true, wallMat, trimMat, pipeMat);

        // Pasillo 2->3 (vertical X=14.5 y X=23.5, Z [-10..10])
        BuildWallSegment(wallsRoot.transform, "P23_W", new Vector3(14.5f, 0f, -10f), new Vector3(14.5f, 0f, 10f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P23_E", new Vector3(23.5f, 0f, -10f), new Vector3(23.5f, 0f, 10f), false, wallMat, trimMat, pipeMat);

        // Pasillo 3->4 (horizontal Z=14.5 y Z=23.5, X [7..10])
        BuildWallSegment(wallsRoot.transform, "P34_S", new Vector3(7f, 0f, 14.5f), new Vector3(10f, 0f, 14.5f), true, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P34_N", new Vector3(7f, 0f, 23.5f), new Vector3(10f, 0f, 23.5f), true, wallMat, trimMat, pipeMat);

        // Pasillo 4->5 (horizontal Z=14.5 y Z=23.5, X [-10..-7])
        BuildWallSegment(wallsRoot.transform, "P45_S", new Vector3(-10f, 0f, 14.5f), new Vector3(-7f, 0f, 14.5f), true, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P45_N", new Vector3(-10f, 0f, 23.5f), new Vector3(-7f, 0f, 23.5f), true, wallMat, trimMat, pipeMat);

        // Pasillo 5->1 (vertical X=-23.5 y X=-14.5, Z [-10..10])
        BuildWallSegment(wallsRoot.transform, "P51_W", new Vector3(-23.5f, 0f, -10f), new Vector3(-23.5f, 0f, 10f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P51_E", new Vector3(-14.5f, 0f, -10f), new Vector3(-14.5f, 0f, 10f), false, wallMat, trimMat, pipeMat);

        // 4. Cobertura y assets apilados (siempre ligeramente elevados para evitar z-fighting)
        var propsRoot = new GameObject("RoomPropsAndCover");
        propsRoot.transform.SetParent(layoutRoot.transform, false);

        // Cajas apiladas en esquinas de las salas
        CreateStackedCrates(propsRoot.transform, new Vector3(-25.5f, 0f, -12.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(25.5f, 0f, -25.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(25.5f, 0f, 25.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(-4.5f, 0f, 24.0f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(-25.5f, 0f, 25.5f), crateMat, trimMat);

        // Obstáculos/coberturas en el centro de cada sala (con offset Y > 0.2f para cero z-fighting)
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab", new Vector3(19f, 0.35f, -19f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Satelite_Chatarra.prefab", new Vector3(19f, 0.45f, 19f), 0.65f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab", new Vector3(0f, 0.35f, 19f), 0.75f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Roca_Estratificada.prefab", new Vector3(-19f, 0.35f, 19f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Asteroide_Mineral.prefab", new Vector3(0f, 0.38f, -18f), 0.48f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab", new Vector3(19f, 0.35f, 0f), 0.55f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Roca_Estratificada.prefab", new Vector3(-19f, 0.35f, 0f), 0.55f);
    }

    public static void BuildThreeRoomWavesArena(
        Material floorRoomMat,
        Material floorCorridorMat,
        Material wallMat,
        Material trimMat,
        Material pipeMat,
        Material crateMat,
        Material teleporterMat,
        Material gateBarMat,
        Material gateStatusMat,
        out Transform[] teleporterPads,
        out Cap1TreasureGate treasureGate)
    {
        var layoutRoot = new GameObject("WavesArena_3Rooms");

        // 1. Pisos no solapados
        // Sala 1 (Llegada de la Nave): X [-10..10], Z [-34..-18]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala1_Llegada", -10f, 10f, -34f, -18f, floorRoomMat);
        // Pasillo 1->2: X [-4..4], Z [-18..-12]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_1_2", -4f, 4f, -18f, -12f, floorCorridorMat);
        // Sala 2 (Gran Sala de Combate): X [-18..18], Z [-12..16]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala2_Combate", -18f, 18f, -12f, 16f, floorRoomMat);
        // Pasillo 2->3: X [-4..4], Z [16..22]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_2_3", -4f, 4f, 16f, 22f, floorCorridorMat);
        // Sala 3 (Sala de Tesoros): X [-12..12], Z [22..36]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala3_Tesoros", -12f, 12f, 22f, 36f, floorRoomMat);

        // 2. Muros y adornos
        var wallsRoot = new GameObject("WallsAndDecor");
        wallsRoot.transform.SetParent(layoutRoot.transform, false);

        BuildRoomWalls(wallsRoot.transform, "Sala1", -10f, 10f, -34f, -18f,
            openSouth: null, openNorth: (-4f, 4f), openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        BuildWallSegment(wallsRoot.transform, "P12_W", new Vector3(-4.5f, 0f, -18f), new Vector3(-4.5f, 0f, -12f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P12_E", new Vector3(4.5f, 0f, -18f), new Vector3(4.5f, 0f, -12f), false, wallMat, trimMat, pipeMat);

        BuildRoomWalls(wallsRoot.transform, "Sala2", -18f, 18f, -12f, 16f,
            openSouth: (-4f, 4f), openNorth: (-4f, 4f), openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        BuildWallSegment(wallsRoot.transform, "P23_W", new Vector3(-4.5f, 0f, 16f), new Vector3(-4.5f, 0f, 22f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P23_E", new Vector3(4.5f, 0f, 16f), new Vector3(4.5f, 0f, 22f), false, wallMat, trimMat, pipeMat);

        BuildRoomWalls(wallsRoot.transform, "Sala3", -12f, 12f, 22f, 36f,
            openSouth: (-4f, 4f), openNorth: null, openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        // 3. Cobertura y cajas apiladas en Sala 2 y Sala 3 (elevadas para cero z-fighting)
        var propsRoot = new GameObject("ArenaProps");
        propsRoot.transform.SetParent(layoutRoot.transform, false);

        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab", new Vector3(-6.5f, 0.35f, -3.5f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab", new Vector3(6.5f, 0.35f, -3.5f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Satelite_Chatarra.prefab", new Vector3(0f, 0.48f, 2.5f), 0.68f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Roca_Estratificada.prefab", new Vector3(-7.0f, 0.35f, 8.5f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Roca_Estratificada.prefab", new Vector3(7.0f, 0.35f, 8.5f), 0.72f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab", new Vector3(-8.5f, 0.38f, 32f), 0.70f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab", new Vector3(8.5f, 0.38f, 32f), 0.70f);

        CreateStackedCrates(propsRoot.transform, new Vector3(-15.5f, 0f, -9.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(14.5f, 0f, -9.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(-15.5f, 0f, 13.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(14.5f, 0f, 13.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(-9.5f, 0f, 24.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(8.5f, 0f, 24.5f), crateMat, trimMat);

        // 4. Plataformas teletransportadoras en el piso de Sala 2
        var padsRoot = new GameObject("TeleporterPads");
        padsRoot.transform.SetParent(layoutRoot.transform, false);
        Vector3[] padPositions =
        {
            new(-11.5f, 0.08f, -5.0f),
            new(11.5f, 0.08f, -5.0f),
            new(-12.5f, 0.08f, 3.0f),
            new(12.5f, 0.08f, 3.0f),
            new(-8.5f, 0.08f, 11.0f),
            new(8.5f, 0.08f, 11.0f)
        };
        teleporterPads = new Transform[padPositions.Length];
        for (int i = 0; i < padPositions.Length; i++)
        {
            var pad = new GameObject($"TeleporterPad_{i + 1}");
            pad.transform.SetParent(padsRoot.transform, false);
            pad.transform.position = padPositions[i];

            var baseDisc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseDisc.name = "Base";
            baseDisc.transform.SetParent(pad.transform, false);
            baseDisc.transform.localPosition = Vector3.zero;
            baseDisc.transform.localScale = new Vector3(2.8f, 0.06f, 2.8f);
            Object.DestroyImmediate(baseDisc.GetComponent<Collider>());
            if (wallMat != null) baseDisc.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var glowRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glowRing.name = "GlowCore";
            glowRing.transform.SetParent(pad.transform, false);
            glowRing.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            glowRing.transform.localScale = new Vector3(2.1f, 0.03f, 2.1f);
            Object.DestroyImmediate(glowRing.GetComponent<Collider>());
            if (teleporterMat != null) glowRing.GetComponent<MeshRenderer>().sharedMaterial = teleporterMat;

            teleporterPads[i] = pad.transform;
        }

        // 5. Barrera de láseres bloqueando el acceso a la Sala de Tesoros (Z = 18)
        treasureGate = BuildLaserGate(layoutRoot.transform, new Vector3(0f, 0f, 18.0f), wallMat, gateBarMat, gateStatusMat);
    }

    public static void BuildBossArena(
        Material floorRoomMat,
        Material floorCorridorMat,
        Material wallMat,
        Material trimMat,
        Material pipeMat,
        Material crateMat,
        Material gateLaserMat,
        Material gateStatusMat,
        Material pedestalGlowMat,
        out Cap1TreasureGate treasureGate)
    {
        var layoutRoot = new GameObject("BossArena_3Rooms");

        // Sala 1 (Llegada): X [-10..10], Z [-34..-18]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala1_Llegada", -10f, 10f, -34f, -18f, floorRoomMat);
        // Pasillo 1->2: X [-4..4], Z [-18..-12]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_1_2", -4f, 4f, -18f, -12f, floorCorridorMat);
        // Sala 2 (Gran Arena del Jefe): X [-19..19], Z [-12..18]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala2_Jefe", -19f, 19f, -12f, 18f, floorRoomMat);
        // Pasillo 2->3: X [-4..4], Z [18..24]
        CreateFloorRect(layoutRoot.transform, "Floor_Pasillo_2_3", -4f, 4f, 18f, 24f, floorCorridorMat);
        // Sala 3 (Cámara del Motor Mejorado): X [-11..11], Z [24..38]
        CreateFloorRect(layoutRoot.transform, "Floor_Sala3_Motor", -11f, 11f, 24f, 38f, floorRoomMat);

        var wallsRoot = new GameObject("WallsAndDecor");
        wallsRoot.transform.SetParent(layoutRoot.transform, false);

        BuildRoomWalls(wallsRoot.transform, "Sala1", -10f, 10f, -34f, -18f,
            openSouth: null, openNorth: (-4f, 4f), openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        BuildWallSegment(wallsRoot.transform, "P12_W", new Vector3(-4.5f, 0f, -18f), new Vector3(-4.5f, 0f, -12f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P12_E", new Vector3(4.5f, 0f, -18f), new Vector3(4.5f, 0f, -12f), false, wallMat, trimMat, pipeMat);

        BuildRoomWalls(wallsRoot.transform, "Sala2", -19f, 19f, -12f, 18f,
            openSouth: (-4f, 4f), openNorth: (-4f, 4f), openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        BuildWallSegment(wallsRoot.transform, "P23_W", new Vector3(-4.5f, 0f, 18f), new Vector3(-4.5f, 0f, 24f), false, wallMat, trimMat, pipeMat);
        BuildWallSegment(wallsRoot.transform, "P23_E", new Vector3(4.5f, 0f, 18f), new Vector3(4.5f, 0f, 24f), false, wallMat, trimMat, pipeMat);

        BuildRoomWalls(wallsRoot.transform, "Sala3", -11f, 11f, 24f, 38f,
            openSouth: (-4f, 4f), openNorth: null, openWest: null, openEast: null,
            wallMat, trimMat, pipeMat);

        // 4 Pilares sólidos tácticos en Sala 2 (bloquean rayo láser, línea de visión y provocan stun en embestida)
        var propsRoot = new GameObject("ArenaCoverPillars");
        propsRoot.transform.SetParent(layoutRoot.transform, false);
        Vector3[] pillarCoords =
        {
            new(-8.5f, 0f, -3.5f),
            new(8.5f, 0f, -3.5f),
            new(-8.5f, 0f, 9.5f),
            new(8.5f, 0f, 9.5f)
        };
        for (int i = 0; i < pillarCoords.Length; i++)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = $"CoverPillar_{i + 1}";
            pillar.transform.SetParent(propsRoot.transform, false);
            pillar.transform.position = pillarCoords[i] + Vector3.up * 1.65f;
            pillar.transform.localScale = new Vector3(2.4f, 3.2f, 2.4f);
            if (wallMat != null) pillar.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "Trim";
            cap.transform.SetParent(pillar.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            cap.transform.localScale = new Vector3(1.12f, 0.08f, 1.12f);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            if (trimMat != null) cap.GetComponent<MeshRenderer>().sharedMaterial = trimMat;
        }

        CreateStackedCrates(propsRoot.transform, new Vector3(-16.5f, 0f, -9.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(15.5f, 0f, -9.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(-16.5f, 0f, 15.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(15.5f, 0f, 15.5f), crateMat, trimMat);

        // Pedestal del Motor Mejorado en Sala 3 (Z = 31)
        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "EnginePedestal";
        pedestal.transform.SetParent(propsRoot.transform, false);
        pedestal.transform.position = new Vector3(0f, 0.45f, 31f);
        pedestal.transform.localScale = new Vector3(2.6f, 0.45f, 2.6f);
        if (wallMat != null) pedestal.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

        var pedRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedRing.name = "PedestalGlow";
        pedRing.transform.SetParent(pedestal.transform, false);
        pedRing.transform.localPosition = new Vector3(0f, 0.96f, 0f);
        pedRing.transform.localScale = new Vector3(0.85f, 0.12f, 0.85f);
        Object.DestroyImmediate(pedRing.GetComponent<Collider>());
        if (pedestalGlowMat != null) pedRing.GetComponent<MeshRenderer>().sharedMaterial = pedestalGlowMat;

        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab", new Vector3(-8.5f, 0.38f, 34f), 0.70f);
        PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Cristales_Voxel.prefab", new Vector3(8.5f, 0.38f, 34f), 0.70f);

        // Barrera láser bloqueando Sala 3 (Z = 20)
        treasureGate = BuildLaserGate(layoutRoot.transform, new Vector3(0f, 0f, 20.0f), wallMat, gateLaserMat, gateStatusMat);
    }

    static Cap1TreasureGate BuildLaserGate(Transform parent, Vector3 pos, Material wallMat, Material laserMat, Material statusMat)
    {
        var gateGo = new GameObject("TreasureRoomGate");
        gateGo.transform.SetParent(parent, false);
        gateGo.transform.position = pos;

        var gateBlocker = gateGo.AddComponent<BoxCollider>();
        gateBlocker.center = new Vector3(0f, 1.6f, 0f);
        gateBlocker.size = new Vector3(8.0f, 3.2f, 0.8f);

        for (int side = -1; side <= 1; side += 2)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = side < 0 ? "Emitter_L" : "Emitter_R";
            post.transform.SetParent(gateGo.transform, false);
            post.transform.localPosition = new Vector3(side * 3.85f, 1.6f, 0f);
            post.transform.localScale = new Vector3(0.45f, 3.2f, 0.55f);
            Object.DestroyImmediate(post.GetComponent<Collider>());
            if (wallMat != null) post.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
        }

        var lasersRoot = new GameObject("LaserBeams");
        lasersRoot.transform.SetParent(gateGo.transform, false);

        for (int row = 0; row < 4; row++)
        {
            var hBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hBeam.name = $"LaserH_{row + 1}";
            hBeam.transform.SetParent(lasersRoot.transform, false);
            hBeam.transform.localPosition = new Vector3(0f, 0.55f + row * 0.68f, 0f);
            hBeam.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            hBeam.transform.localScale = new Vector3(0.14f, 3.85f, 0.14f);
            Object.DestroyImmediate(hBeam.GetComponent<Collider>());
            if (laserMat != null) hBeam.GetComponent<MeshRenderer>().sharedMaterial = laserMat;
        }

        for (int b = -2; b <= 2; b++)
        {
            var vBeam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            vBeam.name = $"LaserV_{b + 3}";
            vBeam.transform.SetParent(lasersRoot.transform, false);
            vBeam.transform.localPosition = new Vector3(b * 1.45f, 1.6f, 0f);
            vBeam.transform.localScale = new Vector3(0.11f, 1.5f, 0.11f);
            Object.DestroyImmediate(vBeam.GetComponent<Collider>());
            if (laserMat != null) vBeam.GetComponent<MeshRenderer>().sharedMaterial = laserMat;
        }

        var statusBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        statusBar.name = "StatusLight";
        statusBar.transform.SetParent(gateGo.transform, false);
        statusBar.transform.localPosition = new Vector3(0f, 3.15f, 0f);
        statusBar.transform.localScale = new Vector3(7.9f, 0.22f, 0.42f);
        Object.DestroyImmediate(statusBar.GetComponent<Collider>());
        var statusRenderer = statusBar.GetComponent<MeshRenderer>();
        if (statusMat != null) statusRenderer.sharedMaterial = statusMat;

        var gate = gateGo.AddComponent<Cap1TreasureGate>();
        gate.Configure(gateBlocker, statusRenderer, lasersRoot);
        return gate;
    }

    public static void BuildSafeZoneRoom(
        bool isMerchant,
        Material floorRoomMat,
        Material wallMat,
        Material trimMat,
        Material pipeMat,
        Material crateMat,
        Material accentMat)
    {
        var root = new GameObject(isMerchant ? "SafeZone_Merchant" : "SafeZone_Workshop");

        // Sala única acogedora 26 x 24 (X [-13..13], Z [-12..12])
        CreateFloorRect(root.transform, "Floor_SafeRoom", -13f, 13f, -12f, 12f, floorRoomMat);

        var wallsRoot = new GameObject("WallsAndDecor");
        wallsRoot.transform.SetParent(root.transform, false);
        BuildRoomWalls(wallsRoot.transform, "Safe", -13f, 13f, -12f, 12f,
            null, null, null, null, wallMat, trimMat, pipeMat);

        var propsRoot = new GameObject("Props");
        propsRoot.transform.SetParent(root.transform, false);
        CreateStackedCrates(propsRoot.transform, new Vector3(-10.5f, 0f, 9.5f), crateMat, trimMat);
        CreateStackedCrates(propsRoot.transform, new Vector3(10.0f, 0f, -9.5f), crateMat, trimMat);

        if (isMerchant)
        {
            var counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counter.name = "TradeCounter";
            counter.transform.SetParent(propsRoot.transform, false);
            counter.transform.position = new Vector3(5.5f, 0.58f, 3.2f);
            counter.transform.localScale = new Vector3(4.2f, 1.12f, 1.0f);
            if (wallMat != null) counter.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var counterStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counterStrip.name = "CounterGlow";
            counterStrip.transform.SetParent(counter.transform, false);
            counterStrip.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            counterStrip.transform.localScale = new Vector3(1.02f, 0.12f, 1.04f);
            Object.DestroyImmediate(counterStrip.GetComponent<Collider>());
            if (accentMat != null) counterStrip.GetComponent<MeshRenderer>().sharedMaterial = accentMat;

            PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Satelite_Chatarra.prefab", new Vector3(10f, 0.45f, 9f), 0.55f);
        }
        else
        {
            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bench.name = "WorkshopBench";
            bench.transform.SetParent(propsRoot.transform, false);
            bench.transform.position = new Vector3(5.5f, 0.55f, 5.5f);
            bench.transform.localScale = new Vector3(3.6f, 1.05f, 1.5f);
            if (wallMat != null) bench.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            var holo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            holo.name = "WorkshopHolo";
            holo.transform.SetParent(bench.transform, false);
            holo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            holo.transform.localRotation = Quaternion.Euler(20f, 35f, 15f);
            holo.transform.localScale = new Vector3(0.32f, 0.55f, 0.32f);
            Object.DestroyImmediate(holo.GetComponent<Collider>());
            if (accentMat != null) holo.GetComponent<MeshRenderer>().sharedMaterial = accentMat;

            PlaceObstacleProp(propsRoot.transform, "Assets/Overborne/Ambiente/Obstaculos/Prefabs/Columna_Fragmentada.prefab", new Vector3(10f, 0.35f, 9f), 0.65f);
        }
    }

    static void CreateFloorRect(Transform parent, string name, float minX, float maxX, float minZ, float maxZ, Material mat)
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = name;
        floor.transform.SetParent(parent, false);
        float w = maxX - minX;
        float d = maxZ - minZ;
        floor.transform.position = new Vector3((minX + maxX) * 0.5f, -0.5f, (minZ + maxZ) * 0.5f);
        floor.transform.localScale = new Vector3(w, 1f, d);
        if (mat != null) floor.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void BuildRoomWalls(
        Transform parent,
        string prefix,
        float minX,
        float maxX,
        float minZ,
        float maxZ,
        (float a, float b)? openSouth,
        (float a, float b)? openNorth,
        (float a, float b)? openWest,
        (float a, float b)? openEast,
        Material wallMat,
        Material trimMat,
        Material pipeMat)
    {
        BuildHorizontalWallWithOpening(parent, prefix + "_S", minX, maxX, minZ - 0.5f, openSouth, wallMat, trimMat, pipeMat);
        BuildHorizontalWallWithOpening(parent, prefix + "_N", minX, maxX, maxZ + 0.5f, openNorth, wallMat, trimMat, pipeMat);
        BuildVerticalWallWithOpening(parent, prefix + "_W", minZ, maxZ, minX - 0.5f, openWest, wallMat, trimMat, pipeMat);
        BuildVerticalWallWithOpening(parent, prefix + "_E", minZ, maxZ, maxX + 0.5f, openEast, wallMat, trimMat, pipeMat);
    }

    static void BuildHorizontalWallWithOpening(
        Transform parent, string name, float minX, float maxX, float z, (float a, float b)? opening,
        Material wallMat, Material trimMat, Material pipeMat)
    {
        if (!opening.HasValue)
        {
            BuildWallSegment(parent, name, new Vector3(minX, 0f, z), new Vector3(maxX, 0f, z), true, wallMat, trimMat, pipeMat);
            return;
        }
        var (oa, ob) = opening.Value;
        if (oa > minX + 0.2f)
            BuildWallSegment(parent, name + "_L", new Vector3(minX, 0f, z), new Vector3(oa, 0f, z), true, wallMat, trimMat, pipeMat);
        if (ob < maxX - 0.2f)
            BuildWallSegment(parent, name + "_R", new Vector3(ob, 0f, z), new Vector3(maxX, 0f, z), true, wallMat, trimMat, pipeMat);
    }

    static void BuildVerticalWallWithOpening(
        Transform parent, string name, float minZ, float maxZ, float x, (float a, float b)? opening,
        Material wallMat, Material trimMat, Material pipeMat)
    {
        if (!opening.HasValue)
        {
            BuildWallSegment(parent, name, new Vector3(x, 0f, minZ), new Vector3(x, 0f, maxZ), false, wallMat, trimMat, pipeMat);
            return;
        }
        var (oa, ob) = opening.Value;
        if (oa > minZ + 0.2f)
            BuildWallSegment(parent, name + "_B", new Vector3(x, 0f, minZ), new Vector3(x, 0f, oa), false, wallMat, trimMat, pipeMat);
        if (ob < maxZ - 0.2f)
            BuildWallSegment(parent, name + "_T", new Vector3(x, 0f, ob), new Vector3(x, 0f, maxZ), false, wallMat, trimMat, pipeMat);
    }

    static void BuildWallSegment(
        Transform parent,
        string name,
        Vector3 start,
        Vector3 end,
        bool horizontal,
        Material wallMat,
        Material trimMat,
        Material pipeMat)
    {
        float length = horizontal ? Mathf.Abs(end.x - start.x) : Mathf.Abs(end.z - start.z);
        if (length < 0.2f) return;

        Vector3 center = (start + end) * 0.5f;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector3(center.x, WallHeight * 0.5f + 0.01f, center.z);
        wall.transform.localScale = horizontal
            ? new Vector3(length, WallHeight, WallThickness)
            : new Vector3(WallThickness, WallHeight, length);
        if (wallMat != null) wall.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

        // Adorno: franja superior de acento
        var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        trim.name = name + "_Trim";
        trim.transform.SetParent(parent, false);
        Object.DestroyImmediate(trim.GetComponent<Collider>());
        trim.transform.position = new Vector3(center.x, WallHeight + 0.08f, center.z);
        trim.transform.localScale = horizontal
            ? new Vector3(length + 0.1f, 0.14f, WallThickness + 0.18f)
            : new Vector3(WallThickness + 0.18f, 0.14f, length + 0.1f);
        if (trimMat != null) trim.GetComponent<MeshRenderer>().sharedMaterial = trimMat;

        // Adorno: columnas en extremos y centro si es largo
        int pillarCount = length >= 8f ? 3 : 2;
        for (int i = 0; i < pillarCount; i++)
        {
            float t = pillarCount == 1 ? 0.5f : (float)i / (pillarCount - 1);
            Vector3 pPos = Vector3.Lerp(start, end, t);
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = $"{name}_Col_{i}";
            pillar.transform.SetParent(parent, false);
            pillar.transform.position = new Vector3(pPos.x, (WallHeight + 0.35f) * 0.5f + 0.02f, pPos.z);
            pillar.transform.localScale = new Vector3(1.28f, WallHeight + 0.35f, 1.28f);
            if (wallMat != null) pillar.GetComponent<MeshRenderer>().sharedMaterial = wallMat;
        }

        // Adorno: tuberías paralelas en la cara del muro
        if (length >= 3.0f)
        {
            for (int row = 0; row < 2; row++)
            {
                var pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pipe.name = $"{name}_Pipe_{row}";
                pipe.transform.SetParent(parent, false);
                Object.DestroyImmediate(pipe.GetComponent<Collider>());
                float y = 2.0f + row * 0.52f;
                pipe.transform.position = new Vector3(center.x, y, center.z);
                pipe.transform.rotation = horizontal ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f);
                pipe.transform.localScale = horizontal
                    ? new Vector3(0.22f, length * 0.48f, 1.24f)
                    : new Vector3(1.24f, length * 0.48f, 0.22f);
                if (pipeMat != null) pipe.GetComponent<MeshRenderer>().sharedMaterial = pipeMat;
            }
        }
    }

    static void CreateStackedCrates(Transform parent, Vector3 basePos, Material crateMat, Material trimMat)
    {
        var group = new GameObject("StackedCrates");
        group.transform.SetParent(parent, false);
        group.transform.position = basePos;

        CreateCrate(group.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 1.0f, 1.1f), 8f, crateMat);
        CreateCrate(group.transform, new Vector3(1.2f, 0.45f, 0.2f), new Vector3(0.95f, 0.85f, 0.95f), -12f, crateMat);
        CreateCrate(group.transform, new Vector3(0.45f, 1.48f, 0.1f), new Vector3(0.85f, 0.82f, 0.85f), 22f, trimMat);
    }

    static void CreateCrate(Transform parent, Vector3 localPos, Vector3 scale, float rotY, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.transform.SetParent(parent, false);
        c.transform.localPosition = localPos;
        c.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        c.transform.localScale = scale;
        if (mat != null) c.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void PlaceObstacleProp(Transform parent, string assetPath, Vector3 pos, float scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        GameObject go = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
    }
}
