using UnityEngine;

public class SceneTransition : MonoBehaviour
{
    [Header("Configuração")]
    public string sceneToLoad;
    public string spawnPointName = "SpawnPoint";

    [Tooltip("Arraste o objeto vazio 'PromptPoint' aqui para o anel aparecer no lugar certo.")]
    public Transform promptAnchor;

    private bool playerInRange = false;

    void Update()
    {
        if (PauseManager.IsPaused || GameOverManager.IsGameOver) return;
        if (SceneLoader.Instance != null && SceneLoader.Instance.IsTransitioning) return;

        if (playerInRange && KeyBindings.GetDown(GameAction.Interact))
        {
            SceneLoader.Instance.LoadScene(sceneToLoad, spawnPointName);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            if (InteractionUI.Instance != null)
            {
                // Se você arrastou um ponto específico, usa ele. Senão, usa o próprio objeto.
                Transform target = promptAnchor != null ? promptAnchor : transform;
                InteractionUI.Instance.ShowPrompt(target);
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            if (InteractionUI.Instance != null) InteractionUI.Instance.HidePrompt();
        }
    }
}