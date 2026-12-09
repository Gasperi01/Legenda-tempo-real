using UnityEngine;

public class ControleApp : MonoBehaviour
{
    public GameObject painel;   // fundo + título + botão Iniciar
    public GameObject botaoParar;
    public AudioManager audioManager;

    void Start()
    {
        if (painel == null) Debug.LogError("ControleApp: campo Painel Inicial está vazio");
        if (botaoParar == null) Debug.LogError("ControleApp: campo Botao Parar está vazio");
        if (audioManager == null) Debug.LogError("ControleApp: campo Audio Manager está vazio");

        MostrarMenu();
    }

    public void Iniciar()
    {
        Debug.Log("Iniciar chamado");
        if (painel != null) painel.SetActive(false);
        if (botaoParar != null) botaoParar.SetActive(true);
        if (audioManager != null) audioManager.enabled = true;
    }

    public void Parar()
    {
        if (audioManager != null) audioManager.enabled = false;
        MostrarMenu();
    }

    void MostrarMenu()
    {
        if (painel != null) painel.SetActive(true);
        if (botaoParar != null) botaoParar.SetActive(false);
        if (audioManager != null) audioManager.enabled = false;
    }

    public void Sair()
    {
        Application.Quit();
    }
}