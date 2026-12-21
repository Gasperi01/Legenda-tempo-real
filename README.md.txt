# ARLegenda
Legenda em tempo real em português, em VR (Cardboard), em Android.

## Requisitos
- Unity 2022.3
- Plugin Google Cardboard XR
- Chave da API Google Speech-to-Text 
- Internet

Opções do menu
*Reconhecimento:
    - Google (online, maior acerto) (padrão)
    - Vosk (offline, menor acerto)
Vídeo:
    - Com delay (aproxima o vídeo da legenda do google)(padrão)
    - Ao vivo (recomendado quando utilizar Vosk)

Configurar a chave da API

A chave não vai para o repositório. Depois de clonar o projeto:

1.Crie o arquivo Assets/secrets/Resources/google_api_key.txt.
2.Cole nele somente a chave e salve.

## Como rodar
1. Abra o projeto na Unity.
2. Configure a chave.
3. Gere o APK e instale no seu Android.
4.Permita o uso da câmera e do microfone 
5.Escolha as opções e toque em Iniciar.
6.Para voltar ao menu, use o botão de fechar do Cardboard.

## Scripts principais
- GoogleSpeechManager	Reconhecimento online (Google)
- VoskManager	reconhecimento offline (vosk)
- LegendaController: mostra a legenda
- LegendaFollowCamera	Mantém a legenda à frente do olhar
- ControleApp: menu e modo VR
- CameraAoVivo	exibe a câmera ao vivo
- DelayedWebcam	exibe a câmera com atraso


## Próximos passos
- Proteger a chave de API
