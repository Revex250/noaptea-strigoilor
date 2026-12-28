# Empire of Islands, proiectul Unity

**În lucru. Jocul nu se poate juca încă.**

| Parte | Stare |
|---|---|
| `Scripts/Core`: insule, economie, producție, corăbii, rivali, misiuni, salvare | scris și testat în afara Unity |
| `Scripts/Runtime`: clădiri, corăbii, copaci și texturi generate din cod | scris, neîncercat în Unity |
| `Resources/Shaders`: apă, frunze, oameni, fum | scrise, neîncercate în Unity |
| `Assets/Townhouses`: șase case FBX cu texturi, LOD și coliziune | gata de import, neîncercate în Unity |
| Cameră, teren, oameni, interfață, sunet, scenă de pornire | nefăcute |

## Cum folosești casele
1. Deschide un proiect Unity cu Built-in Render Pipeline (2022.3 sau 6).
2. În Project Settings > Player, pune Color Space pe Linear.
3. Copiază `Assets/Townhouses` în folderul `Assets` al proiectului.
4. Din meniu, alege Tools > Townhouses > Build Prefabs.

În URP sau HDRP materialele apar roz.
