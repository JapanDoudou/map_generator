# Map Generator

[Conception](PLAN.md) · [Backlog](BACKLOG.md) · [Suivi du socle](tickets/F01.md) · [Revue QA Red / Green](docs/QA-generation.md)

## Atlas — scène principale

Importer [project.godot](godot/MapGenerator.Editor/project.godot) dans Godot 4.8 .NET. Compiler puis appuyer sur **F5**. Après migration, rouvrir le projet depuis ce nouveau dossier dans le gestionnaire Godot.

Atlas démarre en fenêtre **QHD (2560 × 1440)**. Pour changer la résolution dans Godot, ouvrir **Projet → Paramètres du projet → Affichage → Fenêtre → Taille**, modifier **Viewport Width** et **Viewport Height**, puis relancer avec **F5**. Les dimensions de la carte se règlent séparément dans Atlas.

### Créer et réutiliser une ville

1. Dans Atlas, ouvrir **Ville →**. Le profil **Standard** propose une zone de 64 × 64 tuiles, une place de 8 × 8 et 65 % de parcelles bâties. **Paramètres avancés** règle les rues secondaires et l’influence de la pente.
2. Choisir la graine, le terrain et les portes de simulation. Cliquer sur **Générer la ville**. Zoomer au trackpad ou à la molette, déplacer la carte par glissement et revenir à la vue initiale avec **Recentrer la carte**.
3. Saisir un nom puis cliquer sur **Enregistrer le profil**. Le fichier JSON est conservé dans `user://cities/`. Enregistrer sous le même nom remplace le profil personnel. Pour le retrouver, le sélectionner puis cliquer sur **Charger le profil**.
4. Cliquer sur **Retour au monde**. Sous **Villes et routes**, choisir le profil. Pour reproduire la démonstration en 1024², garder la graine 77 et choisir **Standard**. Dans les paramètres avancés de l’eau, régler **Bassin minimal par source** à **2 048** pour espacer les cours d’eau et libérer des emprises sèches.
5. Cliquer sur **Régénérer la carte**, puis **Entités → Voir une maison**. Les portes corail relient les routes aux rues ivoire. Le monde fournit le relief et les portes réels et dérive une variante par ville. **Historique · 8 × 8** conserve la carte initiale.

Le contour de la ville suit les rues à l’intérieur de la zone disponible. **Lieux d’intérêt** indique le centre de la place et les entrées des bâtiments en coordonnées locales, depuis le coin supérieur gauche. Dans **Monde → Entités**, survoler le bâtiment pour lire ses coordonnées mondiales.

| Lieu | Couleur | Attribution |
|---|---|---|
| Place centrale | Sable | Toujours présente |
| Hôtel | Violet | Premier bâtiment par proximité de la place |
| Épicerie | Vert | Deuxième bâtiment |
| Forge | Orange | Troisième bâtiment |

Les bâtiments restants sont des maisons dorées. À 0 % de parcelles bâties, seule la place reste dans la liste. Les marchands sont représentés par leur boutique.

![Simulation d’une ville de 48 tuiles](docs/atlas-lieux.png)

![La ville raccordée dans le monde](docs/atlas-lieux-monde.png)

Pour la CLI, intégrer le contenu du [profil de ville](profiles/cities/standard.json) sous la clé `city` du profil du monde. Le [monde de démonstration](profiles/urban-1024.json) est prêt à générer avec `dotnet run --project src/MapGenerator.Cli -- terrain profiles/urban-1024.json atlas`. Ouvrir `atlas.entities.ppm` pour voir les rues et les bâtiments.

### Suivre la génération

Le panneau **Direct** en haut à droite est actif dès le lancement. Il montre le relief, les sources et les lacs, les rivières, la température, les biomes, les ponts, les villes et routes, puis les entités. Chaque ligne indique le temps de calcul de la phase. La barre mesure la proportion de phases terminées. Les phases ont des durées différentes.

- **Pause** termine la phase en cours et conserve son image. **Pas** avance d’une phase. Après la dernière, un pas valide l’affichage final. **Lecture** reprend l’enchaînement automatique.
- **Annuler la génération** en bas à droite interrompt aussi une pause. La dernière carte validée redevient visible et inspectable.
- Pour une génération rapide, désactiver **Direct** entre deux calculs, puis cliquer sur **Régénérer la carte**. La CLI utilise toujours ce mode batch.

Le réglage **Preview Seconds** du nœud Generation définit le temps minimal d’affichage automatique de chaque étape. Les aperçus sont limités à 1 024 pixels par axe. L’inspection détaillée revient avec la carte finale à pleine résolution.

![Pause sur la phase Biomes, graine 77](docs/atlas-live.png)

### Explorer le résultat

Une fois la génération initiale terminée, **Réseau** affiche 6 villes, 3 villages et 1 pont avec la graine 77. Le mode **Partiellement connectés** garde le continent 3 isolé. **Relief** retrouve la carte naturelle sans superposition. Si Atlas était déjà lancé avant une mise à jour, arrêter la partie avec **F8** puis relancer avec **F5**.

Dans **Monde → Réseau**, zoomer sur la côte au sud de la carte. Avec les réglages initiaux, le cyan indique un débarquement naturel en (260, 975), le sable une plage sans sortie en (254, 973) et le violet une falaise en (360, 979). Le survol confirme chaque catégorie. Le [critère géographique](docs/adr/0038-littoral.md) vérifie une sortie sèche vers l’intérieur avant les obstacles et les réservations. Les ponts et les routes restent visibles par-dessus le littoral.

![Plages et falaises dans Atlas](docs/atlas-littoral.png)

Sur la même carte, survoler le bleu en (281, 966) pour lire « Zone inondable » et le vert en (439, 949) pour lire « Marais ». Le [classement des zones humides](docs/adr/0039-zones-humides.md) tient compte des cuvettes, du niveau des lacs et cours d’eau voisins et de l’humidité. Les terrains exposés sont écartés sur toute l’emprise lors du contrôle hydrologique d’une ferme. Le placement des fermes reste à venir.

![Marais et berges inondables dans Atlas](docs/atlas-marais.png)

Pour reproduire le [réseau de démonstration](profiles/network-1024.json), choisir **Interconnectés** à partir de ces réglages et générer. La graine 77 donne 6 villes, 3 villages et 3 ponts en 1024². La CLI produit le même aperçu dans `atlas.network.ppm` avec `dotnet run --project src/MapGenerator.Cli -- terrain profiles/network-1024.json atlas`.

![Éditeur Atlas, graine 77](docs/atlas-godot.png)

#### Inspecter une maison

En haut à gauche, choisir **Entités** puis **Voir une maison**. Chaque clic centre la carte sur la maison suivante à 1 200 %. Pour retrouver la vue d’ensemble, cliquer sur le pourcentage en bas à droite. Si la couche est grisée, activer **Villes et routes** et régénérer.

Avec les réglages initiaux, la graine 77 affiche 15 entités urbaines, 478 arbres, 655 rochers ou formations, 240 buissons à baies et 365 filons de fer. Les six villes sont en bleu et les trois villages en vert menthe. Chaque ville contient une maison témoin de 5 × 4 tuiles en or. Le point rose indique son ancre. Survoler les vingt tuiles de la première maison affiche les mêmes identifiants `city-1` et `house-1`.

La CLI écrit la couche dans `atlas.entities.ppm` avec la commande ci-dessus. Chaque pixel représente une tuile. L’image sert au diagnostic, sans sérialiser l’index.

![Vue Entités centrée sur la première maison](docs/atlas-entites.png)

Le relief initial reprend le [profil 1 024](profiles/terrain-1024.json). Choisir le format, la graine, le nombre de continents et la force du relief. **Hasard** tire une autre graine. **Régénérer la carte** applique les réglages. Une annulation ou un profil impossible conserve la dernière carte valide.

- Dans **Continents**, ouvrir les paramètres avancés pour la découpe des côtes, le bras de mer et la surface minimale. Changer la taille ou le nombre de continents recalcule la surface minimale proportionnellement à la place disponible par continent. Ajuster ensuite sa valeur si nécessaire.
- À partir de deux continents, choisir **Connexions entre continents**. **Isolés** interdit les liaisons par défaut. **Partiellement connectés** autorise les paires sauf celles du dernier continent, qui reste isolé. **Interconnectés** impose les liaisons 1–2, 2–3 et suivantes, et autorise les autres. Dans les paramètres avancés, préciser les exceptions par paire. Changer de préréglage les efface. Après **Régénérer la carte**, le bilan liste les liaisons imposées et autorisées. Choisir **Réseau** en haut de la carte pour voir les ponts dorés et leurs deux accès blancs. Les paramètres avancés des connexions règlent la portée en tuiles et le dénivelé maximal des accès en mètres. En mode partiel, imposer 1–2 sur la graine 77 à trois continents pour tester une traversée.
- Sous **Villes et routes**, choisir les quantités par continent. Cliquer sur **Régénérer la carte**, puis sur **Réseau** en haut à gauche. Le corail indique les villes, le vert menthe les villages et le blanc les portes utilisées. Les repères de localités sont agrandis pour la lecture et le survol indique l’emprise réelle. Les routes principales sont crème et les chemins secondaires ocre. Survoler une tuile pour lire son affectation. Désactiver **Villes et routes** puis régénérer pour ne garder que les ponts, le littoral et les zones humides.
- Dans **Relief**, ouvrir les paramètres avancés pour les limites d’altitude et de profondeur. Le curseur principal renforce les chaînes de montagnes.
- Passer de **Relief** à **Altitude** ou **Continents** sans recalcul. Survoler une tuile pour lire son altitude, glisser pour se déplacer et cliquer sur le pourcentage pour recentrer.
- Dans **Monde** et **Ville**, placer le pointeur sur la zone à examiner. Écarter deux doigts sur le trackpad pour zoomer et les rapprocher pour dézoomer, entre 100 et 1 200 %. La molette utilise le même point de zoom. Les boutons + et − zooment au centre de la vue Monde.

Pour reproduire le contrôle graphique depuis la racine, après compilation, lancer avec un environnement graphique et la commande Godot .NET dans le PATH

```sh
EDITOR_CAPTURE="$PWD/atlas.png" godot --path godot/MapGenerator.Editor --script "$PWD/tests/network_startup.gd"
```

## Qualité C#

Consulter la [carte du code et les écarts du prototype](ARCHITECTURE.md). Depuis la racine avec le SDK de `global.json`, exécuter `sh scripts/lint.sh` puis `sh tests/run.sh`. La CI lance les mêmes scripts.

Le [script de lint](scripts/lint.sh) vérifie la mise en forme avec `dotnet format`, applique les [règles Roslyn](scripts/Readability/Program.cs) et compile chaque projet avec les analyseurs .NET 10 recommandés, les règles de style configurées et les avertissements traités comme erreurs. Il couvre les fichiers C# de `src`, `godot`, `tests` et `scripts` hors sorties générées. Roslyn provient du SDK .NET.

- `MGCS001` interdit un ternaire dans un autre ternaire.
- `MGCS002` limite une expression logique à trois opérateurs combinés `&&` ou `||`, parenthèses comprises. Extraire un prédicat métier ou introduire une garde.
- `MGCS003` interdit un `else` après une branche qui finit explicitement par `return`, `throw`, `break` ou `continue`.

Pour appliquer le formatage, lancer `sh scripts/lint.sh --fix` sur un arbre dont les modifications sont connues. Le script reformate toutes les sources C# puis vérifie les autres règles. Examiner les diagnostics, simplifier la logique concernée et relancer sans option. Rejouer les exemples positifs et négatifs avec `python3 -m unittest discover -s tests -p test_lint.py`.

## Exécuter les tests

Depuis la racine, lancer `sh tests/run.sh` avec Python 3, Git, le SDK .NET 10 et Godot 4.8.0 édition .NET. Les prérequis NuGet sont détaillés ci-dessous. Le lanceur découvre les fichiers `tests/test_*.py` avec `unittest`. Il compile les trois projets, vérifie la CLI, les dépendances et le hook Git, puis contrôle son propre comportement face à un échec dans une suite temporaire.

La commande affiche le rapport et le conserve dans `TestResults/tests.log`. Un échec produit un code de sortie non nul. Les messages de rejet de commits dans le test du hook sont attendus. Le [workflow GitHub Actions](.github/workflows/tests.yml) exécute la même commande sur les push et les pull requests, puis conserve le rapport dans l’artefact `regression-report`, y compris en cas d’échec.

## Vérifier MG-001

Depuis la racine, avec le SDK .NET 10 (version minimale dans `global.json`) et les paquets NuGet de Godot 4.8.0 disponibles en cache ou en ligne, lancer la commande suivante.

```sh
sh tests/MG-001.sh
```

Le script compile la CLI et Core, contrôle leurs références résolues, vérifie la sortie de la CLI puis compile le projet Godot. Le contrôle MSBuild refuse les assemblages dont le nom contient « Godot » dans Core et la CLI. Un échec entraîne un code de sortie non nul.

Sur macOS, pour une restauration hors ligne avec Godot installé dans Applications, utiliser le dossier `/Applications/Godot_mono.app/Contents/Resources/GodotSharp/Tools/nupkgs` comme source NuGet locale.

Pour tester uniquement la partie indépendante du moteur, exécuter `dotnet build src/MapGenerator.Cli` puis `dotnet run --no-build --project src/MapGenerator.Cli`. La CLI affiche actuellement le nom de l’application.

Pour ouvrir la scène, importer `godot/MapGenerator.Editor/project.godot` dans Godot 4.8.0 édition .NET. La solution de l’éditeur référence le projet Godot, qui compile Core comme dépendance.

## Vérifier MG-004

Le test utilise `GODOT_BIN`, puis la commande `godot` du PATH, puis l’installation macOS dans `/Applications/Godot_mono.app`. Si nécessaire, définir `GODOT_BIN` avec le chemin de l’exécutable de l’édition .NET.

```sh
python3 -m unittest discover -s tests -p test_godot.py -v
```

Le test compile le projet puis lance Godot sans fenêtre. Le [test de génération](tests/generation.gd) charge la scène principale. Le [test historique](tests/main_scene.gd) ouvre la scène de régression routière et vérifie la racine `Main` de type `Label` et le texte « Map Generator » après `_Ready()`. Une erreur Godot, une sortie anormale, une confirmation absente ou un délai dépassant 30 secondes font échouer le test. Le rendu graphique reste à vérifier séparément.

## Commits et versions

Activer le contrôle local avec `git config --local core.hooksPath .githooks` après clonage si aucun autre gestionnaire de hooks n’est installé. Python 3 est requis. Lancer `sh tests/commit-msg.sh` pour tester le hook dans un dépôt temporaire.

Suivre la [procédure de clôture](skills/finish-ticket/SKILL.md). Exemple de titre valide : `feat(core): initialiser la grille (MG-005)`. Pour les tickets, le hook vérifie aussi la nouvelle entrée indexée dans [CHANGELOG.md](CHANGELOG.md). Les changements restent sous « À publier » jusqu’à une livraison versionnée.

## Profils v1

Créer `monde.json` avec `{"version":1,"seed":42,"grid":{"width":512,"height":512}}` puis lancer `dotnet run --project src/MapGenerator.Cli -- profile monde.json effectif.json`. La commande valide le profil et écrit les paramètres effectifs dans le fichier de destination, en remplaçant son contenu. Les dimensions sont en tuiles. Les champs `unitsPerTile` et `metersPerTile` valent 1 par défaut.

Les plages `continents`, `biomes`, `caves`, `dungeons` et `villages` utilisent `{"min":1,"max":3}` pour une plage inclusive de 1 à 3. La surcharge `"villageOverrides":{"1":{"min":0,"max":0}}` désactive les villages sur le premier continent. Les identifiants commencent à 1. Sans grottes, tous les donjons prévus sont en extérieur.

Le paramètre `memoryBudgetBytes` vaut 536870912 octets (512 Mio) par défaut. Il couvre les données numériques des couches. Prévoir séparément la mémoire des objets .NET et du moteur.

## Carte témoin de 512 × 512 tuiles

![Carte témoin avec crête au nord, rivière centrale et baie au sud](docs/carte-temoin.png)

Lancer `dotnet run --project src/MapGenerator.Cli -- sample carte.ppm`. Pour reproduire cet aperçu PNG avec ImageMagick, lancer `magick carte.ppm carte.png`.

La carte fixe sert aux essais de tracé. La rivière descend depuis la crête au nord vers la baie. Les trois grands carrés orange représentent les réservations des villes (40 × 40) et le petit celui du village (20 × 20). Les motifs de toits servent de légende visuelle. Cette image de référence conserve les localités fixes sans routes. Cette commande utilise toujours le même terrain, indépendamment du profil v1.

## Scène de régression routière

Compiler avec `dotnet build godot/MapGenerator.Editor/MapGenerator.Godot.csproj`, puis lancer `godot --path godot/MapGenerator.Editor res://Regression/Main.tscn` avec Godot .NET 4.8. Sur macOS, remplacer `godot` par `/Applications/Godot_mono.app/Contents/MacOS/Godot` si nécessaire.

La [capture historique](docs/reseau-godot.png) illustre le réseau de référence. La scène de régression conserve les commandes nécessaires aux tests.

Utiliser la molette pour zoomer autour du pointeur, glisser avec le bouton gauche pour déplacer la carte et cliquer pour sélectionner une tuile. Les vues **Altitude**, **Terrain** et **Localités** conservent la sélection. **Recentrer** rétablit le cadrage initial.

**Recalculer** reconstruit le même terrain fixe en arrière-plan avec le nombre automatique de threads. Le numéro de carte augmente après chaque calcul accepté. **Annuler** conserve la dernière carte terminée, y compris si le calcul est terminé mais que son résultat attend encore son affichage. Sur une machine rapide, le calcul peut finir avant le premier clic.

## Tester le placement automatique

![Sites calculés et accès candidats](docs/placement-godot.png)

**Vue d’ensemble** et **Placement** partagent les mêmes villes, routes, chemins et ponts. **Localités** isole les emprises de ces villes et du village. La commande `dotnet run --project src/MapGenerator.Cli -- network` produit le graphe correspondant.

Dans **Placement**, les portes utilisées sont jaunes et les portes disponibles blanches. Cliquer sur une voie affiche sa nature. Cliquer dans une emprise en dehors des rues affiche le score du site. Sur les autres tuiles, le cadre simule une ville centrée sur la sélection. Le rouge signale un refus et le vert une emprise disponible. Le bouton **Masquer la variante** retire le tracé en pointillés.

Le [réglage du prototype](src/MapGenerator.Core/Samples/PlacementStudy.cs) propose trois villes de 40 × 40 puis un village de 20 × 20, avec 64 tuiles libres sur au moins un axe. Le générateur échantillonne les origines tous les 12 pixels. Il exclut l’eau et la crête et vérifie les quatre voisins de chaque tuile. Le seuil de pente du relief témoin est un réglage de démonstration de 5 mètres de dénivelé par mètre horizontal. Chaque accès fait 3 tuiles de large, avec 6 tuiles de dégagement extérieur.

Le score additionne la distance de Manhattan du centre à l’obstacle le plus proche, plafonnée à 512, et 12 points par accès. Le générateur essaie les sites par score décroissant, avec au plus 4 096 essais par type. Les villes sont fixées avant les villages. Un échec concerne les possibilités explorées sur cet échantillon. Les paramètres de placement sont disponibles en C# dans `PlacementSettings`. Leur édition dans Godot reste à venir.

## Relief continental de 1 024 × 1 024 tuiles

![Trois continents, relief ombré de la graine 77](docs/terrain-1024.png)

Le [profil de test](profiles/terrain-1024.json) impose trois continents d’au moins 75 000 tuiles et 12 tuiles de mer entre eux. La [carte d’altitude 16 bits](docs/altitude-1024.png) conserve un échantillon par tuile. Le relief coloré montre les profondeurs en bleu, les plaines en vert, les crêtes en brun et les sommets en blanc. Ces couleurs représentent l’altitude seule.

Depuis la racine, avec ImageMagick pour les deux conversions PNG, lancer

```sh
dotnet run --project src/MapGenerator.Cli -- terrain profiles/terrain-1024.json terrain
magick terrain.ppm -strip terrain.png
magick terrain.pgm -strip -depth 16 altitude.png
magick terrain.network.ppm -strip reseau.png
```

La commande remplace les fichiers du préfixe indiqué. Le PGM encode les mètres signés décalés de 32 768 en entiers non signés sur 16 bits, octet fort en premier. Soustraire 32 768 à la valeur brute du PGM ou du PNG gris. La terre commence strictement au-dessus du niveau marin. Ces diagnostics sont distincts du format de livraison F13.

Dans Atlas, survoler une tuile terrestre pour lire **Aval** suivi des coordonnées X et Y du voisin vers lequel l’eau s’écoule. Le calcul suit la surface de drainage, qui peut dépasser le sol dans une cuvette. Les lacs et l’océan terminent les trajets.

Dans **Hydrologie**, choisir un bouton par ligne puis **Régénérer la carte**. Le bouton central reprend le réglage initial. Une saisie avancée hors préréglage désélectionne les trois boutons de la ligne.

| Réglage rapide | Premier choix | Choix initial | Dernier choix |
|---|---|---|---|
| Nombre de cours d’eau (bassin minimal par source) | Peu · 512 tuiles | Modéré · 128 tuiles | Beaucoup · 32 tuiles |
| Longueur moyenne (altitude minimale des sources) | Courte · 0 m | Moyenne · 800 m | Longue · 1 600 m |
| Sinuosité | Faible · 0 % | Naturelle · 70 % | Forte · 100 % |

La longueur suit le cours d’eau jusqu’au lac ou à la mer. Les valeurs en mètres indiquent une altitude. Les sources hautes ont généralement un trajet plus long et sont plus rares. Le relief peut même empêcher toute source si les sommets restent sous le seuil. Plusieurs sources peuvent rejoindre le même fleuve.

Dans **Relief**, les points cyan marquent les sources. Zoomer puis survoler leur centre pour lire « Source » et le débit relatif. Une tuile terrestre apporte une unité de pluie. Les lacs et l’océan reçoivent uniquement le cumul entrant. Déplier **Hydrologie → Paramètres avancés de l’eau**, puis générer à nouveau. Le bassin minimal (`minimumBasinTiles`, 128 tuiles) et l’altitude minimale (`minimumHeightMeters`, 800 m au-dessus de la mer) filtrent les sources. La pluie uniforme (`rainfall`, 1 par défaut) multiplie le débit. Zéro supprime les sources. En CLI, ajouter le groupe optionnel `"hydrology": {"minimumBasinTiles": 128, "minimumHeightMeters": 800, "rainfall": 1}` au profil v1.

Le même volet règle les lits. Un ruisseau occupe une tuile. Au seuil de débit (`riverDischarge`, 512 par défaut), il devient une rivière de trois tuiles. La largeur augmente par paliers impairs jusqu’à `maximumWidthTiles` (5 par défaut, de 3 à 15). Le survol distingue le débit de l’axe et l’apport local d’une rive. La largeur affichée est nominale, les rives s’arrêtent au littoral.

Dans Hydrologie, la **sinuosité** (`meanderPercent`, 70 % par défaut) module la descente et la traversée des plateaux avec du bruit de Perlin. À 0 %, retrouver les tracés antérieurs. Changer ce réglage peut déplacer les sources et les confluences.

Au survol de l’axe, lire la pente du fond et le type de courant. Dans **Hydrologie**, la distance de mesure (`gradeDistanceTiles`, 3 par défaut, de 1 à 64) suit le cours, diagonales comprises. La pente utilise la distance par tuile (`grid.metersPerTile`). Elle s’arrête à la surface du lac ou de la mer. Les rives gardent leur propre indication.

L’eau calme est bleue, les rapides bleu clair au-dessus de `rapidsPercent` et les cascades blanches au-dessus de `waterfallPercent`. Les marqueurs de source restent prioritaires. À égalité, la catégorie inférieure s’applique. Le relief de référence est très accentué avec 1 m par tuile. Les seuils de jeu par défaut sont de 1 200 % et 3 500 %, soit des chutes de 12 et 35 m par mètre horizontal. Pour conserver le même classement à **100 m par tuile**, régler les seuils à **12 % et 35 %**.

Le PGM et la vue Altitude donnent le fond après creusement. La profondeur cible `bedDepthMeters` vaut 2 m par défaut (de 1 à 100). Le lit reste au-dessus de la mer sur terre et respecte le seuil d’altitude aux sources. Aux cols, il peut être beaucoup plus profond pour maintenir une pente descendante ou nulle. La surface d’écoulement tient compte de l’eau qui remplit le lit.

Dans **Relief**, la graine 77 en 1 024² montre un lac bleu à l’ouest du grand continent de gauche. Les eaux au niveau de la mer ou en dessous qui ne rejoignent aucun bord par quatre voisins sont des lacs. La [surface de drainage](docs/adr/0013-drainage.md) remplit les autres cuvettes jusqu’au col le plus bas sans changer le PGM physique. Core accepte aussi des coordonnées de lacs à conserver en altitude. Ce choix reste interne à Core.

Les valeurs par défaut du groupe optionnel `terrain` sont `minimumArea` de 64 tuiles, `seaGap` de 3 tuiles, `minimumMeters` de −2 400, `seaLevelMeters` de 0 et `maximumMeters` de 4 200. Les options `coastRoughness` (0 à 1, défaut 0,22) et `mountainStrength` (0 à 2, défaut 1) règlent la découpe du littoral et la force des chaînes. La plage `continents` fixe la cible inclusive. La [croissance continentale v2](docs/adr/0012-continents.md) conserve le pourtour océanique. Elle vise 43 % de la surface intérieure, ou le total des minima si celui-ci est supérieur. Les premiers continents reçoivent une part plus importante de la surface disponible au-delà du minimum. Un continent bloqué peut rester sous sa cible s’il atteint son minimum. Le générateur essaie jusqu’à quatre dispositions avant de signaler un échec. La même graine produit un relief différent de la version à partitions. Le budget de travail estimé est de 64 octets par tuile.

## Climat dans Atlas

Dans le panneau de droite, descendre sous Hydrologie. Choisir la chaleur, l’humidité et la couverture forestière puis générer. Le survol indique la température en °C, l’humidité et le potentiel forestier en pourcentage. Ce dernier mesure la capacité du milieu à accueillir une forêt. Les points roses de **Potentiel forestier** indiquent les emplacements candidats.

Pour comparer les bosquets, ouvrir **Climat → Paramètres avancés**, régler **Densité potentielle** à 0 % puis à 200 % et régénérer après chaque changement. Dans **Entités**, les couronnes vertes entourent un pied brun. Le survol indique l’espèce, l’identifiant et les collisions des arbres en 2D et 3D. Les arbres restent disponibles quand **Villes et routes** est désactivé. La CLI produit le même aperçu dans `.entities.ppm` avec le réglage `climate.forest`.

Avec les réglages initiaux (1 024 × 1 024, graine 77), zoomer sur la côte au sud-est, près de (808, 918). Les deux pins ont des couronnes contiguës. Survoler les deux tuiles vertes entre les pieds bruns pour lire « 2D bloquée · 3D libre ». Sur chaque pied, les deux profils sont bloqués. Atlas teste les collisions au sol avec un rayon de personnage de 0,4 tuile.

Dans **Monde → Entités**, faire un **clic droit** sur le pin en (809, 918) pour le couper. Son voisin reste debout. Survoler l’emplacement vide pour retrouver son identifiant et refaire un clic droit pour restaurer le pin. Chaque modification remplace la sauvegarde de cette configuration dans `user://trees/`.

Une génération démarre toujours intacte. Pour reprendre une coupe après régénération, faire **Maj + clic droit** sur la carte avant toute nouvelle coupe. [Aperçu après relecture](docs/atlas-arbre-coupe.png).

![Passage entre deux pins dans la vue Entités](docs/atlas-collisions-arbres.png)

Dans **Monde → Entités**, les points gris clair indiquent les rochers et le centre des formations grises. Avec la graine 77 en 1 024 × 1 024, zoomer près de (312, 935). Toute la formation `rock-312-935` bloque le passage en 2D et au sol en 3D. Survoler son bord pour retrouver le même identifiant qu’au centre. La CLI affiche les mêmes emprises dans `.entities.ppm`.

![Formation rocheuse dans Atlas](docs/atlas-rochers.png)

Dans **Monde → Entités**, repérer les baies rouges dans les plaines humides et les filons de fer cyan en altitude. Zoomer près de (288, 943) sur la graine 77 et survoler les sept tuiles du filon. Elles partagent le même identifiant `iron-288-943`.

La CLI accepte par exemple `"berryBushes": 4` et `"ironVeins": 2` à la racine du profil JSON v1. Chaque nombre fixe un quota mondial exact. Zéro désactive la ressource. Un champ omis conserve tous les sites compatibles, comme dans Atlas. Un quota impossible interrompt la génération et indique le nombre de sites disponibles. Voir les [critères de placement](docs/adr/0037-ressources.md).

![Filon de fer dans Atlas](docs/atlas-ressources.png)

Dans **Monde → Entités**, survoler une plage vert citron pour lire les coordonnées des hautes herbes. Le générateur couvre 12 % des tuiles admissibles et arrondit le nombre de tuiles à l’entier inférieur. Les routes, sentiers, portes, ponts, réservations, arbres, rochers, baies, filons, eaux, toundras et déserts restent dégagés. La couche reste visible sans ville ni arbre et ne compte pas dans le total des entités.

Pour ajuster cette proportion en CLI, ajouter par exemple `"tallGrassPercent": 25` à la racine du profil JSON v1. Utiliser 0 pour supprimer les hautes herbes et 100 pour couvrir toutes les tuiles admissibles. Atlas utilise la valeur par défaut.

![Hautes herbes dans la vue Entités](docs/atlas-hautes-herbes.png)

Le profil v1 accepte un groupe facultatif `climate`. Par exemple `{"model":"Latitudinal","equatorAridity":100}` assèche l’équateur. À zéro, l’équateur est humide et deux ceintures plus sèches apparaissent vers 30°. Les réglages avancés déplacent l’équateur, élargissent les tropiques, déforment les bandes par bruit et modifient la température polaire. Le refroidissement vaut par défaut 6 °C par km au-dessus de la mer. La pluie du profil et les 12 premières tuiles depuis l’eau modulent l’humidité sans changer le réseau hydrographique.

Le modèle **Régional · Voronoï** (`"model":"Voronoi"`) place de 2 à 64 noyaux sur le monde entier. Un noyau peut tomber en mer. Augmenter leur nombre réduit la surface moyenne. Le poids de chaque noyau fait varier son aire. Deux bruits déforment les frontières. Une transition à zéro conserve la région la plus proche après pondération. Une valeur élevée mélange les influences voisines. Le contraste rapproche ou éloigne leurs températures et humidités.

Le modèle **Atmosphérique**, actif par défaut, combine latitude et transport d’humidité. Par exemple `{"model":"Atmospheric","wind":"West"}` transporte l’humidité vers l’est. Choisir West, East, North ou South selon la provenance du vent. La mer et les lacs rechargent l’air. En montant, il perd une partie de son humidité sur le versant exposé. L’autre versant est plus sec. Le modèle simplifie la circulation à un seul vent dominant, avec diffusion latérale. La portée correspond à la distance sur terrain plat à laquelle il reste environ 37 % de l’apport initial. Avec une intensité nulle, seul le climat de fond et les corrections locales subsistent.

### Comparer deux climats

1. Dans **Climat**, remplacer **Vue du terrain** par Température, Humidité ou Potentiel forestier. La vue Biomes montre leur répartition. Les quatre vues sont disponibles dès la première génération. Le bleu nuit représente les surfaces en eau. Le survol donne les valeurs numériques même au-delà de la plage de couleurs.
2. Modifier le modèle ou ses paramètres, puis cliquer sur **Régénérer la carte**. Le modèle affiché dans la légende correspond au résultat généré. Le zoom et le cadrage restent identiques.
3. Alterner entre **Voir le climat précédent** et **Revenir au climat actuel**. Atlas conserve une génération précédente tant que seuls le climat ou les biomes changent. Changer la graine, le terrain ou l’hydrologie réinitialise la comparaison. Les boutons Relief, Altitude et Continents rétablissent les vues du terrain.

La commande `dotnet run --project src/MapGenerator.Cli -- terrain profiles/terrain-1024.json /tmp/atlas` produit aussi les images `/tmp/atlas.temperature.ppm`, `/tmp/atlas.humidity.ppm`, `/tmp/atlas.forest.ppm` et `/tmp/atlas.biomes.ppm`.

### Afficher les biomes

Dans **Climat**, ouvrir **Vue du terrain** et sélectionner **Vue · Biomes**. Survoler une terre pour lire son biome. Le bouton **Relief** ramène à la carte topographique. Sous le climat, **Biomes** permet de choisir de 2 à 7 types puis de régénérer. Atlas en demande 5 au démarrage.

Le générateur retient les types dominants parmi la toundra, la taïga, la prairie, le désert, la forêt tempérée, la savane et la forêt tropicale. Dans chaque région de Voronoï déformée par bruit, les tuiles votent pour leur type préféré. Le biome le plus fréquent prend le dessus dans les zones de transition. Des climats très différents peuvent donc conserver des biomes distincts dans une même région.

Pour comparer, garder la graine 77 et choisir **Biomes → Paramètres avancés des biomes → Noyaux de Voronoï**. Générer avec 24 puis 64 noyaux. Dans **Vue · Biomes**, utiliser **Voir le climat précédent** pour alterner. Les traits sombres délimitent les régions terrestres. Le survol indique le numéro de région et le biome. Certains noyaux tombent en mer. Ce réglage fonctionne avec les trois climats et ne change ni la température ni l’humidité. Les noyaux du modèle **Régional · Voronoï** règlent le climat séparément.

Les paramètres avancés règlent le nombre de noyaux (1 à 64), le lissage (0 à 5 passes) et la surface minimale en tuiles par type sur toute la carte. Les lits recouvrent le biome de fond et comptent dans sa surface. Les lacs et la mer en sont exclus. Si le désert ou la savane demandés manquent après le vote, le générateur recherche des terres compatibles avant le lissage. Un désert peut être froid. Si la génération échoue, Atlas indique que la carte précédente reste affichée. Réduire le nombre de types ou le minimum de surface puis cliquer sur **Régénérer la carte**. À graine et réglages identiques, revenir de quatre à sept types reproduit la première carte à sept types.

Dans un profil JSON v1, ajouter `"biomes":{"min":5,"max":5},"biomeSettings":{"minimumAreaTiles":1,"regions":24,"smoothingPasses":2}` pour les réglages initiaux d’Atlas. Sans plage explicite, la CLI conserve deux types. Une plage variable donne une cible reproductible indiquée par la commande `terrain`.

### Inspecter les territoires

Dans **Monde → Climat → Vue · Biomes**, la graine 77 donne 293 territoires pour 5 biomes avec les réglages initiaux. Survoler (880, 176) pour lire le territoire 167784 dans la région de Voronoï 20. Son niveau de difficulté est de 3 sur 3 et il n’exige aucun prérequis. Ses deux voisins partagent une frontière avec lui. La traversée dépend des obstacles sur place.

Le [découpage](docs/adr/0040-territoires.md) regroupe les tuiles d’un même biome qui se touchent par un côté. Deux forêts en contact uniquement par un coin constituent deux territoires. Le niveau passe de 1 à 2 puis à 3 lorsque l’altitude moyenne atteint 15 % puis 30 % du dénivelé maximal configuré au-dessus de la mer.

![Lecture du territoire 167784 dans Atlas](docs/atlas-territoires.png)

### Déclarer une progression facultative

Avec les réglages initiaux d’Atlas, ouvrir la scène principale depuis la racine du dépôt en lui passant le [profil de progression](profiles/progression.json).

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path godot/MapGenerator.Editor -- --progression="$PWD/profiles/progression.json"
```

Dans **Monde → Climat → Vue · Biomes**, survoler (871, 162) pour lire le départ 54980. La tuile voisine (871, 163) appartient au territoire 167784. L’entrée exige la victoire dans le donjon `crypte` ou l’événement de ville `conseil`. Le survol présente les deux premières règles et leurs deux premiers objectifs, puis indique le nombre restant. Atlas relit le fichier à chaque génération. Relancer sans argument pour retrouver l’accès libre.

Dans un profil JSON Monde v1 utilisé par la CLI, placer le contenu de ce fichier sous la clé `progression`. Les identifiants dépendent de la carte. Adapter le départ et les cibles après modification du terrain ou des biomes. La commande `profile` contrôle la structure et `terrain` vérifie les références géographiques, y compris les ponts.

- `startTerritory` indique le départ. Chaque règle possède un `id` unique, une `source` et une `target`.
- `scope` vaut `Territory` pour couvrir toutes les entrées, même depuis un troisième territoire. Pour contrôler uniquement la porte locale de l’exemple, choisir `Passage` et ajouter `"passage":{"fromX":871,"fromY":162,"toX":871,"toY":163}`. Pour un pont maritime, donner ses deux accès. Le contrôle couvre les deux sens.
- `barrier` distingue les frontières `Geographic` et `Event`. La liste `objectives` réunit des références `Dungeon` ou `CityEvent` avec leur identifiant. Un événement peut préciser `cityId`. Choisir `All` pour exiger tous les objectifs, `Any` pour une alternative.
- Ce [contrat](docs/adr/0041-profil-progression.md) décrit les règles. La liaison aux lieux concrets et la simulation de l’ouverture relèvent des tickets suivants.

![Inspection de la règle hauts-plateaux dans Atlas](docs/atlas-progression.png)

### Vérifier les frontières

Avec le même profil, choisir **Monde → Réseau**. Sur la graine 77, les 172 franchissements de la limite événementielle des hauts plateaux apparaissent en rose. Zoomer en (871, 163) pour lire la règle. Chaque passage est compté une seule fois et ses deux extrémités sont colorées. Un territoire protégé couvre aussi les entrées depuis un autre voisin et les ponts. Une porte locale laisse les autres passages inchangés.

Pour essayer un passage géographique orange, reprendre les coordonnées du passage local ci-dessus et choisir `"barrier":"Geographic"`. Les marches de plus de 120 m sont fermées dans ce prototype. Les routes franchissent la limite sans couper les coins. Les ponts existants relient leurs deux accès. Les [réservations](docs/adr/0042-frontieres.md) empêchent les localités, arbres et autres obstacles de recouvrir une porte. La CLI utilise les mêmes couleurs dans `.network.ppm`.

![Frontière des hauts plateaux dans Atlas](docs/atlas-frontieres.png)

### Retrouver un lieu par son nom

Dans **Monde → Réseau**, survoler (425, 390) avec la graine 77 et les réglages initiaux. La ville **Fauvelys** se situe dans le territoire **Brumerive**. Ouvrir **Entités → Voir une maison** pour retrouver son nom à côté de `city-1`. Avec un profil de ville détaillé, les hôtels, épiceries et forges reçoivent aussi un nom au survol.

Le profil Monde v1 accepte un lexique facultatif de noms complets, par exemple `"nameLexicon":["Sélune","Val d’Aube"]`. Donner au moins un nom, chaque entrée de 1 à 40 unités UTF-16, sans espaces périphériques ni caractères de contrôle. Atlas utilise le lexique par défaut. La CLI valide le lexique et le transmet au générateur. Les images de diagnostic conservent leurs couleurs. Les noms sont disponibles dans `GenerationResult.Names` pour les consommateurs de Core.

Les [homonymes](docs/adr/0043-noms.md) sont numérotés à partir de 2. Les territoires ont des noms uniques dans le monde, les localités et services dans leur territoire. Les références aux lieux restent fondées sur leurs identifiants.

![Fauvelys dans Brumerive](docs/atlas-noms.png)

### Inspecter les réservations de donjons

Dans **Monde → Réseau**, avec les réglages initiaux et la graine 77, zoomer en (216, 258). Le carré prune de 11 × 11 tuiles réserve le donjon extérieur **Brumefont** dans le territoire de Brumerive. La tuile magenta indique son entrée sud. Le tracé contourne la réservation et l’approche reste dégagée. Les salles viendront avec MG-056.

Pour demander deux donjons extérieurs dans un profil Monde v1, préciser `"caves":{"min":0,"max":0},"dungeons":{"min":2,"max":2}`. Pour imposer un donjon souterrain sur les deux, passer la plage de grottes à 1–1 et ajouter `"undergroundDungeons":1`. Une entrée souterraine occupe 3 × 3 tuiles. Sans nombre souterrain imposé et avec des grottes, la répartition est tirée selon la graine. La commande `terrain` indique les quantités obtenues et dessine les réservations dans `.network.ppm`.

Avec des villes, un donjon est prévu par défaut. Un quota `dungeons` explicite est honoré même sans ville. Pour retrouver un aperçu sans exploration dans un ancien profil effectif, retirer les champs `dungeons` et `undergroundDungeons`, conserver zéro grotte et désactiver les localités. Voir les [règles de réservation](docs/adr/0044-reservations-donjons.md).

![Brumefont dans la vue Réseau](docs/atlas-donjons.png)

### Placer des camps

Ouvrir Atlas avec le [profil de camps](profiles/camps.json) depuis la racine du dépôt.

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path godot/MapGenerator.Editor -- --camps="$PWD/profiles/camps.json"
```

Dans **Monde → Réseau**, chercher les entrées orange et vert clair. Le camp desservi réserve 5 × 5 tuiles avant les routes. Son sentier rejoint une ville du continent. Le camp isolé de 3 × 3 est choisi après les routes. Survoler les emprises pour lire les noms et identifiants.

En CLI, ajouter à la racine du profil Monde v1 `"camps":{"connected":1,"isolated":1,"minimumRoadDistanceTiles":16}`. Le quota `connected` est obligatoire et exige au moins une ville par continent. Le plafond `isolated` peut rester partiellement rempli. Chaque tuile du camp isolé doit respecter la distance minimale aux routes, sentiers et ponts, mesurée en pas horizontaux ou verticaux. Le minimum accepté est de 2 tuiles. Sans le groupe `camps`, les anciens profils conservent leur résultat. Voir les [critères de placement](docs/adr/0045-camps.md).

Avec la graine 77 et les réglages initiaux, survoler le camp isolé Valgarde en (387, 288) et le camp desservi Fleurcrête en (833, 607).

![Sentier au sud de Fleurcrête](docs/atlas-camps.png)

### Placer des ruines et des monuments

Lancer Atlas avec le [profil d’exploration](profiles/exploration.json).

```sh
/Applications/Godot_mono.app/Contents/MacOS/Godot --path godot/MapGenerator.Editor -- --exploration="$PWD/profiles/exploration.json"
```

Dans Monde → Réseau, inspecter la ruine ocre en (608, 255) et le monument turquoise en (452, 776) avec la graine 77 et les paramètres initiaux. Pour imposer cette même ruine, ajouter `"fixedRuins":[{"x":605,"y":249}]` au groupe. Les coordonnées désignent le coin nord-ouest de l’emprise de 7 × 7. Le monument occupe 3 × 3. Chaque entrée est au centre du bord sud.

Pour la CLI, placer le contenu du fichier sous la clé `exploration` du profil Monde v1. Les quotas `ruins` et `monuments` sont exacts, à zéro par défaut. Les ruines imposées comptent dans le quota. Le réglage `minimumCityGapTiles` laisse 12 tuiles par défaut et au moins une entre les emprises et les villes ou villages, sur au moins un axe. Une origine indisponible interrompt la génération. Voir les [règles de réservation](docs/adr/0046-exploration.md).

![Entrée de la ruine de Fauvevent](docs/atlas-ruines.png)
