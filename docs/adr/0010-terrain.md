# ADR 0010 — Relief continental v1

**Statut** — Accepté le 2026-12-19 pour [MG-031 à MG-035](../../tickets/F07.md).

## Contexte et options

Le relief physique doit respecter le nombre demandé et rester indépendant de la grille routière fixe. Un seuil global de bruit donne un nombre incontrôlé de terres. Des noyaux espacés et une croissance connexe donnent une référence pour corriger les effets du seuil marin.

## Décision

Dans Core, fixer la permutation de Perlin par flux v1, composer les octaves dans l’ordre et départager les noyaux par indice. Réserver la séparation entre masses avant le relief. Utiliser des couches entières, zéro pour la mer, identifiants terrestres à partir de un, altitude signée en mètres. Recompter à quatre voisins après application du niveau marin. La CLI traduit les données en aperçus de diagnostic. Les options de terrain ajoutées au profil v1 ont des valeurs par défaut pour les anciens fichiers.

La croissance utilise une file de priorité par partition avec départage par indice linéaire. Sur le relief, chaque bloc lit la même distance au rivage et échantillonne les mêmes coordonnées mondiales. Après seuillage, rétablir les cellules divergentes d’après le masque de croissance, puis recompter. La version actuelle retire les îlots sous la surface minimale et rejette une référence qui ne permet pas de retrouver la cible.

## Conséquences et vérification

Conserver le témoin fixe. Vérifier les valeurs de bruit, les contraintes impossibles, les composantes et la parité entre découpages. Le rendu de référence utilise trois masses sur 1 024 × 1 024 tuiles. Ces aperçus ne définissent pas le format d’export F13.

La partition est remplacée par la [croissance continentale v2](0012-continents.md). Les règles de relief et de recomptage restent en vigueur.
