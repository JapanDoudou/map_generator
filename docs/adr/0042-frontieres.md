# ADR 0042 — Réservation des franchissements

**Statut** — Accepté le 2026-12-31 pour [MG-124](../../tickets/F11.md).

## Contexte et options

Limiter les contrôles aux routes omettrait les passages à pied, les frontières communes avec un troisième territoire et les autres ponts. Un masque par tuile confondrait deux franchissements au même endroit. Les [règles du profil](0041-profil-progression.md) portent sur des paires de tuiles.

## Décision

Avant placement des localités, recenser chaque contact cardinal sec et chaque pont par ses deux extrémités. Conserver les règles cumulées dans les deux sens. Les limites événementielles contrôlent chaque franchissement couvert. Pour les frontières géographiques terrestres du relief synthétique, seules les marches de 120 m au plus sont praticables. Ce seuil de prototype distingue les ruptures du relief synthétique des accès en pente, dont le passage témoin de 107 m. Il ne modélise pas une pente de marche réelle. Les falaises plus hautes bloquent le franchissement. Les lits restent fermés et les ponts existants restent des traversées explicites.

Réserver les deux extrémités avant les localités et les obstacles. Les routes traversent une porte par un pas cardinal, jamais en diagonale. Elles respectent les coupures physiques sans simuler les acquis.

## Conséquences et vérification

Le placement peut déplacer les arbres. Inclure les règles effectives dans la clé de sauvegarde des coupes et conserver les clés existantes des mondes sans progression. Conserver le profil existant et le résultat des mondes libres. Comparer col et plaine, deux ponts, entrées tierces, cumul, refus d’un accès impossible et dégagement des réservations. Vérifier la vue Réseau. La liaison des objectifs et la validation complète des contournements restent à venir.
