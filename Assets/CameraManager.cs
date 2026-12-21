using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Android;

/// <summary>
/// Câmera do app (CameraManager): captura o vídeo e o exibe ao vivo (delaySeconds = 0) ou com atraso.
/// O atraso existe para o vídeo casar com a legenda, que demora um pouco para ser reconhecida.
/// Funciona com um buffer: cada quadro novo é guardado com o horário e só é exibido
/// quando já passou "delaySeconds" desde que foi capturado.
/// O ControleApp ajusta delaySeconds conforme a opção escolhida no menu.
/// </summary>
public class CameraManager : MonoBehaviour
{
    // Onde o vídeo é exibido (arraste o RawImage do fundo no Inspector)
    [SerializeField] private RawImage display;

    // Atraso do vídeo em segundos: 0 = ao vivo
    [Range(0f, 2f)] public float delaySeconds = 2f;

    [Header("Buffer (resolução menor = menos memória)")]
    [SerializeField] private int bufferWidth = 640;
    [SerializeField] private int bufferHeight = 360;

    // Limite de quadros guardados. Como a captura é limitada a ~33 quadros por segundo,
    // 75 quadros cobrem os 2 s de atraso máximo.
    private const int MaxFrames = 75;

    // Um quadro guardado: a imagem e o horário em que foi capturada
    private struct Frame
    {
        public RenderTexture rt;
        public float time;
    }

    // Queue = FILA: o primeiro que entra é o primeiro que sai (como a fila de um banco).
    //   Enqueue(x) coloca x no FIM da fila
    //   Dequeue()  tira e devolve o item do INÍCIO (o mais antigo)
    //   Peek()     só espia o item do início, sem tirar
    // Aqui ela guarda os quadros em ordem de captura: o mais antigo fica na frente,
    // exatamente o que precisa ser exibido primeiro quando o atraso passar.

    private WebCamTexture cam;                                   // a câmera do aparelho
    private readonly Queue<Frame> queue = new Queue<Frame>();    // fila de quadros esperando o atraso passar
    private readonly Queue<RenderTexture> pool = new Queue<RenderTexture>();   // "estoque" de imagens livres para reaproveitar
    private Frame current;       // quadro que está sendo exibido agora
    private bool hasCurrent;     // true depois que o primeiro quadro foi exibido
    private float ultimaCaptura; // horário da última captura (limita a ~33 quadros por segundo)

    // Roda uma vez, no início. É uma coroutine para poder esperar a permissão da câmera.
    private IEnumerator Start()
    {
        // Pede a permissão de câmera do Android, se ainda não foi concedida
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            Permission.RequestUserPermission(Permission.Camera);

        // Espera o usuário responder; no editor não espera
        while (Application.platform == RuntimePlatform.Android &&
               !Permission.HasUserAuthorizedPermission(Permission.Camera))
            yield return null;

        // Só abre a câmera depois da permissão
        cam = new WebCamTexture();
        cam.Play();
    }

    // Roda a cada quadro: captura, escolhe o quadro certo e exibe
    private void Update()
    {
        if (cam == null) return;   // câmera ainda não abriu

        // 1) CAPTURA: se a câmera trouxe imagem nova (e já passou ~0,03 s da última),
        //    copia para uma imagem do buffer e guarda com o horário
        if (cam.didUpdateThisFrame && Time.time - ultimaCaptura >= 0.03f)
        {
            ultimaCaptura = Time.time;
            RenderTexture rt = GetTexture();
            Graphics.Blit(cam, rt);   // copia (e reduz) a imagem da câmera para o buffer
            queue.Enqueue(new Frame { rt = rt, time = Time.time });   // entra no fim da fila

            // Segurança: se a fila passar do limite, descarta os quadros mais antigos
            while (queue.Count > MaxFrames)
                pool.Enqueue(queue.Dequeue().rt);   // tira o mais antigo da fila e devolve a imagem ao estoque
        }

        // 2) ESCOLHA DO QUADRO: pega o mais recente que já "venceu" o atraso,
        //    ou seja, capturado há pelo menos delaySeconds.
        //    Com delaySeconds = 0, o quadro recém-capturado já serve (vídeo ao vivo).
        
        float target = Time.time - delaySeconds;
        while (queue.Count > 0 && queue.Peek().time <= target)   // Peek: olha o mais antigo sem tirar
        {
            if (hasCurrent) pool.Enqueue(current.rt);   // o quadro anterior volta para reaproveitar
            current = queue.Dequeue();   // agora ele sai da fila e passa a ser o exibido
            hasCurrent = true;
        }

        // 3) EXIBIÇÃO: mostra o quadro escolhido (fica o mesmo até chegar outro)
        if (hasCurrent) display.texture = current.rt;
    }

    // Devolve uma imagem do buffer: reaproveita uma livre ou cria uma nova.
    // Reaproveitar evita criar e destruir imagens a todo momento.
    private RenderTexture GetTexture()
    {
        return pool.Count > 0
            ? pool.Dequeue()
            : new RenderTexture(bufferWidth, bufferHeight, 0);
    }

    // Ao destruir o objeto (fim do app): fecha a câmera e libera a memória das imagens
    private void OnDestroy()
    {
        if (cam != null) cam.Stop();
        foreach (var f in queue) f.rt.Release();
        foreach (var rt in pool) rt.Release();
        if (hasCurrent) current.rt.Release();
    }
}