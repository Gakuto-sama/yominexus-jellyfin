# YomiNexus Connector 0.2

[English](README.md) · [Installation Docker guidée](https://github.com/Gakuto-sama/yominexus/blob/main/docs/installation.md) · [MIT](LICENSE)

Plugin Jellyfin Web pour le conteneur [YomiNexus](https://github.com/Gakuto-sama/yominexus). Ce dépôt est l’unique source du connecteur.

## Installation

Sauvegardez la configuration de Jellyfin. Dans **Tableau de bord → Extensions → Dépôts**, cliquez sur **+**. Nommez le dépôt **YomiNexus**, collez cette URL et enregistrez.

~~~text
https://raw.githubusercontent.com/Gakuto-sama/yominexus-jellyfin/catalog/manifest.json
~~~

1. Si nécessaire, ajoutez aussi le dépôt de **File Transformation** avec `https://www.iamparadox.dev/jellyfin/plugins/manifest.json`.
2. Dans **Catalogue**, installez **File Transformation** puis **YomiNexus Connector**. Redémarrez Jellyfin pendant une pause de lecture.
3. Ouvrez **Mes extensions → YomiNexus Connector**. Avec la stack fournie, saisissez `http://yominexus:8080`. Sur un autre réseau, choisissez une adresse joignable depuis le serveur Jellyfin. L’adresse d’administration facultative doit être joignable depuis votre navigateur.
4. Testez la connexion, activez et enregistrez. Redémarrez Jellyfin après activation, puis rechargez Jellyfin Web. Cherchez le livre ouvert à droite du profil.

Gardez le dépôt pour les mises à jour. Si vous utilisiez déjà l’ancien connecteur, choisissez la mise à jour dans Jellyfin. La version 0.2.1.0 reprend les anciens réglages si la nouvelle configuration est absente. Vérifiez les adresses. Évitez de doubler l’installation avec une copie manuelle de la DLL.

![Livre ouvert dans Jellyfin Web](toolbar.png)

Les services Suwayomi, Komga, Komf et les bibliothèques se configurent dans le conteneur. Aucun script YomiNexus à ajouter dans JavaScript Injector, et aucune route Nginx propre au module à copier. Le proxy normal de Jellyfin reste utilisable.

## Fonctionnement et permissions

Le connecteur utilise la session Jellyfin pour rechercher des séries, demander des chapitres et suivre les demandes. Les administrateurs Jellyfin peuvent les approuver. Dans YomiNexus, ouvrez **Paramètres → Gestion des utilisateurs** pour limiter les comptes autorisés et choisir les sources Suwayomi partagées par ces comptes. Les permissions de lecture des livres publiés restent gérées par Jellyfin.

## Construction et paquet

Cible de cette version : Jellyfin **12.4**, SDK **.NET 10**. Ne pas déclarer compatibles d’autres versions ou des clients natifs indépendants de Jellyfin Web sans les tester.

```sh
dotnet build -c Release
python scripts/package_release.py --assembly bin/Release/net10.0/YomiNexusConnector.dll
```

Le script crée une archive déterministe contenant uniquement le DLL et son empreinte SHA-256. L’option `--download-url https://.../archive.zip` génère aussi un catalogue Jellyfin pour une véritable URL de publication. Elle ne publie rien et n’inclut aucune configuration ou clé locale. Le checksum MD5 du catalogue répond au format Jellyfin ; l’empreinte SHA-256 est fournie séparément.
