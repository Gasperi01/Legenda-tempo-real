# ARLegenda
Legenda em tempo real em português, em VR (Cardboard), em Android.

## Requisitos
- Unity 2022.3
- Plugin Google Cardboard XR
- Chave da API Google Speech-to-Text e internet

## Como rodar
1. Abra o projeto na Unity.
2. Preencha a chave no campo Api Key do AudioManager.
3. Gere o APK e instale no seu Android.

## Scripts principais
- AudioManager: capta o áudio e envia ao Google
- LegendaController: mostra a legenda
- ControleApp: menu e modo VR

## Próximos passos
- Proteger a chave de API
- Menu com Google (online) ou Vosk (offline)
- Opção com ou sem delay