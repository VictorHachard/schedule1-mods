# Changelog

## 1.5.1

- Les dealers finissent vraiment leur trajet avant un deal qui peut attendre. En 1.5.0, le temps restant était compté quatre heures trop court : presque tous les deals passaient pour urgents et coupaient encore le trajet.
- Un deal de nuit est compté jusqu'à 4 h, quand l'horloge du jeu s'arrête.

## 1.5.0

- Un dealer en trajet le termine avant de partir à un deal, tant qu'il reste largement le temps de servir le client. Avant, chaque deal coupait le trajet et l'argent s'accumulait.
- Un dealer va aussi se resservir quand un seul produit lui manque, même s'il a beaucoup d'un autre.
- Il ne traverse plus la ville pour moins de 10 unités, sauf s'il n'a plus rien.
- Plus de limite de dealers en trajet en même temps : le réglage `MaxTrips` disparaît.

## 1.4.1

- Enlever le mod ne fait plus rien perdre : ce que portent les cases 6 à 10 des dealers est enregistré dans la réserve que le jeu leur donne déjà. Sans le mod, ils y reprennent leurs affaires tout seuls. `InventorySlots` s'arrête donc à 15, ce que la réserve peut contenir.
- Les réglages ont une deuxième copie dans `UserData/DealerLogistics`. Si le fichier de la partie est abîmé ou manque (coupure de courant, plantage), la copie prend le relais et le fichier abîmé est gardé de côté.

## 1.4.0

- Coffre : plus de limite de 1 000 $ à la main. Un clic gauche prend toute la pile, la molette règle le montant, et Maj + clic envoie tout de l'autre côté.
- Coffre : glisser de l'argent sur une pile de plus de 1 000 $ en sortait au lieu d'en ajouter.
- Coffre : le montant sous le curseur et celui qui reste dans la case suivent ce que l'on déplace.
- Appli Dealers : le nombre de clients n'affiche plus « /10 » un court instant à l'ouverture.
- Appli Dealers : la page se met à jour toute seule quand les clients, l'argent ou l'inventaire changent, sans avoir à en sortir.
- « Tout le quartier » attribue les clients en une ou deux secondes au lieu de deux secondes chacun.
- Le journal note les trajets coupés par un deal.

## 1.3.0

- Dix cases d'inventaire par dealer au lieu de cinq.
- Un dealer peut avoir autant de clients que son quartier compte d'habitants : 14 à Northtown, 11 à Downtown et aux Docks, 10 ailleurs.
- « Tout le quartier » dans l'appli Dealers : il prend tous les clients débloqués de son quartier qui n'ont pas de dealer, puis les nouveaux.

## 1.2.0

- Le produit d'une étagère est partagé entre les dealers cochés, en comptant ce que chacun a déjà : le premier arrivé ne prend plus tout.
- Chaque coffre a son montant minimum de dépôt, réglable sur le clipboard.
- En allant au coffre, un dealer ne se ressert au passage que s'il lui reste moins de 30 unités.

## 1.1.1

- Coffre : les très grosses sommes se répartissent sur plusieurs emplacements, pour ne plus perdre de dollars à l'arrondi.
- Un trajet repris après un deal respecte aussi la limite de dealers dehors en même temps.

## 1.1.0

- Les étagères et les coffres se règlent sur le clipboard, en cochant les dealers. Le nom des étagères ne compte plus.
- Décocher un dealer annule son trajet en cours vers ce rangement.

## 1.0.0

- Trajets automatiques des dealers : dépôt au coffre et réapprovisionnement.
- Coffre-fort sans limite de montant, avec « Tout prendre » et « Tout déposer ».
- Demande depuis le dialogue des dealers et statut dans l'appli Dealers.
- Français et anglais, selon la langue du jeu.
