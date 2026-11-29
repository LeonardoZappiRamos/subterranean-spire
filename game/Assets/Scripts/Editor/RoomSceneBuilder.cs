using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Enemies;
using SubterraneanSpire.Feel;
using SubterraneanSpire.Items;
using SubterraneanSpire.Leaderboard;
using SubterraneanSpire.Player;
using SubterraneanSpire.Rooms;
using SubterraneanSpire.Score;
using SubterraneanSpire.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SubterraneanSpire.EditorTools
{
    // One click builds the playable placeholder game (art, tiles, room prefabs, enemies, scene) so gameplay
    // can be tested before real art exists. Re-running overwrites everything it generated.
    public static class RoomSceneBuilder
    {
        const string ArtDir = "Assets/Art/Placeholder";
        const string AudioDir = "Assets/Audio";
        // Render URL from render.yaml (service name). Use http://localhost:8080 with docker compose.
        const string ApiUrl = "https://subterranean-spire-api.onrender.com";
        const string PrefabDir = "Assets/Prefabs";
        const string EnemyDataDir = "Assets/Data/Enemies";
        const string ItemDataDir = "Assets/Data/Items";
        const string FloorScalingPath = "Assets/Data/FloorScaling.asset";
        const string RoomDir = "Assets/Prefabs/Rooms";
        const string RoomsSourcePath = "ArtSource/rooms.txt";  // relative to the Unity project folder
        const string ScenePath = "Assets/Scenes/Room.unity";
        const string HeroSheetPath = "Assets/Art/Hero/hero.png";
        static readonly string[] HeroRows = { "down", "up", "side" };  // = HeroAnimator field names
        const int HeroColumns = 6;
        const string EnemySheetPath = "Assets/Art/Enemies/enemies.png";
        static readonly string[] EnemyRows = { "chaser", "shooter", "charger" };
        const int EnemyColumns = 2;
        const int Ppu = 16;
        const int RefWidth = 320, RefHeight = 180;   // integer-scales to 720p (4x) and 1080p (6x)
        const int RoomWidth = 20, RoomHeight = 11;   // tiles incl. walls, fits the reference resolution

        [MenuItem("Spire/Build Placeholder Room Scene")]
        public static void Build()
        {
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
            {
                EditorUtility.DisplayDialog("Spire", "Import TextMeshPro first: Window > TextMeshPro > Import TMP Essential Resources.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Must come first: opening a scene unloads unreferenced assets, which would null out
            // the tiles/material/prefab created below before they get assigned.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Directory.CreateDirectory(ArtDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(EnemyDataDir);
            Directory.CreateDirectory(ItemDataDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            // Readability hierarchy: dark floor, clear walls, vivid player and projectiles.
            var floorTile = CreateTile("Floor", Tile.ColliderType.None,
                (x, y) => (x + y) % 8 == 0 ? new Color32(46, 41, 53, 255) : new Color32(38, 34, 44, 255));
            var wallTile = CreateTile("Wall", Tile.ColliderType.Grid,
                (x, y) => (x + y) % 8 == 0 ? new Color32(72, 65, 84, 255) : new Color32(96, 88, 110, 255));
            var rockTile = CreateTile("Rock", Tile.ColliderType.Grid,
                (x, y) => x == 0 || y == 0 || x == Ppu - 1 || y == Ppu - 1 ? new Color32(48, 42, 40, 255)
                    : y >= Ppu - 4 ? new Color32(140, 128, 112, 255) : new Color32(112, 100, 88, 255));
            var hero = ImportSheet(HeroSheetPath, "hero", HeroRows, HeroColumns);
            var enemySprites = ImportSheet(EnemySheetPath, "enemy", EnemyRows, EnemyColumns);
            var projectileSprite = SavePng("Projectile", 4, (x, y) => new Color32(255, 230, 90, 255));
            var enemyProjectileSprite = SavePng("EnemyProjectile", 4, (x, y) => new Color32(255, 60, 120, 255));

            var frictionless = new PhysicsMaterial2D("Frictionless") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(frictionless, ArtDir + "/Frictionless.physicsMaterial2D");

            var projectilePrefab = BuildProjectilePrefab("Projectile", projectileSprite);
            var enemyProjectilePrefab = BuildProjectilePrefab("EnemyProjectile", enemyProjectileSprite);
            var feedback = FeedbackBuilder();
            var enemies = BuildEnemies(enemySprites, frictionless, enemyProjectilePrefab, feedback);
            var rooms = BuildRoomPrefabs(floorTile, wallTile, rockTile);

            var center = new Vector3(RoomWidth / 2f, RoomHeight / 2f, 0f);

            var camera = BuildCamera(center);
            var player = BuildPlayer(center, hero, frictionless, projectilePrefab);
            feedback(player.gameObject, new Color32(230, 40, 60, 255), 0.25f, 0.4f,  // getting hit should be felt
                Clip("player_hurt"), Clip("player_die"));
            var trapdoor = BuildTrapdoor();
            var run = BuildRun(rooms, enemies, player, trapdoor, BuildItems(), camera);
            BuildAudio(camera, player, run, trapdoor);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Placeholder room built: {ScenePath}");
        }

        static GameObject BuildCamera(Vector3 center)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(PixelPerfectCamera), typeof(CameraShake),
                typeof(AudioListener)) { tag = "MainCamera" };
            go.transform.position = center + Vector3.back * 10f;

            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var ppc = go.GetComponent<PixelPerfectCamera>();
            ppc.assetsPPU = Ppu;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
            ppc.cropFrameX = ppc.cropFrameY = true;  // integer zoom with black bars, so the UI frame can match it
            return go;
        }

        // Music + run SFX on the camera (WAVs from game/ArtSource/sfx.py).
        static void BuildAudio(GameObject camera, HealthSystem player, GameObject run, Trapdoor trapdoor)
        {
            var sfx = camera.AddComponent<AudioSource>();
            sfx.playOnAwake = false;

            var music = camera.AddComponent<AudioSource>();
            music.clip = Clip("music");
            music.loop = true;
            music.volume = 0.5f;  // under the SFX

            var audio = new SerializedObject(camera.AddComponent<GameAudio>());
            audio.FindProperty("sfx").objectReferenceValue = sfx;
            audio.FindProperty("music").objectReferenceValue = music;
            audio.FindProperty("shooting").objectReferenceValue = player.GetComponent<PlayerShooting>();
            audio.FindProperty("rooms").objectReferenceValue = run.GetComponent<RoomController>();
            audio.FindProperty("items").objectReferenceValue = run.GetComponent<RunItemManager>();
            audio.FindProperty("trapdoor").objectReferenceValue = trapdoor;
            audio.FindProperty("shoot").objectReferenceValue = Clip("shoot");
            audio.FindProperty("roomClear").objectReferenceValue = Clip("room_clear");
            audio.FindProperty("itemPick").objectReferenceValue = Clip("item_pick");
            audio.FindProperty("descend").objectReferenceValue = Clip("descend");
            audio.ApplyModifiedPropertiesWithoutUndo();
        }

        static AudioClip Clip(string name)
        {
            var path = $"{AudioDir}/{name}.wav";
            AssetDatabase.ImportAsset(path);  // the WAV is written outside Unity
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new FileNotFoundException($"{path} missing: run python game/ArtSource/sfx.py");
            return clip;
        }

        // One prefab per layout in game/ArtSource/rooms.txt (format documented there).
        static RoomLayout[] BuildRoomPrefabs(TileBase floorTile, TileBase wallTile, TileBase rockTile)
        {
            Directory.CreateDirectory(RoomDir);
            var layouts = File.ReadAllText(RoomsSourcePath).Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(block => block.Split('\n').Where(line => line.Length > 0 && !line.StartsWith("# ")).ToArray())
                .Where(rows => rows.Length > 0)
                .ToArray();

            var prefabs = new RoomLayout[layouts.Length];
            for (var i = 0; i < layouts.Length; i++)
                prefabs[i] = BuildRoomPrefab($"Room{i + 1:00}", layouts[i], floorTile, wallTile, rockTile);

            // Drop prefabs left over from layouts that were removed from rooms.txt.
            for (var i = layouts.Length + 1; AssetDatabase.DeleteAsset($"{RoomDir}/Room{i:00}.prefab"); i++) { }
            return prefabs;
        }

        static RoomLayout BuildRoomPrefab(string name, string[] rows, TileBase floorTile, TileBase wallTile, TileBase rockTile)
        {
            if (rows.Length != RoomHeight || rows.Any(r => r.Length != RoomWidth) || string.Concat(rows).Count(c => c == 'T') != 1)
                throw new FormatException($"{RoomsSourcePath} {name}: needs {RoomHeight} rows of {RoomWidth} chars and exactly one T");

            var root = new GameObject(name, typeof(Grid), typeof(RoomLayout));
            var floor = CreateTilemap(root.transform, "Floor", -10);
            var walls = CreateTilemap(root.transform, "Walls", -5);
            var trapdoorSpot = new GameObject("TrapdoorSpot").transform;
            trapdoorSpot.SetParent(root.transform, false);

            var wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            var wallCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            var composite = walls.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            for (var row = 0; row < RoomHeight; row++)
            for (var x = 0; x < RoomWidth; x++)
            {
                var cell = new Vector3Int(x, RoomHeight - 1 - row, 0);  // first text row is the top of the room
                switch (rows[row][x])
                {
                    case '#': walls.SetTile(cell, wallTile); break;
                    case 'o': floor.SetTile(cell, floorTile); walls.SetTile(cell, rockTile); break;
                    case 'T': floor.SetTile(cell, floorTile); trapdoorSpot.localPosition = cell + new Vector3(0.5f, 0.5f); break;
                    case '.': floor.SetTile(cell, floorTile); break;
                    default: throw new FormatException($"{RoomsSourcePath} {name}: unknown tile '{rows[row][x]}'");
                }
            }

            var layout = new SerializedObject(root.GetComponent<RoomLayout>());
            layout.FindProperty("floor").objectReferenceValue = floor;
            layout.FindProperty("walls").objectReferenceValue = walls;
            layout.FindProperty("trapdoor").objectReferenceValue = trapdoorSpot;
            layout.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{RoomDir}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RoomLayout>();
        }

        static Trapdoor BuildTrapdoor()
        {
            var edge = new Color32(40, 24, 14, 255);
            var closed = SavePng("TrapdoorClosed", Ppu, (x, y) =>
                x == 0 || y == 0 || x == Ppu - 1 || y == Ppu - 1 ? edge
                : y % 4 == 0 ? new Color32(86, 54, 30, 255) : new Color32(128, 84, 46, 255));
            var open = SavePng("TrapdoorOpen", Ppu, (x, y) =>
                x == 0 || y == 0 || x == Ppu - 1 || y == Ppu - 1 ? edge : new Color32(6, 4, 8, 255));

            var go = new GameObject("Trapdoor", typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(Trapdoor));
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = closed;
            renderer.sortingOrder = -8;  // on the floor, under everything that moves

            var collider = go.GetComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(0.6f, 0.6f);  // the player has to step in, not brush the edge
            collider.enabled = false;

            var trapdoor = new SerializedObject(go.GetComponent<Trapdoor>());
            trapdoor.FindProperty("closedSprite").objectReferenceValue = closed;
            trapdoor.FindProperty("openSprite").objectReferenceValue = open;
            trapdoor.ApplyModifiedPropertiesWithoutUndo();
            return go.GetComponent<Trapdoor>();
        }

        static GameObject BuildRun(RoomLayout[] rooms, EnemyData[] enemies, HealthSystem player, Trapdoor trapdoor, ItemData[] items,
            GameObject camera)
        {
            var go = new GameObject("Run", typeof(WaveSpawner), typeof(RoomController), typeof(RunItemManager),
                typeof(ScoreSystem), typeof(Hud), typeof(RunScreens), typeof(LeaderboardManager), typeof(PodiumScreen));
            var canvas = BuildCanvas(camera);

            var score = new SerializedObject(go.GetComponent<ScoreSystem>());
            score.FindProperty("rooms").objectReferenceValue = go.GetComponent<RoomController>();
            score.FindProperty("player").objectReferenceValue = player;
            score.ApplyModifiedPropertiesWithoutUndo();

            var hud = new SerializedObject(go.GetComponent<Hud>());
            hud.FindProperty("score").objectReferenceValue = go.GetComponent<ScoreSystem>();
            hud.FindProperty("player").objectReferenceValue = player;
            BuildHudUI(hud, canvas);  // before the item overlay, so the overlay draws on top
            hud.ApplyModifiedPropertiesWithoutUndo();

            var itemManager = new SerializedObject(go.GetComponent<RunItemManager>());
            SetArray(itemManager.FindProperty("items"), items);
            itemManager.FindProperty("shooting").objectReferenceValue = player.GetComponent<PlayerShooting>();
            itemManager.FindProperty("movement").objectReferenceValue = player.GetComponent<PlayerMovement>();
            itemManager.FindProperty("health").objectReferenceValue = player;
            BuildItemChoiceUI(itemManager, canvas);
            itemManager.ApplyModifiedPropertiesWithoutUndo();

            var leaderboard = new SerializedObject(go.GetComponent<LeaderboardManager>());
            leaderboard.FindProperty("baseUrl").stringValue = ApiUrl;
            leaderboard.ApplyModifiedPropertiesWithoutUndo();

            var podium = new SerializedObject(go.GetComponent<PodiumScreen>());
            podium.FindProperty("leaderboard").objectReferenceValue = go.GetComponent<LeaderboardManager>();

            var screens = new SerializedObject(go.GetComponent<RunScreens>());
            screens.FindProperty("player").objectReferenceValue = player;
            screens.FindProperty("score").objectReferenceValue = go.GetComponent<ScoreSystem>();
            screens.FindProperty("leaderboard").objectReferenceValue = go.GetComponent<LeaderboardManager>();
            screens.FindProperty("podium").objectReferenceValue = go.GetComponent<PodiumScreen>();
            BuildScreensUI(screens, podium, canvas);  // last: drawn over everything
            screens.ApplyModifiedPropertiesWithoutUndo();
            podium.ApplyModifiedPropertiesWithoutUndo();

            var scaling = AssetDatabase.LoadAssetAtPath<FloorScaling>(FloorScalingPath);
            if (scaling == null)  // created once, so Inspector tuning survives rebuilds
            {
                scaling = ScriptableObject.CreateInstance<FloorScaling>();
                AssetDatabase.CreateAsset(scaling, FloorScalingPath);
            }

            var spawner = new SerializedObject(go.GetComponent<WaveSpawner>());
            SetArray(spawner.FindProperty("enemies"), enemies);
            spawner.FindProperty("scaling").objectReferenceValue = scaling;
            spawner.ApplyModifiedPropertiesWithoutUndo();

            var controller = new SerializedObject(go.GetComponent<RoomController>());
            SetArray(controller.FindProperty("layouts"), rooms);
            controller.FindProperty("spawner").objectReferenceValue = go.GetComponent<WaveSpawner>();
            controller.FindProperty("trapdoor").objectReferenceValue = trapdoor;
            controller.FindProperty("player").objectReferenceValue = player;
            controller.FindProperty("items").objectReferenceValue = go.GetComponent<RunItemManager>();
            controller.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        // GDD item list. Like EnemyData, values are only written when the asset is new.
        static ItemData[] BuildItems() => new[]
        {
            ItemAsset("DoubleShot", "Double Shot", "+1 projectile per shot. Stacks.", i => i.extraProjectiles = 1),
            ItemAsset("SharpStone", "Sharp Stone", "+0.5 damage.", i => i.damage = 0.5f),
            ItemAsset("NewRubberBand", "New Rubber Band", "+0.75 shots per second.", i => i.fireRate = 0.75f),
            ItemAsset("Marble", "Piercing Marble", "Shots pass through 1 more enemy.", i => i.pierce = 1),
            ItemAsset("Sneakers", "Sneakers", "+0.75 move speed.", i => i.moveSpeed = 0.75f),
            ItemAsset("LongSight", "Long Sight", "+2 range.", i => i.range = 2f),
            ItemAsset("Snack", "Snack", "Heal 1 heart.", i => i.heal = 1f),
            ItemAsset("PotLid", "Pot Lid", "+1 shield heart.", i => i.shield = 1f),
            ItemAsset("ExtraHeart", "Extra Heart", "+1 max heart.", i => i.maxHealth = 1f),
        };

        static ItemData ItemAsset(string fileName, string displayName, string description, Action<ItemData> effect)
        {
            var path = $"{ItemDataDir}/{fileName}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
            if (item != null) return item;

            item = ScriptableObject.CreateInstance<ItemData>();
            item.displayName = displayName;
            item.description = description;
            effect(item);
            AssetDatabase.CreateAsset(item, path);
            return item;
        }

        // Returns the 640x360 "Frame" (2x the game's pixel resolution) that all UI is built in. It sits centred
        // over the camera's cropped pixel-perfect frame at any window size (see PixelPerfectCanvas).
        static Transform BuildCanvas(GameObject camera)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(GraphicRaycaster), typeof(PixelPerfectCanvas));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var fit = new SerializedObject(canvasGo.GetComponent<PixelPerfectCanvas>());
            fit.FindProperty("pixelCamera").objectReferenceValue = camera.GetComponent<PixelPerfectCamera>();
            fit.ApplyModifiedPropertiesWithoutUndo();

            var frame = UiObject("Frame", canvasGo.transform);
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = new Vector2(RefWidth * 2, RefHeight * 2);
            return frame;
        }

        // A strip over the room's top wall row: hearts left, floor centre, score + combo right.
        static void BuildHudUI(SerializedObject hud, Transform canvas)
        {
            var strip = UiObject("Hud", canvas);
            strip.anchorMin = new Vector2(0f, 1f);
            strip.anchorMax = Vector2.one;
            strip.pivot = new Vector2(0.5f, 1f);
            strip.sizeDelta = new Vector2(-48f, 32f);            // inset from the screen edges
            strip.anchoredPosition = new Vector2(0f, -4f);       // the room starts 2 game pixels below the top

            var hearts = UiObject("Hearts", strip, typeof(HorizontalLayoutGroup));
            Stretch(hearts, Vector2.zero, new Vector2(0.4f, 1f));
            var row = hearts.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleLeft;
            row.spacing = 2f;
            row.childControlWidth = row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var floor = Label(strip, "Floor", "FLOOR 1", 16, Color.white, new Vector2(0.4f, 0f), new Vector2(0.6f, 1f));
            var score = Label(strip, "Score", "0", 16, Color.white, new Vector2(0.6f, 0f), new Vector2(0.88f, 1f));
            score.alignment = TextAlignmentOptions.Right;
            var combo = Label(strip, "Combo", "x1.0", 16, new Color32(255, 230, 90, 255), new Vector2(0.88f, 0f), Vector2.one);
            combo.alignment = TextAlignmentOptions.Right;

            hud.FindProperty("scoreLabel").objectReferenceValue = score;
            hud.FindProperty("comboLabel").objectReferenceValue = combo;
            hud.FindProperty("floorLabel").objectReferenceValue = floor;
            hud.FindProperty("hearts").objectReferenceValue = hearts;
            hud.FindProperty("heart").objectReferenceValue = BuildHeartSprite();
        }

        // 8x8 white heart, tinted by the HUD.
        static Sprite BuildHeartSprite()
        {
            string[] mask =
            {
                ".##..##.",
                "########",
                "########",
                "########",
                ".######.",
                "..####..",
                "...##...",
                "........",
            };
            return SavePng("Heart", mask.Length, (x, y) =>
                mask[mask.Length - 1 - y][x] == '#' ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0));
        }

        // Pause overlay with one card per choice; fills RunItemManager's UI fields.
        static void BuildItemChoiceUI(SerializedObject manager, Transform canvas)
        {
            var panel = UiObject("ItemChoice", canvas, typeof(Image));
            Stretch(panel, Vector2.zero, Vector2.one);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            Label(panel, "Title", "Choose an item", 28, Color.white, new Vector2(0f, 0.78f), new Vector2(1f, 0.92f));

            const int count = 3;
            var choices = new Object[count];
            var names = new Object[count];
            var descriptions = new Object[count];
            for (var i = 0; i < count; i++)
            {
                var card = UiObject($"Choice{i + 1}", panel, typeof(Image), typeof(Button));
                card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.45f);
                card.sizeDelta = new Vector2(180f, 170f);
                card.anchoredPosition = new Vector2((i - (count - 1) / 2f) * 200f, 0f);
                card.GetComponent<Image>().color = new Color32(46, 41, 60, 255);
                card.GetComponent<Button>().targetGraphic = card.GetComponent<Image>();  // hover/press tint

                names[i] = Label(card, "Name", "Item", 20, new Color32(255, 230, 90, 255), new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.95f));
                descriptions[i] = Label(card, "Description", "Description", 15, Color.white, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.66f));
                Label(card, "Key", $"[{i + 1}]", 14, new Color32(150, 140, 170, 255), new Vector2(0f, 0.03f), new Vector2(1f, 0.18f));
                choices[i] = card.GetComponent<Button>();
            }

            manager.FindProperty("panel").objectReferenceValue = panel.gameObject;
            SetArray(manager.FindProperty("choices"), choices);
            SetArray(manager.FindProperty("names"), names);
            SetArray(manager.FindProperty("descriptions"), descriptions);
            panel.gameObject.SetActive(false);
        }

        // Menu (title, controls, Play, Leaderboard), Game Over (summary, name, Submit, Menu) and the podium;
        // fills RunScreens' and PodiumScreen's UI fields.
        static void BuildScreensUI(SerializedObject screens, SerializedObject podiumScreen, Transform canvas)
        {
            var yellow = new Color32(255, 230, 90, 255);
            var grey = new Color32(150, 140, 170, 255);

            var menu = Overlay("Menu", canvas, 0.9f);
            Label(menu, "Title", "SUBTERRANEAN SPIRE", 40, yellow, new Vector2(0f, 0.68f), new Vector2(1f, 0.88f));
            Label(menu, "Controls", "WASD  move\nArrows  shoot", 18, Color.white, new Vector2(0f, 0.44f), new Vector2(1f, 0.64f));
            var play = MenuButton(menu, "Play", "Play  [Enter]", new Vector2(0f, -40f));
            var openBoard = MenuButton(menu, "Leaderboard", "Leaderboard  [L]", new Vector2(0f, -90f));

            var gameOver = Overlay("GameOver", canvas, 0.85f);
            Label(gameOver, "Title", "GAME OVER", 40, new Color32(230, 40, 60, 255), new Vector2(0f, 0.8f), new Vector2(1f, 0.94f));
            var summary = Label(gameOver, "Summary", "", 18, Color.white, new Vector2(0f, 0.5f), new Vector2(1f, 0.8f));
            var hint = Label(gameOver, "NameHint", "", 14, grey, new Vector2(0f, 0.4f), new Vector2(1f, 0.48f));
            var nameInput = NameInput(gameOver, new Vector2(0f, -45f));
            var submit = MenuButton(gameOver, "Submit", "Submit  [Enter]", new Vector2(-110f, -110f));
            var gameOverMenu = MenuButton(gameOver, "ToMenu", "Menu  [Esc]", new Vector2(110f, -110f));

            var board = Overlay("Podium", canvas, 0.92f);
            Label(board, "Title", "PODIUM", 28, yellow, new Vector2(0f, 0.89f), new Vector2(1f, 0.98f));
            // 1st in the middle and tallest, 2nd left, 3rd right; name + score above each block.
            var places = new Object[3];
            Color32[] medal = { new Color32(255, 200, 40, 255), new Color32(190, 190, 210, 255), new Color32(205, 125, 60, 255) };
            float[] x = { 0f, -140f, 140f }, height = { 70f, 50f, 36f };
            for (var i = 0; i < 3; i++)
            {
                var block = UiObject($"Place{i + 1}", board, typeof(Image));
                block.anchorMin = block.anchorMax = new Vector2(0.5f, 0.5f);
                block.pivot = new Vector2(0.5f, 0f);
                block.sizeDelta = new Vector2(130f, height[i]);
                block.anchoredPosition = new Vector2(x[i], 20f);
                block.GetComponent<Image>().color = medal[i];
                Label(block, "Number", $"{i + 1}", 22, new Color32(27, 20, 36, 255), Vector2.zero, Vector2.one);

                var label = Label(block, "Entry", "-", 14, Color.white, new Vector2(-0.1f, 1f), new Vector2(1.1f, 1f));
                label.rectTransform.sizeDelta = new Vector2(0f, 40f);
                label.rectTransform.pivot = new Vector2(0.5f, 0f);
                places[i] = label;
            }
            var status = Label(board, "Status", "", 16, Color.white, new Vector2(0f, 0.46f), new Vector2(1f, 0.56f));
            var list = Label(board, "List", "", 11, Color.white, new Vector2(0.15f, 0.16f), new Vector2(0.85f, 0.45f));
            list.alignment = TextAlignmentOptions.Top;
            var retry = MenuButton(board, "Retry", "Play again  [Enter]", new Vector2(-110f, -147f));
            var podiumMenu = MenuButton(board, "ToMenu", "Menu  [Esc]", new Vector2(110f, -147f));

            screens.FindProperty("menu").objectReferenceValue = menu.gameObject;
            screens.FindProperty("playButton").objectReferenceValue = play;
            screens.FindProperty("leaderboardButton").objectReferenceValue = openBoard;
            screens.FindProperty("gameOver").objectReferenceValue = gameOver.gameObject;
            screens.FindProperty("summary").objectReferenceValue = summary;
            screens.FindProperty("nameInput").objectReferenceValue = nameInput;
            screens.FindProperty("nameHint").objectReferenceValue = hint;
            screens.FindProperty("submitButton").objectReferenceValue = submit;
            screens.FindProperty("gameOverMenuButton").objectReferenceValue = gameOverMenu;
            screens.FindProperty("retryButton").objectReferenceValue = retry;
            screens.FindProperty("podiumMenuButton").objectReferenceValue = podiumMenu;

            podiumScreen.FindProperty("panel").objectReferenceValue = board.gameObject;
            SetArray(podiumScreen.FindProperty("podium"), places);
            podiumScreen.FindProperty("list").objectReferenceValue = list;
            podiumScreen.FindProperty("status").objectReferenceValue = status;

            gameOver.gameObject.SetActive(false);
            board.gameObject.SetActive(false);
        }

        static TMP_InputField NameInput(RectTransform parent, Vector2 offsetFromCentre)
        {
            // TMP's own factory builds the viewport/text/placeholder hierarchy an input field needs.
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = "NameInput";
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(220f, 34f);
            rect.anchoredPosition = offsetFromCentre;
            go.GetComponent<Image>().color = new Color32(46, 41, 60, 255);

            var input = go.GetComponent<TMP_InputField>();
            input.characterLimit = 16;  // API limit
            input.textComponent.fontSize = 18;
            input.textComponent.color = Color.white;
            input.textComponent.alignment = TextAlignmentOptions.Center;
            var placeholder = (TMP_Text)input.placeholder;
            placeholder.text = "Name";
            placeholder.fontSize = 18;
            placeholder.alignment = TextAlignmentOptions.Center;
            return input;
        }

        static RectTransform Overlay(string name, Transform canvas, float alpha)
        {
            var panel = UiObject(name, canvas, typeof(Image));
            Stretch(panel, Vector2.zero, Vector2.one);
            panel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.06f, alpha);
            return panel;
        }

        static Button MenuButton(RectTransform parent, string name, string text, Vector2 offsetFromCentre)
        {
            var rect = UiObject(name, parent, typeof(Image), typeof(Button));
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(200f, 40f);
            rect.anchoredPosition = offsetFromCentre;
            rect.GetComponent<Image>().color = new Color32(46, 41, 60, 255);
            var button = rect.GetComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            Label(rect, "Label", text, 18, Color.white, Vector2.zero, Vector2.one);
            return button;
        }

        static RectTransform UiObject(string name, Transform parent, params Type[] components)
        {
            var go = new GameObject(name, components.Prepend(typeof(RectTransform)).ToArray());
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static TextMeshProUGUI Label(RectTransform parent, string name, string text, float size, Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var rect = UiObject(name, parent, typeof(TextMeshProUGUI));
            Stretch(rect, anchorMin, anchorMax);
            var label = rect.GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static HealthSystem BuildPlayer(Vector3 position, Sprite[][] hero, PhysicsMaterial2D material, Projectile projectilePrefab)
        {
            var go = new GameObject("Player",
                typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(HealthSystem),
                typeof(PlayerMovement), typeof(PlayerShooting), typeof(HeroAnimator)) { tag = "Player" };
            go.transform.position = position;

            var health = new SerializedObject(go.GetComponent<HealthSystem>());
            health.FindProperty("maxHealth").floatValue = 3f;
            health.FindProperty("invulnerability").floatValue = 1f;
            health.ApplyModifiedPropertiesWithoutUndo();

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = hero[0][0];
            renderer.sortingOrder = 10;

            var animator = new SerializedObject(go.GetComponent<HeroAnimator>());
            for (var row = 0; row < HeroRows.Length; row++)
            {
                var frames = animator.FindProperty(HeroRows[row]);
                frames.arraySize = HeroColumns;
                for (var col = 0; col < HeroColumns; col++)
                    frames.GetArrayElementAtIndex(col).objectReferenceValue = hero[row][col];
            }
            animator.ApplyModifiedPropertiesWithoutUndo();

            var body = go.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.GetComponent<CircleCollider2D>();
            collider.radius = 0.35f;
            collider.sharedMaterial = material;

            var shooting = new SerializedObject(go.GetComponent<PlayerShooting>());
            shooting.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            shooting.ApplyModifiedPropertiesWithoutUndo();
            return go.GetComponent<HealthSystem>();
        }

        // Normal kinds first (same order as EnemyRows), then their Elite variants.
        static EnemyData[] BuildEnemies(Sprite[][] sprites, PhysicsMaterial2D material, Projectile enemyProjectile, Feedback feedback)
        {
            // Death bursts in each kind's body colour (see ArtSource/enemy_sprites.py).
            var hit = Clip("enemy_hit");
            var die = Clip("enemy_die");
            var chaser = BuildEnemyPrefab<Chaser>("Chaser", sprites[0], material, null,
                go => feedback(go, new Color32(96, 220, 72, 255), 0f, 0.12f, hit, die));
            var shooter = BuildEnemyPrefab<Shooter>("Shooter", sprites[1], material,
                s => s.FindProperty("projectilePrefab").objectReferenceValue = enemyProjectile,
                go => feedback(go, new Color32(196, 72, 230, 255), 0f, 0.12f, hit, die));
            var charger = BuildEnemyPrefab<Charger>("Charger", sprites[2], material, null,
                go => feedback(go, new Color32(255, 150, 40, 255), 0f, 0.12f, hit, die));

            var elite = new Color(1f, 0.55f, 0.55f);
            const float eliteWeight = 0.35f;  // with all six unlocked, about 1 in 4 spawns is Elite
            return new[]
            {
                EnemyAsset("Chaser", chaser, 1, Color.white, 1f, d => { d.maxHealth = 3f; d.moveSpeed = 2.5f; }),
                EnemyAsset("Shooter", shooter, 1, Color.white, 1f, d => { d.maxHealth = 2f; d.moveSpeed = 1.5f; }),
                EnemyAsset("Charger", charger, 2, Color.white, 1f, d => { d.maxHealth = 5f; d.moveSpeed = 1.2f; }),
                EnemyAsset("ChaserElite", chaser, 5, elite, 1.2f, d => { d.maxHealth = 6f; d.moveSpeed = 3.2f; d.weight = eliteWeight; d.points = 200; }),
                EnemyAsset("ShooterElite", shooter, 5, elite, 1.2f, d => { d.maxHealth = 4f; d.moveSpeed = 1.8f; d.attackSpeed = 1.6f; d.weight = eliteWeight; d.points = 200; }),
                EnemyAsset("ChargerElite", charger, 5, elite, 1.2f, d => { d.maxHealth = 10f; d.moveSpeed = 1.5f; d.attackSpeed = 1.5f; d.weight = eliteWeight; d.points = 200; }),
            };
        }

        static Enemy BuildEnemyPrefab<T>(string name, Sprite[] frames, PhysicsMaterial2D material, Action<SerializedObject> configure,
            Action<GameObject> addFeedback) where T : Enemy
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(T));
            addFeedback(go);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = frames[0];
            renderer.sortingOrder = 9;

            var body = go.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.GetComponent<CircleCollider2D>();
            collider.radius = 0.4f;
            collider.sharedMaterial = material;

            var enemy = new SerializedObject(go.GetComponent<T>());
            var frameList = enemy.FindProperty("frames");
            frameList.arraySize = frames.Length;
            for (var i = 0; i < frames.Length; i++) frameList.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            configure?.Invoke(enemy);
            enemy.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Enemy>();
        }

        // Stats are only written when the asset is new, so Inspector tuning survives rebuilds.
        static EnemyData EnemyAsset(string name, Enemy prefab, int minFloor, Color tint, float scale, Action<EnemyData> defaults)
        {
            var path = $"{EnemyDataDir}/{name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                data.minFloor = minFloor;
                data.tint = tint;
                data.scale = scale;
                defaults(data);
                AssetDatabase.CreateAsset(data, path);
            }
            data.prefab = prefab;
            EditorUtility.SetDirty(data);
            return data;
        }

        // Adds HitFeedback to a GameObject: death colour, hit/death shake (tiles), hit/death sounds.
        delegate void Feedback(GameObject go, Color deathColor, float hitShake, float deathShake, AudioClip hitSound, AudioClip deathSound);

        // Shared flash material and particle prefabs, then a function that wires them onto an object.
        static Feedback FeedbackBuilder()
        {
            // GUI/Text Shader draws texture alpha x vertex colour: the sprite as a solid white silhouette.
            var flash = new Material(Shader.Find("GUI/Text Shader"));
            AssetDatabase.CreateAsset(flash, ArtDir + "/Flash.mat");
            var particleMaterial = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(particleMaterial, ArtDir + "/Particle.mat");

            var sparks = BuildParticlePrefab("HitSparks", particleMaterial, count: 5, speed: 3f, lifetime: 0.2f, pixels: 1);
            var burst = BuildParticlePrefab("DeathBurst", particleMaterial, count: 16, speed: 4f, lifetime: 0.45f, pixels: 2);

            return (go, deathColor, hitShake, deathShake, hitSound, deathSound) =>
            {
                var feel = new SerializedObject(go.AddComponent<HitFeedback>());
                feel.FindProperty("flashMaterial").objectReferenceValue = flash;
                feel.FindProperty("hitParticles").objectReferenceValue = sparks;
                feel.FindProperty("deathParticles").objectReferenceValue = burst;
                feel.FindProperty("deathColor").colorValue = deathColor;
                feel.FindProperty("hitShake").floatValue = hitShake;
                feel.FindProperty("deathShake").floatValue = deathShake;
                feel.FindProperty("hitSound").objectReferenceValue = hitSound;
                feel.FindProperty("deathSound").objectReferenceValue = deathSound;
                feel.ApplyModifiedPropertiesWithoutUndo();
            };
        }

        // One-shot burst of square pixels flying outward and slowing down; destroys itself when done.
        static ParticleSystem BuildParticlePrefab(string name, Material material, int count, float speed, float lifetime, int pixels)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            var particles = go.GetComponent<ParticleSystem>();

            var main = particles.main;
            main.playOnAwake = false;  // HitFeedback sets the colour, then plays
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = (float)pixels / Ppu;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.1f;

            var limit = particles.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0f;
            limit.dampen = 0.15f;  // fast pop, then drift to a stop

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 11;  // over the player

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ParticleSystem>();
        }

        static Projectile BuildProjectilePrefab(string name, Sprite sprite)
        {
            var go = new GameObject(name,
                typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(Projectile));

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 5;

            var body = go.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var collider = go.GetComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.125f;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
            return prefab.GetComponent<Projectile>();
        }

        static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return go.GetComponent<Tilemap>();
        }

        static Tile CreateTile(string name, Tile.ColliderType collider, Func<int, int, Color32> pixel)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = SavePng(name, Ppu, pixel);
            tile.colliderType = collider;
            AssetDatabase.CreateAsset(tile, $"{ArtDir}/{name}Tile.asset");
            return tile;
        }

        // Slices a 16x16-grid sheet written by a game/ArtSource script (rows top to bottom).
        // Returns sprites as [row][column].
        static Sprite[][] ImportSheet(string path, string prefix, string[] rows, int columns)
        {
            AssetDatabase.ImportAsset(path); // the PNG is written outside Unity
            var importer = PixelArtImporter(path);
            importer.spriteImportMode = SpriteImportMode.Multiple;

            var height = rows.Length * Ppu;
            var slices = new List<SpriteMetaData>();
            for (var row = 0; row < rows.Length; row++)
            for (var col = 0; col < columns; col++)
                slices.Add(new SpriteMetaData
                {
                    name = $"{prefix}_{rows[row]}_{col}",
                    rect = new Rect(col * Ppu, height - (row + 1) * Ppu, Ppu, Ppu), // texture y grows upward
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                });
#pragma warning disable CS0618 // spritesheet is deprecated, but still the shortest way to slice a fixed grid
            importer.spritesheet = slices.ToArray();
#pragma warning restore CS0618
            importer.SaveAndReimport();

            var byName = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            return rows
                .Select(row => Enumerable.Range(0, columns).Select(col => byName[$"{prefix}_{row}_{col}"]).ToArray())
                .ToArray();
        }

        // Writes a solid/patterned PNG and imports it with the project's pixel-art settings.
        static Sprite SavePng(string name, int size, Func<int, int, Color32> pixel)
        {
            var texture = new Texture2D(size, size);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
                pixels[y * size + x] = pixel(x, y);
            texture.SetPixels32(pixels);

            var path = $"{ArtDir}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = PixelArtImporter(path);
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // 16 PPU, Point filter, no compression, no mipmaps (see AGENTS.md art rules).
        static TextureImporter PixelArtImporter(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = Ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            return importer;
        }
    }
}
