using UnityEngine;

public class IsometricCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Posicionamento (Ajuste para sua escala)")]
    [Tooltip("Distância da câmera até o player. Na sua escala, use algo como (1500, 1500, -1500)")]
    public Vector3 offset = new Vector3(1000f, 1000f, -1000f);

    [Header("Follow")]
    [Tooltip("Velocidade que a câmera acompanha o player.")]
    public float smoothSpeed = 10f;

    [Tooltip("Marque para a câmera sempre olhar diretamente para o player (mantém ele no centro).")]
    public bool lookAtTarget = true;

    [Header("Ângulo Isométrico")]
    public Vector3 isometricRotation = new Vector3(30f, -45f, 0f);

    void Start()
    {
        // Aplica o ângulo isométrico no começo
        transform.rotation = Quaternion.Euler(isometricRotation);

        // Se não arrastou o target no inspector, procura pelo player
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                target = player.transform;
        }
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Calcula onde a câmera deveria estar
        Vector3 desiredPosition = target.position + offset;

        // Move a câmera suavemente até lá
        // (Nota: Usei Time.unscaledDeltaTime para a câmera não travar quando o jogo pausar)
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.unscaledDeltaTime);

        // Opcional: Força a câmera a olhar para o player, garantindo que ele fique no centro
        if (lookAtTarget)
        {
            transform.LookAt(target.position);
        }
    }
}