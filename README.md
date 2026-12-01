# felix-launcher-bootstrap

Le **démarreur** du Felix Launcher : un tout petit programme (Native AOT, pas besoin d'installer .NET)
qui installe le launcher, le met à jour, le lance — et gère son installation (dossier, raccourcis, désinstallation).
Windows, Linux et macOS.

## Pour les joueurs — télécharger
https://github.com/Felix-Mcorg/felix-launcher-bootstrap/releases/latest

| Système | Fichier | À savoir |
|---|---|---|
| Windows | `FelixLauncher-Setup.exe` | Double-clic. Voir « Windows affiche un avertissement » ci-dessous |
| macOS Apple Silicon (M1 et plus) | `FelixLauncher-Setup-osx-arm64.dmg` | Ouvrir le .dmg, glisser **Felix Launcher** dans Applications. Premier lancement : voir ci-dessous |
| macOS Intel | `FelixLauncher-Setup-osx-x64.dmg` | Idem |
| Linux (x86_64) | `FelixLauncher-Setup-x86_64.AppImage` | Clic droit > Propriétés > « Exécutable » (ou `chmod +x`), puis double-clic. Sans AppImage : l'exécutable brut `FelixLauncher-Setup-linux-x64` |

**macOS — premier lancement.** L'application n'est pas notarisée par Apple (il faut un compte développeur payant) :
macOS affiche « ne peut pas être ouverte ». Va dans **Réglages Système > Confidentialité et sécurité**, descends
jusqu'au message sur « Felix Launcher » et clique **Ouvrir quand même** (une seule fois).
Sur les anciennes versions de macOS : clic droit sur l'application > Ouvrir.

Lancé depuis l'application (macOS) ou l'AppImage (Linux), le démarreur n'ouvre pas de terminal : il utilise les choix
par défaut (dossier standard, raccourcis, mises à jour automatiques). Tout se change ensuite dans le launcher,
sous Paramètres > Installation. Les messages d'erreur sont dans `<installation>/logs/bootstrap.log`.

## Windows affiche un avertissement ou un antivirus le signale ?
C'est un **faux positif**, très courant pour les petits programmes non signés qui téléchargent d'autres programmes.
Deux choses y contribuent : (1) le fichier n'a pas de **signature numérique** (certificat payant) et n'a pas encore de
« réputation » auprès de Microsoft SmartScreen ; (2) il se comporte comme un installeur (télécharge, décompresse, lance).

Ce qui a été fait dans le code pour ne pas ressembler à un logiciel malveillant :
aucun appel à PowerShell (les raccourcis sont de simples fichiers `.url`), aucune commande `cmd /c ping … & rmdir`
pour se supprimer (la désinstallation se relance depuis un dossier temporaire, comme un désinstalleur classique),
icône et informations de fichier (société, produit, version), code source public sous licence MIT.

Ce qu'il reste à faire pour supprimer l'avertissement :
1. **Signer le programme** : c'est la vraie solution. Options : le programme gratuit pour l'open source de la
   **SignPath Foundation** (le dépôt doit être public avec une licence libre, c'est le cas), ou **Azure Artifact Signing**
   (quelques euros par mois, selon ton pays et ton statut), ou un certificat de signature de code classique (payant).
   Même signé, SmartScreen demande un peu de temps pour accorder sa confiance.
2. **Déclarer le faux positif** à Microsoft pour chaque nouvelle version : https://www.microsoft.com/wdsi/filesubmission
   (« Je pense que ce fichier n'est pas dangereux »). Même démarche chez l'éditeur de ton antivirus s'il en est un autre.
3. En attendant, pour les joueurs : SmartScreen > **Informations complémentaires** > **Exécuter quand même**.
   Si Defender a mis le fichier en quarantaine : Sécurité Windows > Protection contre les virus > Historique de protection > Restaurer.

## Premier lancement
Un petit assistant demande, en console (Entrée = valeur proposée) :
1. le **dossier d'installation** ;
2. les **raccourcis** (bureau et menu) ;
3. les **mises à jour automatiques**.

Ensuite il télécharge le launcher (empreinte SHA-256 vérifiée), s'installe et lance le launcher.
Le fichier téléchargé peut être supprimé : le démarreur s'est copié dans le dossier d'installation.

## Modifier l'installation ou désinstaller
- **Depuis le launcher** : Paramètres > Installation (déplacer le dossier, mises à jour automatiques, raccourcis, désinstaller).
- **Depuis le démarreur** : pendant la mise à jour, appuie sur **M** (ou lance `FelixBootstrap --menu`) pour ouvrir le menu.

### Commandes (sans interface)
| Commande | Effet |
|---|---|
| *(aucune)* | Met à jour (si activé) puis lance le launcher |
| `--menu` | Menu d'options (dossier, mises à jour, raccourcis, réparation, désinstallation) |
| `--update` | Cherche une mise à jour même si les mises à jour automatiques sont coupées |
| `--set auto-update on\|off` | Active ou coupe les mises à jour automatiques |
| `--set shortcuts on\|off`, `--shortcuts create\|remove` | Raccourcis |
| `--move-install <dossier>` | Déplace l'installation (mods et mondes ne bougent pas) |
| `--uninstall [--delete-game-data]` | Désinstalle. Les mods et mondes sont **conservés** sauf avec `--delete-game-data` |
| `--yes` | Ne pose aucune question · `--no-launch` : ne lance pas le launcher · `--wait-pid <n>` : attend la fin du processus n |

## Où sont les fichiers ?
| | Windows | macOS | Linux |
|---|---|---|---|
| Installation (par défaut) | `%LOCALAPPDATA%\FelixLauncher` | `~/Library/Application Support/FelixLauncher` | `~/.local/share/FelixLauncher` |
| Choix du joueur (`bootstrap.json`) | `%APPDATA%\FelixLauncher` | `~/Library/Application Support/FelixLauncher Settings` | `~/.config/felix-launcher` |

```
<installation>/
├─ app/1.0.12/FelixLauncher(.exe) ...   version courante
├─ app/1.0.11/...                        version précédente (retour en arrière)
├─ bootstrap/FelixBootstrap(.exe)        copie du démarreur (cible des raccourcis)
├─ current.json   settings.json   shortcuts.created
├─ tmp/
└─ logs/bootstrap.log
```
`bootstrap.json` est volontairement **hors** de l'installation : il retient où elle se trouve, même après un déplacement.

## Numéro de version (automatique)
Chaque envoi sur `main` publie une release : fichier `VERSION` (ex. `1.0`) + numéro d'exécution → `1.0.1`, `1.0.2`…
Le numéro est injecté à la compilation (`-p:Version=…`) et affiché par `--version`. Pour passer à `1.1.x`, modifie `VERSION`.

## Contrat avec le dépôt `felix-launcher`
Chaque release du launcher contient, pour chaque système :
| Élément | Détail |
|---|---|
| Tag | `vX.Y.Z` |
| `FelixLauncher-<système>.zip` | `<système>` = `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64` ; l'exécutable (`FelixLauncher.exe` ou `FelixLauncher`) est **à la racine** du zip |
| `FelixLauncher-<système>.zip.sha256` | SHA-256 du zip (sans lui, l'installation est refusée) |

Arguments donnés au launcher : `--bootstrapped`, `--install-root <dossier>`, `--bootstrapper <chemin>`,
`--bootstrap-version <v>`, `--bootstrap-config <chemin de bootstrap.json>`.

## Pour les développeurs
Licence MIT. SDK **.NET 10**. `dotnet test` fonctionne partout. Compiler en Native AOT demande, en local, la chaîne de compilation C++
du système (Visual Studio « Desktop C++ » / `clang` + `zlib1g-dev` / Xcode) ; sur GitHub, tout est déjà prêt.
