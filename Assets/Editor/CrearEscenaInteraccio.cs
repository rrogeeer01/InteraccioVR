using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class CrearEscenaInteraccio
{
    const int Directe = 1 << 23, Raig = 1 << 24, Socket = 1 << 25;

    [MenuItem("Tools/Crear Escena Interaccio")]
    static void Crear()
    {
        var original = SceneManager.GetActiveScene();
        var rig = original.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<XROrigin>()).FirstOrDefault();
        if (!rig || Application.isPlaying) { Debug.LogWarning("Obre l'escena de locomoció en mode edició."); return; }
        string path = AssetDatabase.GenerateUniqueAssetPath("Assets/Interaccio_Roger.unity");
        if (!EditorSceneManager.SaveScene(original, path, true)) return;
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        rig = Object.FindFirstObjectByType<XROrigin>();
        var root = Nou("Zona d’interacció", null, rig.Origin.transform.position);
        root.transform.rotation = rig.Origin.transform.rotation;
        var zona = root.transform;
        foreach (var i in rig.GetComponentsInChildren<XRBaseInteractor>(true))
        {
            i.interactionLayers = i.interactionLayers.value & ~(Directe | Raig | Socket);
            if (i is XRRayInteractor r) r.enableUIInteraction = false;
            if (i is NearFarInteractor n) n.enableUIInteraction = false;
        }
        Ma(rig, "LeftHand", false);
        Ma(rig, "RightHand", true);
        var events = Object.FindFirstObjectByType<EventSystem>();
        if (!events) events = Nou("EventSystem", zona, Vector3.zero).AddComponent<EventSystem>();
        foreach (var m in events.GetComponents<BaseInputModule>()) m.enabled = m is XRUIInputModule;
        if (!events.GetComponent<XRUIInputModule>()) events.gameObject.AddComponent<XRUIInputModule>();

        Caixa("Taula", zona, new Vector3(0,.72f,1.15f), new Vector3(2.5f,.12f,.8f));
        Agafable("Cub 1 · Directe", zona, -.85f,.9f,1,Directe);
        Agafable("Cub 2 · Raig", zona, -.52f,.9f,1,Raig);
        var cub = Agafable("Cub 3 · Llançament", zona,-.18f,.9f,1,Directe | Raig);
        cub.throwOnDetach = true;
        cub.movementType = XRBaseInteractable.MovementType.Instantaneous;
        cub.gameObject.AddComponent<InteractionExtras>();
        var peca = Agafable("Peça", zona,.18f,.9f,1,Directe | Socket);
        peca.useDynamicAttach = false;
        var baseSocket = Caixa("Base receptacle",zona,new Vector3(.5f,.8f,1),new Vector3(.27f,.04f,.27f));
        var receptor = Nou("Receptacle",zona,baseSocket.transform.localPosition + Vector3.up * .12f);
        var trigger = receptor.AddComponent<SphereCollider>();
        trigger.radius = .15f; trigger.isTrigger = true;
        receptor.AddComponent<Rigidbody>().isKinematic = true;
        var socket = receptor.AddComponent<XRSocketInteractor>();
        socket.attachTransform = Nou("Encaix",receptor.transform,Vector3.zero).transform;
        socket.attachTransform.localRotation = Quaternion.Euler(0,45,0);
        socket.interactionLayers = Socket;

        var doble = Agafable("Barra de dues mans",zona,.9f,.91f,1.25f,Directe);
        doble.transform.localScale = new Vector3(.55f,.12f,.12f);
        doble.selectMode = InteractableSelectMode.Multiple;
        doble.useDynamicAttach = true;
        doble.addDefaultGrabTransformers = false;
        var tr = doble.gameObject.AddComponent<XRGeneralGrabTransformer>();
        tr.allowTwoHandedScaling = true;
        tr.allowTwoHandedRotation = XRGeneralGrabTransformer.TwoHandedRotationMode.TwoHandedAverage;
        doble.startingSingleGrabTransformers = new System.Collections.Generic.List<XRBaseGrabTransformer> { tr };
        doble.startingMultipleGrabTransformers = new System.Collections.Generic.List<XRBaseGrabTransformer> { tr };

        var boto = Caixa("Interruptor",zona,new Vector3(-1,.86f,1.43f),Vector3.one*.14f);
        boto.AddComponent<XRSimpleInteractable>().interactionLayers = Directe | Raig;
        var lamp = boto.AddComponent<InteractionExtras>();
        lamp.funcio = InteractionExtras.Funcio.LampToggle;
        lamp.indicador = Caixa("Pilot",zona,new Vector3(-1,1.18f,1.48f),Vector3.one*.13f).GetComponent<Renderer>();
        lamp.llum = Nou("Llum",zona,new Vector3(-1,1.45f,1.4f)).AddComponent<Light>();
        lamp.llum.range = 3; lamp.llum.intensity = 2;

        var canvas = new GameObject("Panell tàctil",typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));
        canvas.transform.SetParent(zona,false);
        canvas.transform.localPosition = new Vector3(0,1.38f,1.48f);
        canvas.transform.localScale = Vector3.one*.002f;
        var cv = canvas.GetComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace; cv.worldCamera = rig.Camera;
        ((RectTransform)canvas.transform).sizeDelta = new Vector2(350,130);
        var ui = new GameObject("Canviar color",typeof(RectTransform),typeof(Image),typeof(Button));
        ui.transform.SetParent(canvas.transform,false);
        ((RectTransform)ui.transform).sizeDelta = new Vector2(170,60);
        ui.GetComponent<Image>().color = Color.gray;
        var poke = ui.AddComponent<InteractionExtras>();
        poke.funcio = InteractionExtras.Funcio.PokeUIController;
        poke.textUI = Etiqueta(ui.transform,0);
        poke.indicador = Caixa("Mostra de color",zona,new Vector3(.48f,1.39f,1.5f),Vector3.one*.15f).GetComponent<Renderer>();
        var selector = Caixa("Canviar MovementType",zona,new Vector3(-.18f,.86f,1.43f),Vector3.one*.14f);
        selector.AddComponent<XRSimpleInteractable>().interactionLayers = Directe | Raig;
        var mode = selector.AddComponent<InteractionExtras>();
        mode.funcio = InteractionExtras.Funcio.MovementTypeCycler;
        mode.cub = cub; mode.textUI = Etiqueta(canvas.transform,-54);

        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path,true) };
        Selection.activeObject = root;
    }

    static void Ma(XROrigin rig,string ma,bool dreta)
    {
        var hand = Nou(ma + " · Interacció",rig.CameraFloorOffsetObject.transform,Vector3.zero);
        string prefix = "<XRController>{" + ma + "}/";
        var pose = hand.AddComponent<TrackedPoseDriver>();
        pose.positionInput = new InputActionProperty(new InputAction("Posició",InputActionType.Value,prefix+"devicePosition"));
        pose.rotationInput = new InputActionProperty(new InputAction("Rotació",InputActionType.Value,prefix+"deviceRotation"));
        pose.ignoreTrackingState = true;
        var grip = Nou("Directe",hand.transform,Vector3.forward*.04f);
        var esfera = grip.AddComponent<SphereCollider>();
        esfera.radius = .085f; esfera.isTrigger = true;
        var direct = grip.AddComponent<XRDirectInteractor>();
        direct.interactionLayers = Directe;
        direct.selectInput = Boto(prefix+"gripPressed");
        direct.activateInput = Boto(prefix+"triggerPressed");
        direct.allowHoveredActivate = true;
        var dit = Nou("Punta tàctil",hand.transform,Vector3.forward*.13f).AddComponent<XRPokeInteractor>();
        dit.interactionLayers = 0; dit.enableUIInteraction = true;
        if (!dreta) return;
        var aim = Nou("Raig d’interacció",rig.CameraFloorOffsetObject.transform,Vector3.zero);
        var pointer = aim.AddComponent<TrackedPoseDriver>();
        pointer.positionInput = new InputActionProperty(new InputAction("Punter",InputActionType.Value,prefix+"pointerPosition"));
        pointer.rotationInput = new InputActionProperty(new InputAction("Direcció",InputActionType.Value,prefix+"pointerRotation"));
        pointer.ignoreTrackingState = true;
        var ray = aim.AddComponent<XRRayInteractor>();
        ray.interactionLayers = Raig; ray.enableUIInteraction = false;
        ray.raycastTriggerInteraction = QueryTriggerInteraction.Ignore;
        ray.selectInput = Boto(prefix+"secondaryButton");
        ray.activateInput = Boto(prefix+"triggerPressed");
        ray.allowHoveredActivate = false;
        aim.AddComponent<LineRenderer>();
        aim.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>();
    }

    static XRInputButtonReader Boto(string path) => new XRInputButtonReader("Botó",
        inputSourceMode: XRInputButtonReader.InputSourceMode.InputAction) {
        inputActionPerformed = new InputAction("Prémer",InputActionType.Button,path) };

    static Text Etiqueta(Transform parent,float y)
    {
        var t = new GameObject("Text",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent,false);
        t.rectTransform.anchoredPosition = Vector2.up*y;
        t.rectTransform.sizeDelta = new Vector2(280,48);
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 22; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        return t;
    }

    static XRGrabInteractable Agafable(string nom,Transform parent,float x,float y,float z,int mask)
    {
        var g = Caixa(nom,parent,new Vector3(x,y,z),Vector3.one*.17f);
        g.AddComponent<Rigidbody>();
        var grab = g.AddComponent<XRGrabInteractable>(); grab.interactionLayers = mask;
        return grab;
    }

    static GameObject Nou(string nom,Transform parent,Vector3 pos)
    {
        var g = new GameObject(nom); g.transform.SetParent(parent,false);
        g.transform.localPosition = pos; return g;
    }

    static GameObject Caixa(string nom,Transform parent,Vector3 pos,Vector3 mida)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = nom;
        g.transform.SetParent(parent,false); g.transform.localPosition = pos;
        g.transform.localScale = mida; return g;
    }
}
