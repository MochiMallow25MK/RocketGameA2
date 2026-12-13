using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Tools > Rocket > Build Game : creates MainMenu, Level1, Level2 and the Build Settings.
public static class GameBuilder
{
    const string Art = "Assets/GameDevTV Assets/";

    [MenuItem("Tools/Rocket/Build Game")]
    static void Build()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") == null)
        {
            EditorUtility.DisplayDialog("Rocket Game", "First use Window > TextMeshPro > Import TMP Essential Resources, then run Tools > Rocket > Build Game again.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();
        AddTag("Friendly");

        var paths = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2.unity" };
        BuildLevel(paths[1], false);
        BuildLevel(paths[2], true);
        BuildMenu(paths[0]);
        EditorBuildSettings.scenes = paths.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Rocket Game", "Game built. Press Play!", "OK");
    }

    static void AddTag(string tag)
    {
        UnityEditorInternal.InternalEditorUtility.AddTag(tag);
    }

    static void BuildMenu(string path)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Sprites/MenuBackground.png");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();

        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        Child("Background", canvas.transform, typeof(Image));
        Label("Title", canvas.transform, "ROCKET GAME");
        var menu = canvas.AddComponent<MainMenu>();
        UnityEventTools.AddPersistentListener(MakeButton("StartButton", canvas.transform, "Start Game").onClick, menu.StartGame);
        UnityEventTools.AddPersistentListener(MakeButton("Quit Game", canvas.transform, "Quit Game").onClick, menu.QuitGame);

        typeof(MainMenuStyler).GetMethod("Style", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        EditorSceneManager.SaveScene(scene, path);
    }

    static GameObject Child(string name, Transform parent, System.Type type)
    {
        var go = new GameObject(name, typeof(RectTransform), type);
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Label(string name, Transform parent, string text)
    {
        var t = Child(name, parent, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.rectTransform.sizeDelta = new Vector2(380, 90);
    }

    static Button MakeButton(string name, Transform parent, string text)
    {
        var go = Child(name, parent, typeof(Image));
        var button = go.AddComponent<Button>();
        Label("Text", go.transform, text);
        return button;
    }

    static void BuildLevel(string path, bool hard)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects);
        var cam = Camera.main;
        cam.transform.position = new Vector3(0, 10, -32);
        cam.fieldOfView = 45;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.05f, 0.13f);

        Block("Ground", new Vector3(0, -1, 0), new Vector3(60, 2, 10), "Grey", null);
        Block("Start Pad", new Vector3(-15, 0.5f, 0), new Vector3(5, 1, 4), "Rocket Blue", "Friendly");
        Block("Finish Pad", new Vector3(15, 0.5f, 0), new Vector3(5, 1, 4), "GameDev.tv Green", "Finish");
        foreach (var x in new[] { -22f, 22f }) Wall(new Vector3(x, 12, 0), new Vector3(1, 30, 10));
        Wall(new Vector3(0, 24, 0), new Vector3(46, 1, 10));

        // Obstacles (touching any of these is a crash)
        Prop("Rock_Cliff_Env_01", new Vector3(-5, 4, 0), new Vector3(4, 8, 4));
        Prop("Rock_Env", new Vector3(3, 18, 0), new Vector3(5, 6, 4));
        Prop("Building_02", new Vector3(8, 3, 0), new Vector3(3, 6, 3));
        Prop("Rock_Small_Env_05", new Vector3(-12, 17, 0), new Vector3(3, 3, 3));
        // Scenery behind the flight path
        Prop("Building_17", new Vector3(-9, 4, 10), new Vector3(5, 8, 5));
        Prop("Rover_01_Neutral", new Vector3(1, 1, 6), new Vector3(3, 2, 3));
        Prop("Rock_Cliffs_Env_01", new Vector3(15, 4, 12), new Vector3(12, 8, 5));
        Prop("Crate_02_2_Glow", new Vector3(-19, 1, 4), new Vector3(2, 2, 2));

        if (hard)
        {
            Prop("Rock_Env", new Vector3(-4, 19, 0), new Vector3(4, 5, 4));
            var mover = Prop("Crate_02_2_Glow", new Vector3(2, 5, 0), new Vector3(2.5f, 2.5f, 2.5f));
            var so = new SerializedObject(mover.AddComponent<Oscillator>());
            so.FindProperty("movementVector").vector3Value = new Vector3(0, 7, 0);
            so.FindProperty("speed").floatValue = 0.35f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        BuildRocket(new Vector3(-15, 2.25f, 0));
        EditorSceneManager.SaveScene(scene, path);
    }

    static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials and Textures/" + name + ".mat");

    static void Block(string name, Vector3 pos, Vector3 size, string mat, string tag)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        if (tag != null) go.tag = tag;
    }

    static void Wall(Vector3 pos, Vector3 size)
    {
        var go = new GameObject("Boundary") { tag = "Friendly" };
        go.transform.position = pos;
        go.AddComponent<BoxCollider>().size = size;
    }

    // Scales a model to fit inside "size" and centres it, whatever its original scale or pivot.
    static Bounds Fit(GameObject model, Vector3 centre, Vector3 size)
    {
        var rs = model.GetComponentsInChildren<Renderer>();
        System.Func<Bounds> measure = () => { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; };
        var s = measure().size;
        model.transform.localScale *= Mathf.Min(size.x / s.x, size.y / s.y, size.z / s.z);
        model.transform.position += centre - measure().center;
        foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        return measure();
    }

    static GameObject Prop(string name, Vector3 pos, Vector3 size)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Models/" + name + ".fbx"));
        foreach (var r in model.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = r.sharedMaterials.Select(m => Mat("Colour_Palette_Sci Fi")).ToArray();
        var bounds = Fit(model, pos, size);
        model.transform.SetParent(root.transform, true);
        root.AddComponent<BoxCollider>().size = bounds.size * 0.85f;
        return root;
    }

    static void BuildRocket(Vector3 pos)
    {
        var rocket = new GameObject("Rocket") { tag = "Player" };
        rocket.transform.position = pos;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Prefabs/Rick's Weird Space Pod.prefab"));
        Fit(model, pos, new Vector3(2, 2.4f, 2));
        model.transform.SetParent(rocket.transform, true);

        var capsule = rocket.AddComponent<CapsuleCollider>();
        capsule.height = 2.4f;
        capsule.radius = 0.6f;
        var rb = rocket.AddComponent<Rigidbody>();
        rb.mass = 1;
        rb.linearDamping = 0.25f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rocket.AddComponent<AudioSource>().playOnAwake = false;

        var move = rocket.AddComponent<Movement>();
        var thrust = new InputAction("Thrust", InputActionType.Button);
        thrust.AddBinding("<Keyboard>/space");
        thrust.AddBinding("<Keyboard>/upArrow");
        var turn = new InputAction("Rotation", InputActionType.Value);
        turn.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/leftArrow").With("Negative", "<Keyboard>/rightArrow");
        turn.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/a").With("Negative", "<Keyboard>/d");
        Set(move, "thrust", thrust);
        Set(move, "rotation", turn);
        Set(move, "thrustStrength", 850f);
        Set(move, "rotationStrength", 120f);
        Set(move, "mainEngineSFX", Clip("Main engine thrust"));
        Set(move, "mainEngineParticles", Fx("Rocket Jet", rocket, new Vector3(0, -1.2f, 0), Vector3.down));
        Set(move, "rightThrustParticles", Fx("Side Thruster", rocket, new Vector3(0.7f, 0.3f, 0), Vector3.right));
        Set(move, "leftThrustParticles", Fx("Side Thruster", rocket, new Vector3(-0.7f, 0.3f, 0), Vector3.left));

        var hit = rocket.AddComponent<CollisionHandler>();
        Set(hit, "successSFX", Clip("Success"));
        Set(hit, "crashSFX", Clip("Death Explosion"));
        Set(hit, "successParticles", Fx("Success", rocket, Vector3.zero, Vector3.up));
        Set(hit, "crashParticles", Fx("Explosion", rocket, Vector3.zero, Vector3.up));
    }

    static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        EditorUtility.SetDirty((Object)target);
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audios/SFX - " + name + ".ogg");

    static ParticleSystem Fx(string name, GameObject parent, Vector3 pos, Vector3 direction)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Particles/" + name + " Particles.prefab"));
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.LookRotation(direction);

        const string path = "Assets/Particles/ParticleURP.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            mat.SetFloat("_Surface", 1);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            AssetDatabase.CreateAsset(mat, path);
        }
        foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>()) r.sharedMaterial = mat;
        return go.GetComponent<ParticleSystem>();
    }
}
