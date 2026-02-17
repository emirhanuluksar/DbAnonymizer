# DbAnonymizer

![Build Status](https://img.shields.io/badge/build-passing-brightgreen)
![.NET Version](https://img.shields.io/badge/.NET-9.0-purple)
![License](https://img.shields.io/badge/license-MIT-blue)

DbAnonymizer is a high-performance, configuration-driven CLI tool designed to anonymize sensitive Personally Identifiable Information (PII) in PostgreSQL and SQL Server databases. Built with a focus on speed (Dapper) and safety (Dry-Run by default), it ensures your staging and testing environments are compliant and secure.

---

## 🚀 Features

- **Configuration Driven**: Define masking rules simply via `masking-config.json`.
- **Strategy Pattern**: Extensible architecture supporting various masking strategies (Email, Phone, Name, Address, etc.).
- **High Performance**: Utilizes **Dapper** for raw SQL execution and batched updates.
- **Safety First**: Defaults to `--dry-run` to preview changes without modifying data.
- **Realistic Data**: Powered by **Bogus** to generate authentic-looking fake data.
- **Professional UI**: Interactive CLI with progress bars and tables via **Spectre.Console**.
- **Auto-Provisioning**: Automatically creates database and tables with dummy data if missing (perfect for demos).

---

## 🛠 Architecture

The solution follows **SOLID Principles** strictly:

- **Single Responsibility**: Services are decoupled from UI and Data Access.
- **Open/Closed**: New masking strategies can be added without modifying existing code.
- **Dependency Inversion**: High-level modules depend on abstractions (`IDatabaseRepository`, `IMaskingStrategy`, `IUserInterface`).

```mermaid
classDiagram
    class Program {
        +Main()
    }
    class AnonymizerService {
        +RunAnonymizationAsync()
    }
    class IDatabaseRepository {
        <<interface>>
        +GetTableDataAsync()
        +ExecuteBatchAsync()
    }
    class IUserInterface {
        <<interface>>
        +ShowProgressAsync()
        +ShowTable()
    }
    class MaskingConfig {
        +List~TableConfig~ Tables
    }

    Program --> AnonymizerService
    AnonymizerService --> IDatabaseRepository
    AnonymizerService --> IUserInterface
    AnonymizerService --> MaskingConfig
```

---

## 📦 Installation & Usage

1. **Clone the repository**

   ```bash
   git clone https://github.com/emirhanuluksar/DbAnonymizer.git
   cd DbAnonymizer
   ```

2. **Configure your Database**
   Edit `masking-config.json` to point to your target database and define rules.

3. **Run in Dry-Run Mode (Safe)**
   Preview what would change without committing.

   ```bash
   dotnet run -- --dry-run
   ```

4. **Execute Anonymization**
   Commit changes to the database.
   ```bash
   dotnet run -- --force
   ```

---

## ⚙️ Configuration

The `masking-config.json` file controls the entire process.

```json
{
  "ConnectionString": "Host=localhost;Database=mydb;Username=postgres;Password=password",
  "Tables": [
    {
      "Schema": "public",
      "TableName": "Users",
      "PrimaryKeyColumn": "Id",
      "Columns": [
        { "ColumnName": "FullName", "Strategy": "Name" },
        { "ColumnName": "Email", "Strategy": "Email" },
        {
          "ColumnName": "SSN",
          "Strategy": "Fixed",
          "FixedValue": "XXX-XX-XXXX"
        }
      ]
    }
  ]
}
```

### Supported Strategies

- `Email`: Generates realistic emails.
- `Name`: Generates full names.
- `Phone`: Generates phone numbers.
- `Address`: Generates full street addresses.
- `RandomString`: Generates alphanumeric strings.
- `Fixed`: Sets a static value (requires `FixedValue` property).

---

## 💻 Tech Stack

- **.NET 9**
- **Dapper** (ORM)
- **Spectre.Console** (CLI UI)
- **Bogus** (Fake Data)
- **Npgsql** (PostgreSQL Driver)

---

## 🤝 Contributing

1. Fork the project.
2. Create your feature branch (`git checkout -b feature/AmazingFeature`).
3. Commit your changes (`git commit -m 'Add some AmazingFeature'`).
4. Push to the branch (`git push origin feature/AmazingFeature`).
5. Open a Pull Request.

---

**Author**: Emirhan Uluksar
**Version**: 1.0.0
