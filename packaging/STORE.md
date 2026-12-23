# Publier BlackScreens sur le Microsoft Store

Ce fichier est un mode d'emploi : il n'y a rien à y remplir. L'identité de l'application (nom, éditeur) est dans `store-identity.json`. Elle vient de Partner Center, page « Identité du produit », et ne change pas d'une version à l'autre.

## Fabriquer le paquet

    powershell -ExecutionPolicy Bypass -File packaging\build-msix.ps1

Le fichier `.msix` est créé dans un nouveau dossier de `artifacts\store`. Il n'est pas signé : le Store s'en charge.

## Première publication

Dans Partner Center, ouvrir BlackScreens et commencer un envoi :

1. Envoyer le fichier `.msix`.
2. Donner l'adresse de confidentialité : https://github.com/BlueBird67/BlackScreens/blob/master/PRIVACY.md
3. Remplir le questionnaire de classification par âge.
4. Copier la justification de `runFullTrust` ci-dessous.
5. Copier les fiches en français et en anglais ci-dessous.
6. Ajouter au moins une capture d'écran, et les images `StoreListing-*.png` de `packaging\Assets` : affiche 1440x2160, carré 2160x2160, vignette 300x300, super héros 3840x2160.
7. Choisir le prix (gratuit) et la visibilité, puis envoyer.

## Publier une mise à jour

1. Augmenter `<Version>` dans `BlackScreens.csproj` : le Store refuse deux fois le même numéro.
2. Compléter la liste des nouveautés dans `README.md` et `MainWindow.xaml`.
3. Lancer les tests : `dotnet test tests/BlackScreens.Tests`
4. Fabriquer le paquet.
5. Dans Partner Center, créer une mise à jour, remplacer le paquet et indiquer les nouveautés.

## Justification de runFullTrust (demandée par le Store)

> BlackScreens is a WPF desktop application. It needs full trust to use Win32 functions: RegisterHotKey for global shortcuts, SetWindowPos to cover a whole monitor and stay on top, and QueryDisplayConfig to identify monitors. It does not run as administrator and does not use the network.

## Fiche en français

**Description courte** : Éteignez virtuellement n'importe quel écran avec un raccourci clavier.

**Description**

Plusieurs écrans, mais un seul vous intéresse ? BlackScreens recouvre les autres d'un écran noir, d'une simple touche.

- Alt+1, Alt+2, Alt+3… pour éteindre ou rallumer un écran
- Alt+0 pour tous les écrans à la fois
- Vos fenêtres ne bougent pas, et le retour est immédiat
- Chaque écran garde son numéro, même après une veille ou un débranchement
- Opacité réglable, ou image de votre choix à la place du noir
- Raccourcis modifiables, clic au travers, lancement au démarrage de Windows

BlackScreens affiche une image noire : l'écran reste allumé électriquement. Gratuit, open source, sans publicité ni collecte de données.

**Mots-clés** : multi-écrans, écran noir, éteindre écran, moniteur, assombrir, concentration, OLED

## Fiche en anglais

**Short description**: Virtually switch off any screen with a keyboard shortcut.

**Description**

Several screens, but only one matters right now? BlackScreens covers the others with a black screen, with a single shortcut.

- Alt+1, Alt+2, Alt+3… to switch a screen off or on
- Alt+0 for all screens at once
- Your windows do not move, and the screen comes back immediately
- Each screen keeps its number, even after sleep or unplugging
- Adjustable opacity, or your own image instead of black
- Shortcuts can be changed, click through, start with Windows

BlackScreens displays a black picture: the monitor itself stays powered on. Free, open source, no ads and no data collection.

**Keywords**: multi monitor, black screen, turn off screen, monitor, dim, focus, OLED
