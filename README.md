# Interacció VR · Meta Quest 3S

**Nom i cognoms** · Roger Dilmé / ____________________

Pràctica independent de la de locomoció. El menú **Tools → Crear Escena Interaccio** desa una còpia de l’escena activa, hi afegeix una taula davant del jugador i selecciona la còpia per a la compilació.

| Element | Control i resultat |
|---|---|
| Cub 1 | Acosta una mà i prem el grip. Només l’interactor directe comparteix el bit 23. |
| Cub 2 | Apunta amb la mà dreta i mantén B. Només el raig d’interacció comparteix el bit 24. |
| Cub 3 | Admet els dos mètodes. Cian en repòs, groc en hover i verd seleccionat. Deixa anar el grip en moure la mà per provar el llançament amb `throwOnDetach`. |
| Selector del tipus de moviment | Activa el botó darrere del cub 3 amb el gallet. Amb el raig, mantén B per seleccionar-lo abans de prémer el gallet. El text indica el mode. |
| Interruptor i pilot | Activa l’interruptor de l’esquerra amb el gallet. L’esdeveniment `activated` commuta la llum i el pilot. Hover i selecció canvien el color de l’interruptor. |
| Panell tàctil | Toca el botó amb la punta virtual del comandament. El text i la mostra alternen entre blau i magenta. El Canvas World Space utilitza `TrackedDeviceGraphicRaycaster`, `XRPokeInteractor` i `XRUIInputModule`. Els raigs tenen la UI desactivada. |
| Peça i receptacle | Mou la peça amb el grip i deixa-la dins del trigger. Només la peça comparteix el bit 25 amb el socket. El fill `Encaix` fixa el centre i una orientació de 45°. |
| Barra de dues mans | Agafa-la amb els dos grips. `SelectMode.Multiple` permet la doble selecció. `XRGeneralGrabTransformer` combina les orientacions i escala segons la separació de les mans. |

## Comparació de MovementType

| Mode | Què cal observar amb el mateix moviment |
|---|---|
| Instantaneous | El Transform segueix la mà directament. Comprova la resposta i la penetració en acostar-lo a la taula. |
| Kinematic | El Rigidbody cinemàtic segueix la mà als passos de física. Observa el seguiment amb moviments ràpids. |
| VelocityTracking | La velocitat lineal i angular guia el Rigidbody. Observa els contactes i el retard amb canvis bruscos de direcció. |

## Evidències

Compilació dels dos scripts comprovada amb Unity 6000.3.24f1 i XRI 3.0.11. Prova física pendent.

- Escena i jerarquia de la zona · [captura]
- Inspector de capes, MovementType i Attach Transform · [captures]
- Quest 3S — directe, raig i llançament · [vídeo o captures]
- Quest 3S — llum, poke, encaix i escala amb dues mans · [vídeo o captures]
- Mode preferit i diferència observada · ____________________
