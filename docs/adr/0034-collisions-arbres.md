# ADR 0034 — Arbres contigus et gabarit au sol

**Statut** — Accepté le 2026-12-30 pour [MG-060](../../tickets/F12.md).

## Contexte et options

Les points de [MG-058](0032-bosquets.md) sont trop éloignés pour former une barrière. Réduire partout la distance de Poisson modifierait aussi la répartition des bosquets. Deux couches de collision précalculées figeraient le gabarit et exigeraient une mise à jour lors du retrait.

## Décision

Conserver les points de départ. Pour un point planté sur quatre en moyenne, tenter un voisin à trois tuiles à l’est ou à l’ouest selon le flux tree-pair.v1 dérivé de l’indice mondial. Appliquer les mêmes exclusions et le même filtre climatique. Le contenu végétal change à profil inchangé.

Interroger l’index de [MG-046](0027-entites.md) à la demande. Le modèle d’arbre porte un masque 2D plein et un tronc cylindrique de rayon 0,5 tuile centré sur l’ancre. Au sol, le personnage 3D est un disque de rayon 0,4 tuile par défaut. Le contact tangent est permis. Les coordonnées entières désignent les centres des tuiles.

## Conséquences et vérification

Le test concerne les arbres au sol uniquement. Pas de physique aérienne ni de sauvegarde. Vérifier la barrière, le passage, les limites de rayon, le retrait sur emprise partagée, le rejeu et l’inspection dans Atlas.
