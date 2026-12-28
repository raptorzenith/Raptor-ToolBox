# raptor-toolbox — 2026-12-27

Compatibilité partielle, profil provisoire 1.0. Contrôle local du manifeste et du point d’entrée via node scripts/check-discovery.mjs. Installation automatique non proposée. À vérifier dans le Hub graphique et à réévaluer avant toute distribution.

Contrôle local autonome testé sous Windows sur copies isolées avec changement de PID et arrêt. Bot simulé sans Discord. Profils Edge séparés pour les pages locales. Le contrôle local ne modifie pas les capacités du Hub. Distribution source sans version publiée. Schéma applicatif officiel absent du dossier schemas local, profil provisoire 1.0 conservé.

## Vérification du 28 décembre 2026

Manifeste conforme au [schéma 1.0](https://github.com/raptorzenith/Raptor-Catalog/blob/fa47584d04c9ca09965f6d0bf7e791e64b98ffaf/schemas/raptor.schema.json). Les tests du Hub couvrent la lecture du répertoire local et sa séparation des paquets signés. La conformité du manifeste ne valide pas les opérations d’installation et de mise à jour depuis le Hub.

Tests isolés 0.2.0-alpha.1 réussis avec scripts/test.ps1 — empreintes, version, diagnostic, archive portable, installation, réparation, restauration et désinstallation. Aucune installation automatique via le Hub.

## Intégration vérifiée avec le Hub 0.4.0-alpha.1

Canal Alpha, catalogue signé de révision 2. Téléchargement public, contrôle SHA-256, installation en dossier isolé, lancement --version et désinstallation réussis. Mise à jour automatique vérifiée avec une ancienne version simulée et téléchargement réel. Une migration entre deux releases distinctes reste à tester. Ce résultat remplace les limites de découverte antérieures.
