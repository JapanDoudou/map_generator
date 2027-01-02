# ADR 0045 — Camps et sentiers

**Statut** — Accepté le 2027-01-02 pour [MG-053](../../tickets/F11.md).

## Contexte et options

Placer tous les camps avant les routes empêcherait de vérifier l’isolement sur les voies définitives. Les placer tous après pourrait sacrifier un emplacement imposé. Le profil v1 accepte un groupe facultatif `camps`. Sans demande, conserver les profils existants et les sauvegardes des arbres.

## Décision

Après les [donjons](0044-reservations-donjons.md) et avant les routes, réserver exactement `connected` camps de 5 × 5 avec couronne sèche. Depuis l’approche sud, tracer un sentier vers la ville du même continent en réutilisant les voies rencontrées. Respecter les [franchissements](0042-frontieres.md).

Après les rues, placer au plus `isolated` camps de 3 × 3. Chaque tuile du camp reste à au moins `minimumRoadDistanceTiles` pas cardinaux des voies, sentiers et ponts. Cette distance projetée ignore le relief. Une distance minimale de deux préserve un intervalle libre. Un site opportuniste absent ne fait pas échouer le monde.

## Conséquences et vérification

Vérifier les deux types, le sentier continu, la distance indépendante sur toute l’emprise, les exclusions, la conservation des noms existants, le rejeu par blocs et la lecture dans Atlas. Les règles effectives des camps participent à la clé de sauvegarde des arbres.
