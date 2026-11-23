using UnityEngine;

public interface IInteractable
{
    void Interact();
    Transform GetInteractionTransform();
    string GetInteractionName(); // NOVO AQUI
}