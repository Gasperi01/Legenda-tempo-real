
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class AudioManager : MonoBehaviour
{
    AudioClip clip;
    string device;
    int sampleWindow = 32000;
    public LegendaController legenda;
    public VoskManager voskManager;
    float tempoSemSom = 0f;
    bool enviando = false;
    float tempoFalando = 0f;
    
    void Start()
    {
        if (Microphone.devices.Length > 0)
        {
            device = Microphone.devices[0];
            clip = Microphone.Start(device, true, 10, 16000);
            Debug.Log("Microfone iniciado: " + device);
            Debug.Log("Canais do áudio: " + clip.channels); 
        }
        
    }

    float[] GetLastSamples()
    {
        int micPosition = Microphone.GetPosition(device);

        if (micPosition <= 0 || clip == null)
            return null;

        int startPosition = micPosition - sampleWindow;

        if (startPosition < 0)
        {
            startPosition = 0;
        }

        float[] samples = new float[sampleWindow];
        clip.GetData(samples, startPosition);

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
        {
            total += Mathf.Abs(waveData[i]);
        }

        return total / sampleWindow;
    }

    float[] ConvertToMono(float[] stereoSamples)
    {
        float[] mono = new float[stereoSamples.Length / 2];

        for (int i = 0; i < mono.Length; i++)
        {
            mono[i] = (stereoSamples[i * 2] + stereoSamples[i * 2 + 1]) / 2f;
        }

        return mono;
    }
IEnumerator EnviarAudioGoogle()
{
    enviando = true;

    float[] samples = GetLastSamples();

    if (samples == null)
    {
        Debug.Log("Samples nulos, esperando mais áudio...");
        enviando = false;
        yield break;
    }

    if (clip.channels == 2)
        samples = ConvertToMono(samples);

    short[] pcm = new short[samples.Length];

    for (int i = 0; i < samples.Length; i++)
    {
        pcm[i] = (short)(samples[i] * short.MaxValue);
    }

    byte[] bytes = new byte[pcm.Length * 2];
    System.Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);

    string base64Audio = System.Convert.ToBase64String(bytes);

    Debug.Log("Áudio pronto para envio");

    // aqui vamos encaixar o código GoogleSpeech que já funcionou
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

string url = "https://speech.googleapis.com/v1/speech:recognize?key= AIzaSyAwxIcQO7xKMHp3ipaOgJRzo_5F5GHSLnQ";


UnityWebRequest request = new UnityWebRequest(url, "POST");

byte[] body = System.Text.Encoding.UTF8.GetBytes(json);

request.uploadHandler = new UploadHandlerRaw(body);
request.downloadHandler = new DownloadHandlerBuffer();
request.SetRequestHeader("Content-Type", "application/json");

yield return request.SendWebRequest();

if (request.result != UnityWebRequest.Result.Success)
{
    Debug.LogError(request.error);
}
else
{
    string resposta = request.downloadHandler.text;

int inicio = resposta.IndexOf("\"transcript\":");

if (inicio >= 0)
{
    string texto = resposta.Substring(inicio);
    //.Split('"')[3];

    Debug.Log("Legenda limpa" + texto);
    legenda.AtualizarLegenda(texto, false);
}

}
  
    enviando = false;
    
}


    //float tempo = 0f;
    //float intervalo = 0.2f;

        void Update()
        {
           
           float volume = GetVolume();
          // Debug.Log("Volume: " + volume);

            //   voskManager.ProcessAudio(samples);
            
            if (volume > 0.005f)
            {
               
                tempoFalando += Time.deltaTime;
                tempoSemSom = 0f;
                //Debug.Log("Falando - tempo: " + tempoFalando);

                if (tempoFalando > 1f && !enviando)
                {
                   Debug.Log("Detectou fala, enviando...");
                    StartCoroutine(EnviarAudioGoogle());
                    tempoFalando = 0f;
                }
            }
            else
            {
            tempoSemSom += Time.deltaTime;

            if (tempoSemSom > 1f)
            {
                tempoFalando = 0f;
            }
            }

            }
            

}

