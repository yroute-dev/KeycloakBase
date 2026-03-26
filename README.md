# KeycloakTest - Authentifizierung & Autorisierung mit Keycloak

Eine vollständige Demo-Anwendung für .NET 10 mit Keycloak-Authentifizierung, rollenbasierter Autorisierung, Blazor Web App, MAUI und einer Minimal API.

## 📚 Inhalt

- [Architektur-Übersicht](#architektur-übersicht)
- [Voraussetzungen](#voraussetzungen)
- [Einrichtung](#einrichtung)
- [Keycloak Login Setup (Libraries)](#keycloak-login-setup-libraries)
- [Keycloak-Konfiguration](#keycloak-konfiguration)
- [TailwindCSS-Setup](#tailwindcss-setup)
- [Rollen und Berechtigungen](#rollen-und-berechtigungen)
- [API-Dokumentation](#api-dokumentation)
- [Projektstruktur](#projektstruktur)

---

## 🏗️ Architektur-Übersicht

```
┌─────────────────────────────────────────────────────────────────┐
│                    .NET Aspire AppHost                          │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐        │
│  │ Keycloak │  │ MongoDB  │  │  Redis   │  │MongoExpr.│        │
│  │ :8080    │  │ :27017   │  │ :6379    │  │ :8081    │        │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘  └──────────┘        │
│       │             │             │                             │
│  ┌────┴─────────────┴─────────────┴────┐                       │
│  │           API Service               │                       │
│  │   - JWT Bearer Auth                 │                       │
│  │   - ToDo CRUD API                   │                       │
│  │   - FluentValidation                │                       │
│  └────────────────┬────────────────────┘                       │
│                   │                                             │
│  ┌────────────────┴────────────────────┐                       │
│  │         Blazor Web App              │◄──────── Browser      │
│  │   - OpenID Connect                  │                       │
│  │   - TailwindCSS UI                  │                       │
│  └─────────────────────────────────────┘                       │
│                                                                 │
│  ┌─────────────────────────────────────┐                       │
│  │           MAUI App                  │◄──────── Mobile/Desktop│
│  └─────────────────────────────────────┘                       │
└─────────────────────────────────────────────────────────────────┘
```

---

## ⚙️ Voraussetzungen

- **.NET 10 SDK** oder höher
- **Docker Desktop** (muss laufen!)
- **Node.js** (v18+) für TailwindCSS
- **Visual Studio 2022** (empfohlen) oder VS Code

---

## 🚀 Einrichtung

### 1. Repository klonen und Abhängigkeiten installieren

```bash
# Projekt öffnen
cd KeycloakTest

# NuGet-Pakete wiederherstellen
dotnet restore

# Projekt bauen
dotnet build
```

### 2. TailwindCSS einrichten

```bash
# In das Web-Projekt wechseln
cd KeycloakTest/KeycloakTest.Web

# npm-Pakete installieren
npm install

# CSS einmalig bauen
npm run css:build

# ODER für Entwicklung (Watch-Mode)
npm run css:watch
```

### 3. Anwendung starten

```bash
# Zurück zum Solution-Root
cd ..

# AppHost starten (startet alle Container automatisch)
dotnet run --project KeycloakTest.AppHost
```

Das Aspire Dashboard öffnet sich automatisch unter: https://localhost:15xxx

---

## 🔐 Keycloak Login Setup (Libraries)

Die Keycloak/Login-Logik ist in drei Projekte ausgelagert:

- `YRoute.Keycloak.Base` (gemeinsame DTOs und Interfaces)
- `YRoute.Keycloak.Maui` (MAUI/OIDC/PKCE)
- `YRoute.Keycloak.Web` (Blazor/OpenIdConnect)

### MAUI integrieren

1. Referenzen hinzufügen: `YRoute.Keycloak.Base`, `YRoute.Keycloak.Maui`
2. In `MauiProgram.cs`:

   - `builder.Services.AddKeycloakMaui(builder.Configuration);`
   - `MauiAppServices.SetProvider(app.Services);`

### Blazor Web integrieren

1. Referenzen hinzufügen: `YRoute.Keycloak.Base`, `YRoute.Keycloak.Web`
2. In `Program.cs`:

   - `var keycloakConfig = builder.AddKeycloakWeb();`
   - `app.UseKeycloakWeb();`
   - `app.MapKeycloakEndpoints();`
   - `app.LogKeycloakConfiguration(keycloakConfig, builder.Configuration);`

### Hinweis zu Kommentaren

Neu hinzugefügter oder nicht auslagerbarer Code ist mit `### Keycloak Login Code` markiert.

---

## 🎨 Keycloak Login Theme „yroute“

- Das Theme liegt unter `KeycloakThemes/yroute` und enthält Logo, CSS und Übersetzungen, die sich am Layout von [yroute.de](https://yroute.de/) orientieren.
- Der AppHost bindet den Ordner automatisch nach `/opt/keycloak/themes` und macht ihn im Container verfügbar.
- Theme aktivieren: **Realm Settings → Themes → Login Theme → `yroute` → Save**.
- Anpassungen (Farben, Schrift, Logo) können direkt über die Dateien `theme.properties`, `login/resources/css/styles.css` und die SVG-/Message-Dateien erfolgen; Aspire-Neustart lädt die Änderungen.

---

## 🔐 Keycloak-Konfiguration

Nach dem ersten Start muss Keycloak konfiguriert werden:

### 1. Keycloak Admin-Konsole öffnen

- URL: http://localhost:8080/admin
- Standard-Login: `admin` / `admin` (kann in AppHost geändert werden)

### 2. Realm erstellen

1. Klicke auf das Dropdown oben links (zeigt "master")
2. **"Create Realm"** klicken
3. Name: `keycloaktest`
4. **"Create"** klicken

### 3. Clients erstellen

#### Web Client (für Blazor Web App)

1. Gehe zu **Clients** → **Create client**
2. **Client ID**: `web-client`
3. **Client authentication**: `On` (Confidential Client)
4. **Valid redirect URIs**: `https://localhost:*/*`, `http://localhost:*/*`
5. **Web origins**: `+`
6. Speichern und **Client Secret** kopieren (unter Credentials-Tab)  MzjmjBzUZMcsVE7UZxERnYsCj3ErUsB7  

#### API Client (für die API)

1. Gehe zu **Clients** → **Create client**
2. **Client ID**: `api-client`
3. **Client authentication**: `Off` (Public Client)
4. **Standard flow**: Deaktivieren
5. **Direct access grants**: Aktivieren
6. Speichern

### 4. Rollen erstellen

1. Gehe zu **Realm roles** → **Create role**
2. Erstelle drei Rollen:
   - `admin`
   - `edit`
   - `readonly`

### 5. Client Scopes konfigurieren

1. Gehe zu **Client scopes** → **Create client scope**
2. Name: `roles`
3. Speichern
4. **Mappers** Tab → **Add mapper** → **By configuration**
5. Wähle **"Realm Roles"**
6. Konfiguriere:
   - Name: `realm roles`
   - Token Claim Name: `role`
   - Add to ID token: `On`
   - Add to access token: `On`
   - Add to userinfo: `On`

7. Gehe zurück zu **Clients** → `web-client` → **Client scopes**
8. **Add client scope** → `roles` → **Add** (als Default)

### 6. Testbenutzer erstellen

1. Gehe zu **Users** → **Create new user**
2. Erstelle Benutzer:

| Username | Email | Rollen |
|----------|-------|--------|
| admin | admin@test.de | admin |
| editor | editor@test.de | edit |
| reader | reader@test.de | readonly |

3. Für jeden Benutzer:
   - **Credentials** Tab → **Set password** → `Password123!`
   - **Temporary**: `Off`
   - **Role mapping** Tab → **Assign role** → Entsprechende Rolle zuweisen

### 7. Client Secret in der App konfigurieren

Das Client Secret muss in der App konfiguriert werden:

```bash
# User Secrets für Web-Projekt setzen
cd KeycloakTest/KeycloakTest.Web
dotnet user-secrets set "Keycloak:ClientSecret" "DEIN_CLIENT_SECRET"
```

Oder in `appsettings.Development.json`:

```json
{
  "Keycloak": {
    "Realm": "keycloaktest",
    "ClientId": "web-client",
    "ClientSecret": "DEIN_CLIENT_SECRET"
  }
}
```

---

## 🎨 TailwindCSS-Setup

### Entwicklung

```bash
cd KeycloakTest/KeycloakTest.Web
npm run css:watch
```

Dieser Befehl überwacht Änderungen und kompiliert CSS automatisch.

### Produktion

```bash
npm run css:build
```

### CSS-Datei Pfade

- **Eingabe**: `KeycloakTest.Web/Styles/app.css`
- **Ausgabe**: `KeycloakTest.Web/wwwroot/css/app.css`

---

## 👥 Rollen und Berechtigungen

| Aktion | readonly | edit | admin |
|--------|----------|------|-------|
| ToDos anzeigen | ✅ | ✅ | ✅ |
| ToDo als erledigt markieren (PATCH) | ✅ | ✅ | ✅ |
| ToDo erstellen | ❌ | ✅ | ✅ |
| ToDo bearbeiten (PUT) | ❌ | ✅ | ✅ |
| ToDo löschen | ❌ | ✅ | ✅ |
| Benutzer verwalten | ❌ | ❌ | ✅ |

### Besonderheit: PATCH für readonly

Die `readonly`-Rolle kann ToDos als "erledigt" markieren. Dies ist ein bewusstes Design für den Anwendungsfall, dass Aufgaben von verschiedenen Personen abgearbeitet, aber nicht geändert werden können.

---

## 📡 API-Dokumentation

### Base URL

- Development: `https://localhost:5xxx`
- OpenAPI: `/openapi/v1.json`

### Authentifizierung

Alle API-Aufrufe (außer `/api/test/public`) erfordern einen gültigen JWT Bearer Token im Header:

```http
Authorization: Bearer <access_token>
```

### Endpunkte

#### ToDos

| Methode | Pfad | Beschreibung | Berechtigung |
|---------|------|--------------|--------------|
| GET | /api/todos | Liste aller ToDos | CanRead |
| GET | /api/todos/{id} | Einzelnes ToDo | CanRead |
| POST | /api/todos | ToDo erstellen | CanEdit |
| PUT | /api/todos/{id} | ToDo aktualisieren | CanEdit |
| PATCH | /api/todos/{id}/completed | Status ändern | CanRead |
| DELETE | /api/todos/{id} | ToDo löschen | CanEdit |

#### Test-Endpunkte

| Methode | Pfad | Beschreibung |
|---------|------|--------------|
| GET | /api/test/public | Öffentlich |
| GET | /api/test/me | Benutzerinfo |
| GET | /api/test/roles | Rollen des Benutzers |
| GET | /api/test/admin-only | Nur Admin |
| GET | /api/test/can-edit | Admin oder Edit |
| GET | /api/test/can-read | Alle Rollen |

### Request/Response Beispiele

#### ToDo erstellen

```http
POST /api/todos
Content-Type: application/json
Authorization: Bearer <token>

{
  "title": "Dokumentation schreiben",
  "description": "README für das Projekt erstellen",
  "priority": 1,
  "dueDate": "2025-01-15"
}
```

Response:
```json
{
  "id": "507f1f77bcf86cd799439011",
  "title": "Dokumentation schreiben",
  "description": "README für das Projekt erstellen",
  "isCompleted": false,
  "priority": 1,
  "dueDate": "2025-01-15T00:00:00Z",
  "userId": "keycloak-user-id",
  "userTimeZone": "Europe/Berlin",
  "userCulture": "de-DE",
  "createdAt": "2025-01-10T10:30:00Z",
  "updatedAt": null,
  "updatedBy": null
}
```

---

## 📁 Projektstruktur

```
KeycloakTest/
├── KeycloakTest.AppHost/          # Aspire Orchestrierung
│   └── AppHost.cs                 # Container-Konfiguration
│
├── KeycloakTest.ApiService/       # Backend API
│   ├── Authorization/             # Authorization Policies
│   ├── Dtos/                      # Data Transfer Objects
│   ├── Endpoints/                 # Minimal API Endpoints
│   ├── Models/                    # MongoDB Entitäten
│   ├── Services/                  # Business Logic
│   ├── Validators/                # FluentValidation
│   └── Program.cs                 # API Konfiguration
│
├── KeycloakTest.Web/              # Blazor Server Web App
│   ├── Components/                # Blazor Komponenten
│   ├── Services/                  # Auth & Profile Services
│   ├── Styles/                    # TailwindCSS Source
│   ├── wwwroot/css/               # Kompiliertes CSS
│   └── Program.cs                 # Web App Konfiguration
│
├── KeycloakTest.Shared/           # Gemeinsame Komponenten
│   ├── Components/                # Shared Blazor Components
│   ├── Layout/                    # MainLayout, NavMenu
│   ├── Pages/                     # Shared Pages
│   └── Services/                  # Shared Interfaces
│
├── KeycloakTest/                  # MAUI App
│   └── (Mobile/Desktop Clients)
│
├── KeycloakTest.ServiceDefaults/  # Aspire Service Defaults
│
└── KeycloakTest.Tests/            # Unit/Integration Tests
```

---

## 🧪 Testen

### API testen

1. Starte die Anwendung
2. Öffne http://localhost:5xxx/openapi/v1.json
3. Oder nutze die Test-Seite unter `/test`

### Verschiedene Rollen testen

1. Melde dich mit verschiedenen Benutzern an
2. Teste die ToDo-Liste und Bearbeitungsfunktionen
3. Beachte, welche Buttons je nach Rolle sichtbar sind

---

## 🐛 Troubleshooting

### Problem: "Connection refused" zu Keycloak

- Stelle sicher, dass Docker läuft
- Warte einige Sekunden nach dem Start (Keycloak braucht Zeit)

### Problem: "Invalid redirect_uri"

- Prüfe die "Valid redirect URIs" im Keycloak Client
- Füge `https://localhost:*/*` und `http://localhost:*/*` hinzu

### Problem: "Token validation failed"

- Prüfe ob der Realm-Name korrekt ist (`keycloaktest`)
- Prüfe das Client Secret

### Problem: CSS-Styles werden nicht angezeigt

```bash
cd KeycloakTest/KeycloakTest.Web
npm install
npm run css:build
```

### Problem: Rollen werden nicht erkannt

- Stelle sicher, dass der `roles` Client Scope zum Client hinzugefügt ist
- Prüfe den Mapper für Realm Roles

---

## 📝 Lizenz

MIT License - Frei für Lern- und Demonstrationszwecke.

---

## 🤝 Weitere Ressourcen

- [Keycloak Dokumentation](https://www.keycloak.org/documentation)
- [.NET Aspire Docs](https://learn.microsoft.com/dotnet/aspire/)
- [Blazor Dokumentation](https://learn.microsoft.com/aspnet/core/blazor/)
- [TailwindCSS](https://tailwindcss.com/docs)
- [FluentValidation](https://docs.fluentvalidation.net/)
