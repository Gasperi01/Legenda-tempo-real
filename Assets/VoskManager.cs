using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Vosk;


/// <summary>
/// Reconhecimento de fala OFFLINE com o Vosk (alternativa ao GoogleSpeechManager).
/// Fluxo: prepara o modelo -> abre o microfone -> lê o áudio aos poucos -> reconhece em outra thread -> manda o texto para o LegendaController.
/// É ligado e desligado pelo ControleApp conforme a opção escolhida no menu.
/// </summary>
public class VoskManager : MonoBehaviour
{
    // Onde a legenda é exibida (arraste no Inspector)
    public LegendaController legenda;

    [Header("Microfone")]
    public float ganho = 2f;   // 1 = sem mudança; maior = amplifica

    [Header("Legenda")]
    public float intervaloLegenda = 0.5f;   // tempo mínimo entre atualizações parciais
    float ultimaAtualizacao;

    Model model;                 // modelo de linguagem e acústico do Vosk (pesado, carregado uma vez)
    VoskRecognizer recognizer;   // o "ouvinte" que recebe o áudio e devolve texto
    AudioClip clip;              // gravação circular do microfone (10 s)
    string device;               // nome do microfone usado
    int ultimaPosicao;           // até onde do clipe o áudio já foi enviado ao Vosk
    Task<string> tarefa;         // reconhecimento em andamento (null = livre)
    string ultimoTexto = "";     // evita atualizar a legenda com o mesmo texto
    

    // Chamado sempre que o ControleApp liga este componente
    void OnEnable()
    {
        ultimoTexto = "";
        StartCoroutine(Preparar());   // coroutine porque a preparação espera arquivos e tarefas
    }

    // Prepara tudo em 3 etapas: modelo no aparelho, modelo na memória, microfone
    IEnumerator Preparar()
    {
        // Pasta fora do APK, onde o modelo extraído fica guardado no aparelho
        string destino = Path.Combine(Application.persistentDataPath, "vosk-model");

        // 1) Primeira execução: o Android não lê a pasta do modelo de dentro do APK,
        //    então copiamos o vosk-model.zip e extraímos. Nas próximas vezes isso é pulado.
        if (!Directory.Exists(Path.Combine(destino, "am")))   // "am" existe se já foi extraído
        {
            legenda.AtualizarLegenda("Preparando modelo offline...", false);

            string origem = Path.Combine(Application.streamingAssetsPath, "vosk-model.zip");
            if (!origem.Contains("://")) origem = "file://" + origem;   // no editor o caminho é de arquivo
            string zip = Path.Combine(Application.persistentDataPath, "vosk-model.zip");

            // Copia o zip direto para o disco (sem carregar tudo na memória)
            using (var req = UnityWebRequest.Get(origem))
            {
                req.downloadHandler = new DownloadHandlerFile(zip);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError("Vosk: não achei vosk-model.zip em StreamingAssets. " + req.error, this);
                    enabled = false;
                    yield break;
                }
            }

            // Extrai em outra thread para o app não travar; depois apaga o zip
            Task extrair = Task.Run(() =>
            {
                if (Directory.Exists(destino)) Directory.Delete(destino, true);
                ZipFile.ExtractToDirectory(zip, destino);
                File.Delete(zip);
            });
            while (!extrair.IsCompleted) yield return null;   // espera sem bloquear o app
            if (extrair.IsFaulted)
            {
                Debug.LogException(extrair.Exception, this);
                enabled = false;
                yield break;
            }
        }

        // 2) Carrega o modelo na memória (leva alguns segundos), também fora da thread principal.
        //    Só acontece uma vez: ao ligar de novo, o modelo já está carregado.
        if (model == null)
        {
            legenda.AtualizarLegenda("Carregando modelo offline...", false);
            Task<Model> carregar = Task.Run(() => new Model(destino));
            while (!carregar.IsCompleted) yield return null;
            if (carregar.IsFaulted)
            {
                Debug.LogException(carregar.Exception, this);
                enabled = false;
                yield break;
            }
            model = carregar.Result;
            recognizer = new VoskRecognizer(model, 16000f);   // 16 kHz, igual ao microfone
        }

        // 3) Liga o microfone: clipe circular de 10 s, 16 kHz
        ultimaPosicao = 0;
        if (Microphone.devices.Length > 0)
        {
            device = Microphone.devices[0];
            clip = Microphone.Start(device, true, 10, 16000);
        }
        legenda.AtualizarLegenda("", true);   // limpa os avisos de carregamento
    }

    void Update()
    {
        if (clip == null) return;   // microfone ainda não está pronto

        // Se o Vosk ainda está processando o trecho anterior, espera.
        // O áudio novo continua sendo gravado no clipe, então nada é perdido.
        if (tarefa != null && !tarefa.IsCompleted) return;

        // O trecho anterior terminou: pega o resultado e mostra na legenda
        if (tarefa != null)
        {
            if (tarefa.IsFaulted) Debug.LogException(tarefa.Exception, this);
            else Mostrar(tarefa.Result);
            tarefa = null;
        }

        // Quantas amostras novas chegaram desde o último envio.
        // O módulo cuida do clipe circular (quando a posição volta ao início).
        int posicao = Microphone.GetPosition(device);
        int novas = (posicao - ultimaPosicao + clip.samples) % clip.samples;
        if (novas < 3200) return;   // junta pelo menos 0,2 s (3200 amostras a 16 kHz)

        // Lê só o áudio novo do clipe
        float[] amostras = new float[novas];
        clip.GetData(amostras, ultimaPosicao);
        ultimaPosicao = posicao;

        // Envia ao Vosk em outra thread.
        // AcceptWaveform devolve true quando detecta fim de frase (resultado final);
        // caso contrário, devolve só o texto parcial do que está sendo dito.
        byte[] bytes = ParaPcm16(amostras);
        tarefa = Task.Run(() => recognizer.AcceptWaveform(bytes, bytes.Length)
            ? recognizer.Result()
            : recognizer.PartialResult());
    }

    // Extrai o texto do JSON do Vosk e atualiza a legenda
    void Mostrar(string json)
    {
        // O Vosk responde {"text": "..."} (final) ou {"partial": "..."} (parcial)
        Match m = Regex.Match(json, "\"(?:text|partial)\"\\s*:\\s*\"(.*?)\"");
        string texto = m.Success ? m.Groups[1].Value : "";

        // Ignora texto vazio e repetido, para a legenda não piscar
        if (string.IsNullOrWhiteSpace(texto) || texto == ultimoTexto) return;

        // resultado final aparece sempre; parcial respeita o intervalo
        bool final = json.Contains("\"text\"");
        if (!final && Time.time - ultimaAtualizacao < intervaloLegenda) return;

        ultimaAtualizacao = Time.time;
        ultimoTexto = texto;
        legenda.AtualizarLegenda(texto, false);   // false = não limpar a legenda
    }

    // Converte amostras (float de -1 a 1) para PCM de 16 bits, o formato que o Vosk espera
    byte[] ParaPcm16(float[] amostras)
{
    byte[] bytes = new byte[amostras.Length * 2];
    for (int i = 0; i < amostras.Length; i++)
    {
        short v = (short)(Mathf.Clamp(amostras[i] * ganho, -1f, 1f) * short.MaxValue);
        bytes[i * 2] = (byte)(v & 0xff);
        bytes[i * 2 + 1] = (byte)((v >> 8) & 0xff);
    }
    return bytes;
}

    // Chamado sempre que o ControleApp desliga este componente
    void OnDisable()
    {
        StopAllCoroutines();   // cancela a preparação, se ainda estiver em andamento

        // Espera o reconhecimento em curso terminar antes de mexer no recognizer
        if (tarefa != null)
        {
            try { tarefa.Wait(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
            tarefa = null;
        }

        if (recognizer != null) recognizer.Reset();   // descarta frase pela metade
        if (clip != null) Microphone.End(device);     // fecha o microfone
        clip = null;
        if (legenda != null) legenda.AtualizarLegenda("", true);   // limpa a legenda
    }

    // Chamado quando o objeto é destruído (fim do app): libera a memória nativa do Vosk
    void OnDestroy()
    {
        recognizer?.Dispose();
        model?.Dispose();
    }
}