# ARLegenda
Legenda em tempo real em português, em VR (Cardboard), em Android.

## Requisitos
- Unity 2022.3
- Plugin Google Cardboard XR
- Chave da API Google Speech-to-Text 
- Internet

Configurar a chave da API

A chave não vai para o repositório. Depois de clonar o projeto:

1.Crie o arquivo Assets/secrets/Resources/google_api_key.txt.
2.Cole nele somente a chave e salve.

## Como rodar
1. Abra o projeto na Unity.
2. Configure a chave.
3. Gere o APK e instale no seu Android.
4.Permita o uso da câmera e do microfone e toque em Iniciar.

## Scripts principais
- AudioManager: capta o áudio e envia ao Google
- LegendaController: mostra a legenda
- ControleApp: menu e modo VR
-CameraAoVivo	exibe a câmera ao vivo
-DelayedWebcam	exibe a câmera com atraso
-VoskManager	reconhecimento offline (desabilitado)

## Próximos passos
- Proteger a chave de API
- Menu com Google (online) ou Vosk (offline)
- Opção com ou sem delay