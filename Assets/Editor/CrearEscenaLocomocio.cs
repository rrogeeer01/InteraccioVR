using System;
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

public static class CrearEscenaLocomocio
{
    const string Circuit = "Circuit de locomoció";
    [InitializeOnLoadMethod]
    static void PrimeraObertura()
    {
        EditorApplication.delayCall += () =>
        {
            const string path = "Assets/Locomocio_Roger.unity";
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(path) || SessionState.GetBool(path, false)) return;
            var sample = UnityEditor.PackageManager.UI.Sample.FindByPackage("com.unity.xr.interaction.toolkit", "3.0.11").FirstOrDefault(s => s.displayName == "Starter Assets");
            if (!sample.isImported) { sample.Import(); return; }
            SessionState.SetBool(path, true);
            var anterior = SceneManager.GetActiveScene();
            var nova = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(nova);
            Crear();
            if (!nova.GetRootGameObjects().Any(g => g.name == Circuit)) return;
            if (!EditorSceneManager.SaveScene(nova, path)) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            if (anterior.IsValid() && !anterior.isDirty)
                EditorSceneManager.CloseScene(anterior, true);
        };
    }
    const int TeleMask = 1 << 29;

    [MenuItem("Tools/Crear Escena Locomocio", true)]
    static bool Disponible() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/Crear Escena Locomocio")]
    static void Crear()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        if (roots.Any(g => g.name == Circuit)) return;
        var rigs = roots.SelectMany(g => g.GetComponentsInChildren<XROrigin>(true)).ToArray();
        if (rigs.Length > 1) { Debug.LogError("Cal una escena amb un únic XR Origin."); return; }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Circuit);
        try
        {
            var rayPrefab = Prefab("Teleport Interactor");
            var vigPrefab = Prefab("TunnelingVignette");
            var rig = rigs.FirstOrDefault();
            if (!rig)
            {
                rig = Instancia(Prefab("XR Origin (XR Rig)"), null).GetComponent<XROrigin>();
                foreach (var cam in roots.SelectMany(g => g.GetComponentsInChildren<Camera>()))
                    if (cam.CompareTag("MainCamera"))
                    {
                        Undo.RecordObject(cam, Circuit);
                        cam.enabled = false;
                        if (cam.TryGetComponent<AudioListener>(out var listener))
                        { Undo.RecordObject(listener, Circuit); listener.enabled = false; }
                    }
            }
            Undo.RegisterFullObjectHierarchyUndo(rig.gameObject, Circuit);
            if (!rig.Origin) rig.Origin = rig.gameObject;
            if (!rig.Camera) rig.Camera = rig.GetComponentInChildren<Camera>(true);
            if (!rig.CameraFloorOffsetObject)
            {
                rig.CameraFloorOffsetObject = Node("Camera Offset", rig.Origin.transform);
                Undo.RegisterCreatedObjectUndo(rig.CameraFloorOffsetObject, Circuit);
                if (rig.Camera) Undo.SetTransformParent(rig.Camera.transform, rig.CameraFloorOffsetObject.transform, Circuit);
            }
            if (!rig.Camera)
            {
                var head = Node("Main Camera", rig.CameraFloorOffsetObject.transform);
                Undo.RegisterCreatedObjectUndo(head, Circuit);
                head.tag = "MainCamera";
                rig.Camera = head.AddComponent<Camera>();
                rig.Camera.nearClipPlane = 0.05f;
                head.AddComponent<AudioListener>();
                var tracker = head.AddComponent<TrackedPoseDriver>();
                tracker.positionInput = Entrada("Cap", "<XRHMD>/centerEyePosition");
                tracker.rotationInput = Entrada("Orientació", "<XRHMD>/centerEyeRotation");
                tracker.ignoreTrackingState = true;
            }

            var root = Node(Circuit, null);
            Undo.RegisterCreatedObjectUndo(root, Circuit);
            root.transform.position = new Vector3(48f, 0f, 0f);
            rig.Origin.transform.position = root.transform.position + new Vector3(0, 0.06f, -6);
            rig.Origin.transform.rotation = Quaternion.identity;
            var manager = roots.SelectMany(g => g.GetComponentsInChildren<XRInteractionManager>())
                .FirstOrDefault(m => m.isActiveAndEnabled);
            if (!manager) manager = root.AddComponent<XRInteractionManager>();

            var cc = Component<CharacterController>(rig.Origin);
            cc.enabled = true; cc.radius = 0.25f; cc.height = 1.7f;
            cc.center = Vector3.up * 0.85f; cc.skinWidth = 0.025f;
            cc.slopeLimit = 50f; cc.stepOffset = 0.22f; cc.minMoveDistance = 0f;

            var body = EnRig<XRBodyTransformer>(rig);
            var mediator = Component<LocomotionMediator>(body.gameObject);
            body.xrOrigin = rig;
            body.useCharacterControllerIfExists = true;
            body.enabled = mediator.enabled = true;
            var move = EnRig<ContinuousMoveProvider>(rig);
            var snap = EnRig<SnapTurnProvider>(rig);
            var turn = EnRig<ContinuousTurnProvider>(rig);
            var tp = EnRig<TeleportationProvider>(rig);
            foreach (var p in rig.GetComponentsInChildren<LocomotionProvider>(true))
            {
                p.enabled = p == move || p == snap || p == tp;
                if (p == move || p == snap || p == turn || p == tp) p.mediator = mediator;
            }
            foreach (var old in rig.GetComponentsInChildren<MonoBehaviour>(true))
                if (old && old.GetType().FullName == "UnityEngine.XR.Interaction.Toolkit.CharacterControllerDriver")
                    old.enabled = false;

            move.leftHandMoveInput = new XRInputValueReader<Vector2>("Marxa",
                XRInputValueReader.InputSourceMode.InputAction) {
                inputAction = new InputAction("Marxa", InputActionType.Value,
                    "<XRController>{LeftHand}/primary2DAxis") };
            move.rightHandMoveInput = Manual();
            move.forwardSource = rig.Camera.transform;
            move.enableFly = move.useGravity = false;
            move.moveSpeed = 1.8f;
            snap.leftHandTurnInput = Manual(); snap.rightHandTurnInput = Manual();
            turn.leftHandTurnInput = Manual(); turn.rightHandTurnInput = Manual();
            snap.turnAmount = 45f; snap.enableTurnAround = false; snap.enableTurnLeftRight = true;
            snap.debounceTime = snap.delayTime = 0f; turn.turnSpeed = 60f;
            tp.delayTime = 0f;

            foreach (var i in rig.GetComponentsInChildren<XRBaseInteractor>(true))
                i.interactionLayers = i.interactionLayers.value & ~TeleMask;
            var ray = Instancia(rayPrefab, rig.CameraFloorOffsetObject.transform).GetComponent<XRRayInteractor>();
            ray.name = "Raig de teleport dret";
            var pose = Component<TrackedPoseDriver>(ray.gameObject);
            pose.positionInput = Entrada("Posició", "<XRController>{RightHand}/pointerPosition");
            pose.rotationInput = Entrada("Rotació", "<XRController>{RightHand}/pointerRotation");
            pose.ignoreTrackingState = true;
            ray.interactionManager = manager;
            ray.interactionLayers = TeleMask;
            ray.raycastMask = Physics.DefaultRaycastLayers;
            ray.hitClosestOnly = true; ray.enableUIInteraction = false;
            ray.raycastTriggerInteraction = QueryTriggerInteraction.Ignore;
            ray.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.StateChange;
            ray.selectInput = new XRInputButtonReader("Teleport", inputSourceMode:
                XRInputButtonReader.InputSourceMode.InputAction) {
                inputActionPerformed = new InputAction("Teleport", InputActionType.Button,
                    "<XRController>{RightHand}/primaryButton") };

            var vig = rig.Camera.GetComponentInChildren<TunnelingVignetteController>(true);
            if (!vig) vig = Instancia(vigPrefab, rig.Camera.transform).GetComponent<TunnelingVignetteController>();
            vig.gameObject.SetActive(true); vig.enabled = true;
            vig.locomotionVignetteProviders = new List<LocomotionVignetteProvider> {
                new LocomotionVignetteProvider { locomotionProvider = move, enabled = true },
                new LocomotionVignetteProvider { locomotionProvider = turn, enabled = true }
            };
            var modes = Component<LocomotionModeSwitcher>(cc.gameObject);
            modes.snap = snap; modes.continuous = turn; modes.vignette = vig.GetComponent<Renderer>();
            modes.useSnap = modes.useVignette = true;

            Construir(root.transform, manager, tp, body, cc);
            if (!roots.SelectMany(g => g.GetComponentsInChildren<Light>()).Any(l => l.enabled))
            {
                var light = Node("Llum", root.transform).AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            }
            foreach (var c in rig.GetComponentsInChildren<UnityEngine.Component>(true))
                if (c && PrefabUtility.IsPartOfPrefabInstance(c))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            Undo.CollapseUndoOperations(group);
        }
        catch (Exception e)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogError("No s'ha creat el circuit. " + e.Message);
        }
    }

    static void Construir(Transform root, XRInteractionManager manager, TeleportationProvider tp,
        XRBodyTransformer body, CharacterController cc)
    {
        GameObject Bloc(string nom, float x, float y, float z, float w, float h, float d)
            => Caixa(root, nom, new Vector3(x, y, z), new Vector3(w, h, d));

        void Desti(BaseTeleportationInteractable t)
        {
            t.interactionManager = manager; t.teleportationProvider = tp;
            t.colliders.Clear(); t.colliders.Add(t.GetComponent<BoxCollider>());
            t.interactionLayers = TeleMask; t.filterSelectionByHitNormal = true;
            t.upNormalToleranceDegrees = 12f; t.matchDirectionalInput = false;
            t.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectEntered;
        }

        Bloc("Terra", 0,-0.15f,0, 16,0.3f,18);
        foreach (int signe in new[] { -1, 1 })
        {
            Bloc("Mur lateral", signe*8,0.6f,0, 0.2f,1.2f,18);
            Bloc("Mur de fons", 0,0.6f,signe*9, 16,1.2f,0.2f);
        }
        for (int i = 0; i < 2; i++)
        {
            float h = 0.8f + 0.8f*i, x = -4f + 8f*i;
            Bloc("Plataforma " + (i+1), x,h/2,4, 3,h,3);
            float run = 3f;
            var ramp = Bloc("Rampa " + (i+1), x,h/2-0.05f,1, 2,0.1f,Mathf.Sqrt(run*run+h*h));
            ramp.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(h,run)*Mathf.Rad2Deg,0,0);
            var tile = Bloc("Àrea " + (i+1), x,h+0.012f,4, 2.3f,0.024f,2.3f);
            Desti(tile.AddComponent<TeleportationArea>());
            var anchor = Bloc("Ancoratge " + (i+1), x,0.045f,-5, 1.2f,0.09f,1.2f);
            var a = anchor.AddComponent<TeleportationAnchor>();
            Desti(a);
            var target = Node("Peus i direcció", root).transform;
            target.localPosition = new Vector3(x,0.09f,-5);
            target.localRotation = Quaternion.Euler(0, i == 0 ? 90 : -90, 0);
            a.teleportAnchorTransform = target;
            a.matchOrientation = MatchOrientation.TargetUpAndForward;
        }
        Bloc("Obstacle alt", -2,0.7f,-2, 1,1.4f,1);
        Bloc("Obstacle baix", 4,0.3f,-2, 1.5f,0.6f,1);
        var pivot = Node("Porta amb frontissa", root);
        pivot.transform.localPosition = new Vector3(-0.75f,0,0);
        Caixa(pivot.transform,"Fulla",new Vector3(0.75f,1.05f,0),new Vector3(1.5f,2,0.12f));
        Bloc("Muntant", -0.88f,1.05f,0, 0.16f,2.1f,0.18f);
        var rb = pivot.AddComponent<Rigidbody>();
        rb.mass = 3; rb.angularDamping = 1.5f; rb.interpolation = RigidbodyInterpolation.Interpolate;
        var hinge = pivot.AddComponent<HingeJoint>();
        hinge.anchor = Vector3.zero; hinge.axis = Vector3.up;
        hinge.limits = new JointLimits { min = -95f, max = 95f }; hinge.useLimits = true;

        Bloc("Base del trampolí", 0,0.075f,4, 2,0.15f,2);
        var sensor = Node("Sensor del trampolí",root);
        sensor.transform.localPosition = new Vector3(0,0.24f,4);
        var trigger = sensor.AddComponent<BoxCollider>();
        trigger.size = new Vector3(1.85f,0.2f,1.85f); trigger.isTrigger = true;
        sensor.AddComponent<Rigidbody>().isKinematic = true;
        var bounce = sensor.AddComponent<TrampolineBounce>();
        bounce.body = body; bounce.player = cc; bounce.teleport = tp;
    }

    static XRInputValueReader<Vector2> Manual() =>
        new XRInputValueReader<Vector2>("Manual", XRInputValueReader.InputSourceMode.ManualValue);

    static InputActionProperty Entrada(string nom, string path) => new InputActionProperty(
        new InputAction(nom, InputActionType.Value, path));

    static T Component<T>(GameObject g) where T : UnityEngine.Component =>
        g.TryGetComponent<T>(out var c) ? c : Undo.AddComponent<T>(g);

    static T EnRig<T>(XROrigin rig) where T : Behaviour
    {
        var c = rig.GetComponentInChildren<T>(true) ?? Component<T>(rig.gameObject);
        for (var t = c.transform; t; t = t.parent)
        {
            t.gameObject.SetActive(true);
            if (t == rig.transform) break;
        }
        return c;
    }

    static GameObject Prefab(string nom)
    {
        var path = AssetDatabase.FindAssets(nom + " t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => p.Contains("/Starter Assets/") && p.EndsWith("/" + nom + ".prefab"));
        if (path == null) throw new InvalidOperationException("Importa Starter Assets d'XRI 3.0. Falta " + nom);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    static GameObject Instancia(GameObject prefab, Transform parent)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene());
        Undo.RegisterCreatedObjectUndo(g, Circuit);
        g.transform.SetParent(parent, false);
        return g;
    }

    static GameObject Node(string nom, Transform parent)
    {
        var g = new GameObject(nom); g.transform.SetParent(parent,false); return g;
    }

    static GameObject Caixa(Transform parent, string nom, Vector3 pos, Vector3 mida)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = nom; g.transform.SetParent(parent,false);
        g.transform.localPosition = pos; g.transform.localScale = mida;
        return g;
    }
}

