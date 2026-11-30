# Urso Polar com Coca-Cola em Realidade Aumentada

Projeto de Realidade Aumentada feito no **Unity 6 (6000.3.24f1)** a partir do template **AR Mobile** (AR Foundation + XR Interaction Toolkit).

Um urso polar animado, segurando uma garrafa de Coca-Cola, aparece no chão pela câmera do celular. Dá para posicionar, mover, girar, aumentar/diminuir e apagar o urso.

## Download do app (Android)

O instalador está em **[`APK/UrsoPolar.apk`](APK/UrsoPolar.apk)**.

1. Baixe o `.apk` no celular Android.
2. Abra o arquivo e toque em **Instalar** (permita instalar de fonte desconhecida se o celular pedir).
3. O celular precisa ser compatível com **ARCore** (Google Play Services for AR).

## Como usar

| Ação | Gesto |
|---|---|
| Colocar o urso | Aponte para o chão e toque nele |
| Mover | Arraste com 1 dedo |
| Girar | Gire com 2 dedos |
| Aumentar / diminuir | Pinça com 2 dedos |
| Apagar | Selecione o urso e toque na lixeira |

## Como funciona

- `Assets/UrsoPolar/Modelos/`: modelos 3D (urso `.glb` e garrafa `.gltf`), importados com o pacote **glTFast**.
- `Assets/UrsoPolar/Editor/UrsoPolarGerador.cs`: script de editor que monta o prefab `UrsoPolar`. Ele:
  - reaproveita o objeto interativo do template (XR Grab Interactable + AR Transformer), que dá o mover/girar/escalar;
  - coloca o modelo do urso com a animação em loop;
  - prende a garrafa na boca do urso;
  - configura o `ObjectSpawner` da cena para criar o urso ao tocar no chão.
  - Pode ser refeito pelo menu **Urso Polar → Gerar Urso e Configurar Cena**.
- Cena principal: `Assets/Scenes/SampleScene.unity`.

## Abrir o projeto

1. Instale o **Unity 6000.3.24f1** com o módulo **Android Build Support**.
2. Abra esta pasta pelo Unity Hub.
3. Abra `Assets/Scenes/SampleScene.unity` e aperte Play (usa o simulador de RA do XR Interaction Toolkit).

## Créditos

- **Garrafa de Coca-Cola**: "Coca Cola Bottle" por MemoRorschach,
  <https://sketchfab.com/3d-models/coca-cola-bottle-34075fedb0ef40d9a172231134849914>, licença
  [CC-BY-4.0](http://creativecommons.org/licenses/by/4.0/).
- **Urso polar**: modelo `PolarBear.glb` (veja `Assets/UrsoPolar/CREDITOS.txt`).
- Template **AR Mobile** da Unity Technologies.
