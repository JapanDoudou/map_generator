# ADR 0027 — Entités et emprises mondiales

**Statut** — Accepté le 2026-12-22 pour [MG-046](../../tickets/F10.md).

## Contexte et options

Une tuile peut appartenir à plusieurs objets et une maison peut franchir une limite de bloc. Un tableau dense par objet gaspillerait la mémoire. Une liste propre à chaque bloc exigerait de synchroniser les copies.

## Décision

Core conserve une instance immuable par identifiant logique unique dans le monde. Le modèle partagé définit une emprise rectangulaire et le décalage local de son ancre en orientation nord. Les rotations cardinales se font autour de cette ancre. Un dictionnaire clairsemé par indice mondial référence toutes les instances présentes. Le propriétaire modifie seul cet index, hors lecture concurrente. La suppression retire uniquement les références de l’objet ciblé.

Après les routes, le pipeline produit les réservations de localités et une maison témoin par ville. Les identifiants associent type et numéro de localité, indépendamment des blocs. Le dessin ne définit aucune collision. Le placement définitif attend MG-049.

## Conséquences et vérification

GenerationPipeline.Run renvoie désormais GenerationResult. Les clients doivent recompiler. La déconstruction à deux variables reste disponible. La huitième phase représente les entités. La CLI ajoute une image de diagnostic, sans changer le format des profils.

Le coût mémoire suit la somme des surfaces occupées. Vérifier les vingt tuiles d’une maison traversant deux blocs, les rotations, les refus sans mutation, le retrait sur tuile partagée et le rejeu en direct et en batch. Inspecter le rendu dans Atlas.
