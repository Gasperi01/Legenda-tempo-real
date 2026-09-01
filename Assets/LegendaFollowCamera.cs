using UnityEngine;

public class LegendaFollowCamera : MonoBehaviour
{
    public Transform cameraTransform; // arraste a Main Camera do rig do Cardboard aqui
    public float distancia = 2f;
    public float alturaOffset = -0.3f;

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        // posiciona à frente da câmera
        transform.position = cameraTransform.position 
            + cameraTransform.forward * distancia 
            + cameraTransform.up * alturaOffset;

        // sempre de frente pro usuário
        transform.rotation = Quaternion.LookRotation(transform.position - cameraTransform.position);
    }
}