# Raptor ToolBox — Raptor Hub

Lanceur d’utilitaires Windows et de raccourcis personnalisés. Windows utilities and custom shortcut launcher.

- raptor-toolbox / desktop / utilities
- Prérequis — Windows, .NET Framework 4.x
- Source — Build.cmd
- Compiler avec Build.cmd puis lancer Raptor-ToolBox.exe. Conserver %LOCALAPPDATA%/RaptorToolBox/tools.txt.

Profil de découverte 1.0 provisoire. La version se lit dans raptor.json (null si non définie). Utiliser les sources dans un dossier dédié. Avant mise à jour, sauvegarder les données et le code précédent séparément. Restaurer cette copie pour revenir en arrière. Retirer uniquement les fichiers du programme après sauvegarde. Aucun paquet, lancement automatique, réparation ou désinstallation via le Hub.

Run node scripts/check-discovery.mjs from the repository root. Discovery only. Preserve user data before replacing source files.

## Contrôle local des applications

ToolBox interroge Windows toutes les trois secondes. Arrêter demande la fermeture des fenêtres et termine directement les processus Node reconnus. Les opérations du bot et les mesures de Monitor peuvent être interrompues. Plusieurs instances déclenchent une confirmation. Les scripts et raccourcis personnalisés sans processus identifiable sont indiqués comme non suivis.

DevNotes et Portfolio utilisent des fenêtres Edge dédiées. Conserver les profils dans %LOCALAPPDATA%/RaptorToolBox/Windows. Le bouton Navigateur conserve l’accès au stockage du navigateur habituel. Ses onglets restent hors du contrôle de ToolBox.
