# Dealer Logistics

Mod pour **Schedule I** : tes dealers se réapprovisionnent et déposent leur argent tout seuls, sans interface ajoutée par-dessus le jeu.

Testé en solo sur la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

## Mise en place

1. Achète un **coffre-fort** (*Safe*, Bleuball's Boutique) et pose-le dans une de tes propriétés. C'est tout pour l'argent.
2. Prends le clipboard de gestion, sélectionne une étagère, petite ou géante, et coche les dealers qui s'y servent. Mets-y du produit **emballé**.

![Clipboard](docs/clipboard.png) ![Clipboard, coffre](docs/clipboard-coffre.png)

- Le contenu d'une étagère est partagé entre les dealers cochés, en comptant ce que chacun a déjà sur lui.
- Sur un coffre, **Dépôt dès** règle l'argent à partir duquel les dealers y vont. Chaque coffre a le sien.
- Une étagère ne sert à personne tant que rien n'est coché. Un coffre est ouvert à tous par défaut, et se règle de la même façon.
- Tu peux sélectionner plusieurs rangements du même type et les régler d'un coup.
- Décocher un dealer annule aussi son trajet en cours vers ce rangement.

## Ce que ça change

**Le coffre** n'a plus de limite de 1 000 $ par case : tout tient dans une seule pile, et deux boutons déplacent n'importe quelle somme d'un coup.

![Coffre](docs/coffre.png)

**Les dealers** partent d'eux-mêmes entre deux deals, dès 500 $ en poche ou presque à court de produit. Un deal passe toujours avant : le trajet reprend ensuite. On peut aussi le leur demander.

![Dialogue](docs/dialogue.png)

**L'appli Dealers** indique ce que fait chacun.

![Appli Dealers](docs/appli-dealers.png)

Une notification du jeu prévient s'il manque un coffre ou du stock, une fois par jour et par dealer au maximum.

## Bon à savoir

- L'argent et le produit restent des objets normaux du jeu : une partie sauvegardée avec le mod s'ouvre sans lui.
- Les réglages sont rangés dans le dossier de la partie (`DealerLogistics.json`) et enregistrés avec elle. Si tu sauvegardes sans le mod, le jeu efface ce fichier : il faudra recocher.
- Les casiers et les lits ne sont jamais utilisés, pour ne pas toucher aux salaires des employés.
- Certaines propriétés, comme la Grange, ne sont pas accessibles à pied aux dealers. Ils marchent jusqu'à l'entrée, disparaissent quelques secondes à l'intérieur, puis repartent.
- En multijoueur, seul l'hôte fait tourner les trajets. **Ce mode n'a pas été testé.**

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[DealerLogistics]` :

| Réglage | Défaut | Effet |
|---|---|---|
| `Automatic` | `true` | `false` : seulement sur demande |
| `MinCash` | `500` | argent à partir duquel un dealer va au coffre, si le coffre n'a pas son propre montant |
| `RestockBelow` | `5` | se réapprovisionne en dessous de ce nombre d'unités |
| `TopUpBelow` | `30` | en allant au coffre, prend aussi du produit dans la même propriété en dessous de ce nombre d'unités |
| `MaxTrips` | `3` | dealers en trajet en même temps |
| `TripSpeed` | `2.0` | allure pendant les trajets, `1` étant la marche normale |
| `Notifications` | `true` | alertes en cas de problème |

## Performances

Le mod examine un dealer et une propriété à la fois, cinq fois par seconde. Mesuré en jeu avec 4 dealers : 0,005 ms par image en moyenne, 0,32 ms au pire.

## Compiler

Il faut le SDK .NET 8 et avoir lancé le jeu une fois avec MelonLoader.

```
dotnet build DealerLogistics.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/DealerLogistics.dll` dans le dossier `Mods` du jeu.
