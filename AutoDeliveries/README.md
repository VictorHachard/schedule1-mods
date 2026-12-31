# Auto Deliveries

Mod pour **Schedule I** : tu indiques combien garder de chaque article dans une propriété, et les livraisons se commandent toutes seules quand le stock baisse. Tes manutentionnaires vident le van.

Testé en solo sur la version **0.4.9f5** (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**.

## Mise en place

1. Avec le clipboard, donne à un **manutentionnaire** un trajet **quai de chargement → étagère**. C'est lui qui range ce qui arrive.
2. Dans l'appli **Livraisons**, ouvre une boutique, choisis la destination et appuie sur **Garder en stock**.
3. Indique les quantités à garder, puis **Enregistrer**. Mets 0 pour ne plus suivre un article.
4. **Commande auto : oui / non** coupe les commandes automatiques de cette liste sans perdre tes quantités.

![Garder en stock](docs/garder-en-stock.png)

Commander soi-même reste possible à tout moment avec le bouton **Commander** habituel, que l'auto soit activé ou non.

Toutes les propriétés qui ont un quai fonctionnent, avec toutes les boutiques débloquées de l'appli. Une propriété sans quai ne peut pas être livrée : c'est une limite du jeu.

## Comment il commande

- La commande part quand un article passe **sous la moitié** de la quantité voulue. Elle complète aussi les autres articles suivis de la même boutique, pour ne payer les frais de livraison qu'une fois.
- Le stock compte les étagères, ce que portent les employés et ce qui est déjà en route.
- Il choisit un quai libre que quelqu'un vide, et ne commande jamais plus que ce que ses étagères peuvent recevoir. Le van ne reste donc pas bloqué par sa faute.
- Il passe par la page de la boutique : mêmes prix, mêmes frais, mêmes délais que toi. L'achat est payé par la banque, sans jamais descendre sous 5 000 $.

![Notification](docs/notification.png)

Une notification prévient à chaque commande, ou si quelque chose bloque depuis un moment : quai sans manutentionnaire, employé sans lit ou pas payé, étagères pleines, solde trop bas.

## Bon à savoir

- Une boutique ne fait qu'une livraison à la fois, et un quai ne reçoit qu'un van à la fois.
- Rien n'est commandé pendant que l'appli Livraisons est ouverte.
- Les réglages sont rangés dans le dossier de la partie (`AutoDeliveries.json`). Si tu sauvegardes sans le mod, le jeu efface ce fichier : le mod reprend alors sa copie, dans `UserData/AutoDeliveries`.
- En multijoueur, seul l'hôte commande. Testé à deux joueurs sur le même PC, pas encore par Steam.

## Réglages

Dans `UserData/MelonPreferences.cfg`, section `[AutoDeliveries]` :

| Réglage | Défaut | Effet |
|---|---|---|
| `KeepInBank` | `5000` | somme que les commandes automatiques laissent toujours en banque |
| `Notifications` | `true` | commandes passées et problèmes |

## Performances

Le mod examine une liste par seconde. Mesuré en jeu : moins de 0,01 ms par image en moyenne, 1,7 ms sur l'image où part une commande. La toute première ouverture d'une boutique coûte environ 20 ms, une seule fois.

## Compiler

Il faut le SDK .NET 8 et avoir lancé le jeu une fois avec MelonLoader.

```
dotnet build AutoDeliveries.csproj -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project tests
```

Copie ensuite `out/AutoDeliveries.dll` dans le dossier `Mods` du jeu.
