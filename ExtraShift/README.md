# Extra Shift

Mod pour **Schedule I** : un chimiste peut s'occuper de **6 stations** au lieu de 4.

Écrit pour la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

## Mise en place

Prends le clipboard, vise un chimiste et choisis ses stations comme d'habitude : la liste en accepte 6.

## Bon à savoir

- Un chimiste ne fait toujours qu'une chose à la fois. Le gain se voit surtout avec les stations qui tournent seules une fois lancées : station de chimie, four, chaudron.
- Le jeu enregistre lui-même les stations, le mod n'ajoute aucun fichier. Si tu l'enlèves, le chimiste garde ses 6 stations, mais le clipboard n'en affiche plus que 4.
- En multijoueur, chaque joueur doit avoir le mod pour voir toutes les stations. Pas encore testé à plusieurs.

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[ExtraShift]` : `ChemistStations` (6), de 4 à 8.

## Compiler

```
dotnet build ExtraShift.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/ExtraShift.dll` dans le dossier `Mods` du jeu.
