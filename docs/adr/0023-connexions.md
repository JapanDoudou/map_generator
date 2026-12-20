# ADR 0023 — Règles des liaisons intercontinentales

**Statut** — Accepté le 2026-12-20 pour [MG-043](../../tickets/F09.md).

## Contexte et options

Une matrice complète coûte un espace quadratique même sans liaison. Le nombre de continents peut varier selon la graine. Les profils v1 existants doivent rester lisibles.

## Décision

Ajouter le groupe facultatif `connections` au profil v1. Le préréglage `Isolated` interdit par défaut chaque paire. `Partial` réserve le dernier continent à l’isolement et autorise les autres paires. `Connected` impose la chaîne des identifiants successifs et autorise les autres paires. Les exceptions explicites remplacent la règle de base, sous réserve de respecter l’isolement du mode partiel. Une paire ne peut figurer deux fois, même inversée. Ses deux identifiants doivent être garantis par le minimum du profil.

Conserver dans le terrain naturel une table indépendante des exceptions indexées par paire ordonnée. Calculer à la demande la règle symétrique sur le nombre réel de continents. Aucun tirage supplémentaire. La portée physique et les réservations relèvent de MG-044.

## Conséquences et vérification

Le constructeur du terrain naturel reçoit les règles résolues. Les exceptions peuvent rompre la chaîne par défaut. Vérifier l’aller-retour JSON, les conflits, les trois modes, l’identité du relief et la consultation dans Atlas. À deux continents le mode partiel les sépare tous les deux.
