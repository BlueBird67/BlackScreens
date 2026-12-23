# Publier BlackScreens sur le Microsoft Store

## Étapes

1. Créer le compte développeur individuel (gratuit) sur https://storedeveloper.microsoft.com
2. Dans Partner Center, créer une application MSIX et réserver le nom.
3. (Fait) Ouvrir « Identité du produit » et recopier les valeurs dans `store-identity.json` :
   - `Name` : Package/Identity/Name
   - `Publisher` : Package/Identity/Publisher (commence par `CN=`)
   - `PublisherDisplayName` : Package/Properties/PublisherDisplayName
   - `DisplayName` : le nom réservé
   - `Provisional` : `false`
4. Augmenter `<Version>` dans `BlackScreens.csproj` : le Store refuse deux fois le même numéro.
5. `powershell -ExecutionPolicy Bypass -File packaging\build-msix.ps1`
6. Envoyer le fichier `.msix` créé dans `artifacts\store`. Il n'est pas signé : le Store s'en charge.
7. Remplir la fiche avec les textes ci-dessous, puis publier.

Adresse de confidentialité : https://github.com/BlueBird67/BlackScreens/blob/master/PRIVACY.md
(elle existe seulement une fois `PRIVACY.md` envoyé sur `master`).

Icône de la fiche : `Assets\StoreListing-300x300.png`. Au moins une capture d'écran est à fournir.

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
