using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Reconhecimento de fala ONLINE com o Google Speech-to-Text (alternativa ao VoskManager).
/// Fluxo: abre o microfone -> detecta fala pelo volume -> envia trechos de áudio ao Google
/// -> manda a resposta para o LegendaController.
/// É ligado e desligado pelo ControleApp conforme a opção escolhida no menu.
/// </summary>
public class GoogleSpeechManager : MonoBehaviour
{
    // Chave lida do arquivo Resources/google_api_key (fora do Git). Não aparece no Inspector.
    string apiKey;

    [Header("Sensibilidade")]
    public float limiteVolume = 0.001f;   // volume mínimo para considerar que há fala (menor = mais sensível)

    public LegendaController legenda;     // onde a legenda é exibida 
    AudioClip clip;                // gravação circular do microfone (10 s)
    string device;                 // nome do microfone usado
    int sampleWindow = 16000;      // quantas amostras do final do clipe serão enviadas (muda a cada envio)

    float tempoSemSom = 0f;        // há quanto tempo está em silêncio
    float tempoFalando = 0f;       // tempo de fala acumulado desde o último envio parcial
    bool enviando = false;         // true enquanto um envio ao Google está em andamento
    bool emFala;                   // true entre o início e o fim de uma frase
    float inicioFala;              // horário em que a frase atual começou
    bool envioFinalPendente;       // true quando falta enviar a frase inteira ao fim da fala

    // Chamado sempre que o ControleApp liga este componente
    void OnEnable()
    {
        // Lê a chave do arquivo Assets/secrets/Resources/google_api_key.txt
        TextAsset arquivo = Resources.Load<TextAsset>("google_api_key");
        apiKey = arquivo != null ? arquivo.text.Trim() : "";

        // Sem chave não há reconhecimento: desliga o componente e avisa no Console
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            Debug.LogError("GoogleSpeechManager: arquivo google_api_key não encontrado ou vazio.", this);
            enabled = false;
            return;
        }

        // Reinicia o estado, para uma nova sessão não herdar valores da anterior
        enviando = false;
        tempoFalando = 0f;
        tempoSemSom = 0f;
        emFala = false;
        envioFinalPendente = false;

        // Liga o microfone: clipe circular de 10 s, 16 kHz
        if (Microphone.devices.Length > 0)
        {
            device = Microphone.devices[0];
            clip = Microphone.Start(device, true, 10, 16000);
        }
    }

    // Chamado sempre que o ControleApp desliga este componente
    void OnDisable()
    {
        StopAllCoroutines();   // cancela envios em andamento
        enviando = false;

        if (!string.IsNullOrEmpty(device) && Microphone.IsRecording(device))
            Microphone.End(device);   // fecha o microfone

        if (legenda != null)
            legenda.AtualizarLegenda("", true);   // limpa a legenda da tela
    }

    // Pega do clipe as últimas "sampleWindow" amostras (o trecho que será enviado)
    float[] GetLastSamples()
    {
        int micPosition = Microphone.GetPosition(device);   // posição atual de gravação
        if (micPosition <= 0 || clip == null) return null;

        // Início do trecho; o módulo trata o clipe circular (quando volta ao começo)
        int inicio = (micPosition - sampleWindow + clip.samples) % clip.samples;

        float[] samples = new float[sampleWindow];
        clip.GetData(samples, inicio);
        return samples;
    }

    // Mede o volume dos últimos 4096 pontos (cerca de 0,26 s): média do valor absoluto
    float GetVolume()
    {
        int sampleWindow = 4096;   // local; não é o campo sampleWindow da classe
        int micPosition = Microphone.GetPosition(device) - sampleWindow;

        // Logo após o clipe reiniciar (a cada 10 s) ainda não há 4096 amostras: devolve 0
        if (micPosition < 0) return 0;

        float[] waveData = new float[sampleWindow];
        clip.GetData(waveData, micPosition);

        float total = 0;
        for (int i = 0; i < sampleWindow; i++)
            total += Mathf.Abs(waveData[i]);

        return total / sampleWindow;
    }

    // Converte estéreo em mono (média dos dois canais); só é usado se o microfone for estéreo
    float[] ConvertToMono(float[] stereoSamples)
    {
        float[] mono = new float[stereoSamples.Length / 2];
        for (int i = 0; i < mono.Length; i++)
            mono[i] = (stereoSamples[i * 2] + stereoSamples[i * 2 + 1]) / 2f;

        return mono;
    }

    // Monta o pedido, envia o áudio ao Google e entrega a resposta à legenda
    IEnumerator EnviarAudioGoogle()
    {
        // Tamanho do trecho: do início da fala até agora, mais 0,5 s de folga (entre 0,5 s e 5 s)
        float segundos = Time.time - inicioFala + 0.5f;
        sampleWindow = Mathf.Clamp((int)(segundos * 16000), 8000, 16000 * 5);
        enviando = true;   // impede um novo envio enquanto este não terminar

        float[] samples = GetLastSamples();
        if (samples == null)
        {
            enviando = false;
            yield break;
        }

        if (clip.channels == 2)
            samples = ConvertToMono(samples);

        // Converte o áudio (float de -1 a 1) para PCM de 16 bits, o formato LINEAR16 do Google
        short[] pcm = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
            pcm[i] = (short)(samples[i] * short.MaxValue);

        // Transforma em bytes e depois em texto Base64, para caber no JSON
        byte[] bytes = new byte[pcm.Length * 2];
        System.Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
        string base64Audio = System.Convert.ToBase64String(bytes);

        // Corpo do pedido: configuração do áudio (formato, taxa, idioma) e o áudio em si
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

        // Endereço da API, com a chave na própria URL
        string url = "https://speech.googleapis.com/v1/speech:recognize?key=" + apiKey;

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();   // espera a resposta sem travar o app

        if (request.result != UnityWebRequest.Result.Success)
        {
            // Mostra o motivo do erro; não imprime a chave, só o tamanho dela
            Debug.LogError($"{request.error} | chave: {apiKey.Length} caracteres | {request.downloadHandler.text}", this);
        }
        else
        {
            string resposta = request.downloadHandler.text;

            // Só atualiza a legenda se o Google reconheceu algum texto.
            // O LegendaController extrai o campo "transcript" do JSON.
            if (resposta.Contains("\"transcript\""))
            {
                Debug.Log("Resposta do Google: " + resposta);
                legenda.AtualizarLegenda(resposta, false);
            }
        }

        request.Dispose();   // libera a requisição (evita acumular memória)
        enviando = false;    // libera o próximo envio
    }

    // Roda a cada quadro: detecta fala e decide quando enviar
    void Update()
    {
        float volume = GetVolume();

        if (volume > limiteVolume)
        {
            // HÁ FALA
            if (!emFala) { emFala = true; inicioFala = Time.time; }   // marca o início da frase
            envioFinalPendente = true;   // ao silenciar, ainda falta o envio com a frase inteira
            tempoFalando += Time.deltaTime;
            tempoSemSom = 0f;

            // Envio parcial: a cada 0,5 s de fala, para a legenda aparecer enquanto se fala
            if (tempoFalando > 0.5f && !enviando)
            {
                StartCoroutine(EnviarAudioGoogle());
                tempoFalando = 0f;
            }
        }
        else
        {
            // SILÊNCIO
            tempoSemSom += Time.deltaTime;

            // Fim da fala (0,4 s de silêncio): um último envio com a frase inteira,
            // para o final da frase ser reconhecido
            if (envioFinalPendente && tempoSemSom > 0.4f && !enviando)
            {
                StartCoroutine(EnviarAudioGoogle());
                envioFinalPendente = false;
            }

            // Só depois do envio final a frase é dada como encerrada
            if (tempoSemSom > 0.5f && !envioFinalPendente)
            {
                tempoFalando = 0f;
                emFala = false;
            }
        }
    }
}