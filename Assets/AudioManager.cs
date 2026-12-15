using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AudioManager : MonoBehaviour
{
    [Header("Google API")]
    string apiKey;               

    [Header("Sensibilidade")]
public float limiteVolume = 0.001f;   // menor = mais sensível

    AudioClip clip;
    string device;
    int sampleWindow = 16000;
    public LegendaController legenda;
    //public VoskManager voskManager;
    float tempoSemSom = 0f;
    bool enviando = false;
    float tempoFalando = 0f;
    bool emFala;
    float inicioFala;
    bool envioFinalPendente;
    
    void OnEnable(){
    TextAsset arquivo = Resources.Load<TextAsset>("google_api_key");
    apiKey = arquivo != null ? arquivo.text.Trim() : "";

    if (string.IsNullOrWhiteSpace(apiKey))
    {
        Debug.LogError("AudioManager: arquivo google_api_key não encontrado ou vazio.", this);
        enabled = false;
        return;
    }
    
    // reinicia o estado
    enviando = false;
    tempoFalando = 0f;
    tempoSemSom = 0f;
    emFala = false;
    envioFinalPendente = false;

    if (Microphone.devices.Length > 0)
    {
        device = Microphone.devices[0];
        clip = Microphone.Start(device, true, 10, 16000);
    }
}

void OnDisable()
{
    StopAllCoroutines();   // cancela envios em andamento
    enviando = false;

    if (!string.IsNullOrEmpty(device) && Microphone.IsRecording(device))
        Microphone.End(device);

    if (legenda != null)
        legenda.AtualizarLegenda("", true);   // limpa a legenda da tela
}
    

    float[] GetLastSamples()
{
    int micPosition = Microphone.GetPosition(device);
    if (micPosition <= 0 || clip == null) return null;

    int inicio = (micPosition - sampleWindow + clip.samples) % clip.samples;

    float[] samples = new float[sampleWindow];
    clip.GetData(samples, inicio);
    return samples;
}
    float GetVolume()
    {
        int sampleWindow = 4096;
        int micPosition = Microphone.GetPosition(device) - sampleWindow;
        if (micPosition < 0) return 0;

        float[] waveData = new float[sampleWindow];
        clip.GetData(waveData, micPosition);

        float total = 0;
        for (int i = 0; i < sampleWindow; i++)
            total += Mathf.Abs(waveData[i]);

        return total / sampleWindow;
    }

    float[] ConvertToMono(float[] stereoSamples)
    {
        float[] mono = new float[stereoSamples.Length / 2];
        for (int i = 0; i < mono.Length; i++)
            mono[i] = (stereoSamples[i * 2] + stereoSamples[i * 2 + 1]) / 2f;

        return mono;
    }
    IEnumerator EnviarAudioGoogle(){
    // janela cresce com a fala: mínimo 0,5 s, máximo 5 s
    float segundos = Time.time - inicioFala + 0.5f;
    sampleWindow = Mathf.Clamp((int)(segundos * 16000), 8000, 16000 * 5);    enviando = true;

    float[] samples = GetLastSamples();

    if (samples == null)
    {
        enviando = false;
        yield break;
    }

    if (clip.channels == 2)
        samples = ConvertToMono(samples);

    short[] pcm = new short[samples.Length];

    for (int i = 0; i < samples.Length; i++)
        pcm[i] = (short)(samples[i] * short.MaxValue);

    byte[] bytes = new byte[pcm.Length * 2];
    System.Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);

    string base64Audio = System.Convert.ToBase64String(bytes);

    string json = @"{
    ""config"": {
        ""encoding"": ""LINEAR16"",
        ""sampleRateHertz"": 16000,
        ""languageCode"": ""pt-BR""
    },
    ""audio"": {
        ""content"": """ + base64Audio + @"""
    }
}";

string url = "https://speech.googleapis.com/v1/speech:recognize?key=" + apiKey;


UnityWebRequest request = new UnityWebRequest(url, "POST");

byte[] body = System.Text.Encoding.UTF8.GetBytes(json);

request.uploadHandler = new UploadHandlerRaw(body);
request.downloadHandler = new DownloadHandlerBuffer();
request.SetRequestHeader("Content-Type", "application/json");

yield return request.SendWebRequest();

if (request.result != UnityWebRequest.Result.Success)
{
Debug.LogError($"{request.error} | chave: {apiKey.Length} caracteres | {request.downloadHandler.text}", this);}
else
{
    string resposta = request.downloadHandler.text;{

            if (resposta.Contains("\"transcript\""))
            {
                Debug.Log("Resposta do Google: " + resposta);
                legenda.AtualizarLegenda(resposta, false);
            }
    }
        }

        request.Dispose();   // MUDOU: libera a requisição (evita acumular memória)
        enviando = false;

    
}
    void Update()
{
    float volume = GetVolume();

    if (volume > limiteVolume)
    {
        if (!emFala) { emFala = true; inicioFala = Time.time; }
        envioFinalPendente = true;
        tempoFalando += Time.deltaTime;
        tempoSemSom = 0f;

        if (tempoFalando > 0.5f && !enviando)
        {
            StartCoroutine(EnviarAudioGoogle());
            tempoFalando = 0f;
        }
    }
    else
    {
        tempoSemSom += Time.deltaTime;

        // fim da fala: um último envio com a frase inteira
        if (envioFinalPendente && tempoSemSom > 0.4f && !enviando)
        {
            StartCoroutine(EnviarAudioGoogle());
            envioFinalPendente = false;
        }

        if (tempoSemSom > 0.5f && !envioFinalPendente)
        {
            tempoFalando = 0f;
            emFala = false;
        }
    }
}
            

}

