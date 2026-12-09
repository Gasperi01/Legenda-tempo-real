using UnityEngine;

public class LegendaFollowCamera : MonoBehaviour
{
    public Transform cameraTransform; // arraste a Main Camera do rig do Cardboard aqui
    public float distancia = 2f;
    public float alturaOffset = -0.3f;
     public float suavidade = 6f;

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        // direção horizontal do olhar (ignora inclinar a cabeça para cima/baixo)
        Vector3 frente = cameraTransform.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.001f) frente = cameraTransform.up; // olhando reto pra cima/baixo
        frente.Normalize();

        Vector3 alvo = cameraTransform.position + frente * distancia;
        alvo.y = cameraTransform.position.y + alturaOffset;

        transform.position = Vector3.Lerp(transform.position, alvo, Time.deltaTime * suavidade);

        Vector3 paraFrente = transform.position - cameraTransform.position;
        transform.rotation = Quaternion.LookRotation(paraFrente);

    }
}