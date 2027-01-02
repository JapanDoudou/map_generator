# Revue QA de la génération

Les résultats sont vierges. Les repères chiffrés proviennent des [sondes Godot](../tests/test_godot.py), des [tests CLI](../tests/test_cli.py) et du [guide](../README.md) sur la version contenant MG-053. Les vérifier sur la révision testée avant de modifier une référence.

## Première séance à deux · P0

Ouvrir [le projet](../godot/MapGenerator.Editor/project.godot) dans Godot 4.8 .NET, compiler puis lancer la scène principale avec F5. Relever `git rev-parse --short HEAD`. Partir de **Monde**, graine 77, 1024 × 1024, 3 continents partiellement connectés, 2 villes et 1 village par continent, profil **Historique · 8 × 8**. Attendre la fin de la génération. Les coordonnées sont en tuiles (x, y) depuis le coin supérieur gauche.

Une personne manipule, l’autre compare l’observation à l’attendu et consigne une preuve. Faire ces six essais dans l’ordre. À distance, envoyer par exemple « QA-02 · (425,390) · Fauvelys · capture jointe ». Convenir du verdict ensemble.

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-01 | Afficher **Réseau** et compter les symboles. | 6 villes corail, 3 villages menthe, un pont entre 1 et 2. Le continent 3 reste isolé. | — |
| QA-02 | Zoomer près de (425,390) et survoler cette tuile. | Ville 1 Fauvelys, territoire 184560 Brumerive. | — |
| QA-03 | Passer sur **Entités**, cliquer sur **Voir une maison**, balayer le bâtiment puis recliquer. | Zoom à 1 200 %. Les 5 × 4 tuiles partagent `house-1`, puis la visite passe à `house-2`. | — |
| QA-04 | Recentrer avec le pourcentage. Dans **Réseau**, examiner (216,258). | Entrée magenta de Brumefont au sud d’une emprise prune de 11 × 11. Les voies contournent l’emprise. | — |
| QA-05 | Saisir `abc` comme graine et tenter de régénérer. Remettre 77. | La valeur invalide est refusée. La dernière carte reste consultable. | — |
| QA-06 | Ouvrir **Ville** depuis Monde, choisir Standard, côté 48 et **Générer la ville**. | Place sable, hôtel violet, épicerie verte et forge orange dans les lieux d’intérêt. Repérer leurs accès depuis la place. | — |

**Green** si tout l’attendu est observé, y compris un refus prévu. **Red** dès qu’un écart est observé. Conserver la carte, le profil et la preuve avant de réduire le cas et de le rejouer. **Bloqué** si un prérequis manque. **—** signifie à faire. Un premier passage conforme peut être Green directement.

Copier cette ligne dans le journal de séance pour chaque variante d’un cas, avec un verdict et une preuve distincts (par exemple QA-12a, QA-12b, QA-12c). Garder la première preuve Red et ajouter le résultat du même essai après correction, puis rejouer les cas voisins. Pour un défaut confirmé, lier le ticket et reproduire l’écart par un test automatisé avant la correction.

```text
Cas | révision et environnement | graine, profil et écarts aux défauts | vue et tuile | obtenu | verdict | capture ou log | ticket | retest, révision et preuve
```

## Revue détaillée · P1

Repartir des réglages de départ pour chaque ligne indépendante (F8 puis F5 si nécessaire). Après chaque modification de génération, cliquer sur **Régénérer la carte** ou **Générer la ville** et attendre la fin. Un simple changement de vue conserve la carte. Pour les comparaisons, garder le même cadrage et la même tuile.

### Monde, relief et réseau

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-07 | En mode Direct, passer à 512², lancer, faire **Pause**, **Pas**, puis **Annuler**. Relancer avec **Lecture** puis comparer au calcul sans Direct. | Arrêt entre phases, un seul pas, retour à la carte 1024² après annulation. Les deux calculs terminés donnent le même réseau 512². | — |
| QA-08 | Essayer 512², 1024² et 2048², puis un seul continent. | Dimensions finales conformes, minimum de surface recalculé, choix de liaisons masqué avec un seul continent. | — |
| QA-09 | Comparer les vues **Continents** et **Relief** pour 77, 78 puis 77. | La silhouette varie et la première côte revient au même endroit. | — |
| QA-10 | Comparer **Découpe des côtes** à 0 puis 0,22. Repartir des défauts et comparer **Plaines** et **Hautes montagnes**. | Contours plus découpés au second essai. Les hauteurs des sommets augmentent dans le second relief. | — |
| QA-11 | Sur un vrai trackpad, pincer dans les deux sens hors centre, loin des bords, puis sur le volet. Essayer aussi molette, glissement et boutons de zoom. | La tuile sous le pointeur reste ancrée pendant le pincement hors butées. Le volet ne zoome pas la carte. Le glissement déplace la vue, les boutons zooment au centre. | — |
| QA-12 | À 512², désactiver **Villes et routes**. Comparer **Isolés**, **Partiellement connectés**, **Interconnectés** à 3 continents. | Aucun site urbain. Respectivement 0 pont, liaison 1–2 seule, puis 3 ponts. | — |
| QA-13 | À 512² interconnecté, comparer 2 villes et 1 village par continent puis 1 et 0. | 6 villes et 3 villages puis 3 villes et aucun village. Les trois ponts subsistent. | — |
| QA-14 | À 512² en mode partiel, imposer 1–3. Rétablir les défauts de liaison puis imposer 1–2 avec une portée de 4 096 et ensuite 1. | Premier refus pour le continent 3 isolé. La portée longue fonctionne, la courte signale 1–2 et préserve le dernier réseau valide. | — |
| QA-15 | Sur **Réseau**, comparer (260,975), (254,973), (360,979), (281,966), (439,949). | Dans l’ordre, plage de débarquement cyan, sable sans sortie, falaise violette, zone inondable bleue, marais vert. | — |

### Eau, climat et biomes

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-16 | Sur **Relief**, pointer (20,20), (160,380), (300,300). | Océan et lac sans aval puis terre drainée vers (299,299). | — |
| QA-17 | Inspecter (721,92), (747,74), (720,62), (785,60). | Source de débit relatif 137, rive avec apport local, rapides vers (720,61), cascade à 5 300 %. | — |
| QA-18 | Dans **Hydrologie**, parcourir les trois choix croissants du nombre de cours d’eau, de longueur et de sinuosité. Lire les paramètres avancés. | Bassin minimal 512 / 128 / 32, altitude minimale 0 / 800 / 1 600, sinuosité 0 / 70 / 100. | — |
| QA-19 | Dans les réglages avancés de l’eau, mettre la pluie à 0. Revenir aux défauts et régler le seuil des cascades au même niveau que les rapides (1 200). | Aucune source sans pluie. L’égalité des seuils est refusée et la carte précédente est conservée. | — |
| QA-20 | Passer de 1 à 100 m par tuile en ramenant les seuils rapides et cascades de 1 200 et 3 500 à 12 et 35. | Les deux sites de QA-17 conservent leur catégorie malgré le changement de pente exprimée en %. | — |
| QA-21 | En **Atmosphérique**, inverser le vent d’ouest en est. Sur **Humidité**, alterner **Voir le climat précédent** et **Revenir au climat actuel**. Changer ensuite la graine. | L’humidité des versants varie, le cadrage reste fixe, la comparaison disparaît au changement de graine. | — |
| QA-22 | En **Latitudinal**, déplacer l’équateur. En **Régional · Voronoï**, varier le nombre de régions. Lire **Température**. | La bande chaude suit l’équateur. Le découpage thermique régional réagit au nombre de régions. | — |
| QA-23 | Sur **Biomes**, examiner (880,176). Essayer 7, 4 puis 7 types. | Initialement territoire 167784, région 20, difficulté 3/3, deux voisins, sans prérequis. La légende suit les trois choix et le premier résultat à 7 revient. | — |
| QA-24 | Passer de 24 à 64 noyaux de Voronoï dans les réglages avancés des biomes, puis demander 4 000 000 tuiles minimum par type. | Les frontières varient et la température reste stable. Diagnostic Biomes sur le minimum impossible, dernière carte conservée. | — |

### Entités, villes et profils

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-25 | Comparer **Potentiel forestier** et **Entités** à 0 puis 200 % de densité potentielle. | Aucun arbre à 0, bosquets à 200. Distinguer les candidats roses des arbres réellement placés. Vérifier plusieurs tronçons sans hautes herbes sur la route. | — |
| QA-26 | Sur **Entités**, comparer (809,918) et (808,918), puis les tuiles du rocher à (312,935). | Tronc bloqué en 2D et 3D, couronne bloquée seulement en 2D. Même identifiant `rock-312-935` sur toute l’emprise du rocher. | — |
| QA-27 | En environnement de test isolé, clic droit sur (809,918), régénérer, Maj + clic droit pour recharger, puis clic droit pour restaurer. | Le pin disparaît seul, revient après génération, disparaît au rechargement puis revient. Le voisin (806,918) subsiste. La sauvegarde dans `user://trees/` peut remplacer celle de cette configuration. | — |
| QA-28 | Reprendre QA-06, graine 77, vallonné, portes nord, sud et ouest. Passer les parcelles de 65 à 0 %, puis revenir à 65 %. | Seule la place reste au répertoire à 0 %. Les mêmes lieux et bâtiments reviennent à 65 %. | — |
| QA-29 | Depuis QA-28 à 65 %, changer une porte, puis comparer séparément relief plat, vallonné et accidenté, rues secondaires à 0 et 100, influence de pente à 0 et 100. | Chaque porte active rejoint la place. Relever les détours et branches qui changent. Le contour peut suivre les rues sans remplir le carré. Rejouer un cas à l’identique. | — |
| QA-30 | Depuis QA-28 à 65 %, essayer le nom `../invalid`, puis **Enregistrer le profil** sous un nom personnel inédit. Passer à 80, puis **Charger le profil**. | Nom invalide refusé. Retour à 48 et au même rendu à simulation égale. Le profil contient les cinq réglages urbains et la version. Graine, relief simulé et portes restent indépendants. | — |
| QA-31 | **Retour au monde**, choisir le profil de QA-30 dans **Villes et routes** et un bassin minimal par source de 2 048. Visiter deux villes dans **Entités**, puis régénérer. | Rues ivoire raccordées aux routes par les portes corail. Comparer les lieux nommés et les tracés propres aux deux sites. Chaque site retrouve son plan au rejeu. | — |

## Frontières · P1 avec profil de progression

Depuis la racine du dépôt, garder le même terminal pour les commandes suivantes. Adapter `GODOT_BIN` à l’exécutable .NET, par exemple `export GODOT_BIN=/Applications/Godot_mono.app/Contents/MacOS/Godot` sur macOS. Modifier uniquement la copie du [profil de progression](../profiles/progression.json), relue à chaque génération.

```sh
qa=$(mktemp -d)
cp profiles/progression.json "$qa/progression.json"
"${GODOT_BIN:-godot}" --path godot/MapGenerator.Editor -- --progression="$qa/progression.json"
```

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-32 | Inspecter **Biomes** en (871,162) puis (871,163), puis ouvrir **Réseau**. | Départ 54980, territoire protégé 167784, crypte OU conseil. 172 franchissements roses sur le réseau. | — |
| QA-33 | Dans la règle, remplacer `Any` par `All`. | Sur la cible, crypte ET conseil. Même limite géographique. | — |
| QA-34 | Régler `scope` à `Passage` et `barrier` à `Geographic`. Ajouter à la règle `"passage":{"fromX":871,"fromY":162,"toX":871,"toY":163}`. | Un seul franchissement orange aux deux extrémités indiquées. Vérifier la tuile voisine hors du passage. | — |

## Profils et rejouabilité · P2 en ligne de commande

Créer un répertoire temporaire neuf et conserver les fichiers comme preuves. Comparer les sorties binaires, en excluant les durées des journaux.

```sh
qa=$(mktemp -d)
for profile in terrain network urban
do
  dotnet run --project src/MapGenerator.Cli -- terrain "profiles/$profile-1024.json" "$qa/$profile"
done
dotnet run --project src/MapGenerator.Cli -- terrain profiles/network-1024.json "$qa/replay"
for file in "$qa"/network.*; do cmp "$file" "$qa/replay.${file##*/network.}" && echo "$file OK" || break; done
```

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-35 | Comparer [terrain](../profiles/terrain-1024.json), [réseau](../profiles/network-1024.json) et [urbain](../profiles/urban-1024.json) dans les journaux et les images `.network.ppm` et `.entities.ppm`. | Terrain sans villes ni donjons. Réseau avec 6 villes, 3 villages et 3 ponts. Urbain avec rues et bâtiments Standard 64. | — |
| QA-36 | Lancer `wc -c "$qa"/network.*` puis relever le résultat des comparaisons avec `replay.*`. | À 1024², huit images par préfixe (sept PPM et un PGM) totalisent 24 117 386 octets. Huit comparaisons identiques, `cmp` silencieux et code 0 pour chacune. | — |
| QA-37 | Utiliser le JSON ci-dessous avec la commande `terrain`. Ajouter ensuite `"undergroundDungeons":1` à la racine, puis passer les deux bornes de `caves` à 1. Changer de préfixe à chaque essai. | Deux donjons extérieurs sans grotte. Refus du souterrain sans grotte, code 1 sans sortie. Avec une grotte, deux donjons dont un souterrain réservé. | — |
| QA-38 | Lancer `dotnet run --project tests/CoreChecks` et relever les comparaisons de déterminisme dans les [tests Core](../tests/CoreChecks). | Aucun écart sur les cas couverts en 1, 2, 4 threads et automatique, y compris aux limites des blocs. | — |
| QA-39 | Lancer `PYTHONPATH=tests python3 -m unittest test_cli.CliTests.test_MG_119_resources` et vérifier les assertions de la [sonde](../tests/test_cli.py). | Sur 377 × 351, quatre buissons à baies rouges et deux filons de fer de sept tuiles chacun. Quota de 999 999 buissons refusé sans sortie partielle. | — |
| QA-40 | Lancer `dotnet run --project src/MapGenerator.Cli -- profile profiles/urban-1024.json "$qa/effectif.json"`. Répéter avec le fichier produit en entrée et `"$qa/relu.json"` en sortie. | Le profil effectif conserve la graine 77, le côté 64 et le bassin de 2 048. La relecture conserve les paramètres, à contrôler avec `diff "$qa/effectif.json" "$qa/relu.json"`. | — |

Pour QA-37, enregistrer le contenu dans `"$qa/donjons.json"` et lancer `dotnet run --project src/MapGenerator.Cli -- terrain "$qa/donjons.json" "$qa/essai1"`. Relever le code avec `echo $?` immédiatement après chaque commande.

```json
{"version":1,"seed":77,"grid":{"width":239,"height":211},"citiesPerContinent":2,"caves":{"min":0,"max":0},"dungeons":{"min":2,"max":2}}
```

## Camps · P1 avec le profil de démonstration

Lancer Atlas depuis la racine du dépôt avec une copie du [profil des camps](../profiles/camps.json). Utiliser la graine 77 en 1 024² avec les réglages initiaux.

```sh
qa=$(mktemp -d)
cp profiles/camps.json "$qa/camps.json"
"${GODOT_BIN:-godot}" --path godot/MapGenerator.Editor -- --camps="$qa/camps.json"
```

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-41 | Dans **Réseau**, inspecter (833,607), puis suivre le sentier au sud. | Fleurcrête, camp desservi de 5 × 5. L’entrée orange rejoint le réseau du continent 2. La voie contourne les autres emprises. | — |
| QA-42 | Examiner (387,288), puis régler `minimumRoadDistanceTiles` à 3 000 dans la copie et régénérer. | Valgarde est isolé, sans sentier, à au moins 16 pas cardinaux des voies à l’origine. À 3 000, le camp facultatif disparaît. Fleurcrête reste desservi. | — |
| QA-43 | Garder `connected` à 1 et désactiver **Villes et routes**. Régénérer puis réactiver les villes et relancer. | Le premier essai demande une ville pour desservir le camp et garde la carte précédente. Le second revient à une génération valide. | — |

## Ruines et monuments · graine 77 en 1 024²

```sh
qa=$(mktemp -d)
cp profiles/exploration.json "$qa/exploration.json"
"${GODOT_BIN:-godot}" --path godot/MapGenerator.Editor -- --exploration="$qa/exploration.json"
```

| Cas | Action | Attendu observable | Verdict et preuve |
| --- | --- | --- | --- |
| QA-44 | Dans **Réseau**, inspecter (608,255) puis (452,776). | Fauvevent occupe 7 × 7 tuiles ocre et Fleurcrête 3 × 3 turquoise. Chaque entrée donne au sud sur un passage dégagé. | — |
| QA-45 | Ajouter `"fixedRuins":[{"x":605,"y":249}]` à la copie du profil puis régénérer. Doubler ensuite cette origine dans la liste et passer `ruins` à 2. | Le premier essai conserve l’entrée en (608,255). Le second signale un chevauchement en (605,249). Revenir à une seule origine pour retrouver la carte. | — |

## À ouvrir lorsque les tickets seront prêts

Ces essais restent hors du décompte Red / Green de cette version. Voir le [backlog](../BACKLOG.md).

- [MG-054 à MG-056](../tickets/F11.md) — ouvertures, galeries et salles. MG-056 reporté pour détailler les automates cellulaires, les bâtiments anguleux à couloirs et les grottes ouvertes et tortueuses. QA-04 et QA-37 couvrent les réservations.
- [MG-121 à MG-123 et MG-125](../tickets/F11.md) — sanctuaires, fermes, routes commerciales et rattachement des objectifs à des lieux accessibles.
- [MG-126 à MG-128 et exports](../tickets/F13.md), [MG-130](../tickets/F14.md) — validation de la progression, simulation des déblocages et relecture d’un monde complet. QA-32 à QA-34 vérifient les règles affichées. Les images CLI servent d’aperçus.
- Les lieux marchands et l’hôtel sont inspectables comme bâtiments. Les achats, le repos et les interactions avec les personnages relèvent du jeu.
