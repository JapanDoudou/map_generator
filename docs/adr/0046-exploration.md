# ADR 0046 — Ruines et monuments isolés

**Statut** — Accepté le 2027-01-02 pour [MG-120](../../tickets/F11.md#mg-120).

## Contexte et options

Un placement après les routes pourrait condamner une ruine imposée. Réserver les lieux avant les voies permet de protéger leur entrée. Un groupe facultatif `exploration` versionné dans le profil du monde regroupe les paramètres des lieux sauvages. Atlas lit ce même groupe avec `--exploration`. Les anciens profils et les clés de sauvegarde sans demande restent inchangés.

## Décision

En version 1, réserver exactement `ruins` emprises de 7 × 7 et `monuments` emprises de 3 × 3. Les origines nord-ouest `fixedRuins` comptent dans le quota, dans l’ordre déclaré. Après les [camps desservis](0045-camps.md), vérifier chaque origine puis compléter par les flux stables `ruins.v1` et `monuments.v1`. Rejeter une contrainte impossible avec son diagnostic. La réservation gloutonne ne cherche pas à déplacer les localités, donjons ou camps existants.

Conserver au moins `minimumCityGapTiles` tuiles entières entre les rectangles des lieux et des localités sur au moins un axe. Exiger une couronne sèche libre. Réserver l’emprise et l’approche extérieure de l’entrée centrale sud contre les routes et les obstacles. Les trois tuiles juste au sud de l’approche doivent aussi être sèches et libres lors du placement. La tuile centrale reste dégagée de végétation et de rochers. Cette accessibilité locale ne garantit pas encore un sentier jusqu’à une ville. MG-123 traite les liaisons.

## Conséquences et vérification

Vérifier l’origine imposée, les chevauchements, la coexistence avec les franchissements, les camps et les donjons, le rejeu par blocs et les noms dans Atlas. Les réglages actifs participent à la clé des sauvegardes des arbres.
