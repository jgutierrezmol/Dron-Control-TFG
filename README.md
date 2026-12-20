# Dron-Control-TFG

## Com executar la versió compilada (Release / Executable)
Per provar directament l'estat actual del joc sense necessitat d'instal·lar Unity:
1. Aneu a la secció **Releases** d'aquest repositori.
2. Descarregueu el fitxer `.zip` corresponent a l'últim lliurament.
3. Descomprimiu **tot el contingut** del fitxer `.zip` en una carpeta local.
4. Executeu el fitxer `Dron Control.exe`.

## Com provar el joc en Unity
- La versió de l'editor és **Unity 2021.3.4f1**.
- Obriu l'escena `Assets/Scenes/Splash.unity` i premeu Play. 
- Després dels splashes s'obre `Assets/Scenes/MainTitle.unity`. 
- L'escena de la partida és `Assets/Scenes/Game.unity`.

### Objectiu
- L'objectiu és que les diferents ciutats arribin a un determinat nivell i quantitat de recursos. És configurable per a cada mapa.

### Controls
- Al menú inicial: **Jugar** entra a la partida i **Sortir** tanca l'aplicació.
- Clic esquerre en un centre de producció: comença una ruta. Els clics següents afegeixen punts. Un clic en una estació de recàrrega afegeix una parada, i un clic en una ciutat confirma la ruta si és vàlida i hi ha un dron lliure.
- Clic dret: desfa l'últim punt. Si només queda l'origen, cancel·la el traçat.
- **Esc**: cancel·la el traçat. Si no n'hi ha cap, obre o tanca el menú de pausa.
- Clic esquerre sobre una ruta ja creada: la selecciona i passa a groc. 
- **Supr** o **Retrocés** esborra la ruta seleccionada.
- Clic esquerre sobre un dron: l'atura o el reprèn.
- La velocitat de simulació es pot modificar amb els botons de la interfície x0,5, x1 i x2.
- La simulació es pot aturar clicant el botó x0.
- **Espai**: pausa o reprèn el temps, sense obrir el menú. Equival a clicar el botó x0.
- **1**, **2** i **3**: velocitat lenta (x0,5), normal (x1) i ràpida (x2).
- Al menú de victòria o derrota, **Repetir** torna a carregar la partida i **Tornar a l'inici** torna al menú.