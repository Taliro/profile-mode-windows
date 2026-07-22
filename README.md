# Profile Mode

⚠️ Deprecated ! Replaced by https://github.com/Taliro/scena


[![Publish Windows setup](https://github.com/Taliro/profile-mode-windows/actions/workflows/release.yml/badge.svg)](https://github.com/Taliro/profile-mode-windows/actions/workflows/release.yml)

Application Windows WPF qui active des espaces de travail depuis des tuiles, le tray ou un raccourci clavier global.

## Utilisation

1. Ouvrir **Configuration**, créer ou sélectionner un profil.
2. Ajouter les exécutables et renseigner l'écran (indexé à partir de `0`), la position et la taille.
3. Ajouter si besoin des fichiers `.lnk`, scripts, exécutables ou dossiers à exécuter à l'activation. Chaque action accepte un nom, des arguments, un dossier de travail et un délai.
4. Saisir un raccourci comme `Ctrl+Alt+1`, puis enregistrer.
5. Cliquer sur une tuile. Passer à une autre tuile ferme les processus lancés par le profil précédent.

La configuration est enregistrée dans `%USERPROFILE%\ProfileMode\settings.json`. Fermer la fenêtre réduit l'application dans le tray ; **Quitter** dans le menu du tray arrête l'application.

## Architecture modulaire

- `ProfileMode.App` est le host WPF et le point de composition de l'application.
- `Modules/Profiles` regroupe le modèle, l'activation, l'édition, le stockage et les vues des profils.
- `Modules/Actions` contient l'édition et les stratégies d'exécution des raccourcis, scripts et commandes.
- `Modules/Applications`, `WindowLayouts`, `Hotkeys`, `Notifications` et `WindowsStartup` isolent chacune une capacité fonctionnelle.
- `Shared` reste limité aux briques réellement communes : MVVM, journalisation, dialogues, styles et convertisseurs.

Chaque module expose sa propre méthode d'enregistrement DI. Le host assemble les modules sans connaître leurs détails d'implémentation. Aucun bus CQRS ni séparation artificielle commande/requête n'est utilisé.

Compiler avec `dotnet build profile-mode-windows.sln`.

## Installateur Windows

L'installateur demande à l'utilisateur le dossier dans lequel installer l'application.
Il publie une version Windows x64 autonome : le poste cible n'a donc pas besoin
d'installer .NET séparément.

L'installation est effectuée uniquement pour l'utilisateur courant dans
`%LOCALAPPDATA%\Programs\Profile Mode` et ne demande pas de droits administrateur.

1. Installer [Inno Setup 6](https://jrsoftware.org/isdl.php).
2. Exécuter `./build-installer.ps1` depuis PowerShell.
3. Récupérer l'installateur dans `artifacts/installer`.

### Publication GitHub

Chaque tag Git au format `v*` (par exemple `v1.0.0`) déclenche automatiquement
la GitHub Action `Publish Windows setup`. Elle compile l'application, génère
l'installateur Windows et le joint à une GitHub Release. Le workflow peut aussi
être lancé manuellement depuis l'onglet **Actions** de GitHub en indiquant la version.

### Roadmap 

- [x] Ajout d'une notification windows lors de la fermeture de windows qui préviens que l'application est réduite.
- [x] Refactoring du code pour plus de clarté. 
- [x] Ajouter une checkbox dans le tray quand le profile est activé
- [x] Dans la configuration de profile, pouvoir ajouter une command directement en plus du path 
- [x] Retire les boutton windows et le integrer au design (avec possibilité de déplacer la fenetre)
- [x] Le ViewModel principal a été remplacé par des ViewModels fonctionnels composables.
- [x] Je pense que le découpage est pas terminé.
- [ ] Avoir un system de command a la fermeture du profile.
