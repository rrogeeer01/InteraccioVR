using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Un sol MonoBehaviour serialitzable. Els quatre comportaments comparteixen aquest fitxer.
public sealed class InteractionExtras : MonoBehaviour
{
    public enum Funcio { InteractableVisualFeedback, LampToggle, PokeUIController, MovementTypeCycler }
    public Funcio funcio;
    public Renderer indicador;
    public Light llum;
    public Text textUI;
    public XRGrabInteractable cub;
    XRBaseInteractable interactiu;
    bool altern;

    void Awake()
    {
        interactiu = GetComponent<XRBaseInteractable>();
        if (funcio == Funcio.PokeUIController)
        {
            GetComponent<Button>().onClick.AddListener(PokeUIController);
            MostraUI();
            return;
        }
        interactiu.hoverEntered.AddListener(_ => InteractableVisualFeedback());
        interactiu.hoverExited.AddListener(_ => InteractableVisualFeedback());
        interactiu.selectEntered.AddListener(_ => InteractableVisualFeedback());
        interactiu.selectExited.AddListener(_ => InteractableVisualFeedback());
        if (funcio == Funcio.LampToggle)
        {
            interactiu.activated.AddListener(_ => LampToggle());
            ColorObjecte(indicador, llum.enabled ? Color.yellow : Color.gray);
        }
        if (funcio == Funcio.MovementTypeCycler)
        {
            interactiu.activated.AddListener(_ => MovementTypeCycler());
            textUI.text = cub.movementType.ToString();
        }
        InteractableVisualFeedback();
    }

    void InteractableVisualFeedback() => ColorObjecte(GetComponent<Renderer>(),
        interactiu.isSelected ? Color.green : interactiu.isHovered ? Color.yellow : Color.cyan);

    void LampToggle()
    {
        llum.enabled = !llum.enabled;
        ColorObjecte(indicador, llum.enabled ? Color.yellow : Color.gray);
    }

    void PokeUIController() { altern = !altern; MostraUI(); }
    void MostraUI()
    {
        ColorObjecte(indicador, altern ? Color.magenta : Color.blue);
        textUI.text = altern ? "Magenta" : "Blau";
    }

    void MovementTypeCycler()
    {
        var m = cub.movementType;
        cub.movementType = m == XRBaseInteractable.MovementType.Instantaneous
            ? XRBaseInteractable.MovementType.Kinematic
            : m == XRBaseInteractable.MovementType.Kinematic
            ? XRBaseInteractable.MovementType.VelocityTracking
            : XRBaseInteractable.MovementType.Instantaneous;
        textUI.text = cub.movementType.ToString();
    }

    static void ColorObjecte(Renderer r, Color c)
    {
        var bloc = new MaterialPropertyBlock();
        r.GetPropertyBlock(bloc);
        bloc.SetColor("_Color", c);
        bloc.SetColor("_BaseColor", c);
        r.SetPropertyBlock(bloc);
    }
}
