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

**Le coffre** n'a plus de limite de 1 000 $ par case : tout tient dans une seule pile, et deux boutons déplacent n'importe quelle somme d'un coup. À la main aussi, sans limite : clic gauche pour toute la pile, clic droit pour 100 $, molette pour régler le montant, Maj + clic pour tout envoyer.

![Coffre](docs/coffre.png)

**Les dealers** partent d'eux-mêmes entre deux deals, dès 500 $ en poche ou presque à court de produit. Ils finissent leur trajet avant un deal tant que le client peut attendre ; sinon le deal passe avant et le trajet reprend ensuite. On peut aussi le leur demander.

![Dialogue](docs/dialogue.png)

**L'appli Dealers** indique ce que fait chacun.

![Appli Dealers](docs/appli-dealers.png)

**Plus de place et de clients.** Un dealer a dix cases d'inventaire au lieu de cinq, et autant de clients que son quartier compte d'habitants : 14 à Northtown, 11 à Downtown et aux Docks, 10 ailleurs.

**Tout le quartier : oui / non**, dans la même appli, lui confie son quartier entier. Il prend les clients débloqués qui n'ont pas de dealer, puis les nouveaux au fur et à mesure. Ceux que tu as donnés à un autre dealer ne bougent pas. Retirer à la main un client de son quartier coupe l'option.

Une notification du jeu prévient s'il manque un coffre ou du stock, une fois par jour et par dealer au maximum.

![Tout le quartier](docs/quartier.png)

## Bon à savoir

- L'argent et le produit restent des objets normaux du jeu : une partie sauvegardée avec le mod s'ouvre sans lui. Ce que portent les cases 6 à 10 des dealers, que le jeu ne connaît pas, est enregistré dans leur réserve : rien n'est perdu.
- Les réglages sont rangés dans le dossier de la partie (`DealerLogistics.json`) et enregistrés avec elle. Si tu sauvegardes sans le mod, le jeu efface ce fichier : le mod reprend alors sa copie, dans `UserData/DealerLogistics`.
- Les casiers et les lits ne sont jamais utilisés, pour ne pas toucher aux salaires des employés.
- Certaines propriétés, comme la Grange, ne sont pas accessibles à pied aux dealers. Ils marchent jusqu'à l'entrée, disparaissent quelques secondes à l'intérieur, puis repartent.
- En multijoueur, seul l'hôte fait tourner les trajets. Testé à deux joueurs sur le même PC, pas encore par Steam. Chaque joueur doit avoir le mod, avec le même `InventorySlots`.

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[DealerLogistics]` :

| Réglage | Défaut | Effet |
|---|---|---|
| `Automatic` | `true` | `false` : seulement sur demande |
| `MinCash` | `500` | argent à partir duquel un dealer va au coffre, si le coffre n'a pas son propre montant |
| `RestockBelow` | `5` | se réapprovisionne en dessous de ce nombre d'unités, au total ou pour un produit de son étagère |
| `TopUpBelow` | `30` | en allant au coffre, prend aussi du produit dans la même propriété en dessous de ce nombre d'unités |
| `InventorySlots` | `10` | cases d'inventaire des dealers, 15 au plus. Compte au chargement de la partie |
| `MaxCustomers` | `0` | clients par dealer. `0` : autant que d'habitants dans son quartier |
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
