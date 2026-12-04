using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoryIntroManager : MonoBehaviour
{
    public static StoryIntroManager Instance;

    [Header("Referência")]
    public SimpleDialogueUI dialogueUI;

    public bool IntroFinished { get; private set; } = false;
    private bool isPlayingSequence = false;
    private int currentLineIndex = 0;

    private List<string> pdfLines = new List<string>()
    {
        "Por anos, seus pais e todos nós lutamos para manter a colônia de pé neste lugar hostil.",
        "Mas aquela criatura foi tirando tudo de nós, um por um, até não restar mais nada.",
        "O último ataque acabou com o resto do grupo. Agora, só sobramos nós dois neste maldito lugar...",
        "Eu prometi aos seus pais que manteria você seguro, garoto... e ver você passar por tudo isso parte o que resta de mim.",
        "Aquela coisa está mais agressiva do que nunca, e não vamos durar muito se continuarmos escondidos aqui.",
        "Nossa única esperança de sair deste planeta é terminar o comunicador de longo alcance para enviar um pedido de socorro.",
        "Enquanto eu não consigo transmitir o sinal, precisamos sobreviver à escuridão.",
        "Odeio ter que pedir isso a você... Ainda é só uma criança, não deveria carregar esse peso sozinho.",
        "Mas estou ferido demais para andar lá fora agora. Preciso que você vá até a floresta buscar suprimentos.",
        "Procure também nas antigas estações de pesquisa e no bunker da colônia. As peças que faltam para o comunicador devem estar lá.",
        "Por favor, tome cuidado. Mantenha sua lanterna sempre acesa — a luz é a única coisa que mantém aquela criatura afastada.",
        "Se encontrar sucata ou materiais úteis, traga para mim. Eu te ajudo a fabricar ferramentas melhores aqui na cabana.",
        "E não desligue o seu walkie-talkie por um segundo sequer. Se ouvir qualquer barulho estranho ou sentir medo, me chame na hora, está bem?"
    };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        LockPlayer(true);
    }

    void Update()
    {
        if (!isPlayingSequence) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            if (dialogueUI.TryAdvance())
            {
                NextLine();
            }
        }
    }

    public void StartIntro()
    {
        if (isPlayingSequence || IntroFinished) return;

        isPlayingSequence = true;
        dialogueUI.Show();

        dialogueUI.SetText("Ah, você acordou. Eu estava montando isso pra você.");
        currentLineIndex = -1;
    }

    private void NextLine()
    {
        if (currentLineIndex == -1)
        {
            StartCoroutine(GiveFlashlightSequence());
            return;
        }

        if (currentLineIndex < pdfLines.Count)
        {
            dialogueUI.SetText(pdfLines[currentLineIndex]);
            currentLineIndex++;
        }
        else
        {
            StartCoroutine(FinishIntroSequence());
        }
    }

    IEnumerator GiveFlashlightSequence()
    {
        // A tela escurece, mas o HUD continua bloqueado
        dialogueUI.FadeOut();
        yield return new WaitForSecondsRealtime(0.6f);

        // Mostra a notificação isolada no centro
        GameplayHUD hud = FindAnyObjectByType<GameplayHUD>();
        if (hud != null)
            hud.ShowCenterNotification("Você recebeu uma lanterna");

        // Espera os 3 segundos da notificação
        yield return new WaitForSecondsRealtime(3f);

        // Volta a tela do diálogo
        dialogueUI.FadeIn();
        yield return new WaitForSecondsRealtime(0.6f);

        currentLineIndex = 0;
        NextLine();
    }

    IEnumerator FinishIntroSequence()
    {
        dialogueUI.FadeOut();
        yield return new WaitForSecondsRealtime(0.6f);

        dialogueUI.Hide(); // <-- Libera o HUD AQUI
        yield return new WaitForSecondsRealtime(3f); // Dá um tempinho pro HUD aparecer com fade

        IntroFinished = true;
        isPlayingSequence = false;
        LockPlayer(false);

        QuestManager.ReportEvent("talk:adulto");
    }

    private void LockPlayer(bool locked)
    {
        PlayerMovement.CanRun = !locked;
        Flashlight.CanUse = !locked;
        InventoryUI.CanOpen = !locked;
    }
}