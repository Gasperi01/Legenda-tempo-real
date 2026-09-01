using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using Vosk;

public class VoskManager : MonoBehaviour
{
    bool temNovoTexto = false;
    bool processando = false;
    string textoCompleto = "";
    string textoParcial = "";
    string ultimoTexto = "";
    float tempoUltimaFala = 0f;    
    
    Model model;
    VoskRecognizer recognizer;

    public LegendaController legenda;    
    void Start()
    {
        Debug.Log("Iniciando Vosk...");

    string modelPath = Path.Combine(Application.streamingAssetsPath, "vosk-model");

    model = new Model(modelPath);

    //Debug.Log("Modelo carregado!");

    recognizer = new VoskRecognizer(model, 16000.0f);

   // Debug.Log("Recognizer criado!");
    }


    public void ProcessAudio(float[] samples)
    {
        if (samples == null || samples.Length == 0)
        return;

        if (processando) return; 

        processando = true;

        
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
        byte[] bytes = ConvertTo16Bit(samples);

        if (recognizer.AcceptWaveform(bytes, bytes.Length))
        {
            string result = LimparTexto(recognizer.Result());
            result = RemoverRepeticoes(result);

            if (!string.IsNullOrWhiteSpace(result) && result.Length > 2)
            {
                
                textoCompleto = LimitarLinha(result, 50);// 👈 substitui (não acumula)
                textoParcial = "";
                temNovoTexto = true;
            }
        }
        else
        {
            string partial = LimparTexto(recognizer.PartialResult());
            partial = RemoverRepeticoes(partial);

            if (!string.IsNullOrWhiteSpace(partial) && partial.Length > 2)
            {
                if (textoParcial.Length > 0 && partial.Length < textoParcial.Length)
                    return;
                                            
                textoParcial = partial;
                temNovoTexto = true;
                    }
                }
            }
                catch (System.Exception e)
                {
                    Debug.LogError("Erro no Vosk: " + e.Message);
                }
                finally
                {
                     processando = false; 
         }
    });
    }



    string LimparTexto(string json)
    {
        // remove {"text": "..."}
        int start = json.IndexOf(":") + 2;
        int end = json.Length - 2;

        if (start > 0 && end > start)
            return json.Substring(start, end - start);

        return "";
    }

    byte[] ConvertTo16Bit(float[] samples)
    {
    int rescaleFactor = 32767;

    byte[] byteData = new byte[samples.Length * 2];

    for (int i = 0; i < samples.Length; i++)
    {
        float clamped = Mathf.Clamp(samples[i], -1f, 1f);
        short value = (short)(clamped * rescaleFactor);

        byteData[i * 2] = (byte)(value & 0x00ff);
        byteData[i * 2 + 1] = (byte)((value & 0xff00) >> 8);
    }

    return byteData;
    }

    string LimitarLinha(string texto, int max = 40)
    {
        if (texto.Length > max)
            return texto.Substring(texto.Length - max);

        return texto;
    }

    string RemoverRepeticoes(string texto)
{
    string[] palavras = texto.Split(' ');

    List<string> resultado = new List<string>();

    string ultima = "";

    foreach (string palavra in palavras)
    {
        if (palavra != ultima)
        {
            resultado.Add(palavra);
            ultima = palavra;
        }
    }

    return string.Join(" ", resultado);
}


    // Update is called once per frame
    void Update()
    {
        Debug.Log("Atualizando legenda: " + (textoCompleto + textoParcial));
        if (temNovoTexto && legenda != null)
    {
        string textoFinal = !string.IsNullOrWhiteSpace(textoParcial)
            ? textoParcial
            : textoCompleto;

        if (string.IsNullOrWhiteSpace(textoFinal))
            return;
        
        bool ehParcial = !string.IsNullOrWhiteSpace(textoParcial);

            if ( textoFinal == ultimoTexto)
            return;

            ultimoTexto = textoFinal ;

             if (!ehParcial)
            textoParcial = "";        

        legenda.AtualizarLegenda(textoFinal, ehParcial);
        
        tempoUltimaFala = Time.time; // 👈 marca o tempo

        temNovoTexto = false;
    }
    }

}
