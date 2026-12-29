# ADR 0028 — Génération urbaine commune

**Statut** — Accepté le 2026-12-29 pour [MG-100, MG-048, MG-049, MG-101 et MG-102](../../tickets/F10.md).

## Contexte et options

Une scène instanciée depuis le monde empêcherait la CLI de reproduire les calculs. Copier le plan de démonstration ignorerait le terrain réel. Un fichier externe référencé par nom peut changer entre deux générations.

## Décision

Core reçoit une emprise carrée sèche, une vue du relief, les portes retenues, un numéro de ville et la graine du monde. Des flux v1 séparés par domaine et numéro déterminent rues et bâtiments. La scène Ville fournit ces entrées sur un terrain simulé. Le monde embarque la valeur du profil JSON v1 dans le champ facultatif city du profil v1. Son absence conserve les réservations et maisons de 0027. Les lecteurs anciens refusent le nouveau champ inconnu.

La réservation précède les routes. Pour ces villes, le réseau extérieur s’arrête aux seuils. Les plans sont calculés séquentiellement avant publication des entités et intégrés en coordonnées mondiales. Le coût augmente avec la surface réservée. Aucune scène supplémentaire au passage d’une porte.

Les chemins de rues ont quatre voisins pour garantir la continuité à pied. La recherche extérieure accepte aussi les diagonales. Une recherche de Dijkstra multi-source depuis la place donne les chemins vers les portes et les embranchements secondaires. Deux recherches supplémentaires relient les quartiers si la densité de rues est positive. Le coût inclut le dénivelé et une variation reproductible. Les composantes libres donnent les îlots. Les parcelles de façade sont disjointes et leur ordre est mélangé par un flux propre avant application de la densité arrondie au plus proche.

## Conséquences et vérification

Vérifier la relecture stricte, les emprises et seuils, le rejeu isolé des plans du monde, le déterminisme selon les threads et les blocs, la parité CLI et Atlas et les anciens profils. Inspecter les deux scènes dans Godot.
