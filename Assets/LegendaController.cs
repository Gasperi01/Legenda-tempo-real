using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;

public class LegendaController : MonoBehaviour
{
    //public TMP_Text textoUI;
    public TMP_Text legendaText;
    public float tempoParaLimpar = 4f;

    private Coroutine rotinaLimpar;
    void Start()
    {
        AtualizarLegenda("Sistema iniciado...", false);
    }
    public void AtualizarLegenda(string texto, bool limpar)
{
    if (rotinaLimpar != null) StopCoroutine(rotinaLimpar);

    if (limpar)
    {
        legendaText.text = "";
        return;
    }

    string frase = ExtrairTranscript(texto);

    int max = 130;
    if (frase.Length > max)
    {
        int corte = frase.IndexOf(' ', frase.Length - max);
        if (corte >= 0) frase = frase.Substring(corte + 1);
    }

    legendaText.text = frase;
    rotinaLimpar = StartCoroutine(LimparDepoisDeUmTempo());
}
    private string ExtrairTranscript(string texto)
    {
        // procura "transcript": "..." no JSON e captura só o texto entre as aspas
    var m = Regex.Match(texto, "\"transcript\"\\s*:\\s*\"(.*?)\"");
         return m.Success ? m.Groups[1].Value : texto;
    }
     private IEnumerator LimparDepoisDeUmTempo()
    {
        yield return new WaitForSeconds(tempoParaLimpar);
        legendaText.text = "";
    }

}
   

