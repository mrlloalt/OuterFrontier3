using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Painel de CONFIGURACOES do menu de pause.
/// Fica no objeto raiz do prefab PauseSettings (que vem DESLIGADO).
///
/// Como ligar:
///   Btn_Configuracoes (do PauseMenu) > OnClick > arraste o objeto PauseSettings > PauseSettingsMenu > Open()
///   (o botao Voltar do painel ja vem ligado ao Close()).
///
/// Ao abrir, esconde o MenuPanel do pause; ao fechar, ele volta.
/// ESC fecha o painel (se estiver remapeando uma tecla, o ESC so cancela o remapeamento).
///
/// IMPORTANTE: no comeco do Update() do PauseManager, junto com as outras linhas, adicione:
///     if (PauseSettingsMenu.EscapeConsumedThisFrame) return;
/// </summary>
[DefaultExecutionOrder(-100)]
public class PauseSettingsMenu : MonoBehaviour
{
    [Tooltip("Painel do pause que some enquanto as configuracoes estao abertas. Vazio = procura 'MenuPanel' no pai.")]
    public GameObject menuPanel;

    public static bool EscapeConsumedThisFrame => consumedFrame == Time.frameCount;
    static int consumedFrame = -1;

    bool rebindingPrev;

    public void Open()
    {
        if (menuPanel == null && transform.parent != null)
        {
            Transform f = transform.parent.Find("MenuPanel");
            if (f != null) menuPanel = f.gameObject;
        }
        if (menuPanel != null) menuPanel.SetActive(false);

        // Nao deixa o ESC que abriu/fechou alguma coisa vazar neste frame
        consumedFrame = Time.frameCount;
        rebindingPrev = false;
        gameObject.SetActive(true);
    }

    public void Close()
    {
        consumedFrame = Time.frameCount;
        if (KeyBindings.IsRebinding) return;

        if (menuPanel != null)
        {
            menuPanel.SetActive(true);
            Transform b = menuPanel.transform.Find("Btn_Configuracoes");
            if (b != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(b.gameObject);
        }
        gameObject.SetActive(false);
    }

    void OnEnable()
    {
        BrushButton.SelectionLocked = false;
    }

    void Update()
    {
        bool rebinding = KeyBindings.IsRebinding;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            consumedFrame = Time.frameCount;
            // Se estava remapeando, o ESC so cancelou o remapeamento
            if (!rebinding && !rebindingPrev) Close();
        }

        rebindingPrev = rebinding;
    }
}
