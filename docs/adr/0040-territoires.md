# ADR 0040 — Territoires et difficulté indicative

**Statut** — Accepté le 2026-12-31 pour [MG-116](../../tickets/F09.md).

## Contexte et options

Un même type de biome peut se répéter loin de sa première occurrence. Une [région de Voronoï](0022-regions-biomes.md) peut aussi couvrir plusieurs biomes. Pour cibler un territoire, conserver chaque composante connexe du biome terrestre final.

## Décision

Après lissage et avant les réservations, regrouper par côtés communs les tuiles d’un même biome. Garder le fond sous les lits selon [ADR 0021](0021-biomes.md), exclure lac et océan. Donner à chaque composante le premier indice mondial en ordre de lecture augmenté de un. Zéro reste réservé à l’eau. La stabilité vaut à grille et biomes identiques. Deux territoires sont voisins s’ils partagent au moins un côté. Exposer les identifiants voisins dans l’ordre croissant et dans les deux sens.

Le niveau indicatif dépend de l’altitude moyenne après incision, mesurée depuis la mer en proportion du dénivelé maximal configuré. Le niveau 1 passe à 2 dès 15 % et à 3 dès 30 %. Comparer des sommes entières sans arrondi. Le niveau ne crée aucun prérequis. Une frontière géographique ne garantit pas de déplacement possible. Les contraintes physiques de circulation restent indépendantes du classement.

## Conséquences et vérification

Ajouter Territories à la fin du constructeur et de la décomposition positionnelle de NaturalTerrain. Conserver Generate et les profils sans modifier les tirages. Atlas indique le nombre de territoires sur la vue Biomes et les données locales au survol. Le contrat de génération accepte ces informations facultatives. Vérifier la séparation diagonale, la réciprocité et l’ordre des voisins, les seuils avec niveau de mer décalé, le rejeu par blocs et la lecture d’un territoire difficile sans prérequis.
