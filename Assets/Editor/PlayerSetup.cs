#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// בונה את האנימציות של השחקן ומחבר אותן: Tools > Portal Game > Setup Player Animations
// 1. חותך את הגיליונות של הדמות לתמונות של 32 על 32
// 2. יוצר Animation Clips: עמידה, ריצה, עלייה, נפילה, פגיעה ומוות
// 3. יוצר Animator Controller עם המעברים ביניהן
// 4. מקטין את השחקן לגובה של יחידה אחת ומעדכן את כל המספרים שתלויים בגודל שלו
public static class PlayerSetup
{
    const string SheetFolder = "Assets/Art/Player/cyborg_platformer";
    const string OutFolder = "Assets/Generated/PlayerAnim";
    const int Frame = 32;

    // גודל השחקן החדש
    const float ColliderWidth = 0.55f;
    const float ColliderHeight = 0.92f;

    static Sprite firstIdleSprite;

    [MenuItem("Tools/Portal Game/Setup Player Animations")]
    public static void Setup()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            EditorUtility.DisplayDialog("Player Animations", "לא נמצא אובייקט בשם Player בסצנה הפתוחה.", "OK");
            return;
        }
        EnsureFolder(OutFolder);

        AnimationClip idle = MakeClip("Idle", "cyber prisoner idle-Sheet.png", null, 10f, true);
        AnimationClip run = MakeClip("Run", "cyber prisoner run cycle-Sheet.png", null, 14f, true);
        AnimationClip rise = MakeClip("Rise", "cyber prisoner jump cycle -Sheet.png", new[] { 1, 2, 3, 4 }, 14f, false);
        AnimationClip fall = MakeClip("Fall", "cyber prisoner jump cycle -Sheet.png", new[] { 5, 6, 7, 8 }, 10f, false);
        AnimationClip hurt = MakeClip("Hurt", "cyber prisoner hurt-Sheet.png", null, 14f, false);
        AnimationClip death = MakeClip("Death", "cyber prisoner death-Sheet.png", null, 10f, false);

        if (idle == null || run == null || rise == null || fall == null || hurt == null || death == null)
        {
            EditorUtility.DisplayDialog("Player Animations", "חסרים קבצים בתיקייה " + SheetFolder + ". פרטים ב-Console.", "OK");
            return;
        }

        AnimatorController controller = MakeController(idle, run, rise, fall, hurt, death);
        ConfigurePlayer(player, controller);
        ResizeBox();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
        EditorUtility.DisplayDialog("Player Animations", "השחקן מוכן. שמור את הסצנה (Ctrl+S) ולחץ Play.", "OK");
    }

    // =====================================================================
    // Animation Clips
    // =====================================================================
    static AnimationClip MakeClip(string name, string file, int[] frames, float fps, bool loop)
    {
        string texPath = SheetFolder + "/" + file;
        if (AssetImporter.GetAtPath(texPath) is TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = Frame;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null)
        {
            Debug.LogWarning("[PlayerSetup] לא נמצא: " + texPath);
            return null;
        }

        if (frames == null) frames = Enumerable.Range(0, tex.width / Frame).ToArray();

        string clipPath = $"{OutFolder}/Player_{name}.anim";
        AssetDatabase.DeleteAsset(clipPath);
        var clip = new AnimationClip { name = "Player_" + name, frameRate = fps };
        AssetDatabase.CreateAsset(clip, clipPath);

        // בלולאה מוסיפים את הפריים האחרון פעם נוספת, כדי שגם הוא יוצג פריים שלם
        int keyCount = loop ? frames.Length + 1 : frames.Length;
        var keys = new ObjectReferenceKeyframe[keyCount];
        Sprite last = null;
        for (int i = 0; i < frames.Length; i++)
        {
            // נקודת העוגן בתחתית התמונה: הרגליים של הדמות
            var sprite = Sprite.Create(tex, new Rect(frames[i] * Frame, 0, Frame, Frame),
                                       new Vector2(0.5f, 0f), Frame, 0, SpriteMeshType.FullRect);
            sprite.name = $"{name}_{i}";
            AssetDatabase.AddObjectToAsset(sprite, clip);
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprite };
            last = sprite;
        }
        if (loop) keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = last };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);

        if (name == "Idle") firstIdleSprite = (Sprite)keys[0].value;
        return clip;
    }

    // =====================================================================
    // Animator Controller
    // =====================================================================
    static AnimatorController MakeController(AnimationClip idle, AnimationClip run, AnimationClip rise,
                                             AnimationClip fall, AnimationClip hurt, AnimationClip death)
    {
        string path = OutFolder + "/Player.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);

        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ac.AddParameter("VelY", AnimatorControllerParameterType.Float);
        ac.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ac.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var sIdle = State(sm, "Idle", idle, new Vector2(300, 0));
        var sRun = State(sm, "Run", run, new Vector2(550, 0));
        var sRise = State(sm, "Rise", rise, new Vector2(300, 150));
        var sFall = State(sm, "Fall", fall, new Vector2(550, 150));
        var sHurt = State(sm, "Hurt", hurt, new Vector2(300, -150));
        var sDeath = State(sm, "Death", death, new Vector2(550, -150));
        sm.defaultState = sIdle;

        // על הקרקע: עמידה <-> ריצה
        var t = Tr(sIdle, sRun);
        t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        t.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        Tr(sRun, sIdle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        // עוזבים את הקרקע: עולים או נופלים
        foreach (var from in new[] { sIdle, sRun })
        {
            t = Tr(from, sRise);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelY");

            t = Tr(from, sFall);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
            t.AddCondition(AnimatorConditionMode.Less, 0.1f, "VelY");
        }
        Tr(sRise, sFall).AddCondition(AnimatorConditionMode.Less, 0f, "VelY");

        // נוחתים
        Tr(sRise, sIdle).AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        Tr(sFall, sIdle).AddCondition(AnimatorConditionMode.If, 0, "Grounded");

        // פגיעה: מכל מצב, ובסוף האנימציה חוזרים לעמידה
        var toHurt = sm.AddAnyStateTransition(sHurt);
        toHurt.hasExitTime = false;
        toHurt.duration = 0;
        toHurt.canTransitionToSelf = false;
        toHurt.AddCondition(AnimatorConditionMode.If, 0, "Hurt");
        var fromHurt = sHurt.AddTransition(sIdle);
        fromHurt.hasExitTime = true;
        fromHurt.exitTime = 1f;
        fromHurt.duration = 0;

        // מוות: מכל מצב, ונשארים שם
        var toDeath = sm.AddAnyStateTransition(sDeath);
        toDeath.hasExitTime = false;
        toDeath.duration = 0;
        toDeath.canTransitionToSelf = false;
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Dead");

        EditorUtility.SetDirty(ac);
        return ac;
    }

    static AnimatorState State(AnimatorStateMachine sm, string name, Motion motion, Vector2 pos)
    {
        var s = sm.AddState(name, pos);
        s.motion = motion;
        return s;
    }

    static AnimatorStateTransition Tr(AnimatorState from, AnimatorState to)
    {
        var t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0;
        return t;
    }

    // =====================================================================
    // השחקן בגודל החדש
    // =====================================================================
    static void ConfigurePlayer(GameObject player, AnimatorController controller)
    {
        Undo.RegisterFullObjectHierarchyUndo(player, "Setup Player Animations");
        float halfHeight = ColliderHeight / 2f;

        var col = player.GetComponent<BoxCollider2D>();
        if (col != null)
        {
            col.size = new Vector2(ColliderWidth, ColliderHeight);
            col.offset = Vector2.zero;
        }

        Transform groundCheck = player.transform.Find("GroundCheck");
        if (groundCheck != null) groundCheck.localPosition = new Vector3(0, -halfHeight, 0);
        SetField(player.GetComponent<PlayerMovement>(), "groundCheckRadius", 0.15f);

        // התמונה: הרגליים בתחתית ה-Collider
        Transform visual = player.transform.Find("Visual");
        if (visual == null)
        {
            visual = new GameObject("Visual").transform;
            visual.SetParent(player.transform, false);
        }
        visual.localPosition = new Vector3(0, -halfHeight, 0);
        visual.localScale = Vector3.one;
        visual.localRotation = Quaternion.identity;

        var sr = visual.GetComponent<SpriteRenderer>();
        if (sr == null) sr = visual.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = firstIdleSprite;
        sr.color = Color.white;
        sr.sortingOrder = 3;

        var animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        var playerAnimator = player.GetComponent<PlayerAnimator>();
        if (playerAnimator == null) playerAnimator = player.AddComponent<PlayerAnimator>();
        SetField(playerAnimator, "animator", animator);
        SetField(playerAnimator, "spriteRenderer", sr);

        // מספרים שתלויים בגודל השחקן
        SetField(player.GetComponent<PortalTraveller>(), "exitOffset", 0.7f);
        SetField(player.GetComponent<PlayerCarry>(), "offset", 0.85f);
        SetField(player.GetComponent<PlayerCarry>(), "height", 0.15f);
    }

    // קופסה קטנה יותר, שמתאימה לשחקן בגובה יחידה אחת
    static void ResizeBox()
    {
        var box = GameObject.Find("Box");
        if (box == null) return;
        Undo.RegisterFullObjectHierarchyUndo(box, "Resize Box");
        const float size = 0.7f;
        var col = box.GetComponent<BoxCollider2D>();
        if (col != null) col.size = new Vector2(size, size);
        var visual = box.transform.Find("Visual");
        if (visual != null) visual.localScale = new Vector3(size, size, 1f);
        SetField(box.GetComponent<PortalTraveller>(), "exitOffset", 0.55f);
    }

    // =====================================================================
    // עזרים
    // =====================================================================
    static void SetField(Component c, string field, object value)
    {
        if (c == null) return;
        var so = new SerializedObject(c);
        var p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning($"[PlayerSetup] {c.GetType().Name}: לא נמצא שדה '{field}'");
            return;
        }
        switch (value)
        {
            case float f: p.floatValue = f; break;
            case UnityEngine.Object o: p.objectReferenceValue = o; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
#endif
