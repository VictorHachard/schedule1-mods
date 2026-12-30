# Mods Schedule I

Mods pour **Schedule I**, écrits de zéro et intégrés aux écrans du jeu. Interface en français ou en anglais, selon la langue du jeu.

| Mod | Ce qu'il fait |
|---|---|
| [**Dealer Logistics**](DealerLogistics) | Les dealers prennent leur produit sur tes étagères et déposent leur argent au coffre, sans limite de montant. Plus d'inventaire, plus de clients, et un quartier entier par dealer. |
| [**Auto Deliveries**](AutoDeliveries) | Les livraisons se commandent toutes seules quand le stock d'une propriété baisse. |
| [**Supply Lines**](SupplyLines) | Jusqu'à 50 routes par propriété, suivies par tous ses manutentionnaires. |
| [**Street Ledger**](StreetLedger) | Une appli Stats sur le téléphone : gains par jour, meilleurs produits, dealers, clients et quartiers. |

![Dealer Logistics](DealerLogistics/docs/clipboard.png)

![Auto Deliveries](AutoDeliveries/docs/garder-en-stock.png)

![Supply Lines](SupplyLines/docs/routes.png) ![Street Ledger](StreetLedger/docs/stats.png)

Chaque mod est indépendant : tu peux n'en installer qu'un. Ils ont été testés ensemble, en solo, sur la version **0.4.9f5** du jeu (branche Steam par défaut, IL2CPP) avec **MelonLoader 0.7.5**. Le multijoueur n'a pas été testé.

## Installer

1. Installe [MelonLoader](https://github.com/LavaGang/MelonLoader), puis lance le jeu une fois.
2. Compile les mods, avec le SDK .NET 8 :

```
dotnet build DealerLogistics -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet build AutoDeliveries -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet build SupplyLines -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
dotnet build StreetLedger -c Release -o out -p:GameDir="C:\chemin\vers\Schedule I"
```

3. Copie les `.dll` du dossier `out` dans le dossier `Mods` du jeu.

Fais une copie de ta sauvegarde avant d'installer un mod.

---

Projet de fan, sans lien avec TVGS.
