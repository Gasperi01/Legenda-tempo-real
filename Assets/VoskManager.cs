using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Vosk;

public class VoskManager : MonoBehaviour
{
    public LegendaController legenda;

    Model model;
    VoskRecognizer recognizer;
    AudioClip clip;
    string device;
    int ultimaPosicao;
    Task<string> tarefa;
    string ultimoTexto = "";

    void OnEnable()
    {
        ultimoTexto = "";
        StartCoroutine(Preparar());
    }

    IEnumerator Preparar()
    {
        string destino = Path.Combine(Application.persistentDataPath, "vosk-model");

        // 1) primeira execução: copia o modelo de dentro do APK e extrai
        if (!Directory.Exists(Path.Combine(destino, "am")))
        {
            legenda.AtualizarLegenda("Preparando modelo offline...", false);

            string origem = Path.Combine(Application.streamingAssetsPath, "vosk-model.zip");
            if (!origem.Contains("://")) origem = "file://" + origem;
            string zip = Path.Combine(Application.persistentDataPath, "vosk-model.zip");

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

            Task extrair = Task.Run(() =>
            {
                if (Directory.Exists(destino)) Directory.Delete(destino, true);
                ZipFile.ExtractToDirectory(zip, destino);
                File.Delete(zip);
            });
            while (!extrair.IsCompleted) yield return null;
            if (extrair.IsFaulted)
            {
                Debug.LogException(extrair.Exception, this);
                enabled = false;
                yield break;
            }
        }

        // 2) carrega o modelo fora da thread principal (demora alguns segundos)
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
            recognizer = new VoskRecognizer(model, 16000f);
        }

        // 3) liga o microfone
        ultimaPosicao = 0;
        if (Microphone.devices.Length > 0)
        {
            device = Microphone.devices[0];
            clip = Microphone.Start(device, true, 10, 16000);
        }
        legenda.AtualizarLegenda("", true);
    }

    void Update()
    {
        if (clip == null) return;
        if (tarefa != null && !tarefa.IsCompleted) return;   // o áudio espera no clipe

        if (tarefa != null)
        {
            if (tarefa.IsFaulted) Debug.LogException(tarefa.Exception, this);
            else Mostrar(tarefa.Result);
            tarefa = null;
        }

        int posicao = Microphone.GetPosition(device);
        int novas = (posicao - ultimaPosicao + clip.samples) % clip.samples;
        if (novas < 3200) return;   // junta pelo menos 0,2 s

        float[] amostras = new float[novas];
        clip.GetData(amostras, ultimaPosicao);
        ultimaPosicao = posicao;

        byte[] bytes = ParaPcm16(amostras);
        tarefa = Task.Run(() => recognizer.AcceptWaveform(bytes, bytes.Length)
            ? recognizer.Result()
            : recognizer.PartialResult());
    }

    void Mostrar(string json)
    {
        Match m = Regex.Match(json, "\"(?:text|partial)\"\\s*:\\s*\"(.*?)\"");
        string texto = m.Success ? m.Groups[1].Value : "";

        if (string.IsNullOrWhiteSpace(texto) || texto == ultimoTexto) return;

        ultimoTexto = texto;
        legenda.AtualizarLegenda(texto, false);
    }

    static byte[] ParaPcm16(float[] amostras)
    {
        byte[] bytes = new byte[amostras.Length * 2];
        for (int i = 0; i < amostras.Length; i++)
        {
            short v = (short)(Mathf.Clamp(amostras[i], -1f, 1f) * short.MaxValue);
            bytes[i * 2] = (byte)(v & 0xff);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xff);
        }
        return bytes;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (tarefa != null)
        {
            try { tarefa.Wait(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
            tarefa = null;
        }
        if (recognizer != null) recognizer.Reset();
        if (clip != null) Microphone.End(device);
        clip = null;
        if (legenda != null) legenda.AtualizarLegenda("", true);
    }

    void OnDestroy()
    {
        recognizer?.Dispose();
        model?.Dispose();
    }
}