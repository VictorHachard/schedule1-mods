# Supply Lines

Mod pour **Schedule I** : les routes appartiennent à la **propriété**, plus à chaque manutentionnaire. Fini la limite de 5 par employé : celui qui est libre prend la prochaine route prête.

Écrit pour la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

![Routes](docs/routes.png)

## Mise en place

1. Dans une de tes propriétés, prends le clipboard en main et appuie sur **E sans rien viser**, quand « Routes de la propriété » s'affiche.
2. **Copier celles des manutentionnaires** reprend d'un coup les routes que tu avais déjà données.
3. **Nouvelle route** en ajoute une : la source et l'arrivée se choisissent comme d'habitude, en visant le meuble.

| Employés que la propriété peut avoir | Routes |
|---|---|
| jusqu'à 5 | 10 |
| 6 à 10 | 25 |
| plus de 10 | 50 |

## Comment elles sont suivies

- Un manutentionnaire libre prend la route prête **la plus proche**. Une route qui attend depuis plus d'une minute passe avant, pour qu'aucune ne soit oubliée.
- Deux employés ne prennent jamais la même route en même temps.
- Les stations confiées à un manutentionnaire passent toujours avant les routes.
- Dès qu'une propriété a une route, celles des manutentionnaires sont mises au repos. Elles restent enregistrées et reprennent si tu enlèves le mod.

Chaque route affiche son état : en cours, attend quelqu'un, rien à prendre, arrivée pleine, inaccessible ou à compléter.

## Bon à savoir

- Un manutentionnaire doit toujours avoir un lit et être payé.
- Les routes sont rangées dans le dossier de la partie (`SupplyLines.json`). Si tu sauvegardes sans le mod, le jeu efface ce fichier : le mod reprend alors sa copie, dans `UserData/SupplyLines`.
- [Auto Deliveries](../AutoDeliveries) reconnaît ces routes pour savoir quels quais sont vidés.
- En multijoueur, seul l'hôte règle les routes. Testé à deux joueurs sur le même PC, pas encore par Steam.

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[SupplyLines]` : `SmallPlace` (10), `MediumPlace` (25) et `LargePlace` (50).

## Compiler

```
dotnet build SupplyLines.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/SupplyLines.dll` dans le dossier `Mods` du jeu.
