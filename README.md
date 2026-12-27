# MediBook

MediBook est une application web de gestion des rendez-vous médicaux. Elle met en relation des patients et des médecins, et permet à chacun d'accéder aux fonctionnalités correspondant à son rôle.

## Fonctionnalités

### Patient

- Créer un compte et se connecter.
- Consulter les médecins, leurs spécialités et les créneaux disponibles.
- Demander un rendez-vous en choisissant un créneau et en indiquant éventuellement un motif.
- Consulter la liste de ses rendez-vous et leur statut.

### Médecin

- Accéder à son espace médecin et gérer son profil professionnel.
- Ajouter et supprimer des créneaux de disponibilité futurs.
- Consulter ses rendez-vous et les demandes associées.
- Confirmer ou refuser une demande de rendez-vous.

### Administrateur

- Consulter le tableau de bord et les utilisateurs.
- Ajouter, modifier et gérer les profils des médecins.
- Consulter les rendez-vous et mettre à jour leur statut.

## Technologies

- **Framework** : ASP.NET Core MVC et Razor Pages
- **Langage** : C#
- **Authentification et rôles** : ASP.NET Core Identity
- **Accès aux données** : Entity Framework Core
- **Base de données** : SQLite
- **Version cible** : .NET 10

## Prérequis

- Le SDK .NET 10
- Un navigateur web récent

Vérifiez l'installation du SDK avec :

```powershell
dotnet --version
```

## Installation et lancement

Depuis le dossier du projet, exécutez :

```powershell
dotnet restore
dotnet run
```

Ouvrez ensuite l'adresse indiquée par la commande dans le terminal. Par défaut, le projet démarre sur `http://localhost:5000`.

Au démarrage, l'application applique les migrations Entity Framework Core, initialise les rôles et prépare des médecins et des créneaux de démonstration lorsque nécessaire.

Pour compiler le projet sans le lancer :

```powershell
dotnet build
```

## Configuration

La chaîne de connexion SQLite est définie dans `appsettings.json` sous `ConnectionStrings:DefaultConnection`. Par défaut, la base de données est le fichier `MediBook.db` à la racine du projet.

La création d'un compte administrateur est facultative. Pour en configurer un, fournissez **les deux** paramètres suivants à l'application :

- `AdminAccount__Email`
- `AdminAccount__Password`

Ces paramètres peuvent être fournis sous forme de variables d'environnement ou via le gestionnaire de secrets .NET. Ne stockez pas de vrais mots de passe dans le dépôt.

## Organisation du projet

| Dossier ou fichier | Rôle |
| --- | --- |
| `Controllers/` | Contrôleurs MVC pour les médecins, rendez-vous, l'espace médecin et l'administration |
| `Models/` | Entités métier et statuts des rendez-vous |
| `ViewModels/` | Modèles utilisés pour transmettre les données aux vues |
| `Views/` | Vues de l'application MVC |
| `Pages/` | Pages Razor, notamment celles liées à l'identité |
| `Data/` | Contexte Entity Framework Core et initialisation des données |
| `Migrations/` | Migrations de la base de données |
| `Services/` | Services de l'application |
| `wwwroot/` | Fichiers statiques : CSS, JavaScript et images |
| `Program.cs` | Configuration des services, de l'identité, de la base et des routes |
