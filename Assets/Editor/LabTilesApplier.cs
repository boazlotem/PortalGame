#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// מחליף את הריבועים של השלב באריחי המעבדה: Tools > Portal Game > Apply Lab Tiles
// משאיר את הצורה של השלב בדיוק כמו שהיא (כל משבצת שיש בה אריח נשארת מוצקה),
// ובוחר לכל משבצת אריח לפי השכנים שלה: פינות, קצוות, פס צהוב למעלה, ומילוי.
// אפשר להריץ שוב ושוב: אחרי שמשנים את צורת השלב, מריצים שוב והכל מתעדכן.
public static class LabTilesApplier
{
    const string TexturePath = "Assets/Art/Tiles/Tileset/level_tileset.png";
    const string OutFolder = "Assets/Generated/LabTiles";
    const int Cell = 32;

    static Texture2D tex;
    static Texture2D portalTex;   // לוח בהיר לקירות של פורטלים, נוצר מתוך הגיליון
    static readonly Dictionary<string, Tile> cache = new Dictionary<string, Tile>();

    // מפת המוצקות של השלב
    static bool[,] solid;
    static int minX, minY, width, height;

    [MenuItem("Tools/Portal Game/Apply Lab Tiles")]
    public static void Apply()
    {
        tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        if (tex == null)
        {
            EditorUtility.DisplayDialog("Lab Tiles", "לא נמצא הקובץ " + TexturePath, "OK");
            return;
        }
        cache.Clear();
        EnsureFolder(OutFolder);
        portalTex = MakePortalTexture();

        Tilemap metal = FindTilemap("Metal");
        Tilemap portal = FindTilemap("Portalable");
        if (metal == null || portal == null)
        {
            EditorUtility.DisplayDialog("Lab Tiles", "לא נמצאו ה-Tilemaps בשם Metal ו-Portalable בסצנה הפתוחה.", "OK");
            return;
        }

        Transform grid = metal.transform.parent;
        TilemapRenderer metalRenderer = metal.GetComponent<TilemapRenderer>();
        Tilemap background = FindTilemap("Background") ?? CreateTilemap(grid, "Background", -10, metalRenderer);
        Tilemap decor = FindTilemap("Decor") ?? CreateTilemap(grid, "Decor", 1, metalRenderer);

        Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { metal, portal, background, decor }, "Apply Lab Tiles");

        BuildSolidMap(metal, portal);

        // ---------- מתכת ----------
        foreach (var pos in metal.cellBounds.allPositionsWithin)
        {
            if (!metal.HasTile(pos)) continue;
            metal.SetTile(pos, MetalTile(pos.x, pos.y));
        }
        metal.color = Color.white;

        // ---------- קירות לפורטלים: לוח בהיר עם ליבה זוהרת, 2 על 2 ----------
        foreach (var pos in portal.cellBounds.allPositionsWithin)
        {
            if (!portal.HasTile(pos)) continue;
            portal.SetTile(pos, PortalTile(Mod(pos.x, 2), Mod(pos.y, 2)));
        }
        portal.color = Color.white;

        // ---------- רקע: לוחות מתכת עם פתחי אוורור מדי פעם ----------
        background.ClearAllTiles();
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                if (solid[x, y]) continue;
                int wx = x + minX, wy = y + minY;
                Tile t = Hash(wx, wy) % 17 == 0 ? T(6, 3, false) : T(8, 3, false);
                background.SetTile(new Vector3Int(wx, wy, 0), t);
            }

        // ---------- קישוטים: קוצים ולייזר ----------
        decor.ClearAllTiles();
        DecorateSpikes(decor);
        DecorateLaser(decor);

        RefreshColliders(metal);
        RefreshColliders(portal);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(metal.gameObject.scene);
        EditorUtility.DisplayDialog("Lab Tiles", "האריחים הוחלפו. אל תשכח לשמור את הסצנה (Ctrl+S).", "OK");
    }

    // =====================================================================
    // בחירת אריח מתכת לפי השכנים
    // =====================================================================
    static Tile MetalTile(int x, int y)
    {
        bool u = S(x, y + 1), d = S(x, y - 1), l = S(x - 1, y), r = S(x + 1, y);

        // משטח דק בגובה אריח אחד (פנוי מלמעלה ומלמטה)
        if (!u && !d)
        {
            if (!l && !r) return T(5, 1, true);
            if (!l) return T(5, 0, true);
            if (!r) return T(7, 0, true);
            return T(6, 0, true);
        }

        // עמוד דק ברוחב אריח אחד (פנוי משמאל ומימין)
        if (!l && !r)
        {
            if (!u) return T(4, 0, true);
            if (!d) return T(4, 2, true);
            return T(4, 1, true);
        }

        // שורה עליונה: פס צהוב
        if (!u)
        {
            if (!l) return T(0, 0, true);
            if (!r) return T(3, 0, true);
            return Alt(x, y, T(1, 0, true), T(2, 0, true));
        }

        // שורה תחתונה
        if (!d)
        {
            if (!l) return T(0, 3, true);
            if (!r) return T(3, 3, true);
            return Alt(x, y, T(1, 3, true), T(2, 3, true));
        }

        // קצוות
        if (!l) return Alt(0, y, T(0, 1, true), T(0, 2, true));
        if (!r) return Alt(0, y, T(3, 1, true), T(3, 2, true));

        // פינות פנימיות: הקיר ממשיך, הרצפה נעצרת לידו
        if (!S(x + 1, y + 1) || !S(x + 1, y - 1)) return Alt(0, y, T(3, 1, true), T(3, 2, true));
        if (!S(x - 1, y + 1) || !S(x - 1, y - 1)) return Alt(0, y, T(0, 1, true), T(0, 2, true));

        // מילוי פנימי כהה, עם פרטים קטנים מדי פעם
        int h = Hash(x, y) % 7;
        if (h == 0) return T(2, 1, true);
        if (h == 1) return T(1, 2, true);
        return Alt(x, y, T(1, 1, true), T(2, 2, true));
    }

    static Tile Alt(int x, int y, Tile a, Tile b) => Mod(x + y, 2) == 0 ? a : b;

    // מוצק? מחוץ למפה נחשב מוצק, כדי שהקירות החיצוניים ייראו נכון
    static bool S(int wx, int wy)
    {
        int x = wx - minX, y = wy - minY;
        if (x < 0 || y < 0 || x >= width || y >= height) return true;
        return solid[x, y];
    }

    static void BuildSolidMap(Tilemap metal, Tilemap portal)
    {
        metal.CompressBounds();
        portal.CompressBounds();
        BoundsInt a = metal.cellBounds, b = portal.cellBounds;
        minX = Mathf.Min(a.xMin, b.xMin);
        minY = Mathf.Min(a.yMin, b.yMin);
        int maxX = Mathf.Max(a.xMax, b.xMax);
        int maxY = Mathf.Max(a.yMax, b.yMax);
        width = maxX - minX;
        height = maxY - minY;
        solid = new bool[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                var p = new Vector3Int(x + minX, y + minY, 0);
                solid[x, y] = metal.HasTile(p) || portal.HasTile(p);
            }
    }

    // =====================================================================
    // קישוטים
    // =====================================================================
    static void DecorateSpikes(Tilemap decor)
    {
        var spikes = GameObject.Find("Spikes");
        if (spikes == null) return;
        var col = spikes.GetComponent<Collider2D>();
        if (col == null) return;
        Bounds bounds = col.bounds;
        int y = Mathf.FloorToInt(bounds.min.y);
        for (int x = Mathf.FloorToInt(bounds.min.x); x <= Mathf.FloorToInt(bounds.max.x - 0.01f); x++)
            decor.SetTile(new Vector3Int(x, y, 0), T(6, 8, false));
        HideVisual(spikes);
    }

    static void DecorateLaser(Tilemap decor)
    {
        var laser = GameObject.Find("Laser");
        if (laser == null) return;
        var col = laser.GetComponent<Collider2D>();
        if (col == null) return;
        Bounds bounds = col.bounds;
        int x = Mathf.FloorToInt(bounds.center.x);
        int bottom = Mathf.FloorToInt(bounds.min.y);
        int top = Mathf.FloorToInt(bounds.max.y - 0.01f);
        decor.SetTile(new Vector3Int(x, top, 0), T(5, 5, false));      // פולט למעלה
        decor.SetTile(new Vector3Int(x, bottom, 0), T(5, 6, false));   // בסיס למטה
    }

    static void HideVisual(GameObject go)
    {
        var visual = go.transform.Find("Visual");
        if (visual == null) return;
        var sr = visual.GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;
    }

    // =====================================================================
    // יצירת אריחים מתוך הגיליון, לפי עמודה ושורה (מלמעלה), בגודל 32 על 32
    // =====================================================================
    static Tile T(int c, int r, bool collide)
    {
        string key = $"{c}_{r}_{(collide ? "solid" : "bg")}";
        if (cache.TryGetValue(key, out Tile cached)) return cached;

        string path = $"{OutFolder}/lab_{key}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            var rect = new Rect(c * Cell, tex.height - (r + 1) * Cell, Cell, Cell);
            var sprite = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
            sprite.name = "lab_" + key;

            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "lab_" + key;
            tile.sprite = sprite;
            tile.colliderType = collide ? Tile.ColliderType.Grid : Tile.ColliderType.None;

            AssetDatabase.CreateAsset(tile, path);
            AssetDatabase.AddObjectToAsset(sprite, tile);
            EditorUtility.SetDirty(tile);
        }
        cache[key] = tile;
        return tile;
    }

    // =====================================================================
    // לוח הפורטלים: לוקחים את בלוק האבן עם הליבה (2 על 2 אריחים)
    // וצובעים אותו בתכלת-לבן בהיר, כמו המשטחים הלבנים במשחק Portal
    // =====================================================================
    static Texture2D MakePortalTexture()
    {
        string outPath = OutFolder + "/portal_panel.png";

        var src = new Texture2D(2, 2);
        src.LoadImage(System.IO.File.ReadAllBytes(TexturePath));
        // הבלוק נמצא בעמודות 4-5 ובשורות 3-4 (מלמעלה)
        int bx = 4 * Cell, by = src.height - 5 * Cell, size = 2 * Cell;
        Color[] px = src.GetPixels(bx, by, size, size);

        float lo = 1f, hi = 0f;
        foreach (var c in px)
        {
            if (c.a <= 0f) continue;
            float l = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            lo = Mathf.Min(lo, l);
            hi = Mathf.Max(hi, l);
        }
        var dark = new Color(0.24f, 0.45f, 0.5f);
        var light = new Color(0.92f, 0.99f, 0.98f);
        for (int i = 0; i < px.Length; i++)
        {
            float l = px[i].r * 0.299f + px[i].g * 0.587f + px[i].b * 0.114f;
            l = Mathf.InverseLerp(lo, hi, l);
            Color c = Color.Lerp(dark, light, 0.3f + 0.7f * l);
            c.a = px[i].a;
            px[i] = c;
        }
        var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        outTex.SetPixels(px);
        outTex.Apply();
        System.IO.File.WriteAllBytes(outPath, outTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(outTex);

        AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Cell;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
    }

    static Tile PortalTile(int cx, int cy)
    {
        string key = $"portal_{cx}_{cy}";
        if (cache.TryGetValue(key, out Tile cached)) return cached;

        string path = $"{OutFolder}/lab_{key}.asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile != null) AssetDatabase.DeleteAsset(path);   // תמיד מעדכנים, כי הטקסטורה נוצרת מחדש

        var sprite = Sprite.Create(portalTex, new Rect(cx * Cell, cy * Cell, Cell, Cell),
                                   new Vector2(0.5f, 0.5f), Cell, 0, SpriteMeshType.FullRect);
        sprite.name = "lab_" + key;
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.name = "lab_" + key;
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, path);
        AssetDatabase.AddObjectToAsset(sprite, tile);
        EditorUtility.SetDirty(tile);

        cache[key] = tile;
        return tile;
    }

    // =====================================================================
    // עזרים
    // =====================================================================
    static Tilemap FindTilemap(string name)
    {
        foreach (var tm in UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (tm.name == name) return tm;
        return null;
    }

    static Tilemap CreateTilemap(Transform parent, string name, int order, TilemapRenderer copyFrom)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);
        go.transform.SetParent(parent, false);
        var tm = go.AddComponent<Tilemap>();
        var tr = go.AddComponent<TilemapRenderer>();
        tr.sortingOrder = order;
        if (copyFrom != null) tr.sharedMaterial = copyFrom.sharedMaterial;
        return tm;
    }

    static void RefreshColliders(Tilemap tm)
    {
        try
        {
            var tc = tm.GetComponent<TilemapCollider2D>();
            if (tc != null) tc.ProcessTilemapChanges();
            var comp = tm.GetComponent<CompositeCollider2D>();
            if (comp != null) comp.GenerateGeometry();
        }
        catch (Exception) { }
    }

    static int Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 73856093 ^ y * 19349663;
            h ^= h >> 13;
            return h & 0x7fffffff;
        }
    }

    static int Mod(int a, int m) => ((a % m) + m) % m;

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
#endif
