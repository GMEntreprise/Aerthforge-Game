# Audit des ressources gratuites et open source (phase 2.8.1)

Vérifié le 15/12/2026 depuis le Mac de référence : licences lues sur l'API GitHub et sur les sites, contenus listés par les API officielles. Aucun script externe n'a été exécuté. Seules des textures ont été importées, chacune avec sa source et sa somme de contrôle.

Classement : **ADOPT** (utilisé tel quel), **ADAPT** (une partie est reprise ou réécrite), **REFERENCE** (étudié, rien d'importé), **REJECT**.

## Bibliothèques d'assets

| Source | Licence vérifiée | Contenu utile | Verdict |
|---|---|---|---|
| [Poly Haven](https://polyhaven.com) (API `api.polyhaven.com`) | CC0 1.0 | 876 textures scannées, 1003 HDRI, 522 modèles | **ADOPT** pour les textures et les atlas de feuillage. Les modèles de films (sapin 7,9 M triangles, pin 17,4 M) sont inutilisables tels quels : leurs atlas servent de matière aux plantes construites dans Blender. |
| [ambientCG](https://ambientcg.com) (API `ambientcg.com/api/v2`) | CC0 1.0 | Prairies, sols, pavés, tuiles, bois, plâtres en 2K | **ADOPT** (prairie `Ground037`). |
| [cgbookcase](https://www.cgbookcase.com) | Annoncée CC0. La page licence n'a pas pu être lue automatiquement : site en JavaScript, `/license` en 404. | Textures PBR | **À vérifier à la main** avant tout import. Rien d'importé. |
| [zuujis-cc0](https://github.com/zuujis-cc0) | CC0-1.0 sur chaque dépôt | 100 dépôts miroirs d'ambientCG, de 30 Mo à 820 Mo chacun, soit des dizaines de Go | **REJECT** comme source : c'est un miroir. On prend chaque asset à l'unité sur ambientCG, ce qui évite de télécharger des Go inutiles. |
| [awesome-game-assets](https://github.com/jammyfu/awesome-game-assets) | CC0-1.0 (la liste) | Liens vers des bibliothèques | **REFERENCE** : chaque lien suivi garde sa propre licence. |
| [awesome-3d-assets](https://github.com/glbkit-tools/awesome-3d-assets) | NOASSERTION | Liste de liens | **REFERENCE**. Pas de licence déclarée pour la liste. |

## Projets et démonstrations

| Projet | Licence vérifiée | Pipeline | Verdict |
|---|---|---|---|
| [Unity FontainebleauDemo](https://github.com/Unity-Technologies/FontainebleauDemo) | Aucune licence déclarée sur le dépôt (746 Mo) | HDRP, Unity 2019.3 | **REFERENCE** : photogrammétrie, LayeredLit, brouillard volumétrique. Rien d'importé faute de licence claire. |
| [BOTD-Unity6](https://github.com/Far-From-Here-studio/BOTD-Unity6) | Le dépôt se dit CC0, mais il reconditionne la démo *Book of the Dead*, publiée par Unity sur l'Asset Store sous sa propre licence | HDRP Unity 6 | **REFERENCE**. La source légitime est la page Asset Store de Unity, avec le compte de l'utilisateur. HDRP n'est pas compatible avec notre URP sans portage. |
| [book-of-the-dead-environment-hdrp](https://github.com/Delacrowa/book-of-the-dead-environment-hdrp) | Aucune | HDRP, 2020 | **REJECT** : copie sans licence. |
| [Crest](https://github.com/wave-harmonic/crest) | MIT | **Built-in uniquement.** Les versions URP et HDRP sont payantes sur l'Asset Store. | **REFERENCE**. Notre eau URP a été réécrite (réfraction, absorption). Achat possible plus tard, sur accord. |
| [GPU Vegetation Instancer](https://github.com/Myrmecoman/Unity-GPU-Vegetation-Instancer-HDRP_URP) | MIT | URP/HDRP, dernière mise à jour 10/2024, 428 Mo | **REFERENCE**. Le terrain Unity instancié tient le budget mesuré. À réévaluer si la densité augmente. |
| [MinimalAtmosphere](https://github.com/Fewes/MinimalAtmosphere) | MIT | Built-in | **ADAPT (méthode)** : le ciel 2.8 suit la même méthode publique (diffusion simple de Rayleigh et de Mie, Nishita 1993), réécrite pour URP. Aucun fichier copié. |
| [Unity Graphics](https://github.com/Unity-Technologies/Graphics) | Unity Companion License | Sources URP/HDRP | **REFERENCE** : ce sont les sources de nos packages, déjà installés. |
| Démos Unity Originals (Viking Village, Enemies, The Heretic, Adam) | Licences propres à chaque démo, via l'Asset Store | Variables | **REFERENCE** visuelle. Pas d'import automatique. |

## Ce qui a été importé

Voir `ASSET_REGISTER.md`, section « Phase 2.8 », et les manifestes `Content/ThirdParty/PolyHaven/MANIFEST.json` et `Content/ThirdParty/AmbientCG/MANIFEST.json`. Les tests EditMode `EveryPolyHavenFileIsListedWithItsSourceAndLicence` et `EveryAmbientCgScanIsListedWithItsArchiveChecksum` échouent si un fichier n'a pas de provenance.
