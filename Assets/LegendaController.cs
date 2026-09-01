using UnityEngine;
using TMPro;


public class LegendaController : MonoBehaviour
{
    //public TMP_Text textoUI;
    public TextMeshProUGUI textoUI;

    void Start()
    {
        AtualizarLegenda("Sistema iniciado...", false);
    }
    public void AtualizarLegenda(string texto, bool parcial)
    {
        
        if (parcial)
    {
        textoUI.color = new Color(1f, 1f, 0f, 0.6f); // 🟡 partial
    }
    else
    {
        textoUI.color = Color.white; // ⚪ final
    }

     textoUI.text = texto;
   
    }
    
}
   

