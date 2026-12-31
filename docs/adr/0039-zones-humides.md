# ADR 0039 — Marais et zones inondables

**Statut** — Accepté le 2026-12-31 pour [MG-115](../../tickets/F09.md).

## Contexte et options

L’humidité seule classerait les plateaux humides à risque. Recalculer une crue sur les lits incisés changerait la surface de drainage qui garantit les écoulements. Le générateur a déjà la [surface hydraulique](0013-drainage.md), les [lits](0017-lits.md) et le [climat](0020-climat.md).

## Décision

Avant placement, distinguer océan, lac, emprise du lit et terrain émergé. Une cuvette dont le sol est sous la surface de drainage ou une berge cardinale d’un lac ou d’une rivière à 10 m de dénivelé absolu au plus de sa surface est inondable. Avec au moins 75 % d’humidité, ce terrain forme un marais. Il s’agit d’un critère de placement sur relief synthétique. Le calcul ne modifie aucun flux. La bande de rive se limite à une tuile adjacente par un côté. Cette approximation ne prédit ni hauteur ni fréquence des crues. Les submersions marines restent hors périmètre.

## Conséquences et vérification

Conserver un octet par tuile dans NaturalTerrain.Wetlands. Ajouter Wetlands en dernier argument du constructeur et de la décomposition positionnelle. Conserver Generate et les profils. CanFarm vérifie uniquement la compatibilité hydrologique de l’emprise entière. Les accès, la pente et les réservations agricoles relèvent de MG-122. Afficher les deux risques sur Réseau sous le littoral et les ouvrages. Vérifier les seuils, les fermes en limite de zone, la continuité aval, le rejeu par blocs et les inspections dans Atlas.
