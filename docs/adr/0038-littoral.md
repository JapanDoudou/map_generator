# ADR 0038 — Littoral et débarquement naturel

**Statut** — Accepté le 2026-12-31 pour [MG-114](../../tickets/F09.md).

## Contexte et options

La distance au rivage ne distingue pas une côte basse d’une falaise. Réutiliser la pente des accès de [ponts](0024-ponts.md) ferait dépendre le débarquement d’un réglage d’ouvrage. Le relief et l’hydrologie suffisent pour caractériser la rive naturelle.

## Décision

Calculer une couche par tuile après l’incision, avant les réservations. Une rive terrestre touche l’océan par un côté. Exclure les lacs et l’emprise des rivières. Le gabarit témoin du relief synthétique classe comme falaise toute rive à plus de 40 m au-dessus du niveau marin. Une plage plus basse ou égale à cette limite permet le débarquement si une tuile cardinale sèche hors littoral est accessible avec un dénivelé absolu de 40 m au plus. Une plage sans sortie reste distincte d’une falaise.

## Conséquences et vérification

Conserver le résultat dans NaturalTerrain.Coast, à raison d’un octet par tuile. Le constructeur positionnel de NaturalTerrain et sa décomposition reçoivent Coast en dernier argument. Les méthodes Generate et les profils v1 restent identiques. Le test CanLand indique un accès naturel local avant obstacles et réservations. Il ne garantit ni traversée autorisée entre continents ni chemin jusqu’à une ville. Les règles des ponts restent intactes. Superposer les ouvrages et le réseau aux côtes dans Atlas et la CLI.

Comparer deux rives de même longueur, les seuils inclusifs, l’absence de sortie, les eaux intérieures et le rejeu par blocs. Vérifier la vue Réseau et l’inspection dans Atlas.
