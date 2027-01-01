# Mods Schedule I

Mods MelonLoader pour **Schedule I** (Steam 3164500, IL2CPP, Unity 2022.3). Dépôt public. Un dossier par mod, chacun indépendant.

## Les mods

| Dossier | Rôle | Fichier dans la sauvegarde |
|---|---|---|
| `DealerLogistics` | Les dealers se servent sur les étagères et déposent l'argent au coffre. Dix cases d'inventaire, autant de clients que d'habitants du quartier, option « tout le quartier ». | `DealerLogistics.json` |
| `AutoDeliveries` | Commande tout seul ce qui manque dans une propriété. | `AutoDeliveries.json` |
| `SupplyLines` | Les routes des manutentionnaires appartiennent à la propriété : 10, 25 ou 50 selon sa taille. | `SupplyLines.json` |
| `LooseEnds` | Stations d'emballage : complète le dernier pot, ou passe aux sachets quand il n'y a plus de produit. | aucun |
| `ExtraShift` | Six stations par chimiste au lieu de 4 (réglable de 4 à 8). | aucun |
| `HighTide` | Allume l'océan caché du jeu, découpe la mer dans les égouts, interrupteur dans les paramètres graphiques. Local, rien d'enregistré dans la partie. | aucun |
| `StreetLedger` | Appli « Stats » du téléphone : gains, moyennes, meilleurs produits, dealers, clients et quartiers. | `StreetLedger.json` |

`AutoDeliveries` lit les routes de `SupplyLines` par `SupplyLines.Api`, sans en dépendre.

`Shared/SaveFile.cs` est compilé dans chaque mod qui enregistre des réglages. Il garde une deuxième copie dans `UserData/<Mod>`, reconnue par la date de création de la partie, et la reprend si le fichier est abîmé ou manque.

## Règles

- Noms des mods **en anglais**. Interface en français et en anglais (`Text.cs`), selon la langue du jeu. README et changelog en français, code et commentaires en anglais.
- **Aucune mention d'IA** dans les commits, les PR ou les fichiers.
- Tout s'intègre aux écrans du jeu : pas de fenêtre par-dessus, on reprend ses polices, ses cadres et ses boutons.
- Doit fonctionner en **multijoueur** : seul l'hôte décide (`InstanceFinder.IsServer`), et on passe par les fonctions réseau du jeu. Testé à deux joueurs sur le même PC, pas encore par Steam : le README doit le dire tant que c'est vrai.
- Pas de lag : un petit bout de travail par image, jamais tout d'un coup. Le coût se mesure en jeu.
- Une erreur ne doit jamais atteindre le jeu : tout passe par `Mod.Guard`.
- Les décisions sont dans un fichier sans aucun type du jeu (`Rules.cs`, `Planner.cs`, `Sales.cs`…), testé dans `tests/`.

## Pièges du jeu

- À chaque sauvegarde, le jeu **efface les fichiers qu'il ne connaît pas**. Les nôtres sont réécrits sur `SaveManager.onSaveComplete`. Sauvegarder sans le mod les efface : la copie de `Shared/SaveFile.cs` sert à ça.
- Les mods se chargent dans un ordre variable. Une donnée lue dans un fichier doit être chargée **avant la première réponse** (`EnsureLoaded` dans la lecture), sinon elle paraît vide et la sauvegarde suivante l'efface.
- Les cases d'un PNJ sont créées dans `NPC.ApplyNPCData`, avant la lecture de la sauvegarde. `NPCInventory.Awake` est trop tôt.
- `TransitEntitySelector` a besoin du clipboard en main : un essai doit l'équiper d'abord.
- Le jeu n'ouvre le clipboard que sur un objet visé ou sélectionné. **Un essai doit appuyer sur la vraie touche** (`GameInput.GetButtonDown`), pas appeler `Open` : sinon il réussit alors que le joueur ne peut pas y arriver.
- Un champ réseau (argent d'un dealer, banque) ne change que quelques images après l'appel.
- L'argent est en `float` : au-delà de 8 millions par pile, il faut répartir.
- `Dealer.MAX_CUSTOMERS` n'est vérifié que par l'interface : le serveur accepte plus de 10 clients.
- Un manutentionnaire sans poste ni route à lui s'arrête avant `GetTransitRouteReady` : `SupplyLines` le lance après `UpdateBehaviour`.
- Le jeu ne garde que les 500 dernières ventes, sans dire quel dealer. `CompletedBy` : 0 joueur, 1 dealer, 2 cartel (ce n'est pas un gain).
- Les dealers touchent les mêmes primes que le joueur : pluie et couvre-feu 20 %, livraison rapide 10 %, qualité, quantité en trop.
- Un manutentionnaire ne prend que dans `OutputSlots`. Pour vider la case des emballages, `LooseEnds` la prête à cette liste le temps d'un trajet.
- Le jeu oublie la destination choisie dans une boutique de livraison à chaque lancement.
- Le cartel peut voler un dealer (`Dealer.TryRobDealer`) : une partie ou la totalité de son argent et de son produit.
- Sans le mod, le jeu ne lit que 5 cases par dealer. Les autres sont enregistrées dans sa réserve (`Dealer.OverflowItems`, 10 cases) : d'où la limite de 15.
- `Chemist.MAX_ASSIGNED_STATIONS` n'est vérifié que par le clipboard (`ObjectListField.MaxItems`) : `SetList` et le chargement acceptent plus de 4 stations.
- Après le choix d'une source ou d'une arrivée, le jeu rouvre le clipboard là où se trouve le joueur, parfois hors de la propriété (`TransitEntitySelector.OnClose`).
- Une `TransitRoute` reste abonnée à l'horloge du jeu jusqu'à `Destroy()` : l'appeler quand on ne s'en sert plus.
- Le deuxième océan est `Map/StylizedWater2_Ocean/Ocean`. La mer (y = -6,5) passe au-dessus de certains tunnels : `OceanCutoutVolume` la découpe. À revérifier si la carte change.
- La station d'emballage refuse de démarrer s'il reste moins de produit que l'emballage n'en contient (5 pour un pot).

## Compiler et tester

SDK .NET 8, et le jeu lancé une fois avec MelonLoader pour qu'il génère ses assemblies.

```
dotnet build <Mod> -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet run --project <Mod>/tests
```

- **Essayer en jeu sur une copie de la sauvegarde, jamais sur la vraie.** Copier la vraie avant d'installer une version.
- Ne pas toucher au dossier `Mods` pendant que le jeu tourne.
- Pour essayer sans toucher au jeu installé : lancer l'exe avec `--melonloader.basedir <dossier>`, qui a alors ses propres `Mods`, `UserData` et journaux.
- À deux joueurs sur un PC : deux dossiers de ce type. L'hôte ouvre le transport Tugboat, l'autre rejoint `localhost`. Compter 8 Go de RAM libres.
- Vérifier aussi un aller-retour : sauvegarder, quitter, recharger.

## Publier une version

1. `Mod.Version`, `CHANGELOG.md`, README du mod, tableau du README principal.
2. Tests unitaires, essai en jeu, journal MelonLoader sans erreur.
3. Commit, push, tag `<mod>-vX.Y.Z` (exemple : `dealer-logistics-v1.3.0`).
4. Si de nouvelles fonctions du jeu sont utilisées, refaire la référence (voir plus bas).

## « Check les mises à jour du jeu »

Quand on le demande, répondre à deux questions : **est-ce que les mods marchent encore ?** et **est-ce qu'ils servent encore ?**

1. **Version** : comparer le `buildid` de `steamapps/appmanifest_3164500.acf` avec `Build` dans `tools/CheckUpdate/baseline.json`. Identique : le jeu n'a pas bougé, le dire et s'arrêter là, sauf si une mise à jour attend sur Steam.
2. **Assemblies** : après une mise à jour, le jeu doit avoir été lancé une fois avec MelonLoader pour les régénérer.
3. **Compiler tous les mods** contre le nouveau jeu. Une erreur de compilation montre ce qui a été supprimé ou renommé. Lancer les tests unitaires.
4. **Comparer les fonctions utilisées** (environ une minute, 2 Go de RAM, jeu fermé) :

   ```
   dotnet run -c Release --project tools/CheckUpdate -- "<dossier du jeu>" out tools/CheckUpdate/baseline.json
   ```

   - `GONE` : la fonction n'existe plus, le mod est cassé à cet endroit.
   - `CHANGED` : elle existe mais son code a changé. À relire et à tester en jeu, surtout si elle est marquée `(hook)`. Un simple changement de compilateur peut aussi en signaler beaucoup d'un coup.
   - `NEW` : utilisée par un mod mais absente de la référence.
5. **Notes de version** : lire les nouveautés du jeu sur Steam depuis la dernière version testée. Pour chaque mod, dire s'il est toujours utile, en partie remplacé, ou devenu inutile parce que le jeu le fait lui-même. Le dire franchement.
6. **MelonLoader** : vérifier que sa version prend en charge celle du jeu.
7. **Essai en jeu** sur une copie de la sauvegarde pour ce qui a changé, puis lecture du journal.
8. **Compte rendu court**, un verdict par mod : marche, à corriger, ou plus utile. Ne rien installer ni publier sans que ce soit demandé.
9. Une fois tout validé sur la nouvelle version, refaire la référence avec `--save`, et mettre à jour la version testée dans les README.
