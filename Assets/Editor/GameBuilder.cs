// GameBuilder.cs
// GAME2014 Assignment 2 - editor script
// menu GAME2014 > Build Everything
// 1. makes our sprites and sounds (ArtGenerator / AudioGenerator)
// 2. sets the import settings, makes the animations, animators and prefabs
// 3. builds all 7 scenes (menu, instructions, level select, 3 levels, game over)
// so we dont have to place hundreds of objects by hand, and we can change a level and rebuild it

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class GameBuilder
{
    private const float PPU = 16f;
    private const string SceneDir = "Assets/Scenes";
    private const string PrefabDir = "Assets/Prefabs";
    private const string AnimDir = "Assets/Animations";
    private const string PhysicsDir = "Assets/PhysicsMaterials";

    private static readonly Color Yellow = new Color32(255, 205, 117, 255);
    private static readonly Color Cyan = new Color32(115, 239, 247, 255);
    private static readonly Color Orange = new Color32(239, 125, 87, 255);
    private static readonly Color Grey = new Color32(148, 176, 194, 255);
    private static readonly Color Green = new Color32(167, 240, 112, 255);
    private static readonly Color Red = new Color32(228, 59, 68, 255);
    private static readonly Color SpaceBlue = new Color32(12, 12, 28, 255);

    private static int groundLayer, enemyLayer, playerLayer;
    private static LayerMask groundMask;
    private static Material spriteMat;
    private static Font font;
    private static PhysicsMaterial2D noFriction;
    private static Dictionary<string, Sprite> sprites;

    // prefabs
    private static GameObject playerPrefab, explosionPrefab, smallExplosionPrefab;
    private static GameObject robotPrefab, dronePrefab, turretPrefab;
    private static GameObject cratePrefab, checkpointPrefab, exitPrefab;
    private static GameObject movingPrefab, floatingPrefab, collapsingPrefab, bouncePrefab, flipPrefab, explodingPrefab;
    private static Pickup chipPrefab, healthPrefab, shieldPrefab, triplePrefab, rapidPrefab;
    private static Bullet playerBulletPrefab, enemyBulletPrefab;

    // ================================================================ menu items

    [MenuItem("GAME2014/Build Everything")]
    public static void BuildEverything()
    {
        GenerateAssets();
        BuildScenes();
    }

    [MenuItem("GAME2014/1. Generate Art and Audio")]
    public static void GenerateAssets()
    {
        ArtGenerator.GenerateAll();
        AudioGenerator.GenerateAll();
        AssetDatabase.Refresh();
        ConfigureSprites();
        Debug.Log("GAME2014: art and audio generated");
    }

    [MenuItem("GAME2014/2. Build Scenes")]
    public static void BuildScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        sprites = null;
        spriteMat = null;
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PressStart2P-Regular.ttf");

        SetupLayers();
        PrepareFolders();
        BuildPrefabs();

        var scenes = new List<string>
        {
            BuildMainMenu(),
            BuildInstructions(),
            BuildLevelSelect(),
            BuildLevel1(),
            BuildLevel2(),
            BuildLevel3(),
            BuildGameOver(),
        };

        var buildScenes = new List<EditorBuildSettingsScene>();
        foreach (string s in scenes) buildScenes.Add(new EditorBuildSettingsScene(s, true));
        EditorBuildSettings.scenes = buildScenes.ToArray();

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.productName = "Orbital Escape";

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(scenes[0]);
        Debug.Log("GAME2014: all scenes built. Open MainMenu and press Play.");
    }

    // ================================================================ setup

    private static void ConfigureSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtGenerator.ArtDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Point;              // no blur for pixel art
            ti.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = PPU;

            // tiled sprites need a full rect mesh
            bool tiled = file.StartsWith("tile_") || file.StartsWith("bg_") || file == "spikes" ||
                         file.StartsWith("laser_beam") || file.StartsWith("electric_");
            settings.spriteMeshType = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;

            // barrel turns around its left end
            settings.spriteAlignment = file == "turret_barrel" ? (int)SpriteAlignment.LeftCenter : (int)SpriteAlignment.Center;
            ti.SetTextureSettings(settings);

            // 9 slice borders for ui boxes
            if (file == "ui_button" || file == "ui_panel" || file == "ui_btn_pause")
                ti.spriteBorder = new Vector4(4, 4, 4, 4);

            ti.SaveAndReimport();
        }
    }

    private static int EnsureLayer(string name)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 0; i < layers.arraySize; i++)
            if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = name;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
        }
        Debug.LogError("No free layer for " + name);
        return 0;
    }

    private static void SetupLayers()
    {
        groundLayer = EnsureLayer("Ground");
        enemyLayer = EnsureLayer("Enemy");
        playerLayer = EnsureLayer("Player");
        groundMask = 1 << groundLayer;

        // robots dont bump into each other
        Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);
    }

    private static void PrepareFolders()
    {
        foreach (string dir in new[] { PrefabDir, AnimDir, PhysicsDir })
        {
            if (AssetDatabase.IsValidFolder(dir)) AssetDatabase.DeleteAsset(dir);
            AssetDatabase.CreateFolder("Assets", dir.Substring("Assets/".Length));
        }
        if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets", "Scenes");

        noFriction = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
        AssetDatabase.CreateAsset(noFriction, PhysicsDir + "/NoFriction.physicsMaterial2D");
    }

    // ================================================================ helpers

    private static Sprite S(string name)
    {
        if (sprites == null)
        {
            sprites = new Dictionary<string, Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtGenerator.ArtDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) sprites[System.IO.Path.GetFileNameWithoutExtension(path)] = sp;
            }
        }
        Sprite s;
        if (!sprites.TryGetValue(name, out s)) Debug.LogError("Missing sprite: " + name);
        return s;
    }

    private static Sprite[] Frames(params string[] names)
    {
        var list = new Sprite[names.Length];
        for (int i = 0; i < names.Length; i++) list[i] = S(names[i]);
        return list;
    }

    private static AudioClip Clip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioGenerator.AudioDir + "/" + path + ".wav");
        if (c == null) Debug.LogError("Missing audio: " + path);
        return c;
    }

    private static Material SpriteMat()
    {
        if (spriteMat == null)
        {
            spriteMat = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            if (spriteMat == null) spriteMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        }
        return spriteMat;
    }

    private static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogError("Field '" + field + "' not found on " + target.GetType().Name); return; }
        switch (value)
        {
            case Object o: p.objectReferenceValue = o; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case System.Enum e: p.intValue = System.Convert.ToInt32(e); break;
            case Vector2 v: p.vector2Value = v; break;
            case Color c: p.colorValue = c; break;
            case LayerMask m: p.intValue = m.value; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string field, IList<Object> values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetStrings(Object target, string field, string[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPoints(Object target, string field, Vector2[] values)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).vector2Value = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // fills a LootEntry[] field
    private static void SetLoot(Object target, string field, params object[] pickupAndWeight)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        int count = pickupAndWeight.Length / 2;
        p.arraySize = count;
        for (int i = 0; i < count; i++)
        {
            SerializedProperty entry = p.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("prefab").objectReferenceValue = (Pickup)pickupAndWeight[i * 2];
            entry.FindPropertyRelative("weight").floatValue = (float)pickupAndWeight[i * 2 + 1];
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject SpriteObject(string name, Sprite sprite, int order, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        sr.sharedMaterial = SpriteMat();
        return go;
    }

    private static SpriteRenderer Tiled(GameObject go, Vector2 size)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = size;
        return sr;
    }

    private static Rigidbody2D Body(GameObject go, RigidbodyType2D type, float gravity)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = type;
        rb.gravityScale = gravity;
        rb.freezeRotation = true;
        return rb;
    }

    private static void FrameAnim(GameObject go, Sprite[] frames, float fps, bool loop = true)
    {
        var a = go.AddComponent<SpriteFrameAnimator>();
        SetArray(a, "frames", frames);
        Set(a, "framesPerSecond", fps);
        Set(a, "loop", loop);
        Set(a, "target", go.GetComponent<SpriteRenderer>());
    }

    private static AnimationClip MakeClip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps, name = name };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, AnimDir + "/" + name + ".anim");
        return clip;
    }

    // animator with an int "State" parameter, state i plays when State == i (like in the lab)
    private static AnimatorController MakeStateController(string name, string[] stateNames, AnimationClip[] clips)
    {
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimDir + "/" + name + ".controller");
        ctrl.AddParameter("State", AnimatorControllerParameterType.Int);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        for (int i = 0; i < clips.Length; i++)
        {
            AnimatorState state = sm.AddState(stateNames[i]);
            state.motion = clips[i];
            if (i == 0) sm.defaultState = state;

            AnimatorStateTransition t = sm.AddAnyStateTransition(state);
            t.AddCondition(AnimatorConditionMode.Equals, i, "State");
            t.hasExitTime = false;
            t.duration = 0f;
            t.canTransitionToSelf = false;
        }
        return ctrl;
    }

    private static GameObject SavePrefab(GameObject go)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject Place(GameObject prefab, Vector2 pos, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        return go;
    }

    private static void SetLayer(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
    }

    // ================================================================ prefabs

    private static void BuildPrefabs()
    {
        // explosion (also used small for crates)
        AnimationClip explosionClip = MakeClip("Explosion", Frames("explosion_0", "explosion_1", "explosion_2", "explosion_3", "explosion_4", "explosion_5"), 14, false);
        var explosionCtrl = AnimatorController.CreateAnimatorControllerAtPathWithClip(AnimDir + "/Explosion.controller", explosionClip);
        var ex = SpriteObject("Explosion", S("explosion_0"), 30);
        ex.AddComponent<Animator>().runtimeAnimatorController = explosionCtrl;
        Set(ex.AddComponent<AutoDestroy>(), "lifetime", 6f / 14f + 0.05f);
        ex.transform.localScale = Vector3.one * 1.3f;
        explosionPrefab = SavePrefab(ex);

        var sex = SpriteObject("SmallExplosion", S("explosion_0"), 30);
        sex.AddComponent<Animator>().runtimeAnimatorController = explosionCtrl;
        Set(sex.AddComponent<AutoDestroy>(), "lifetime", 6f / 14f + 0.05f);
        sex.transform.localScale = Vector3.one * 0.7f;
        smallExplosionPrefab = SavePrefab(sex);

        // bullets (dynamic with no gravity so the triggers hit everything)
        var pb = SpriteObject("PlayerBullet", S("bullet_player"), 20);
        pb.AddComponent<BoxCollider2D>().isTrigger = true;
        Body(pb, RigidbodyType2D.Dynamic, 0f).collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var pbc = pb.AddComponent<Bullet>();
        Set(pbc, "fromPlayer", true); Set(pbc, "speed", 16f); Set(pbc, "lifetime", 1.1f); Set(pbc, "groundLayer", groundMask);
        playerBulletPrefab = SavePrefab(pb).GetComponent<Bullet>();

        var eb = SpriteObject("EnemyBullet", S("bullet_enemy"), 20);
        eb.AddComponent<CircleCollider2D>().isTrigger = true;
        Body(eb, RigidbodyType2D.Dynamic, 0f);
        var ebc = eb.AddComponent<Bullet>();
        Set(ebc, "fromPlayer", false); Set(ebc, "speed", 6.5f); Set(ebc, "lifetime", 3f); Set(ebc, "groundLayer", groundMask);
        enemyBulletPrefab = SavePrefab(eb).GetComponent<Bullet>();

        BuildPickups();
        BuildPlayer();
        BuildEnemies();
        BuildProps();
        BuildPlatforms();
    }

    private static void BuildPickups()
    {
        chipPrefab = MakePickup("Chip", Pickup.Type.Chip, 50, Frames("chip_0", "chip_1", "chip_2", "chip_3"));
        healthPrefab = MakePickup("HealthPack", Pickup.Type.Health, 25, Frames("pickup_health"));
        shieldPrefab = MakePickup("Shield", Pickup.Type.Shield, 25, Frames("pickup_shield"));
        triplePrefab = MakePickup("TripleShot", Pickup.Type.TripleShot, 25, Frames("pickup_triple"));
        rapidPrefab = MakePickup("RapidFire", Pickup.Type.RapidFire, 25, Frames("pickup_rapid"));
    }

    private static Pickup MakePickup(string name, Pickup.Type type, int points, Sprite[] frames)
    {
        var go = SpriteObject(name, frames[0], 6);
        if (frames.Length > 1) FrameAnim(go, frames, 10);
        go.AddComponent<CircleCollider2D>().isTrigger = true;
        go.GetComponent<CircleCollider2D>().radius = 0.45f;
        var p = go.AddComponent<Pickup>();
        Set(p, "type", type); Set(p, "points", points); Set(p, "groundLayer", groundMask);
        return SavePrefab(go).GetComponent<Pickup>();
    }

    private static void BuildPlayer()
    {
        var idle = MakeClip("Player_Idle", Frames("player_idle_0", "player_idle_1"), 2, true);
        var run = MakeClip("Player_Run", Frames("player_run_0", "player_run_1", "player_run_2", "player_run_3"), 12, true);
        var jump = MakeClip("Player_Jump", Frames("player_jump"), 1, false);
        var fall = MakeClip("Player_Fall", Frames("player_fall"), 1, false);
        var shoot = MakeClip("Player_Shoot", Frames("player_shoot"), 1, false);
        var ctrl = MakeStateController("Player", new[] { "Idle", "Run", "Jump", "Fall", "Shoot" },
                                       new[] { idle, run, jump, fall, shoot });

        var player = SpriteObject("Player", S("player_idle_0"), 10);
        player.tag = "Player";
        player.AddComponent<Animator>().runtimeAnimatorController = ctrl;

        var rb = Body(player, RigidbodyType2D.Dynamic, 3f);
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sharedMaterial = noFriction;

        var col = player.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.55f, 0.95f);
        col.offset = new Vector2(0f, -0.02f);

        var groundCheck = new GameObject("GroundCheck").transform;
        groundCheck.SetParent(player.transform, false);
        groundCheck.localPosition = new Vector3(0f, -0.5f, 0f);

        var shield = SpriteObject("Shield", S("shield_bubble"), 11, player.transform);
        FrameAnim(shield, Frames("shield_bubble"), 1);

        var pc = player.AddComponent<PlayerController>();
        Set(pc, "groundCheck", groundCheck);
        Set(pc, "groundCheckRadius", 0.18f);
        Set(pc, "groundLayer", groundMask);

        var shooter = player.AddComponent<PlayerShooter>();
        Set(shooter, "bulletPrefab", playerBulletPrefab);

        var health = player.AddComponent<PlayerHealth>();
        Set(health, "shieldVisual", shield);
        Set(health, "explosionPrefab", explosionPrefab);

        SetLayer(player, playerLayer);
        playerPrefab = SavePrefab(player);
    }

    private static void SetEnemyLoot(GameObject go, float chance)
    {
        var loot = go.AddComponent<LootDropper>();
        Set(loot, "dropChance", chance);
        SetLoot(loot, "lootTable", chipPrefab, 6f, healthPrefab, 1.5f, shieldPrefab, 1f, triplePrefab, 1f, rapidPrefab, 1f);
    }

    private static void BuildEnemies()
    {
        // security robot
        var walk = MakeClip("Robot_Walk", Frames("robot_walk_0", "robot_walk_1"), 6, true);
        var alert = MakeClip("Robot_Alert", Frames("robot_alert_0", "robot_alert_1"), 8, true);
        var robotCtrl = MakeStateController("Robot", new[] { "Walk", "Alert" }, new[] { walk, alert });

        var robot = SpriteObject("Robot", S("robot_walk_0"), 8);
        robot.AddComponent<Animator>().runtimeAnimatorController = robotCtrl;
        Body(robot, RigidbodyType2D.Dynamic, 3f).sharedMaterial = noFriction;
        var rCol = robot.AddComponent<BoxCollider2D>();
        rCol.size = new Vector2(0.75f, 0.8f);
        rCol.offset = new Vector2(0f, -0.04f);
        var gc = new GameObject("GroundCheck").transform; gc.SetParent(robot.transform, false); gc.localPosition = new Vector3(0.45f, -0.4f, 0f);
        var wc = new GameObject("WallCheck").transform; wc.SetParent(robot.transform, false); wc.localPosition = new Vector3(0.45f, 0f, 0f);
        var rDet = robot.AddComponent<PlayerDetection>();
        Set(rDet, "detectionRange", 7f); Set(rDet, "obstacleLayer", groundMask);
        var pr = robot.AddComponent<PatrolRobot>();
        Set(pr, "maxHealth", 3); Set(pr, "scoreValue", 150);
        Set(pr, "explosionPrefab", explosionPrefab); Set(pr, "bulletPrefab", enemyBulletPrefab);
        Set(pr, "groundCheck", gc); Set(pr, "wallCheck", wc); Set(pr, "groundLayer", groundMask);
        SetEnemyLoot(robot, 0.5f);
        SetLayer(robot, enemyLayer);
        robotPrefab = SavePrefab(robot);

        // drone
        var fly = MakeClip("Drone_Fly", Frames("drone_0", "drone_1"), 12, true);
        var dAlert = MakeClip("Drone_Alert", Frames("drone_alert_0", "drone_alert_1"), 12, true);
        var droneCtrl = MakeStateController("Drone", new[] { "Fly", "Alert" }, new[] { fly, dAlert });

        var drone = SpriteObject("Drone", S("drone_0"), 9);
        drone.AddComponent<Animator>().runtimeAnimatorController = droneCtrl;
        Body(drone, RigidbodyType2D.Kinematic, 0f);
        drone.AddComponent<CircleCollider2D>().radius = 0.4f;
        var dDet = drone.AddComponent<PlayerDetection>();
        Set(dDet, "detectionRange", 8f); Set(dDet, "obstacleLayer", groundMask);
        var dr = drone.AddComponent<Drone>();
        Set(dr, "maxHealth", 2); Set(dr, "scoreValue", 200);
        Set(dr, "explosionPrefab", explosionPrefab); Set(dr, "bulletPrefab", enemyBulletPrefab);
        SetEnemyLoot(drone, 0.6f);
        SetLayer(drone, enemyLayer);
        dronePrefab = SavePrefab(drone);

        // turret
        var tIdle = MakeClip("Turret_Idle", Frames("turret_0", "turret_1"), 2, true);
        var tAlert = MakeClip("Turret_Alert", Frames("turret_alert_0", "turret_alert_1"), 8, true);
        var turretCtrl = MakeStateController("Turret", new[] { "Idle", "Alert" }, new[] { tIdle, tAlert });

        var turret = SpriteObject("Turret", S("turret_0"), 8);
        turret.AddComponent<Animator>().runtimeAnimatorController = turretCtrl;
        var tCol = turret.AddComponent<BoxCollider2D>();
        tCol.size = new Vector2(0.7f, 0.6f);
        tCol.offset = new Vector2(0f, -0.07f);
        var barrel = SpriteObject("Barrel", S("turret_barrel"), 7, turret.transform);
        barrel.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        barrel.transform.localRotation = Quaternion.Euler(0f, 0f, 150f);
        var tDet = turret.AddComponent<PlayerDetection>();
        Set(tDet, "detectionRange", 9f); Set(tDet, "obstacleLayer", groundMask);
        var tu = turret.AddComponent<Turret>();
        Set(tu, "maxHealth", 4); Set(tu, "scoreValue", 250);
        Set(tu, "explosionPrefab", explosionPrefab); Set(tu, "bulletPrefab", enemyBulletPrefab);
        Set(tu, "barrel", barrel.transform);
        SetEnemyLoot(turret, 0.7f);
        SetLayer(turret, enemyLayer);
        turretPrefab = SavePrefab(turret);
    }

    private static void BuildProps()
    {
        // crate
        var crate = SpriteObject("Crate", S("crate"), 5);
        crate.AddComponent<BoxCollider2D>();
        Set(crate.AddComponent<Crate>(), "breakEffect", smallExplosionPrefab);
        var loot = crate.AddComponent<LootDropper>();
        Set(loot, "dropChance", 1f);
        SetLoot(loot, "lootTable", chipPrefab, 4f, healthPrefab, 2f, shieldPrefab, 1f, triplePrefab, 1.5f, rapidPrefab, 1.5f);
        SetLayer(crate, groundLayer);
        cratePrefab = SavePrefab(crate);

        // checkpoint beacon
        var cp = SpriteObject("Checkpoint", S("checkpoint_0"), 4);
        var cpCol = cp.AddComponent<BoxCollider2D>();
        cpCol.isTrigger = true;
        cpCol.size = new Vector2(1f, 1.5f);
        FrameAnim(cp, Frames("checkpoint_1", "checkpoint_2"), 4);
        var cpc = cp.AddComponent<Checkpoint>();
        Set(cpc, "lightAnimator", cp.GetComponent<SpriteFrameAnimator>());
        Set(cpc, "offSprite", S("checkpoint_0"));
        checkpointPrefab = SavePrefab(cp);

        // escape pod
        var pod = SpriteObject("ExitPod", S("exit_pod_0"), 4);
        var podCol = pod.AddComponent<BoxCollider2D>();
        podCol.isTrigger = true;
        podCol.size = new Vector2(1.4f, 1.8f);
        FrameAnim(pod, Frames("exit_pod_0", "exit_pod_1"), 3);
        pod.AddComponent<ExitPod>();
        exitPrefab = SavePrefab(pod);
    }

    private static void OneWay(GameObject go, BoxCollider2D col)
    {
        col.usedByEffector = true;
        var eff = go.AddComponent<PlatformEffector2D>();
        eff.useOneWay = true;
        eff.surfaceArc = 160f;
    }

    private static void BuildPlatforms()
    {
        // moving platform
        var mov = SpriteObject("MovingPlatform", S("plat_moving"), 3);
        Body(mov, RigidbodyType2D.Kinematic, 0f).interpolation = RigidbodyInterpolation2D.Interpolate;
        var movCol = mov.AddComponent<BoxCollider2D>();
        OneWay(mov, movCol);
        mov.AddComponent<CarryPlayer>();
        mov.AddComponent<MovingPlatform>();
        SetLayer(mov, groundLayer);
        movingPrefab = SavePrefab(mov);

        // floating platform
        var fl = SpriteObject("FloatingPlatform", S("plat_floating_0"), 3);
        FrameAnim(fl, Frames("plat_floating_0", "plat_floating_1"), 3);
        Body(fl, RigidbodyType2D.Kinematic, 0f).interpolation = RigidbodyInterpolation2D.Interpolate;
        var flCol = fl.AddComponent<BoxCollider2D>();
        flCol.size = new Vector2(3f, 0.5f);
        flCol.offset = new Vector2(0f, 0.125f);
        OneWay(fl, flCol);
        fl.AddComponent<CarryPlayer>();
        fl.AddComponent<FloatingPlatform>();
        SetLayer(fl, groundLayer);
        floatingPrefab = SavePrefab(fl);

        // collapsing platform (only the visual child shakes)
        var colp = new GameObject("CollapsingPlatform");
        var colpCol = colp.AddComponent<BoxCollider2D>();
        colpCol.size = new Vector2(3f, 0.5f);
        OneWay(colp, colpCol);
        var visual = SpriteObject("Visual", S("plat_collapsing"), 3, colp.transform);
        Set(colp.AddComponent<CollapsingPlatform>(), "visual", visual.transform);
        SetLayer(colp, groundLayer);
        collapsingPrefab = SavePrefab(colp);

        // bounce pad
        var pad = SpriteObject("BouncePad", S("bounce_0"), 3);
        var padCol = pad.AddComponent<BoxCollider2D>();
        padCol.size = new Vector2(1f, 0.3f);
        padCol.offset = new Vector2(0f, -0.1f);
        var bp = pad.AddComponent<BouncePlatform>();
        Set(bp, "idleSprite", S("bounce_0")); Set(bp, "bounceSprite", S("bounce_1"));
        Set(bp, "spriteRenderer", pad.GetComponent<SpriteRenderer>());
        SetLayer(pad, groundLayer);
        bouncePrefab = SavePrefab(pad);

        // flip platform with spikes underneath
        var flip = SpriteObject("FlipPlatform", S("plat_flip"), 3);
        var flipRb = Body(flip, RigidbodyType2D.Kinematic, 0f);
        flipRb.freezeRotation = false;
        flip.AddComponent<BoxCollider2D>();
        flip.AddComponent<FlipPlatform>();
        SetLayer(flip, groundLayer);
        var spikes = SpriteObject("Spikes", S("spikes"), 3, flip.transform);
        Tiled(spikes, new Vector2(3f, 0.5f));
        spikes.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        spikes.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        var spCol = spikes.AddComponent<BoxCollider2D>();
        spCol.isTrigger = true;
        spCol.size = new Vector2(2.8f, 0.35f);
        spikes.AddComponent<Hazard>();
        flipPrefab = SavePrefab(flip);

        // exploding platform
        var exp = SpriteObject("ExplodingPlatform", S("plat_exploding_0"), 3);
        var expCol = exp.AddComponent<BoxCollider2D>();
        OneWay(exp, expCol);
        var ep = exp.AddComponent<ExplodingPlatform>();
        Set(ep, "normalSprite", S("plat_exploding_0")); Set(ep, "warningSprite", S("plat_exploding_1"));
        Set(ep, "explosionPrefab", explosionPrefab);
        SetLayer(exp, groundLayer);
        explodingPrefab = SavePrefab(exp);
    }

    // ================================================================ common scene parts

    private static void NewScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static string SaveScene(string name)
    {
        string path = SceneDir + "/" + name + ".unity";
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), path);
        return path;
    }

    private static Camera MakeCamera(Color bg)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        go.transform.position = new Vector3(0, 0, -10);
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        go.AddComponent<AudioListener>();
        return cam;
    }

    private static void MakeSoundManager()
    {
        var go = new GameObject("SoundManager");
        var music = go.AddComponent<AudioSource>(); music.playOnAwake = false;
        var sfx = go.AddComponent<AudioSource>(); sfx.playOnAwake = false;
        var sm = go.AddComponent<SoundManager>();
        Set(sm, "musicSource", music);
        Set(sm, "sfxSource", sfx);

        // same order as SoundManager.Sound
        SetArray(sm, "sfxClips", new Object[]
        {
            Clip("SFX/sfx_click"), Clip("SFX/sfx_back"), Clip("SFX/sfx_jump"), Clip("SFX/sfx_shoot"),
            Clip("SFX/sfx_enemy_shoot"), Clip("SFX/sfx_player_hit"), Clip("SFX/sfx_enemy_hit"), Clip("SFX/sfx_explosion"),
            Clip("SFX/sfx_chip"), Clip("SFX/sfx_powerup"), Clip("SFX/sfx_heal"), Clip("SFX/sfx_bounce"),
            Clip("SFX/sfx_crumble"), Clip("SFX/sfx_checkpoint"), Clip("SFX/sfx_level_complete"), Clip("SFX/sfx_game_over"),
            Clip("SFX/sfx_laser"),
        });

        SetStrings(sm, "musicKeys", new[] { "MainMenu", "Instructions", "LevelSelect", "Level1", "Level2", "Level3", "GameOver", "GameOverWin" });
        SetArray(sm, "musicClips", new Object[]
        {
            Clip("Music/music_menu"), Clip("Music/music_instructions"), Clip("Music/music_level_select"),
            Clip("Music/music_level1"), Clip("Music/music_level2"), Clip("Music/music_level3"),
            Clip("Music/music_gameover"), Clip("Music/music_victory"),
        });
    }

    private static void MakeEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    // menu scenes: space background that fills the screen
    private static void MenuScene(string bg)
    {
        NewScene();
        MakeCamera(SpaceBlue);
        var back = SpriteObject("Background", S(bg), -100);
        back.transform.localScale = Vector3.one * 1.45f;
        MakeSoundManager();
        MakeEventSystem();
    }

    // ================================================================ ui helpers

    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    private static readonly Vector2 Top = new Vector2(0.5f, 1f);
    private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
    private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    private static readonly Vector2 TopRight = new Vector2(1f, 1f);
    private static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
    private static readonly Vector2 BottomRight = new Vector2(1f, 0f);

    private static Transform MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 1f;   // landscape: keep the height
        go.AddComponent<GraphicRaycaster>();
        return go.transform;
    }

    private static RectTransform UIRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform Stretch(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Text MakeText(Transform parent, string name, string content, int size, Color color,
                                 Vector2 anchor, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = UIRect(parent, name, anchor, pos, box).gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.text = content;
        t.supportRichText = true;
        t.lineSpacing = 1.4f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var shadow = t.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.85f);
        shadow.effectDistance = new Vector2(4, -4);
        return t;
    }

    private static Image MakeImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = UIRect(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    // image at a whole pixel scale so the pixel art stays sharp
    private static Image PixelImage(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float scale)
    {
        Vector2 size = new Vector2(sprite.rect.width, sprite.rect.height) * scale;
        return MakeImage(parent, name, sprite, anchor, pos, size);
    }

    private static void Animate(Image img, Sprite[] frames, float fps)
    {
        var a = img.gameObject.AddComponent<UISpriteAnimator>();
        SetArray(a, "frames", frames);
        Set(a, "framesPerSecond", fps);
    }

    private static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image panel = MakeImage(parent, name, S("ui_panel"), anchor, pos, size);
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 0.4f;
        return panel;
    }

    private static Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize = 34)
    {
        Image img = MakeImage(parent, label + " Button", S("ui_button"), anchor, pos, size);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 0.35f;
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(0.85f, 1f, 1f);
        colors.pressedColor = new Color(0.55f, 0.75f, 0.9f);
        btn.colors = colors;
        MakeText(img.transform, "Label", label, fontSize, Color.white, Center, new Vector2(0, 2), size);
        return btn;
    }

    private static Button SceneButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size,
                                      SceneLoader loader, string scene, bool back = false)
    {
        Button btn = MakeButton(parent, label, anchor, pos, size);
        if (back) UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(loader.LoadSceneBack), scene);
        else UnityEventTools.AddStringPersistentListener(btn.onClick, new UnityAction<string>(loader.LoadScene), scene);
        return btn;
    }

    private static SceneLoader MakeSceneLoader()
    {
        return new GameObject("SceneLoader").AddComponent<SceneLoader>();
    }

    // ================================================================ menu scenes

    private static string BuildMainMenu()
    {
        MenuScene("bg_space");
        SceneLoader loader = MakeSceneLoader();
        Transform ui = MakeCanvas("Canvas", 0);

        Text title = MakeText(ui, "Title", "<color=#FFCD75>ORBITAL</color>\n<color=#73EFF7>ESCAPE</color>", 120, Color.white,
                              Center, new Vector2(0, 280), new Vector2(1400, 340));
        title.gameObject.AddComponent<UIFloat>();
        MakeText(ui, "Subtitle", "A SPACE STATION PLATFORMER", 28, Grey, Center, new Vector2(0, 80), new Vector2(1400, 50));

        // animated characters on the sides
        Image astro = PixelImage(ui, "Astronaut", S("player_run_0"), Center, new Vector2(-620, -80), 16f);
        Animate(astro, Frames("player_run_0", "player_run_1", "player_run_2", "player_run_3"), 10);
        Set(astro.gameObject.AddComponent<UIFloat>(), "distance", new Vector2(0, 25));
        Image drone = PixelImage(ui, "Drone", S("drone_0"), Center, new Vector2(620, 60), 12f);
        Animate(drone, Frames("drone_0", "drone_1"), 12);
        Set(drone.gameObject.AddComponent<UIFloat>(), "distance", new Vector2(40, 20));
        Image robot = PixelImage(ui, "Robot", S("robot_walk_0"), Center, new Vector2(620, -260), 12f);
        Animate(robot, Frames("robot_walk_0", "robot_walk_1"), 6);

        SceneButton(ui, "PLAY", Center, new Vector2(0, -90), new Vector2(560, 130), loader, SceneLoader.LevelSelect);
        SceneButton(ui, "INSTRUCTIONS", Center, new Vector2(0, -250), new Vector2(560, 130), loader, SceneLoader.Instructions);

        MakeText(ui, "Footer", "GAME2014 - MOBILE GAME DEVELOPMENT I", 18, Grey, Bottom, new Vector2(0, 50), new Vector2(1400, 40));
        return SaveScene("MainMenu");
    }

    private static string BuildInstructions()
    {
        MenuScene("bg_space");
        SceneLoader loader = MakeSceneLoader();
        Transform ui = MakeCanvas("Canvas", 0);

        MakeText(ui, "Title", "HOW TO PLAY", 64, Yellow, Top, new Vector2(0, -90), new Vector2(1400, 90));

        // 4 cards with pictures and short words, no wall of text
        RectTransform controls = InfoCard(ui, "CONTROLS", -690);
        InfoRow(controls, 0, S("ui_joystick_bg"), 1.4f, "MOVE", null);
        InfoRow(controls, 1, S("ui_btn_jump"), 2.6f, "JUMP", null);
        InfoRow(controls, 2, S("ui_btn_fire"), 2.6f, "HOLD TO\nSHOOT", null);
        InfoRow(controls, 3, S("icon_finger"), 6f, "PAUSE\nTOP RIGHT", null);

        RectTransform goal = InfoCard(ui, "GOAL", -230);
        InfoRow(goal, 0, S("exit_pod_0"), 2.6f, "REACH THE\nESCAPE POD", Frames("exit_pod_0", "exit_pod_1"));
        InfoRow(goal, 1, S("checkpoint_1"), 3f, "SAVES YOUR\nSPOT", Frames("checkpoint_1", "checkpoint_2"));
        InfoRow(goal, 2, S("icon_heart"), 8f, "3 LIVES\n3 HP EACH", null);
        InfoRow(goal, 3, S("icon_star"), 8f, "BE FAST FOR\nBONUS", null);

        RectTransform loot = InfoCard(ui, "LOOT", 230);
        InfoRow(loot, 0, S("chip_0"), 7f, "CHIP\n+50 PTS", Frames("chip_0", "chip_1", "chip_2", "chip_3"));
        InfoRow(loot, 1, S("pickup_health"), 7f, "REPAIR\n+1 HP", null);
        InfoRow(loot, 2, S("pickup_shield"), 7f, "SHIELD\nBLOCKS A HIT", null);
        InfoRow(loot, 3, S("pickup_triple"), 7f, "TRIPLE SHOT\nRAPID FIRE", Frames("pickup_triple", "pickup_rapid"));

        RectTransform danger = InfoCard(ui, "DANGER", 690);
        InfoRow(danger, 0, S("robot_walk_0"), 6f, "ROBOT\n150 PTS", Frames("robot_walk_0", "robot_walk_1"));
        InfoRow(danger, 1, S("drone_0"), 6f, "DRONE\n200 PTS", Frames("drone_0", "drone_1"));
        InfoRow(danger, 2, S("turret_0"), 6f, "TURRET\n250 PTS", Frames("turret_alert_0", "turret_alert_1"));
        InfoRow(danger, 3, S("spikes"), 4f, "SPIKES\nLASERS", null);

        SceneButton(ui, "BACK", Bottom, new Vector2(0, 90), new Vector2(400, 110), loader, SceneLoader.MainMenu, true);
        return SaveScene("Instructions");
    }

    private static RectTransform InfoCard(Transform parent, string header, float x)
    {
        Image panel = Panel(parent, header + " Card", Center, new Vector2(x, 0), new Vector2(430, 680));
        MakeText(panel.transform, "Header", header, 30, Cyan, Top, new Vector2(0, -50), new Vector2(430, 50));
        return (RectTransform)panel.transform;
    }

    private static void InfoRow(RectTransform card, int index, Sprite icon, float scale, string text, Sprite[] frames)
    {
        float y = 190 - index * 140;
        Image img = PixelImage(card, "Icon " + index, icon, Center, new Vector2(-120, y - 40), scale);
        if (frames != null) Animate(img, frames, 6);
        MakeText(card, "Text " + index, text, 20, Color.white, Center, new Vector2(70, y - 40), new Vector2(260, 100), TextAnchor.MiddleLeft);
    }

    private static string BuildLevelSelect()
    {
        MenuScene("bg_space");
        SceneLoader loader = MakeSceneLoader();
        Transform ui = MakeCanvas("Canvas", 0);

        MakeText(ui, "Title", "SELECT MISSION", 64, Yellow, Top, new Vector2(0, -100), new Vector2(1400, 90));

        string[] names = { "HANGAR BAY", "REACTOR CORE", "OUTER HULL" };
        string[] infos = { "ROBOTS, MOVING\nAND FLOATING\nPLATFORMS", "LASERS, SPARKS\nAND EXPLODING\nPLATFORMS", "LOW GRAVITY,\nFLIPPING\nPLATFORMS" };
        string[] previews = { "bg_hangar", "bg_reactor", "bg_space" };

        var bests = new List<Object>();
        var stars = new List<Object>();
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 560;
            Button card = MakeButton(ui, "", Center, new Vector2(x, -20), new Vector2(500, 600));
            card.name = "Level " + (i + 1) + " Card";
            UnityEventTools.AddIntPersistentListener(card.onClick, new UnityAction<int>(loader.LoadLevel), i + 1);

            Transform c = card.transform;
            MakeImage(c, "Preview", S(previews[i]), Top, new Vector2(0, -150), new Vector2(420, 236));
            MakeText(c, "Name", (i + 1) + " " + names[i], 28, Yellow, Center, new Vector2(0, -10), new Vector2(480, 50));
            MakeText(c, "Info", infos[i], 18, Color.white, Center, new Vector2(0, -110), new Vector2(460, 120));
            bests.Add(MakeText(c, "Best", "BEST 000000", 20, Cyan, Bottom, new Vector2(0, 50), new Vector2(460, 40)));
            stars.Add(PixelImage(c, "Cleared", S("icon_star"), TopRight, new Vector2(-40, -40), 6f).gameObject);
        }

        var ls = ui.gameObject.AddComponent<LevelSelectUI>();
        SetArray(ls, "bestTexts", bests);
        SetArray(ls, "clearedIcons", stars);

        SceneButton(ui, "BACK", Bottom, new Vector2(0, 80), new Vector2(400, 110), loader, SceneLoader.MainMenu, true);
        return SaveScene("LevelSelect");
    }

    private static string BuildGameOver()
    {
        MenuScene("bg_space");
        SceneLoader loader = MakeSceneLoader();
        Transform ui = MakeCanvas("Canvas", 0);

        Text title = MakeText(ui, "Title", "MISSION COMPLETE", 64, Green, Top, new Vector2(0, -100), new Vector2(1600, 90));
        MakeText(ui, "Score Label", "FINAL SCORE", 26, Grey, Top, new Vector2(0, -190), new Vector2(1000, 40));
        Text score = MakeText(ui, "Score", "000000", 80, Yellow, Top, new Vector2(0, -270), new Vector2(1000, 100));
        Text best = MakeText(ui, "Best", "BEST 000000", 24, Cyan, Top, new Vector2(0, -350), new Vector2(1000, 40));

        Image statsPanel = Panel(ui, "Stats Panel", Center, new Vector2(-420, -80), new Vector2(700, 400));
        MakeText(statsPanel.transform, "Header", "STATS", 28, Cyan, Top, new Vector2(0, -40), new Vector2(600, 40));
        Text stats = MakeText(statsPanel.transform, "Stats", "", 22, Color.white, Center, new Vector2(0, -30), new Vector2(600, 300), TextAnchor.UpperLeft);

        Image achPanel = Panel(ui, "Achievements Panel", Center, new Vector2(420, -80), new Vector2(700, 400));
        MakeText(achPanel.transform, "Header", "ACHIEVEMENTS", 28, Cyan, Top, new Vector2(0, -40), new Vector2(600, 40));
        Text ach = MakeText(achPanel.transform, "Achievements", "", 18, Color.white, Center, new Vector2(0, -30), new Vector2(600, 300), TextAnchor.UpperLeft);
        ach.lineSpacing = 1.25f;

        Vector2 btnSize = new Vector2(380, 110);
        Button again = MakeButton(ui, "PLAY AGAIN", Bottom, new Vector2(-630, 100), btnSize, 28);
        UnityEventTools.AddPersistentListener(again.onClick, new UnityAction(loader.PlayAgain));
        Button next = MakeButton(ui, "NEXT LEVEL", Bottom, new Vector2(-210, 100), btnSize, 28);
        UnityEventTools.AddPersistentListener(next.onClick, new UnityAction(loader.NextLevel));
        SceneButton(ui, "LEVELS", Bottom, new Vector2(210, 100), btnSize, loader, SceneLoader.LevelSelect);
        SceneButton(ui, "MAIN MENU", Bottom, new Vector2(630, 100), btnSize, loader, SceneLoader.MainMenu, true);

        var go = ui.gameObject.AddComponent<GameOverUI>();
        Set(go, "titleText", title);
        Set(go, "scoreText", score);
        Set(go, "bestText", best);
        Set(go, "statsText", stats);
        Set(go, "achievementsText", ach);
        Set(go, "nextLevelButton", next.gameObject);
        Set(go, "winColor", Green);
        Set(go, "loseColor", Red);
        return SaveScene("GameOver");
    }

    // ================================================================ level building

    // holds the parents and the style of the level we are building
    private class Level
    {
        public string tile;
        public Camera cam;
        public Transform world, ground, platforms, enemies, hazards, loot;
        public List<Object> lootPoints = new List<Object>();
    }

    private static Level current;

    private static Level StartLevel(string tile, string background, float length, Color bgColor)
    {
        NewScene();
        current = new Level { tile = tile };
        current.world = new GameObject("World").transform;
        current.ground = new GameObject("Ground").transform; current.ground.SetParent(current.world);
        current.platforms = new GameObject("Platforms").transform; current.platforms.SetParent(current.world);
        current.enemies = new GameObject("Enemies").transform; current.enemies.SetParent(current.world);
        current.hazards = new GameObject("Hazards").transform; current.hazards.SetParent(current.world);
        current.loot = new GameObject("Loot").transform; current.loot.SetParent(current.world);

        Camera cam = MakeCamera(bgColor);
        current.cam = cam;

        // background follows the camera a bit slower (parallax)
        var bg = SpriteObject("Background", S(background), -100);
        Tiled(bg, new Vector2(80f, 180f / PPU));
        bg.transform.localScale = Vector3.one * 1.35f;
        bg.transform.position = new Vector3(0f, 0f, 10f);
        var px = bg.AddComponent<Parallax>();
        Set(px, "cam", cam.transform);
        Set(px, "factor", 0.85f);

        // falling into space
        var dead = new GameObject("DeadPlane");
        dead.transform.position = new Vector3(length / 2f, -12f, 0f);
        var deadCol = dead.AddComponent<BoxCollider2D>();
        deadCol.isTrigger = true;
        deadCol.size = new Vector2(length + 60f, 4f);
        dead.AddComponent<DeadPlane>();

        // walls at both ends
        Ground(-12f, 0f, 16f);
        Ground(length, length + 12f, 16f);

        MakeSoundManager();
        MakeEventSystem();
        return current;
    }

    // solid block of floor from x0 to x1, top at "top"
    private static void Ground(float x0, float x1, float top, float bottom = -8f)
    {
        float w = x1 - x0, h = top - bottom;
        var go = new GameObject("Ground " + x0 + "-" + x1);
        go.transform.SetParent(current.ground, false);
        go.transform.position = new Vector3(x0 + w / 2f, bottom + h / 2f, 0f);
        go.layer = groundLayer;
        go.AddComponent<BoxCollider2D>().size = new Vector2(w, h);

        var topTiles = SpriteObject("Top", S("tile_" + current.tile + "_top"), 1, go.transform);
        Tiled(topTiles, new Vector2(w, 1f));
        topTiles.transform.position = new Vector3(x0 + w / 2f, top - 0.5f, 0f);

        if (h > 1f)
        {
            var fill = SpriteObject("Fill", S("tile_" + current.tile + "_fill"), 0, go.transform);
            Tiled(fill, new Vector2(w, h - 1f));
            fill.transform.position = new Vector3(x0 + w / 2f, bottom + (h - 1f) / 2f, 0f);
        }
    }

    private static void Spikes(float x0, float x1, float top)
    {
        float w = x1 - x0;
        var go = SpriteObject("Spikes", S("spikes"), 2, current.hazards);
        Tiled(go, new Vector2(w, 0.5f));
        go.transform.position = new Vector3(x0 + w / 2f, top + 0.25f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(w - 0.2f, 0.3f);
        col.offset = new Vector2(0f, -0.05f);
        go.AddComponent<Hazard>();
    }

    private static void Laser(float x, float bottom, float height, float onTime, float offTime, float delay)
    {
        var root = new GameObject("LaserBarrier");
        root.transform.SetParent(current.hazards, false);
        root.transform.position = new Vector3(x, bottom, 0f);

        var topEm = SpriteObject("Emitter Top", S("laser_emitter"), 4, root.transform);
        topEm.transform.localPosition = new Vector3(0f, height + 0.19f, 0f);
        topEm.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
        var botEm = SpriteObject("Emitter Bottom", S("laser_emitter"), 4, root.transform);
        botEm.transform.localPosition = new Vector3(0f, 0.19f, 0f);

        var beam = SpriteObject("Beam", S("laser_beam_0"), 3, root.transform);
        Tiled(beam, new Vector2(0.375f, height));
        beam.transform.localPosition = new Vector3(0f, height / 2f + 0.19f, 0f);
        FrameAnim(beam, Frames("laser_beam_0", "laser_beam_1"), 12);
        var col = beam.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.25f, height);
        beam.AddComponent<Hazard>();

        var timed = root.AddComponent<TimedHazard>();
        Set(timed, "beam", beam);
        Set(timed, "onTime", onTime);
        Set(timed, "offTime", offTime);
        Set(timed, "startDelay", delay);
    }

    private static void Electric(float x0, float x1, float top, float onTime, float offTime, float delay)
    {
        float w = x1 - x0;
        var root = new GameObject("ElectricFloor");
        root.transform.SetParent(current.hazards, false);
        root.transform.position = new Vector3(x0 + w / 2f, top, 0f);

        var strip = SpriteObject("Strip", S("electric_base"), 2, root.transform);
        Tiled(strip, new Vector2(w, 0.25f));
        strip.transform.localPosition = new Vector3(0f, 0.125f, 0f);

        var arc = SpriteObject("Arcs", S("electric_arc_0"), 3, root.transform);
        Tiled(arc, new Vector2(w, 0.5f));
        arc.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        FrameAnim(arc, Frames("electric_arc_0", "electric_arc_1"), 14);
        var col = arc.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(w, 0.5f);
        arc.AddComponent<Hazard>();

        var timed = root.AddComponent<TimedHazard>();
        Set(timed, "beam", arc);
        Set(timed, "onTime", onTime);
        Set(timed, "offTime", offTime);
        Set(timed, "startDelay", delay);
        Set(timed, "playSound", false);
    }

    private static void Moving(float x, float y, MovingPlatform.MovementType type, float distance, float speed)
    {
        var go = Place(movingPrefab, new Vector2(x, y), current.platforms);
        var mp = go.GetComponent<MovingPlatform>();
        Set(mp, "movementType", type);
        Set(mp, "distance", distance);
        Set(mp, "speed", speed);
    }

    private static void MovingPath(float x, float y, Vector2[] points, float speed)
    {
        var go = Place(movingPrefab, new Vector2(x, y), current.platforms);
        var mp = go.GetComponent<MovingPlatform>();
        Set(mp, "movementType", MovingPlatform.MovementType.Custom);
        SetPoints(mp, "customPoints", points);
        Set(mp, "speed", speed);
    }

    private static void Floating(float x, float y) { Place(floatingPrefab, new Vector2(x, y), current.platforms); }
    private static void Collapsing(float x, float y) { Place(collapsingPrefab, new Vector2(x, y), current.platforms); }
    private static void Exploding(float x, float y) { Place(explodingPrefab, new Vector2(x, y), current.platforms); }

    private static void Bounce(float x, float groundTop, float force)
    {
        var go = Place(bouncePrefab, new Vector2(x, groundTop + 0.25f), current.platforms);
        Set(go.GetComponent<BouncePlatform>(), "bounceForce", force);
    }

    private static void Flip(float x, float y, float delay)
    {
        var go = Place(flipPrefab, new Vector2(x, y), current.platforms);
        Set(go.GetComponent<FlipPlatform>(), "startDelay", delay);
    }

    private static void Robot(float x, float groundTop) { Place(robotPrefab, new Vector2(x, groundTop + 0.45f), current.enemies); }
    private static void TurretAt(float x, float groundTop) { Place(turretPrefab, new Vector2(x, groundTop + 0.375f), current.enemies); }

    private static void DroneAt(float x, float y, float patrol)
    {
        var go = Place(dronePrefab, new Vector2(x, y), current.enemies);
        Set(go.GetComponent<Drone>(), "patrolDistance", patrol);
    }

    private static void CrateAt(float x, float groundTop) { Place(cratePrefab, new Vector2(x, groundTop + 0.5f), current.loot); }
    private static void CheckpointAt(float x, float groundTop) { Place(checkpointPrefab, new Vector2(x, groundTop + 0.75f), current.world); }

    private static void LootPoint(float x, float y)
    {
        var p = new GameObject("LootPoint");
        p.transform.SetParent(current.loot, false);
        p.transform.position = new Vector3(x, y, 0f);
        current.lootPoints.Add(p.transform);
    }

    // player, camera, hud, level manager and loot spawner
    private static string FinishLevel(int number, string levelName, string story, float parTime, Vector2 start,
                                      float exitX, float exitGround, float length, float maxCamY,
                                      float gravity, float jumpForce)
    {
        Place(exitPrefab, new Vector2(exitX, exitGround + 1f), current.world);

        var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
        Set(lm, "levelNumber", number);
        Set(lm, "levelName", levelName);
        Set(lm, "storyText", story);
        Set(lm, "parTime", parTime);

        // random loot
        var spawner = new GameObject("LootSpawner").AddComponent<LootSpawner>();
        spawner.transform.SetParent(current.loot, false);
        SetArray(spawner, "spawnPoints", current.lootPoints);
        SetLoot(spawner, "lootTable", chipPrefab, 7f, healthPrefab, 1.5f, shieldPrefab, 1f, triplePrefab, 1f, rapidPrefab, 1f);

        // player
        var player = Place(playerPrefab, start, null);
        player.GetComponent<Rigidbody2D>().gravityScale = gravity;
        var pc = player.GetComponent<PlayerController>();
        Set(pc, "jumpForce", jumpForce);

        // camera follow
        var cam = current.cam;
        cam.transform.position = new Vector3(start.x + 9f, 3f, -10f);
        var follow = cam.gameObject.AddComponent<CameraFollow>();
        Set(follow, "target", player.transform);
        Set(follow, "offset", new Vector2(2.5f, 1.5f));
        Set(follow, "minX", 9f);
        Set(follow, "maxX", length - 9f);
        Set(follow, "minY", 3f);
        Set(follow, "maxY", maxCamY);

        BuildHud(player, pc);
        return SaveScene("Level" + number);
    }

    private static void BuildHud(GameObject player, PlayerController pc)
    {
        SceneLoader loader = MakeSceneLoader();
        Transform ui = MakeCanvas("HUD", 10);

        // top left: lives and health
        PixelImage(ui, "Heart", S("icon_heart"), TopLeft, new Vector2(70, -60), 6f);
        Text lives = MakeText(ui, "Lives", "x3", 34, Color.white, TopLeft, new Vector2(170, -62), new Vector2(120, 50), TextAnchor.MiddleLeft);

        Image barBack = Panel(ui, "HealthBar", TopLeft, new Vector2(400, -60), new Vector2(300, 46));
        Image fill = MakeImage(barBack.transform, "Fill", S("ui_white"), Center, Vector2.zero, new Vector2(280, 26));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        var bar = barBack.gameObject.AddComponent<HealthBar>();
        Set(bar, "fillImage", fill);
        Set(bar, "fullColor", Green);
        Set(bar, "lowColor", Red);

        Text weapon = MakeText(ui, "Weapon", "BLASTER", 20, Cyan, TopLeft, new Vector2(330, -120), new Vector2(600, 40), TextAnchor.MiddleLeft);

        // top center: score
        MakeText(ui, "Score Label", "SCORE", 18, Grey, Top, new Vector2(0, -35), new Vector2(400, 30));
        Text score = MakeText(ui, "Score", "000000", 44, Yellow, Top, new Vector2(0, -80), new Vector2(500, 60));

        // touch controls
        Image joyBack = MakeImage(ui, "Joystick", S("ui_joystick_bg"), BottomLeft, new Vector2(250, 230), new Vector2(320, 320));
        joyBack.raycastTarget = true;
        Image handle = MakeImage(joyBack.transform, "Handle", S("ui_joystick_handle"), Center, Vector2.zero, new Vector2(150, 150));
        var joy = joyBack.gameObject.AddComponent<Joystick>();
        Set(joy, "background", joyBack.rectTransform);
        Set(joy, "handle", handle.rectTransform);

        Image jumpImg = MakeImage(ui, "JumpButton", S("ui_btn_jump"), BottomRight, new Vector2(-190, 220), new Vector2(230, 230));
        jumpImg.raycastTarget = true;
        var jump = jumpImg.gameObject.AddComponent<TouchButton>();
        Image fireImg = MakeImage(ui, "FireButton", S("ui_btn_fire"), BottomRight, new Vector2(-440, 150), new Vector2(200, 200));
        fireImg.raycastTarget = true;
        var fire = fireImg.gameObject.AddComponent<TouchButton>();

        Set(pc, "joystick", joy);
        Set(pc, "jumpButton", jump);
        Set(pc, "fireButton", fire);

        // pause button and panel
        Button pauseBtn = MakeButton(ui, "", TopRight, new Vector2(-75, -70), new Vector2(100, 100));
        pauseBtn.name = "PauseButton";
        pauseBtn.GetComponent<Image>().sprite = S("ui_btn_pause");
        pauseBtn.GetComponent<Image>().type = Image.Type.Simple;

        RectTransform pausePanel = Stretch(ui, "PausePanel");
        Image dim = pausePanel.gameObject.AddComponent<Image>();
        dim.sprite = S("ui_white");
        dim.color = new Color(0f, 0f, 0f, 0.65f);
        Image box = Panel(pausePanel, "Box", Center, Vector2.zero, new Vector2(620, 560));
        MakeText(box.transform, "Title", "PAUSED", 56, Yellow, Top, new Vector2(0, -80), new Vector2(600, 80));
        Button resume = MakeButton(box.transform, "RESUME", Center, new Vector2(0, 60), new Vector2(440, 100), 30);
        Button restart = MakeButton(box.transform, "RESTART", Center, new Vector2(0, -60), new Vector2(440, 100), 30);
        UnityEventTools.AddPersistentListener(restart.onClick, new UnityAction(loader.PlayAgain));
        SceneButton(box.transform, "MAIN MENU", Center, new Vector2(0, -180), new Vector2(440, 100), loader, SceneLoader.MainMenu, true);

        // level intro banner
        RectTransform bannerRect = UIRect(ui, "LevelBanner", Center, new Vector2(0, 120), new Vector2(1100, 300));
        var banner = bannerRect.gameObject.AddComponent<CanvasGroup>();
        banner.blocksRaycasts = false;
        Image bannerBg = Panel(bannerRect, "Background", Center, Vector2.zero, new Vector2(1100, 300));
        bannerBg.color = new Color(1f, 1f, 1f, 0.9f);
        Text bTitle = MakeText(bannerRect, "Title", "LEVEL 1", 52, Yellow, Center, new Vector2(0, 50), new Vector2(1050, 140));
        Text bStory = MakeText(bannerRect, "Story", "", 22, Color.white, Center, new Vector2(0, -85), new Vector2(1050, 90));

        var hud = ui.gameObject.AddComponent<HUD>();
        Set(hud, "player", player.GetComponent<PlayerHealth>());
        Set(hud, "shooter", player.GetComponent<PlayerShooter>());
        Set(hud, "scoreText", score);
        Set(hud, "livesText", lives);
        Set(hud, "weaponText", weapon);
        Set(hud, "healthBar", bar);
        Set(hud, "pausePanel", pausePanel.gameObject);
        Set(hud, "banner", banner);
        Set(hud, "bannerTitle", bTitle);
        Set(hud, "bannerStory", bStory);

        UnityEventTools.AddPersistentListener(pauseBtn.onClick, new UnityAction(hud.Pause));
        UnityEventTools.AddPersistentListener(resume.onClick, new UnityAction(hud.Resume));
    }

    // ================================================================ the 3 levels

    // level 1: hangar bay - learn the controls, moving / floating / collapsing platforms and a jump pad
    private static string BuildLevel1()
    {
        const float length = 112f;
        StartLevel("hangar", "bg_hangar", length, new Color32(18, 20, 34, 255));

        Ground(0f, 20f, 0f);
        CrateAt(7f, 0f);
        LootPoint(11f, 1f);
        Robot(16f, 0f);

        // first gap: moving platform
        Moving(21.5f, -0.25f, MovingPlatform.MovementType.Horizontal, 4f, 2f);

        Ground(27f, 60f, 0f);
        Ground(33f, 38f, 2f, 0f);
        Robot(30f, 0f);
        LootPoint(35.5f, 3f);

        // jump pad up to a high ledge
        Bounce(41f, 0f, 20f);
        Ground(43f, 50f, 6f, 5f);
        LootPoint(45f, 7f);
        CrateAt(48.5f, 6f);

        CheckpointAt(53f, 0f);
        DroneAt(57f, 5f, 3f);

        // space gap with floating platforms
        Floating(63.5f, 0.5f);
        Floating(68.5f, 1f);
        LootPoint(68.5f, 2.8f);

        Ground(72f, length, 0f);
        CrateAt(75f, 0f);
        Robot(80f, 0f);

        // spikes with a collapsing platform over them
        Spikes(85f, 91f, 0f);
        Collapsing(88f, 2f);
        LootPoint(88f, 3.5f);

        // elevator up to a ledge with a turret
        Moving(95.5f, 0.25f, MovingPlatform.MovementType.Vertical, 4f, 1.5f);
        Ground(97f, 104f, 5f, 4f);
        LootPoint(99f, 6f);
        TurretAt(103f, 5f);
        Robot(106f, 0f);

        return FinishLevel(1, "HANGAR BAY",
            "THE STATION AI WENT ROGUE!\nCROSS THE HANGAR TO GET TO THE REACTOR.",
            100f, new Vector2(4.5f, 1f), 109f, 0f, length, 8f, 3f, 13f);
    }

    // level 2: reactor core - lasers, electric floors, exploding and flipping platforms
    private static string BuildLevel2()
    {
        const float length = 124f;
        StartLevel("reactor", "bg_reactor", length, new Color32(30, 14, 30, 255));

        Ground(0f, 16f, 0f);
        CrateAt(6f, 0f);
        Laser(11f, 0f, 4f, 2f, 2f, 0f);
        LootPoint(14f, 1f);

        Ground(16f, 36f, 0f);
        Electric(18f, 25f, 0f, 2f, 1.6f, 0.5f);
        Exploding(21.5f, 2.2f);
        Robot(29f, 0f);
        TurretAt(34f, 0f);

        // gap with flipping platforms
        Flip(38.5f, 0f, 0f);
        Flip(43.5f, 0.5f, 1.5f);
        LootPoint(43.5f, 2.2f);

        Ground(46f, 72f, 0f);
        CheckpointAt(48f, 0f);
        LootPoint(52f, 1f);
        CrateAt(54f, 0f);
        DroneAt(55f, 5f, 4f);
        Ground(58f, 64f, 2f, 0f);
        TurretAt(61f, 2f);
        Laser(66f, 0f, 4f, 1.8f, 1.8f, 1f);
        Robot(69.5f, 0f);

        // gap: moving platform then an exploding platform
        Moving(73.5f, -0.25f, MovingPlatform.MovementType.Horizontal, 5f, 2f);
        Exploding(82f, 0.5f);

        Ground(84f, length, 0f);
        Electric(88f, 94f, 0f, 2.2f, 1.4f, 0f);
        Collapsing(91f, 2.2f);
        LootPoint(91f, 3.6f);
        CheckpointAt(97f, 0f);
        CrateAt(100f, 0f);
        DroneAt(102f, 5f, 3f);
        Robot(106f, 0f);
        LootPoint(108f, 1f);
        DroneAt(110f, 6f, 4f);
        Spikes(111f, 113f, 0f);
        Laser(115.5f, 0f, 4.5f, 1.5f, 2f, 0.5f);
        TurretAt(118f, 0f);

        return FinishLevel(2, "REACTOR CORE",
            "THE CORE IS OVERLOADING!\nWATCH OUT FOR LASERS AND SPARKS.",
            130f, new Vector2(4.5f, 1f), 121.5f, 0f, length, 7f, 3f, 13f);
    }

    // level 3: outer hull - low gravity in open space, every platform type
    private static string BuildLevel3()
    {
        const float length = 140f;
        StartLevel("hull", "bg_space", length, SpaceBlue);

        Ground(0f, 12f, 0f);
        CrateAt(8f, 0f);
        LootPoint(10f, 1f);

        // floating, flipping, floating
        Floating(14.5f, 0.5f);
        Flip(20.5f, 1.5f, 0.5f);
        Floating(26.5f, 0.5f);
        DroneAt(20f, 7f, 5f);

        Ground(31f, 52f, 0f);
        Robot(36f, 0f);
        Spikes(41f, 43f, 0f);
        LootPoint(42f, 3.5f);
        TurretAt(47f, 0f);

        // jump pad to a ledge, then a platform on a path
        Bounce(50.5f, 0f, 15f);
        Ground(53f, 64f, 6f, 5f);
        LootPoint(57f, 7f);
        DroneAt(58f, 10f, 4f);
        CrateAt(62f, 6f);
        MovingPath(66.5f, 4f, new[] { new Vector2(5f, -3.5f), Vector2.zero }, 1.8f);

        Ground(74f, 92f, 0f);
        CheckpointAt(76f, 0f);
        LootPoint(78f, 1f);
        Robot(80f, 0f);
        Laser(84f, 0f, 4.5f, 2f, 2f, 0f);
        Robot(88f, 0f);
        CrateAt(90.5f, 0f);

        // big gap with all the platform types
        Exploding(94.5f, 0.5f);
        Moving(99.5f, -0.5f, MovingPlatform.MovementType.Vertical, 3.5f, 1.5f);
        Flip(104.5f, 1.5f, 1f);
        Floating(109.5f, 0.5f);
        DroneAt(102f, 7f, 4f);

        Ground(112f, length, 0f);
        CheckpointAt(114f, 0f);
        LootPoint(116f, 1f);
        CrateAt(118f, 0f);
        DroneAt(119f, 6f, 3f);
        Robot(123f, 0f);
        Electric(126f, 130f, 0f, 2f, 1.5f, 0f);
        DroneAt(128f, 7f, 3f);
        TurretAt(133f, 0f);

        return FinishLevel(3, "OUTER HULL",
            "LOW GRAVITY OUTSIDE THE STATION.\nREACH THE ESCAPE POD AND GET OUT!",
            150f, new Vector2(4.5f, 1f), 137f, 0f, length, 9f, 1.8f, 11f);
    }
}
