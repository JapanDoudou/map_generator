# Backlog du générateur de mondes

[Plan de conception](PLAN.md) · [Premier lot](tickets/F01.md)

Les lots suivent l’ordre de développement. Chaque ligne dans une fiche est un ticket à cocher avec son propre test minimal. Les numéros restent stables. Ajouter les nouveaux tickets à la fin de la fiche concernée et indiquer les dépendances si l’ordre change.

Le prototype routier utilise une carte fixe avant la génération naturelle. En production, les réservations obligatoires du lot F11 interviennent avant les routes, les camps opportunistes après, puis la végétation et l’usure finale. Le [plan](PLAN.md) décrit cet ordre d’exécution.

## Conditions de clôture de chaque ticket

- Livrer le comportement et ses tests automatisés dans le même changement. Nommer les tests avec l’identifiant du ticket, par exemple MG_005_Grille_NonCarree. Chaque classe et branche métier ajoutée ou modifiée doit avoir un test pertinent. Le cas indiqué dans la fiche est un minimum. Couvrir aussi les limites et les erreurs applicables.
- Pour chaque correction, reproduire le défaut avec un test qui échoue avant le correctif et réussit après. Conserver les graines et profils nécessaires pour le rejouer.
- Exécuter les tests du ticket et les suites existantes concernées. Lancer la suite complète avant livraison. Documenter la commande, le résultat et les éventuels environnements manquants dans la fiche. Un test indisponible reste à faire.
- Vérifier les résultats avec des valeurs attendues indépendantes, des invariants ou des données de référence versionnées. Justifier chaque modification des références. Pour les rendus, tester aussi les coordonnées et collisions. Pour les performances, réserver les seuils chronométrés à une machine de référence.
- Cocher la case uniquement après réussite. Si le code est découpé en sous-tickets, appliquer ces mêmes conditions à chacun.

## 17 lots et 104 tickets

| Fonctionnalité | Livrable | Tickets |
|---|---|---|
| [F01 — Socle et tests automatisés](tickets/F01.md) | Une commande compile les trois projets et exécute les tests Core, CLI et Godot. | MG-001 à MG-004 et MG-086 (avant F07) |
| [F02 — Configuration et grille du monde](tickets/F02.md) | Un profil versionné produit une grille typée reproductible depuis la CLI. | MG-005 à MG-009 |
| [F03 — Calcul multithread et aperçu Godot](tickets/F03.md) | Une carte témoin de 512 × 512 inspectable pendant les calculs, avec progression et annulation. | MG-010 à MG-014, MG-099 |
| [F04 — Placement des villes et villages](tickets/F04.md) | Des emprises entièrement constructibles avec accès candidats et motifs de rejet visibles. | MG-015 à MG-019 |
| [F05 — Tracé des routes](tickets/F05.md) | Une route entre deux portes, avec son coût, sa largeur et ses franchissements. | MG-020 à MG-024 |
| [F06 — Réseau et usure](tickets/F06.md) | Les villes et villages du prototype sont reliés par un réseau inspectable, avec usure exacte. | MG-025 à MG-030 et MG-084 à MG-085 |
| [F07 — Bruits, continents et altitude](tickets/F07.md) | Une heightmap reproductible avec le nombre demandé de masses terrestres. | MG-031 à MG-035 et MG-088 |
| [F08 — Hydrologie](tickets/F08.md) | Des cours d’eau continus avec sources, débit, lacs, direction et rapides. | MG-036 à MG-040 et MG-089 (après MG-038) et MG-090 (après MG-039) et MG-092 (après MG-091) |
| [F09 — Climat, biomes et connexions](tickets/F09.md) | Un monde naturel avec [biomes configurables](docs/adr/0021-biomes.md) et [connexions par paire](docs/adr/0023-connexions.md) avec [ponts](docs/adr/0024-ponts.md) et [réseau de localités](docs/adr/0025-reseau-naturel.md). [Littoral](docs/adr/0038-littoral.md), [zones humides](docs/adr/0039-zones-humides.md), [territoires](docs/adr/0040-territoires.md) et [règles de progression](docs/adr/0041-profil-progression.md). | MG-041 à MG-045 et MG-093 à MG-095 (entre MG-041 et MG-042), MG-096 et MG-097 après MG-042, MG-114 à MG-117 |
| [F10 — Entités et urbanisme](tickets/F10.md) | Des [entités inspectables](docs/adr/0027-entites.md), puis une ville et un village traversables sans chargement, de la route aux bâtiments. | MG-046 à MG-051 et MG-100 à MG-103 |
| [F11 — Camps, grottes et donjons](tickets/F11.md) | Des lieux d’exploration accessibles avec sous-sol à l’échelle de la surface. [Réservations de donjons](docs/adr/0044-reservations-donjons.md) et [camps](docs/adr/0045-camps.md). [Ruines et monuments](docs/adr/0046-exploration.md). [Passages conditionnels](docs/adr/0042-frontieres.md). | MG-052 à MG-056, MG-120, MG-124 |
| [F12 — Forêts et végétation](tickets/F12.md) | Des arbres individuels [destructibles et restaurables](docs/adr/0035-arbres-temoin.md), des bosquets et des hautes herbes compatibles avec les accès. [Rochers](docs/adr/0036-rochers.md), [baies et filons de fer](docs/adr/0037-ressources.md). | MG-057 à MG-061, MG-118 à MG-119 |
| [F13 — Validation et exports](tickets/F13.md) | Un dossier autonome contenant le monde complet, relisible sans relancer le générateur. [Noms des territoires et lieux](docs/adr/0043-noms.md). | MG-062 à MG-066, MG-129 |
| [F14 — Éditeur de profils et cache](tickets/F14.md) | Une application Godot autonome pour configurer, régénérer et exporter le monde. | MG-067 à MG-070 et MG-087 (après F07) et MG-091 (après MG-040), MG-098 après MG-097, MG-131 |
| [F15 — Trois rendus Godot](tickets/F15.md) | Le même monde explorable en 2D, en 3D low poly et en 3D détaillée. | MG-071 à MG-074 |
| [F16 — Import dans les moteurs](tickets/F16.md) | Un monde témoin commun et trois importateurs vérifiés. | MG-075 à MG-078 |
| [F17 — Performance et livraison](tickets/F17.md) | Une application distribuable avec rapport de performances et suite complète de régression. | MG-079 à MG-083 |
