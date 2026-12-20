# ADR 0015 — Débit relatif et sources

**Statut** — Accepté le 2026-12-20 pour [MG-038](../../tickets/F08.md).

## Contexte et options

Les [directions aval](0014-directions-aval.md) forment un graphe sans cycle. Suivre chaque trajet séparément répéterait les calculs aux confluences. Un seuil de débit seul confondrait un petit bassin très arrosé avec un grand bassin.

## Décision

Parcourir les tuiles dans l’ordre topologique en comptant les affluents en attente. Additionner séparément les aires terrestres en tuiles et les apports entiers dans une couche de 64 bits. Chaque tuile terrestre reçoit une unité par défaut, ou la valeur de la pluie fournie à Core. Les exutoires reçoivent le cumul entrant sans pluie locale. Le débit est relatif.

Retenir la première tuile alimentée de chaque branche qui atteint les seuils de bassin et d’altitude physique au-dessus du niveau marin. Propager la présence d’une source vers l’aval pour éviter les doublons. Valeurs initiales communes à la CLI et à Atlas, 128 tuiles et 800 m. Afficher les sources dans le relief et rendre le débit consultable au survol via des couches facultatives.

## Conséquences et vérification

Coût linéaire en temps et mémoire. Pas de modification du profil persisté. Vérifier les confluences, la conservation de la pluie, les seuils inclusifs, les cycles invalides, la reproductibilité et la parité des aperçus.
