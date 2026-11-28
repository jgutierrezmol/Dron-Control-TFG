# Dron-Control-TFG

## Com executar la versió compilada (Release / Executable)
Per provar directament l'estat actual del joc sense necessitat d'instal·lar Unity:
1. Aneu a la secció **[Releases](../../releases)** d'aquest repositori (a la columna dreta).
2. Descarregueu el fitxer `.zip` corresponent al lliurament (ex. `DronControl_PAC2_Windows.zip`).
3. Descomprimiu **tot el contingut** del fitxer `.zip` en una carpeta local.
4. Executeu el fitxer `.exe` principal.

#Com provar el joc en Unity
- La versió del editor ha sigut **Unity 2021.3.4f1**.
- Obrir l'escena `Assets/Scenes/MainTitle.unity` i premeu Play. L'escena de la partida és `Assets/Scenes/Game.unity`.

### Controls
- Al menú inicial: **Jugar** entra a la partida i **Sortir** tanca l'aplicació.
- Clic esquerre en un centre de producció: comença una ruta. Els clics següents afegeixen punts. Un clic en una estació de recàrrega afegeix una parada de recàrrega, i un clic en una ciutat confirma la ruta.
- Clic dret: desfa l'últim punt de la ruta que s'està dibuixant.
- **Supr**: esborra la ruta seleccionada.
- **Espai**: pausa o reprèn.
- **1**, **2** i **3**: velocitat lenta, normal i ràpida.
