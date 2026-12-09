using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mostra a imagem da webcam com um atraso ajustável, usando um buffer de frames.
/// Coloque em um GameObject e arraste o RawImage que exibe a câmera para "display".
/// </summary>
public class DelayedWebcam : MonoBehaviour
{
    [SerializeField] private RawImage display;

    [Tooltip("Atraso do vídeo em segundos (ajuste até casar com a legenda).")]
    [Range(0f, 2f)] public float delaySeconds = 2f;

    [Header("Buffer (resolução menor = menos memória)")]
    [SerializeField] private int bufferWidth = 640;
    [SerializeField] private int bufferHeight = 360;
    [SerializeField] private int maxFrames = 60;

    private struct Frame
    {
        public RenderTexture rt;
        public float time;
    }

    private WebCamTexture cam;
    private readonly Queue<Frame> queue = new Queue<Frame>();
    private readonly Queue<RenderTexture> pool = new Queue<RenderTexture>();
    private Frame current;
    private bool hasCurrent;

    private void Start()
    {
        cam = new WebCamTexture();
        cam.Play();
    }

    private void Update()
    {
        // 1) Captura: copia o frame novo da câmera para o buffer
        if (cam.didUpdateThisFrame)
        {
            RenderTexture rt = GetTexture();
            Graphics.Blit(cam, rt);
            queue.Enqueue(new Frame { rt = rt, time = Time.time });

            // segurança: descarta os mais antigos se o buffer estourar
            while (queue.Count > maxFrames)
                pool.Enqueue(queue.Dequeue().rt);
        }

        // 2) Exibição: mostra o frame mais recente que já "venceu" o atraso
        float target = Time.time - delaySeconds;
        while (queue.Count > 0 && queue.Peek().time <= target)
        {
            if (hasCurrent) pool.Enqueue(current.rt);
            current = queue.Dequeue();
            hasCurrent = true;
        }

        if (hasCurrent) display.texture = current.rt;
    }

    private RenderTexture GetTexture()
    {
        return pool.Count > 0
            ? pool.Dequeue()
            : new RenderTexture(bufferWidth, bufferHeight, 0);
    }

    private void OnDestroy()
    {
        if (cam != null) cam.Stop();
        foreach (var f in queue) f.rt.Release();
        foreach (var rt in pool) rt.Release();
        if (hasCurrent) current.rt.Release();
    }
}