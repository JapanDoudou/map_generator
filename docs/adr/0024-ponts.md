# ADR 0024 — Ponts entre continents

**Statut** — Accepté le 2026-12-20 pour [MG-044](../../tickets/F09.md).

## Contexte et options

Les [règles de connexion](0023-connexions.md) précisent quelles paires relier. Remblayer le détroit fusionnerait les terres. Un simple segment entre centres ignorerait l’eau et les obstacles.

## Décision

Le profil v1 reçoit un groupe facultatif `bridges`. La portée `maximumSpanTiles` (4096 par défaut, au moins 1) mesure la distance euclidienne entre centres des deux accès terrestres, borne incluse. Le dénivelé `maximumRiseMeters` (250 par défaut, de 0 à 65535) exige un voisin terrestre sec accessible à cette différence d’altitude au plus sur chaque rive.

Limiter les accès à la plus grande composante sèche de chaque continent, à quatre voisins hors emprise des cours d’eau, avec priorité à la première tuile en ordre de lecture en cas d’égalité. Cette réserve doit rester accessible depuis le réseau terrestre.

Réserver les paires obligatoires avant les facultatives, par identifiants croissants. Choisir la paire de rives praticables la plus proche avec un axe rectiligne discrétisé à quatre voisins en mer. Départager par ligne puis colonne du départ puis de l’arrivée. Interdire le partage de cases entre deux ponts. Signaler l’échec obligatoire sans publier de résultat partiel. Une réservation gloutonne peut empêcher un autre pont, sans prouver une impossibilité générale.

## Conséquences et vérification

NaturalTerrain expose les ponts avec leurs deux identifiants et un axe incluant les deux accès. Le relief et l’eau restent intacts. La CLI ajoute la couche `.network.ppm` et Atlas la vue Réseau avec ponts et accès. Vérifier la portée, la pente d’accès, les exclusions, la conservation de la mer et des continents et le rejeu avec différents nombres de threads.
