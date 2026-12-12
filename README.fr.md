# YomiNexus Connector 0.2

[English](README.md) · [Installation Docker guidée](https://github.com/Gakuto-sama/yominexus/blob/main/docs/installation.md) · [MIT](LICENSE)

Plugin Jellyfin Web pour le conteneur [YomiNexus](https://github.com/Gakuto-sama/yominexus). Ce dépôt est l’unique source du connecteur.

## Installation

1. Installer **File Transformation** pour Jellyfin 12.4 depuis le catalogue `https://www.iamparadox.dev/jellyfin/plugins/manifest.json`.
2. Dans Actions, télécharger l’archive d’une validation réussie de la branche principale quand elle est disponible. Extraire cette archive, vérifier la somme SHA-256 puis décompresser le ZIP intérieur. Placer `YomiNexusConnector.dll` dans le sous-dossier `YomiNexusConnector` des plugins Jellyfin. Redémarrer Jellyfin en dehors des lectures.
3. Ouvrir les réglages **YomiNexus Connector** dans Jellyfin.
4. Renseigner l’adresse du conteneur accessible depuis Jellyfin, par exemple `http://yominexus:8080`. Les deux conteneurs doivent partager un réseau Docker, ou disposer d’une autre liaison autorisée.
5. Si nécessaire, renseigner l’adresse d’administration accessible au navigateur. Elle peut différer du nom Docker interne.
6. Enregistrer, tester la liaison et activer le connecteur. Redémarrer Jellyfin et recharger les clients après activation ou désactivation.

Les services Suwayomi, Komga, Komf et les bibliothèques se configurent dans le conteneur. Aucun script YomiNexus à ajouter dans JavaScript Injector, et aucune route Nginx propre au module à copier. Le proxy normal de Jellyfin reste utilisable.

## Fonctionnement et permissions

Le connecteur charge automatiquement `YomiNexus/loader.js`, puis relaie le pont et les trois opérations de demandes. Il tient compte du chemin de base Jellyfin. Seuls `search`, `create` et `list` sont relayés ; l’administration du conteneur n’est pas exposée par ce relais.

Le chargeur fonctionne même lorsque la page reste longtemps sur la connexion Jellyfin : il charge le pont une seule fois, sans attendre une session ni installer une boucle de contrôle. Les opérations du pont vérifient ensuite le compte connecté. Le workflow `Validation` compile le connecteur .NET 10/Jellyfin 12.4 et exécute le test de chargement et de doublons avant fusion.

Les opérations requièrent une session Jellyfin et le conteneur revérifie le compte. Les tests de liaison sont réservés aux administrateurs. Les réponses d’images restent diffusées progressivement ; elles ne sont pas assemblées en mémoire par le connecteur.

L’interrupteur coupe le chargeur et les transformations après le redémarrage/rechargement annoncé. La désactivation native et la désinstallation Jellyfin sont également testées. Un onglet déjà ouvert doit être rechargé pour retirer le JavaScript déjà exécuté.

Si la structure du lecteur natif n’est pas reconnue, sa ressource reste intacte. La présence de ce repli ne démontre pas une lecture Komga page par page : celle-ci doit être testée avec une association et un service Komga réels.

## Mise à jour de l’interface manga

Le conteneur livre le pont JavaScript utilisé par Jellyfin Web. Les mises à jour de la recherche, des demandes, du suivi et de l’assemblage des tomes se déploient donc avec l’image YomiNexus. Recharge Jellyfin Web pour vérifier l’interface avec le connecteur déjà installé.

Pour tester le parcours, ouvre YomiNexus dans Jellyfin, lance une recherche, sélectionne des chapitres, puis vérifie **Demandes et téléchargements**. Cette vue réunit les demandes et la file Suwayomi ; pause, reprise et relance des erreurs restent réservées aux administrateurs et affectent la file partagée. **Séries suivies** distingue la publication chez le fournisseur de la complétude officielle et permet une vérification des nouveautés ou un suivi toutes les douze heures.

Dans **Compléter la série**, la recherche des tomes, les chapitres manquants et le suivi d’assemblage restent intégrés dans Jellyfin. Le conteneur propose aussi sa propre recherche et création de demandes. Les liens explicites vers son administration nécessitent sa propre connexion ; `MANGA_ADMIN_PUBLIC_URL` reste une adresse d’administration accessible au navigateur.

Les compléments confirmés conservent la bibliothèque de la série et leur provenance, y compris avec plusieurs fournisseurs. Les originaux sont conservés après assemblage ; le nettoyage des fiches Komga remplacées et le tri des tomes sont gérés par le conteneur. Ces fonctionnalités utilisent le relais existant : aucun changement du binaire du connecteur, aucun script injecté ni modification des fichiers Jellyfin n’est nécessaire pour ce lot. La recette finale sur installation vierge et un appareil Android physique reste à compléter.

## Construction et paquet

Cible de cette version : Jellyfin **12.4**, SDK **.NET 10**. Ne pas déclarer compatibles d’autres versions ou des clients natifs indépendants de Jellyfin Web sans les tester.

```sh
dotnet build -c Release
python scripts/package_release.py --assembly bin/Release/net10.0/YomiNexusConnector.dll
```

Le script crée une archive déterministe contenant uniquement le DLL et son empreinte SHA-256. L’option `--download-url https://.../archive.zip` génère aussi un catalogue Jellyfin pour une véritable URL de publication. Elle ne publie rien et n’inclut aucune configuration ou clé locale. Le checksum MD5 du catalogue répond au format Jellyfin ; l’empreinte SHA-256 est fournie séparément.
