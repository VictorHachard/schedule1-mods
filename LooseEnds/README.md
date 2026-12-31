# Loose Ends

Mod pour **Schedule I** : les manutentionnaires finissent ce qu'ils emballent. Dans le jeu, une station qui a des pots et moins de 5 unités de produit s'arrête et ne repart pas toute seule.

Écrit pour la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

## Mise en place

Rien à régler. Confie une station d'emballage à un manutentionnaire, comme d'habitude, et garde des sachets sur une étagère de la même propriété.

## Ce qu'il fait

Quand une station est bloquée depuis 20 secondes :

1. **Il reste du même produit sur une étagère** : il apporte juste ce qui manque pour remplir le pot.
2. **Il n'y en a plus** : il range les pots sur une étagère, apporte le nombre exact de sachets et termine.
3. **Un nouveau lot arrive** : les pots repassent en premier.

Il marche, porte et pose les objets comme pour une route normale.

## Bon à savoir

- Le manutentionnaire doit avoir un lit, être payé et être libre. Ses stations passent avant ses routes.
- Il ne prend que les unités qui manquent : le reste du produit sur l'étagère n'est pas touché.
- Des pots qui attendent dans la sortie de la station bloquent les sachets. Donne une destination à la station pour qu'elle se vide.
- Sans sachet dans la propriété, tu reçois une notification, une fois par jour.
- En multijoueur, tout est décidé par l'hôte. Chargé dans une partie à deux joueurs sans erreur, mais ses trajets n'ont été testés qu'en solo.

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[LooseEnds]` : `Patience` (20 secondes) et `Notifications`.

## Compiler

```
dotnet build LooseEnds.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/LooseEnds.dll` dans le dossier `Mods` du jeu.
