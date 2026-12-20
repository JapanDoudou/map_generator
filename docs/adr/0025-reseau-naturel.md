# ADR 0025 — Localités et réseau du terrain naturel

**Statut** — Accepté le 2026-12-20 pour [MG-045](../../tickets/F09.md).

## Contexte et options

Les [portes du prototype](0008-acces.md) et son [occupation calculée](0009-reseau-placement.md) sont réutilisables. Les positions et quotas du témoin ne conviennent pas aux continents générés. Certains profils hydrologiques couvrent toute la terre de rivières. Imposer des villes à chaque génération rendrait ces profils inutilisables.

## Décision

Le profil v1 accepte `citiesPerContinent` de 0 à 12. Zéro par défaut désactive tout le réseau terrestre. Sinon, tirer les villages dans `VillagesFor(id)` avec un flux stable par continent. Appeler `NaturalNetwork.Build` après le terrain et les réservations des [ponts](0024-ponts.md). Conserver séparément emprises, portes utilisées et cellules de voie.

Chercher des villes carrées de huit tuiles de côté et des villages de quatre, entourés d'une couronne libre, sur la plus grande composante sèche de chaque continent. La couronne garantit un contournement à pied quelle que soit la porte choisie. Examiner une ancre sur deux par axe et par catégorie. Classer selon le relief, les obstacles et l'espacement. Un échec sur ces candidats ne prouve pas une impossibilité générale. Signaler le continent et le quota atteint.

Pour limiter le nombre de recherches A*, évaluer les voisins proches par vagues puis choisir un arbre de Kruskal au coût de trajet. Relier chaque village et chaque accès côtier à la ville la plus proche. Les routes ont une tuile de large. Réutiliser la grille de coût, les accès et le tracé du prototype. Le coût tient compte du relief et de la forêt. Les liaisons côtières restent dans leur propre couche.

## Conséquences et vérification

Ce compromis ne minimise pas le coût total des routes. Les sites, axes et portes gardent un ordre déterministe. Aucun franchissement de rivière à ce stade. Vérifier les exclusions, les accès, la couverture par continent, la non-superposition et le rejeu de plusieurs graines en 1, 2, 4 threads et mode automatique.
