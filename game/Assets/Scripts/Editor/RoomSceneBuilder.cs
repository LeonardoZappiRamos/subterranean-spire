using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Enemies;
using SubterraneanSpire.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

namespace SubterraneanSpire.EditorTools
{
    // One click builds a playable placeholder room (art, tiles, prefabs, scene) so gameplay
    // can be tested before real art exists. Re-running overwrites everything it generated.
    public static class RoomSceneBuilder
    {
        const string ArtDir = "Assets/Art/Placeholder";
        const string PrefabDir = "Assets/Prefabs";
        const string EnemyDataDir = "Assets/Data/Enemies";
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
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Must come first: opening a scene unloads unreferenced assets, which would null out
            // the tiles/material/prefab created below before they get assigned.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Directory.CreateDirectory(ArtDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(EnemyDataDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            // Readability hierarchy: dark floor, clear walls, vivid player and projectiles.
            var floorTile = CreateTile("Floor", new Color32(38, 34, 44, 255), new Color32(46, 41, 53, 255), Tile.ColliderType.None);
            var wallTile = CreateTile("Wall", new Color32(96, 88, 110, 255), new Color32(72, 65, 84, 255), Tile.ColliderType.Grid);
            var hero = ImportSheet(HeroSheetPath, "hero", HeroRows, HeroColumns);
            var enemySprites = ImportSheet(EnemySheetPath, "enemy", EnemyRows, EnemyColumns);
            var projectileSprite = SavePng("Projectile", 4, (x, y) => new Color32(255, 230, 90, 255));
            var enemyProjectileSprite = SavePng("EnemyProjectile", 4, (x, y) => new Color32(255, 60, 120, 255));

            var frictionless = new PhysicsMaterial2D("Frictionless") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(frictionless, ArtDir + "/Frictionless.physicsMaterial2D");

            var projectilePrefab = BuildProjectilePrefab("Projectile", projectileSprite);
            var enemyProjectilePrefab = BuildProjectilePrefab("EnemyProjectile", enemyProjectileSprite);
            var enemies = BuildEnemies(enemySprites, frictionless, enemyProjectilePrefab);

            var center = new Vector3(RoomWidth / 2f, RoomHeight / 2f, 0f);

            BuildCamera(center);
            BuildRoom(floorTile, wallTile);
            BuildPlayer(center, hero, frictionless, projectilePrefab);

            // Test setup: one of each normal enemy; WaveSpawner replaces this.
            PlaceEnemy(enemies[0], new Vector2(3.5f, 8.5f));
            PlaceEnemy(enemies[1], new Vector2(16.5f, 8.5f));
            PlaceEnemy(enemies[2], new Vector2(16.5f, 2.5f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Placeholder room built: {ScenePath}");
        }

        static void BuildCamera(Vector3 center)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(PixelPerfectCamera)) { tag = "MainCamera" };
            go.transform.position = center + Vector3.back * 10f;

            var cam = go.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var ppc = go.GetComponent<PixelPerfectCamera>();
            ppc.assetsPPU = Ppu;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
        }

        static void BuildRoom(TileBase floorTile, TileBase wallTile)
        {
            var grid = new GameObject("Grid", typeof(Grid));
            var floor = CreateTilemap(grid.transform, "Floor", -10);
            var walls = CreateTilemap(grid.transform, "Walls", -5);

            var wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            var wallCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            var composite = walls.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            for (var x = 0; x < RoomWidth; x++)
            for (var y = 0; y < RoomHeight; y++)
            {
                var isWall = x == 0 || y == 0 || x == RoomWidth - 1 || y == RoomHeight - 1;
                (isWall ? walls : floor).SetTile(new Vector3Int(x, y, 0), isWall ? wallTile : floorTile);
            }
        }

        static void BuildPlayer(Vector3 position, Sprite[][] hero, PhysicsMaterial2D material, Projectile projectilePrefab)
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
        }

        // Normal kinds first (same order as EnemyRows), then their Elite variants.
        static EnemyData[] BuildEnemies(Sprite[][] sprites, PhysicsMaterial2D material, Projectile enemyProjectile)
        {
            var chaser = BuildEnemyPrefab<Chaser>("Chaser", sprites[0], material, null);
            var shooter = BuildEnemyPrefab<Shooter>("Shooter", sprites[1], material,
                s => s.FindProperty("projectilePrefab").objectReferenceValue = enemyProjectile);
            var charger = BuildEnemyPrefab<Charger>("Charger", sprites[2], material, null);

            var elite = new Color(1f, 0.55f, 0.55f);
            return new[]
            {
                EnemyAsset("Chaser", chaser, 1, Color.white, 1f, d => { d.maxHealth = 3f; d.moveSpeed = 2.5f; }),
                EnemyAsset("Shooter", shooter, 1, Color.white, 1f, d => { d.maxHealth = 2f; d.moveSpeed = 1.5f; }),
                EnemyAsset("Charger", charger, 2, Color.white, 1f, d => { d.maxHealth = 5f; d.moveSpeed = 1.2f; }),
                EnemyAsset("ChaserElite", chaser, 5, elite, 1.2f, d => { d.maxHealth = 6f; d.moveSpeed = 3.2f; }),
                EnemyAsset("ShooterElite", shooter, 5, elite, 1.2f, d => { d.maxHealth = 4f; d.moveSpeed = 1.8f; d.attackSpeed = 1.6f; }),
                EnemyAsset("ChargerElite", charger, 5, elite, 1.2f, d => { d.maxHealth = 10f; d.moveSpeed = 1.5f; d.attackSpeed = 1.5f; }),
            };
        }

        static Enemy BuildEnemyPrefab<T>(string name, Sprite[] frames, PhysicsMaterial2D material, Action<SerializedObject> configure)
            where T : Enemy
        {
            var go = new GameObject(name, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(T));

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

        static void PlaceEnemy(EnemyData data, Vector2 position)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(data.prefab.gameObject);
            go.transform.position = position;
            var enemy = new SerializedObject(go.GetComponent<Enemy>());
            enemy.FindProperty("data").objectReferenceValue = data;
            enemy.ApplyModifiedPropertiesWithoutUndo();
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

        static Tile CreateTile(string name, Color32 baseColor, Color32 detailColor, Tile.ColliderType collider)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = SavePng(name, Ppu, (x, y) => (x + y) % 8 == 0 ? detailColor : baseColor);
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
