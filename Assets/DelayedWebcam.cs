using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;

/// <summary>
/// Mostra a imagem da webcam com um atraso ajustável, usando um buffer de frames.
/// </summary>
public class DelayedWebcam : MonoBehaviour
{
    [SerializeField] private RawImage display;
    [Range(0f, 2f)] public float delaySeconds = 2f;

    [Header("Buffer (resolução menor = menos memória)")]
    [SerializeField] private int bufferWidth = 640;
    [SerializeField] private int bufferHeight = 360;
    private const int MaxFrames = 75;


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
     private float ultimaCaptura;

    private IEnumerator Start()
    {
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            Permission.RequestUserPermission(Permission.Camera);

        while (Application.platform == RuntimePlatform.Android &&
               !Permission.HasUserAuthorizedPermission(Permission.Camera))
            yield return null;

        cam = new WebCamTexture();
        cam.Play();
    }

    private void Update()
    {
        if (cam == null) return;

        if (cam.didUpdateThisFrame && Time.time - ultimaCaptura >= 0.03f)
        {
            ultimaCaptura = Time.time;
            RenderTexture rt = GetTexture();
            Graphics.Blit(cam, rt);
            queue.Enqueue(new Frame { rt = rt, time = Time.time });

            while (queue.Count > MaxFrames)
                pool.Enqueue(queue.Dequeue().rt);
        }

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