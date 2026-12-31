# Street Ledger

Mod pour **Schedule I** : une appli **Stats** sur le téléphone, pour voir combien tu gagnes et grâce à quoi.

Écrit pour la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

![Stats](docs/stats.png) ![Téléphone](docs/telephone.png)

## Ce qu'elle montre

- **Jour, 7 jours, 30 jours ou tout** : total gagné, moyenne par jour, nombre de ventes et commissions.
- La comparaison avec la période d'avant. Pour le jour, c'est avec la veille **à la même heure**.
- Une barre par jour. Passe la souris dessus pour le détail.
- Les 6 meilleurs **produits**, **dealers**, **clients** et **quartiers**.
- Les ventes que le cartel t'a prises, à part.

Le total est ce qui te revient : la commission des dealers est déjà déduite. Les achats et les salaires ne sont pas comptés.

## Bon à savoir

- Le jeu garde ses 500 dernières ventes : l'appli n'est donc pas vide au départ. Le mod garde ensuite tout l'historique, dans le dossier de la partie (`StreetLedger.json`). Si tu sauvegardes sans le mod, le jeu efface ce fichier : le mod reprend alors sa copie, dans `UserData/StreetLedger`.
- Le jeu ne note pas quel dealer a vendu. La vente est comptée pour celui qui a ce client au moment où elle est enregistrée.
- En multijoueur, chaque joueur qui a le mod voit l'appli, mais seul l'hôte garde plus de 500 ventes. Testé à deux joueurs sur le même PC, pas encore par Steam.

## Compiler

```
dotnet build StreetLedger.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/StreetLedger.dll` dans le dossier `Mods` du jeu.
