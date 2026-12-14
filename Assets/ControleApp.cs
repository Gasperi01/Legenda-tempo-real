using System.Collections;
using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.XR.Management;

public class ControleApp : MonoBehaviour
{
    public GameObject painel;
    public GameObject botaoParar;
    public AudioManager audioManager;
    bool vrAtivo;

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        MostrarMenu();
    }

    public void Iniciar()
    {
        //sconde o painel, inicializa o plugin Cardboard (fora do editor) e liga o AudioManager.
        StartCoroutine(IniciarVR());
    }

    IEnumerator IniciarVR()
    {
        // impede a tela de apagar, mostra o painel e mantém o áudio desligado.
        painel.SetActive(false);

        if (!Application.isEditor)
        {
            var xr = XRGeneralSettings.Instance.Manager;
            yield return xr.InitializeLoader();
            if (xr.activeLoader == null)
            {
                Debug.LogError("Falha ao iniciar o VR");
                MostrarMenu();
                yield break;
            }
            xr.StartSubsystems();
            vrAtivo = true;
            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
        }

        audioManager.enabled = true;
    }

    void Update()
    {
        if (!vrAtivo) return;

        if (Api.IsCloseButtonPressed) { Parar(); return; }
        if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
        Api.UpdateScreenParams();
    }

    public void Parar()
    {
        //encerra o VR, restaura a câmera e volta ao menu.
        if (vrAtivo)
        {
            var xr = XRGeneralSettings.Instance.Manager;
            xr.StopSubsystems();
            xr.DeinitializeLoader();
            vrAtivo = false;
            UnityEngine.Camera.main.ResetAspect();
            UnityEngine.Camera.main.fieldOfView = 60f;
        }
        MostrarMenu();
    }

    void MostrarMenu()
    {
        painel.SetActive(true);
        if (botaoParar != null) botaoParar.SetActive(false);
        audioManager.enabled = false;
    }

    public void Sair()
    {
        //fecha o app
        Application.Quit();
    }
}