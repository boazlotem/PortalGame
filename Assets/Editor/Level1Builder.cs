#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// בונה את שלב 1 אוטומטית: Tools > Portal Game > Build Level 1
// יוצר סצנה חדשה (Assets/Scenes/Level1.unity), תגיות, שכבות, ספרייטים, Prefabs,
// את המפה עם Tilemaps, ואת כל האובייקטים עם המחלקות שלך מחוברות.
// הסקריפט מוצא את המחלקות שלך לפי שם, אז הוא לא נשבר אם מחלקה חסרה:
// במקרה כזה הוא מדלג ומדווח ב-Console.
public static class Level1Builder
{
    const string GenFolder = "Assets/Generated";
    const string ScenePath = "Assets/Scenes/Level1.unity";

    static readonly string[] Tags = { "Player", "Enemy", "Turret", "Drone", "EnemyShield", "PlayerShield" };
    static readonly string[] Layers = { "Ground", "Portalable", "Player", "Enemy", "Bullet", "Box", "Laser" };

    static readonly List<string> warnings = new List<string>();
    static Sprite square, circle;
    static Material spriteMat;
    static TileBase tile;
    static PhysicsMaterial2D noFriction;

    // צבעים
    static readonly Color MetalColor = new Color(0.27f, 0.27f, 0.26f);
    static readonly Color WhiteColor = new Color(0.86f, 0.86f, 0.83f);
    static readonly Color PlayerColor = new Color(0.11f, 0.62f, 0.46f);
    static readonly Color RobotColor = new Color(0.89f, 0.29f, 0.29f);
    static readonly Color TurretColor = new Color(0.64f, 0.18f, 0.18f);
    static readonly Color DroneColor = new Color(0.83f, 0.33f, 0.49f);
    static readonly Color ShieldColor = new Color(0.7f, 0.7f, 0.66f);
    static readonly Color LavaColor = new Color(0.94f, 0.6f, 0.15f);
    static readonly Color SpikeColor = new Color(0.89f, 0.29f, 0.29f);
    static readonly Color LaserColor = new Color(1f, 0.2f, 0.2f, 0.85f);
    static readonly Color BoxColor = new Color(0.52f, 0.31f, 0.04f);
    static readonly Color DoorColor = new Color(0.33f, 0.29f, 0.72f);
    static readonly Color ButtonColor = new Color(0.5f, 0.47f, 0.87f);
    static readonly Color ExitColor = new Color(0.39f, 0.6f, 0.13f);
    static readonly Color BulletColor = new Color(0.98f, 0.78f, 0.46f);
    static readonly Color BlueColor = new Color(0.22f, 0.54f, 0.87f);
    static readonly Color OrangeColor = new Color(0.85f, 0.35f, 0.19f);
    static readonly Color Background = new Color(0.1f, 0.1f, 0.12f);

    [MenuItem("Tools/Portal Game/Build Level 1")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        warnings.Clear();

        EnsureTagsAndLayers();
        EnsureFolder("Assets/Scenes");
        EnsureFolder(GenFolder);
        CreateAssets();

        Physics2D.IgnoreLayerCollision(Layer("Bullet"), Layer("Bullet"), true);

        MakeBulletPrefab();
        MakeDronePrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        // טוענים את ה-Prefabs מהדיסק, כדי שההפניות יישמרו בסצנה
        GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GenFolder + "/Bullet.prefab");
        GameObject dronePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GenFolder + "/Drone.prefab");
        Type bulletT = FindType("Bullet");
        Type droneT = FindType("DroneEnemy");
        Component bulletComp = (bulletPrefab != null && bulletT != null) ? bulletPrefab.GetComponent(bulletT) : null;
        Component droneComp = (dronePrefab != null && droneT != null) ? dronePrefab.GetComponent(droneT) : null;
        if (bulletComp == null) warnings.Add("לא הצלחתי לטעון את Bullet.prefab: צריך לגרור אותו ידנית לשדה Bullet Prefab בכל Gun.");
        if (droneComp == null) warnings.Add("לא הצלחתי לטעון את Drone.prefab: צריך לגרור אותו ידנית לשדה Drone Prefab ב-DroneSpawner.");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---------- מפה ----------
        var grid = new GameObject("Grid", typeof(Grid));
        Tilemap metal = MakeTilemap(grid.transform, "Metal", "Ground", MetalColor);
        Tilemap white = MakeTilemap(grid.transform, "Portalable", "Portalable", WhiteColor);
        PaintLevel(metal, white);
        RefreshColliders(metal);
        RefreshColliders(white);

        Transform world = new GameObject("Level Objects").transform;
        Transform enemies = new GameObject("Enemies").transform;
        Transform patrolPoints = new GameObject("Patrol Points").transform;

        // ---------- פורטלים ----------
        Component bluePortal = MakePortal("BluePortal", BlueColor);
        Component orangePortal = MakePortal("OrangePortal", OrangeColor);
        Set(bluePortal, "linkedPortal", orangePortal);
        Set(orangePortal, "linkedPortal", bluePortal);

        // ---------- שחקן ----------
        GameObject player = MakePlayer(bulletComp, bluePortal, orangePortal, out Component shootComp);

        // ---------- קומה 1: לבה ורובוטים ----------
        MakeHazard("Lava", new Vector2(14.5f, 1.4f), new Vector2(9f, 0.8f), LavaColor, "Default", world);
        MakeRobot("Robot_1", 24.5f, 2.8f, 22f, 26.5f, false, bulletComp, enemies, patrolPoints);
        MakeRobot("Robot_2", 30f, 2.8f, 28f, 32.5f, false, bulletComp, enemies, patrolPoints);

        // ---------- קומה 2: קופסה, כפתור, דלת, צריח, רחפנים ----------
        Component door = MakeDoor(new Vector2(19.5f, 16.75f), world);
        MakeButton(new Vector2(23.5f, 14.1f), door, world);
        MakeBox(new Vector2(29.5f, 20.5f), world);
        MakeTurret(new Vector2(12.5f, 15.6f), bulletComp, enemies);
        Component spawner = MakeDroneSpawner(new Vector2(34.5f, 23f), droneComp, world);
        MakeSpawnTrigger(new Vector2(29f, 21.5f), new Vector2(4f, 2f), spawner, world);

        // ---------- קומה 3: לייזר, קוצים, רובוט עם מגן, יציאה ----------
        MakeHazard("Laser", new Vector2(15.5f, 31.5f), new Vector2(0.3f, 11f), LaserColor, "Laser", world);
        MakeHazard("Spikes", new Vector2(21f, 26.3f), new Vector2(8f, 0.6f), SpikeColor, "Default", world);
        MakeRobot("Robot_Shield", 31f, 26.8f, 27f, 35.5f, true, bulletComp, enemies, patrolPoints);
        MakeExit(new Vector2(37.5f, 27.5f), world);

        // ---------- מנהל, UI, מצלמה ----------
        var gm = new GameObject("GameManager");
        Add(gm, "GameManager");

        MakeWeaponWheel(shootComp);
        MakeCamera(player.transform);

        // הפורטלים מתחילים כבויים
        bluePortal.gameObject.SetActive(false);
        orangePortal.gameObject.SetActive(false);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuild();
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;

        foreach (var w in warnings) Debug.LogWarning("[Level1Builder] " + w);
        Debug.Log("[Level1Builder] Level 1 built: " + ScenePath);
        EditorUtility.DisplayDialog("Level 1",
            warnings.Count == 0 ? "השלב נבנה בהצלחה." : $"השלב נבנה עם {warnings.Count} אזהרות. פרטים ב-Console.",
            "OK");
    }

    // =====================================================================
    // המפה. כל אריח הוא יחידה אחת. (x, y) = הפינה השמאלית התחתונה של האריח.
    // קומה 1: y 2-12 | קומה 2: y 14-24 | קומה 3: y 26-36
    // =====================================================================
    static void PaintLevel(Tilemap metal, Tilemap white)
    {
        // מעטפת
        Fill(metal, 0, 0, 39, 0);
        Fill(metal, 0, 37, 39, 37);
        Fill(metal, 0, 0, 0, 37);
        Fill(metal, 39, 0, 39, 37);

        // ----- קומה 1 -----
        Fill(metal, 1, 1, 38, 1);          // רצפה
        Erase(metal, 10, 1, 18, 1);        // בור הלבה
        Fill(metal, 1, 2, 5, 5);           // משטח התחלה (גובה 6)
        Fill(metal, 7, 2, 8, 3);           // מדרגה קטנה כדי לחזור למשטח
        Patch(metal, white, 0, 6, 0, 9);   // קיר שמאלי לבן מעל משטח ההתחלה
        Fill(metal, 19, 2, 20, 2);         // עמוד מעבר ללבה
        Fill(white, 19, 3, 20, 3);         // החלק העליון של העמוד לבן
        Fill(metal, 35, 4, 38, 4);         // מדרגות לקומה 2
        Fill(metal, 30, 7, 33, 7);
        Fill(metal, 35, 10, 38, 10);

        // ----- תקרה 1 / רצפה 2 -----
        Fill(metal, 1, 13, 33, 13);
        Patch(metal, white, 29, 13, 33, 13);   // רצפה לבנה בקומה 2

        // ----- קומה 2 -----
        Fill(metal, 27, 19, 30, 19);       // מדף הקופסה (גבוה מדי לקפיצה)
        Fill(metal, 11, 14, 13, 14);       // בסיס הצריח
        Fill(metal, 1, 16, 4, 16);         // מדרגות לקומה 3
        Fill(metal, 6, 19, 9, 19);
        Fill(metal, 1, 22, 4, 22);

        // ----- תקרה 2 / רצפה 3 -----
        Fill(metal, 6, 25, 38, 25);
        Patch(metal, white, 26, 25, 31, 25);   // תקרה לבנה מעל מדף הקופסה
        Patch(metal, white, 8, 25, 11, 25);    // רצפה לבנה לפני הלייזר

        // ----- קומה 3 -----
        Patch(metal, white, 26, 37, 30, 37);   // תקרה לבנה אחרי הקוצים
    }

    // =====================================================================
    // אובייקטים
    // =====================================================================
    static GameObject MakePlayer(Component bulletComp, Component bluePortal, Component orangePortal, out Component shootComp)
    {
        var go = new GameObject("Player");
        go.tag = "Player";
        go.layer = Layer("Player");
        go.transform.position = new Vector3(3.5f, 7.05f, 0);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 1.9f);
        col.sharedMaterial = noFriction;

        Visual(go.transform, "Visual", square, PlayerColor, Vector2.zero, new Vector2(0.9f, 1.9f), 3);

        var groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(go.transform, false);
        groundCheck.transform.localPosition = new Vector3(0, -0.95f, 0);

        var move = Add(go, "PlayerMovement");
        Set(move, "groundCheck", groundCheck.transform);
        Set(move, "groundLayer", Mask("Ground", "Portalable", "Box"));

        var portalGun = Add(go, "PortalGun");
        Set(portalGun, "bluePortal", bluePortal.transform);
        Set(portalGun, "orangePortal", orangePortal.transform);
        Set(portalGun, "allowedLayers", Mask("Ground", "Portalable"));

        var gun = Add(go, "Gun");
        Set(gun, "bulletPrefab", bulletComp);
        Set(gun, "damage", 10f);
        Set(gun, "fireRate", 0.25f);

        shootComp = Add(go, "PlayerShoot", "WeaponSwitcher");

        var traveller = Add(go, "PortalTraveller", "PortalTraveler");
        Set(traveller, "exitOffset", 1.1f);

        var health = Add(go, "Health");
        Set(health, "maxHealth", 100f);

        var carry = Add(go, "PlayerCarry");
        Set(carry, "boxLayer", Mask("Box"));
        Set(carry, "wallLayers", Mask("Ground", "Portalable"));
        Set(carry, "boxCheckRadius", 0.5f);

        return go;
    }

    static Component MakePortal(string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = new Vector3(-10, -10, 0);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.1f, 1.5f);
        col.isTrigger = true;
        Visual(go.transform, "Visual", square, color, Vector2.zero, new Vector2(0.15f, 1.5f), 5);
        Component portal = Add(go, "Portal");
        return portal != null ? portal : go.transform;
    }

    static void MakeRobot(string name, float x, float y, float leftX, float rightX, bool withShield,
                          Component bulletComp, Transform parent, Transform pointsParent)
    {
        var go = new GameObject(name);
        go.tag = "Enemy";
        go.layer = Layer("Enemy");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(x, y, 0);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var body = go.AddComponent<BoxCollider2D>();
        body.size = new Vector2(0.9f, 1.5f);
        body.sharedMaterial = noFriction;

        // טווח הראייה: בחזית בלבד, מתהפך יחד עם האויב
        var sight = go.AddComponent<BoxCollider2D>();
        sight.isTrigger = true;
        sight.offset = new Vector2(4f, 0f);
        sight.size = new Vector2(8f, 1.5f);

        Visual(go.transform, "Visual", square, RobotColor, Vector2.zero, new Vector2(0.9f, 1.5f), 3);
        Visual(go.transform, "Eye", square, Color.white, new Vector2(0.25f, 0.4f), new Vector2(0.2f, 0.2f), 4);

        var health = Add(go, "Health");
        Set(health, "maxHealth", 50f);

        var gun = Add(go, "Gun");
        Set(gun, "bulletPrefab", bulletComp);
        Set(gun, "damage", 10f);
        Set(gun, "fireRate", 1f);

        Add(go, "EnemyShooter");

        var left = new GameObject(name + "_LeftBound");
        left.transform.SetParent(pointsParent);
        left.transform.position = new Vector3(leftX, y, 0);
        var right = new GameObject(name + "_RightBound");
        right.transform.SetParent(pointsParent);
        right.transform.position = new Vector3(rightX, y, 0);

        var patrol = Add(go, "EnemyPatrol");
        Set(patrol, "moveSpeed", 2f);
        Set(patrol, "leftBound", left.transform);
        Set(patrol, "rightBound", right.transform);

        if (withShield)
        {
            var shield = new GameObject("Shield");
            shield.tag = "EnemyShield";
            shield.layer = Layer("Enemy");
            shield.transform.SetParent(go.transform, false);
            shield.transform.localPosition = new Vector3(0.75f, 0, 0);
            var sc = shield.AddComponent<BoxCollider2D>();
            sc.size = new Vector2(0.3f, 1.7f);
            Visual(shield.transform, "Visual", square, ShieldColor, Vector2.zero, new Vector2(0.3f, 1.7f), 4);
            var sh = Add(shield, "Health");
            Set(sh, "maxHealth", 40f);
        }
    }

    static void MakeTurret(Vector2 pos, Component bulletComp, Transform parent)
    {
        var go = new GameObject("Turret");
        go.tag = "Turret";
        go.layer = Layer("Enemy");
        go.transform.SetParent(parent);
        go.transform.position = pos;

        var body = go.AddComponent<BoxCollider2D>();
        body.size = new Vector2(0.9f, 0.9f);

        var beam = go.AddComponent<BoxCollider2D>();
        beam.isTrigger = true;
        beam.offset = new Vector2(4f, 0f);
        beam.size = new Vector2(8f, 1f);

        Visual(go.transform, "Visual", square, TurretColor, Vector2.zero, new Vector2(0.9f, 0.9f), 3);
        Visual(go.transform, "Beam", square, new Color(1f, 0.3f, 0.3f, 0.35f), new Vector2(4f, 0f), new Vector2(8f, 0.15f), 1);

        var health = Add(go, "Health");
        Set(health, "maxHealth", 60f);

        var gun = Add(go, "Gun");
        Set(gun, "bulletPrefab", bulletComp);
        Set(gun, "damage", 10f);
        Set(gun, "fireRate", 1.2f);

        Add(go, "EnemyShooter");
        var turret = Add(go, "Turret");
        Set(turret, "rotationSpeed", 40f);
    }

    static Component MakeDoor(Vector2 pos, Transform parent)
    {
        var go = new GameObject("Door");
        go.layer = Layer("Ground");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 5.5f);
        Visual(go.transform, "Visual", square, DoorColor, Vector2.zero, new Vector2(1f, 5.5f), 2);
        var door = Add(go, "Door");
        Set(door, "openOffset", 5f);
        Set(door, "movementSpeed", 3f);
        return door;
    }

    static void MakeButton(Vector2 pos, Component door, Transform parent)
    {
        var go = new GameObject("PressureButton");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, 0.6f);
        col.offset = new Vector2(0f, 0.3f);
        Visual(go.transform, "Visual", square, ButtonColor, Vector2.zero, new Vector2(1.8f, 0.2f), 2);
        var button = Add(go, "PressureButton");
        Set(button, "door", door);
        Set(button, "allowedLayers", Mask("Box"), optional: true);
    }

    static void MakeBox(Vector2 pos, Transform parent)
    {
        var go = new GameObject("Box");
        go.layer = Layer("Box");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.95f, 0.95f);
        Visual(go.transform, "Visual", square, BoxColor, Vector2.zero, new Vector2(0.95f, 0.95f), 3);
        var traveller = Add(go, "PortalTraveller", "PortalTraveler");
        Set(traveller, "exitOffset", 0.7f);
    }

    static void MakeHazard(string name, Vector2 pos, Vector2 size, Color color, string layer, Transform parent)
    {
        var go = new GameObject(name);
        go.layer = Layer(layer);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        Visual(go.transform, "Visual", square, color, Vector2.zero, size, 2);
        Add(go, "Hazard", "Laser");
    }

    static Component MakeDroneSpawner(Vector2 pos, Component dronePrefab, Transform parent)
    {
        var go = new GameObject("DroneSpawner");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        Visual(go.transform, "Vent", square, new Color(0.15f, 0.15f, 0.15f), Vector2.zero, new Vector2(1.2f, 0.4f), 1);
        var spawner = Add(go, "DroneSpawner", "DrownSpawner");
        Set(spawner, "dronePrefab", dronePrefab);
        Set(spawner, "amount", 2);
        return spawner;
    }

    static void MakeSpawnTrigger(Vector2 pos, Vector2 size, Component spawner, Transform parent)
    {
        var go = new GameObject("SpawnTrigger");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = size;
        var trigger = Add(go, "SpawnTrigger");
        if (spawner != null) Set(trigger, "spawners", new UnityEngine.Object[] { spawner });
    }

    static void MakeExit(Vector2 pos, Transform parent)
    {
        var go = new GameObject("LevelExit");
        go.transform.SetParent(parent);
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 3f);
        Visual(go.transform, "Visual", square, ExitColor, Vector2.zero, new Vector2(1.2f, 3f), 2);
        Add(go, "LevelExit");
    }

    static void MakeWeaponWheel(Component shootComp)
    {
        var canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.layer = LayerMask.NameToLayer("UI");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var wheel = UIImage("WeaponWheel", canvasGO.transform, new Color(0, 0, 0, 0.55f), Vector2.zero, new Vector2(300, 300));
        var blue = UIImage("BlueOption", wheel.transform, BlueColor, new Vector2(0, 100), new Vector2(80, 80));
        var orange = UIImage("OrangeOption", wheel.transform, OrangeColor, new Vector2(-87, -50), new Vector2(80, 80));
        var gun = UIImage("GunOption", wheel.transform, new Color(0.6f, 0.6f, 0.6f), new Vector2(87, -50), new Vector2(80, 80));

        var wheelUI = Add(canvasGO, "WeaponWheelUI");
        Set(wheelUI, "weaponSwitcher", shootComp);
        Set(wheelUI, "wheel", wheel.GetComponent<RectTransform>());
        Set(wheelUI, "bluePortal", blue);
        Set(wheelUI, "orangePortal", orange);
        Set(wheelUI, "gun", gun);

        Set(shootComp, "weaponWheel", wheelUI);
    }

    static Image UIImage(string name, Transform parent, Color color, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = circle;
        img.color = color;
        return img;
    }

    static void MakeCamera(Transform target)
    {
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(target.position.x, target.position.y, -10f);
        var cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Background;
        camGO.AddComponent<AudioListener>();

        // Cinemachine אם מותקן, אחרת המצלמה פשוט ילד של השחקן
        Type brainT = FindType("Unity.Cinemachine.CinemachineBrain");
        Type vcamT = FindType("Unity.Cinemachine.CinemachineCamera");
        Type composerT = FindType("Unity.Cinemachine.CinemachinePositionComposer");
        if (brainT != null && vcamT != null && composerT != null)
        {
            camGO.AddComponent(brainT);
            var vcGO = new GameObject("CinemachineCamera");
            vcGO.transform.position = camGO.transform.position;
            var vcam = vcGO.AddComponent(vcamT);
            vcGO.AddComponent(composerT);
            vcamT.GetProperty("Follow")?.SetValue(vcam, target);
            Set(vcam, "Lens.OrthographicSize", 7f, optional: true);
        }
        else
        {
            camGO.transform.SetParent(target, true);
            warnings.Add("Cinemachine לא נמצא: המצלמה חוברה כילד של השחקן.");
        }

        // אם אין חומר Unlit, צריך תאורה גלובלית כדי שהספרייטים לא יהיו שחורים
        if (spriteMat == null)
        {
            Type lightT = FindType("UnityEngine.Rendering.Universal.Light2D");
            if (lightT != null)
            {
                var light = new GameObject("Global Light 2D").AddComponent(lightT);
                Set(light, "m_LightType", 4, optional: true);
            }
        }
    }

    // =====================================================================
    // Prefabs
    // =====================================================================
    static GameObject MakeBulletPrefab()
    {
        var go = new GameObject("Bullet");
        go.layer = Layer("Bullet");
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.12f;
        Visual(go.transform, "Visual", circle, BulletColor, Vector2.zero, new Vector2(0.25f, 0.25f), 6);
        var bullet = Add(go, "Bullet");
        Set(bullet, "initSpeed", 15f);
        Set(bullet, "lifeTime", 3f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, GenFolder + "/Bullet.prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject MakeDronePrefab()
    {
        var go = new GameObject("Drone");
        go.tag = "Drone";
        go.layer = Layer("Enemy");
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.4f;
        Visual(go.transform, "Visual", circle, DroneColor, Vector2.zero, new Vector2(0.8f, 0.8f), 3);
        var health = Add(go, "Health");
        Set(health, "maxHealth", 20f);
        var drone = Add(go, "DroneEnemy");
        Set(drone, "flySpeed", 6f);
        Set(drone, "acceleration", 10f);
        Set(drone, "damage", 15f);
        var traveller = Add(go, "PortalTraveller", "PortalTraveler");
        Set(traveller, "exitOffset", 0.6f);
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, GenFolder + "/Drone.prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    // =====================================================================
    // עזרים
    // =====================================================================
    static Tilemap MakeTilemap(Transform grid, string name, string layer, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(grid, false);
        go.layer = Layer(layer);
        var tm = go.AddComponent<Tilemap>();
        tm.color = color;
        var tr = go.AddComponent<TilemapRenderer>();
        if (spriteMat != null) tr.sharedMaterial = spriteMat;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var composite = go.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        var tc = go.AddComponent<TilemapCollider2D>();
        tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        return tm;
    }

    static void RefreshColliders(Tilemap tm)
    {
        try
        {
            tm.GetComponent<TilemapCollider2D>().ProcessTilemapChanges();
            tm.GetComponent<CompositeCollider2D>().GenerateGeometry();
        }
        catch (Exception e) { warnings.Add("עדכון Collider של " + tm.name + " נכשל: " + e.Message); }
    }

    static void Fill(Tilemap tm, int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                tm.SetTile(new Vector3Int(x, y, 0), tile);
    }

    static void Erase(Tilemap tm, int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                tm.SetTile(new Vector3Int(x, y, 0), null);
    }

    // מחליף אריחי מתכת באריחים לבנים
    static void Patch(Tilemap metal, Tilemap white, int x0, int y0, int x1, int y1)
    {
        Erase(metal, x0, y0, x1, y1);
        Fill(white, x0, y0, x1, y1);
    }

    static GameObject Visual(Transform parent, string name, Sprite sprite, Color color, Vector2 localPos, Vector2 size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        if (spriteMat != null) sr.sharedMaterial = spriteMat;
        return go;
    }

    static Type FindType(params string[] names)
    {
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .OrderBy(a => a.GetName().Name == "Assembly-CSharp" ? 0 : 1);
        foreach (var n in names)
            foreach (var a in assemblies)
            {
                var t = a.GetType(n);
                if (t != null) return t;
            }
        return null;
    }

    static Component Add(GameObject go, params string[] names)
    {
        var t = FindType(names);
        if (t == null)
        {
            warnings.Add($"לא נמצאה מחלקה {string.Join(" / ", names)} (על {go.name})");
            return null;
        }
        return go.AddComponent(t);
    }

    static void Set(Component c, string field, object value, bool optional = false)
    {
        if (c == null) return;
        var so = new SerializedObject(c);
        var p = so.FindProperty(field);
        if (p == null)
        {
            if (!optional) warnings.Add($"{c.GetType().Name}: לא נמצא שדה '{field}' (צריך [SerializeField]?)");
            return;
        }
        switch (value)
        {
            case float f: p.floatValue = f; break;
            case int i:
                if (p.propertyType == SerializedPropertyType.Float) p.floatValue = i;
                else p.intValue = i;
                break;
            case bool b: p.boolValue = b; break;
            case LayerMask m: p.intValue = m.value; break;
            case UnityEngine.Object[] arr:
                p.arraySize = arr.Length;
                for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = arr[k];
                break;
            case UnityEngine.Object o: p.objectReferenceValue = o; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static int Layer(string name)
    {
        int l = LayerMask.NameToLayer(name);
        return l < 0 ? 0 : l;
    }

    static LayerMask Mask(params string[] names) => LayerMask.GetMask(names);

    static void EnsureTagsAndLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        var tags = tagManager.FindProperty("tags");
        foreach (var t in Tags)
        {
            if (InternalEditorUtility.tags.Contains(t)) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = t;
        }

        var layers = tagManager.FindProperty("layers");
        foreach (var l in Layers)
        {
            bool exists = false;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == l) exists = true;
            if (exists) continue;
            for (int i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = l; exists = true; break; }
            }
            if (!exists) warnings.Add("אין מקום פנוי לשכבה " + l);
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CreateAssets()
    {
        square = SpriteAsset("Square", 4, (x, y, s) => true, FilterMode.Point);
        circle = SpriteAsset("Circle", 64, (x, y, s) =>
        {
            float c = (s - 1) / 2f;
            return (x - c) * (x - c) + (y - c) * (y - c) <= c * c;
        }, FilterMode.Bilinear);

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader != null)
        {
            string matPath = GenFolder + "/SpriteUnlit.mat";
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (spriteMat == null)
            {
                spriteMat = new Material(shader);
                AssetDatabase.CreateAsset(spriteMat, matPath);
            }
        }

        string tilePath = GenFolder + "/SquareTile.asset";
        var t = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (t == null)
        {
            t = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(t, tilePath);
        }
        t.sprite = square;
        t.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(t);
        tile = t;

        string matPath2 = GenFolder + "/NoFriction.physicsMaterial2D";
        noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath2);
        if (noFriction == null)
        {
            noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(noFriction, matPath2);
        }
    }

    static Sprite SpriteAsset(string name, int size, Func<int, int, int, bool> filled, FilterMode filter)
    {
        string path = $"{GenFolder}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    tex.SetPixel(x, y, filled(x, y, size) ? Color.white : new Color(1, 1, 1, 0));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = size;
        importer.filterMode = filter;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void AddSceneToBuild()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
