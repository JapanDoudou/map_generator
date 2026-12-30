# ADR 0035 — Sauvegarde des arbres du témoin

**Statut** — Accepté le 2026-12-30 pour [MG-061](../../tickets/F12.md).

## Contexte et options

Modifier l’index publié altérerait la référence. Sauvegarder la carte entière dupliquerait les couches du monde. Le témoin doit pouvoir rejouer les retraits sur la même génération.

## Décision

Core reconstruit un index de consultation depuis la source stabilisée en excluant les identifiants détruits. Les couches et modèles immuables sont partagés. Le JSON v1 contient Version, World et Removed (identifiants uniques triés). Refuser les autres versions, mondes, doublons, objets inconnus ou non arborés. Atlas identifie la configuration par SHA-256 de la requête JSON, dans le périmètre de cette version du témoin. Une évolution incompatible exigera une nouvelle version.

Atlas ouvre la génération intacte. Maj + clic droit recharge explicitement la sauvegarde. Le clic droit bascule un arbre de l’emprise source et publie le résultat après remplacement du fichier par renommage. La CLI continue à exporter la référence.

## Conséquences et vérification

Le témoin paie une reconstruction de l’index et un rendu par action en tâche de fond. Contrôler les collisions partagées de [MG-060](0034-collisions-arbres.md), la relecture, les refus et la restauration dans Atlas.
