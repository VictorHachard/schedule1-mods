# High Tide

Mod pour **Schedule I** : une vraie mer autour de la ville, avec des vagues et de l'écume contre les quais.

Écrit pour la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

| Sans le mod | Avec |
|---|---|
| ![Sans](docs/avant.png) | ![Avec](docs/apres.png) |

![Coucher de soleil](docs/soir.png)

## Ce qu'il fait

Le jeu contient déjà un deuxième océan, terminé mais éteint. Le mod l'allume à la place de l'eau plate, et corrige ce qui n'allait pas :

- il **inondait deux tunnels des égouts** : la mer y est maintenant découpée ;
- la nuit, une bande brune restait à l'horizon et l'écume était trop claire : les reflets et l'écume baissent avec le jour ;
- le soleil laisse une traînée sur l'eau, au lieu d'un point.

## Réglage

Dans le jeu : **Paramètres > Graphismes > Nouvel océan**. Le changement est immédiat, dans les deux sens.

## Bon à savoir

- **Pas plus lourd** : mesuré en 3440 × 1440, qualité élevée, en alternant les deux océans sur la même vue, il coûte autant que l'ancien, ou un peu moins.
- Il marche dans les trois niveaux de qualité.
- Seule la mer change. La piscine, les fontaines, les canaux et l'eau des égouts restent ceux du jeu.
- Il ne touche ni à la sauvegarde ni à la partie : en multijoueur, chacun peut l'avoir ou non.
- La lumière et l'occlusion ne sont pas modifiées. Les essais (tonemapping, ombres plus lointaines) étaient moins bons que le jeu, ou ne se voyaient pas.

## Compiler

```
dotnet build HighTide.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/HighTide.dll` dans le dossier `Mods` du jeu.
