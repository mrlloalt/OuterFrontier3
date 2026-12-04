using System.Collections;
using UnityEngine;

public class ForestIntroTrigger : MonoBehaviour
{
    public SimpleDialogueUI dialogueUI;
    public PlayerMovement playerMovement;

    public string[] lines = {
        "Aqui ao redor essas árvores nos protegem, mas não temos muitos mais recursos.",
        "Fale comigo se precisar, O Walkie-Talkie deve durar o suficiente."
    };

    private int currentLine = 0;
    private bool isPlaying = false;

    void Start()
    {
        // Se o jogador JÁ VIU esse diálogo, não toca de novo.
        if (QuestManager.Journal.HasEvent("dialogo_floresta_visto"))
        {
            WalkieTalkieUI.CanUseWalkieTalkie = true; // Garante que o rádio tá liberado
            return;
        }

        StartCoroutine(PlayIntro());
    }

    void Update()
    {
        if (!isPlaying) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            if (dialogueUI.TryAdvance())
            {
                NextLine();
            }
        }
    }

    IEnumerator PlayIntro()
    {
        isPlaying = true;

        // 1. BLOQUEIO TOTAL DO PLAYER (Para não deslizar)
        if (playerMovement != null)
        {
            playerMovement.enabled = false;
            playerMovement.StopMovement(); // Zera a velocidade do Rigidbody
        }

        // 2. ESPERA O FADE DA CENA SUMIR
        yield return new WaitForSeconds(0.5f); // Pausa mínima inicial
        if (FadeManager.Instance != null && FadeManager.Instance.fadeImage != null)
        {
            while (FadeManager.Instance.fadeImage.color.a > 0.1f)
            {
                yield return null;
            }
        }

        // 3. MOSTRA O DIÁLOGO
        if (dialogueUI != null) dialogueUI.Show();
        yield return new WaitForSeconds(0.5f);

        currentLine = 0;
        dialogueUI.SetText(lines[currentLine]);
    }

    void NextLine()
    {
        currentLine++;
        if (currentLine < lines.Length)
        {
            dialogueUI.SetText(lines[currentLine]);
        }
        else
        {
            StartCoroutine(FinishIntro());
        }
    }

    IEnumerator FinishIntro()
    {
        dialogueUI.FadeOut();
        yield return new WaitForSeconds(0.6f);
        dialogueUI.Hide();

        // Libera o player e o rádio
        if (playerMovement != null) playerMovement.enabled = true;
        isPlaying = false;

        QuestManager.ReportEvent("dialogo_floresta_visto");
        WalkieTalkieUI.CanUseWalkieTalkie = true;
    }
}